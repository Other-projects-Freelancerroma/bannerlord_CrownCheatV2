using System;
using Stopwatch = System.Diagnostics.Stopwatch;

using CrownCheatV2.Settings;
using CrownCheatV2.Core;
using CrownCheatV2.UI.ViewModels;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.Data;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace CrownCheatV2.UI
{
    public static class CrownCheatUI
    {
        // ==========================================
        // РЕСУРСЫ ИНТЕРФЕЙСА
        // ==========================================

        private static CrownCheatGlobalLayer _globalLayer;

        private static GauntletMovieIdentifier _movie;

        private static CrownCheatViewModel _viewModel;

        private static GameStateManager _stateManager;

        // ==========================================
        // КОНТЕКСТ ИНТЕРФЕЙСА
        // ==========================================

        private static Campaign _ownerCampaign;

        private static GameState _ownerState;

        // ==========================================
        // СОСТОЯНИЕ ИНТЕРФЕЙСА
        // ==========================================

        private static bool _isOpening;

        private static bool _isClosing;

        private static bool _isPausedByUs;

        private static bool _layerRegistered;

        private static bool _stateDisabled;

        public static bool IsOpen =>
            _globalLayer != null;

        // ==========================================
        // АВТОМАТИЧЕСКИЙ ВОЗВРАТ ИЗ КАТАЛОГОВ
        // ==========================================

        private static Campaign _returnCampaign;

        private static MapState _returnMapState;

        private static GameState _catalogState;

        private static float _catalogOpenTimeout;

        private const float CatalogOpenTimeout = 3f;

        // ==========================================
        // ОТКРЫТИЕ ЧИТ-МЕНЮ
        // ==========================================

        public static void Open()
        {
            if (IsOpen ||
                _isOpening ||
                _isClosing ||
                Campaign.Current == null)
            {
                return;
            }

            Stopwatch openTimer = Stopwatch.StartNew();

            CancelCatalogReturn();

            _isOpening = true;

            try
            {
                // Запоминаем владельца интерфейса
                // до создания ресурсов.

                _ownerCampaign =
                    Campaign.Current;

                _stateManager =
                    GameStateManager.Current;

                _ownerState =
                    _stateManager?.ActiveState;

                // ==================================
                // СОЗДАНИЕ ИНТЕРФЕЙСА
                // ==================================

                _viewModel =
                    new CrownCheatViewModel();

                long viewModelMs = openTimer.ElapsedMilliseconds;

                _globalLayer =
                    new CrownCheatGlobalLayer(
                        "CrownCheatV2Layer",
                        250);

                GauntletLayer layer =
                    _globalLayer.GauntletLayer;

                layer.IsFocusLayer = true;

                long movieStartMs = openTimer.ElapsedMilliseconds;

                _movie = layer.LoadMovie(
                    "CrownCheatV2Panel",
                    _viewModel);

                long movieMs = openTimer.ElapsedMilliseconds - movieStartMs;

                if (_movie == null)
                {
                    throw new InvalidOperationException(
                        "Не удалось загрузить CrownCheatV2Panel.");
                }

                // ==================================
                // УПРАВЛЕНИЕ И ФОКУС
                // ==================================

                layer.InputRestrictions.SetInputRestrictions(
                    true,
                    InputUsageMask.All);

                _layerRegistered = true;

                ScreenManager.AddGlobalLayer(
                    _globalLayer,
                    true);

                ScreenManager.TrySetFocus(layer);

                // ==================================
                // БЛОКИРОВКА ИГРОВОГО СОСТОЯНИЯ
                // ==================================

                if (_stateManager != null)
                {
                    _stateDisabled = true;

                    _stateManager.RegisterActiveStateDisableRequest(
                        _globalLayer);
                }

                // ==================================
                // ПАУЗА
                // ==================================

                if (!MBCommon.IsPaused)
                {
                    _isPausedByUs = true;

                    MBCommon.PauseGameEngine();
                }

                CheatLogger.Info(
                    $"Меню открыто. UI: vm={viewModelMs} ms; " +
                    $"movie={movieMs} ms; " +
                    $"total={openTimer.ElapsedMilliseconds} ms.");
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Ошибка открытия меню.",
                    ex);

                // Освобождаем даже частично
                // созданные ресурсы.

                Close();

                TryCleanup(
                    "Сообщение об ошибке открытия",
                    () => InformationManager.DisplayMessage(
                        new InformationMessage(
                            "CrownCheat V2: ошибка открытия меню.",
                            Colors.Red)));
            }
            finally
            {
                _isOpening = false;
            }
        }

        // ==========================================
        // ПРОВЕРКА КОНТЕКСТА ИНТЕРФЕЙСА
        // ==========================================

        private static bool IsCurrentContext()
        {
            if (_ownerCampaign == null ||
                !ReferenceEquals(
                    Campaign.Current,
                    _ownerCampaign))
            {
                return false;
            }

            if (!ReferenceEquals(
                    GameStateManager.Current,
                    _stateManager))
            {
                return false;
            }

            GameState activeState =
                GameStateManager.Current?.ActiveState;

            return ReferenceEquals(
                activeState,
                _ownerState);
        }

        // ==========================================
        // ПРОВЕРКА ПРИНАДЛЕЖНОСТИ СЛОЯ
        // ==========================================

        internal static bool IsActiveLayer(
            CrownCheatGlobalLayer layer)
        {
            return layer != null &&
                   !_isOpening &&
                   !_isClosing &&
                   ReferenceEquals(
                       layer,
                       _globalLayer) &&
                   IsCurrentContext();
        }

        // ==========================================
        // ЗАКРЫТИЕ ПРИ СМЕНЕ КОНТЕКСТА
        // ==========================================

        internal static bool CloseIfContextChanged()
        {
            if (!IsOpen ||
                _isOpening ||
                _isClosing)
            {
                return false;
            }

            if (IsCurrentContext())
                return false;

            CheatLogger.Info(
                "Игровое состояние изменилось. " +
                "Закрытие чит-меню.");

            Close();

            return true;
        }

        // ==========================================
        // ОТКРЫТИЕ ВАНИЛЬНОГО КАТАЛОГА
        // ==========================================

        internal static void OpenCatalog(
            Action openScreen)
        {
            if (openScreen == null)
                return;

            Campaign campaign =
                Campaign.Current;

            MapState mapState =
                GameStateManager.Current?.ActiveState
                    as MapState;

            if (campaign == null ||
                mapState == null)
            {
                throw new InvalidOperationException(
                    "Каталог доступен только на глобальной карте.");
            }

            CancelCatalogReturn();

            // Закрываем чит-меню и освобождаем
            // управление перед открытием экрана игры.
            //
            // Выбранные фильтры сохраняются
            // внутри метода Close().

            Close();

            try
            {
                openScreen();

                // Запоминаем исходную кампанию
                // и состояние глобальной карты.

                _returnCampaign = campaign;
                _returnMapState = mapState;

                _catalogOpenTimeout =
                    CatalogOpenTimeout;

                GameState activeState =
                    GameStateManager.Current?.ActiveState;

                if (IsCatalogState(activeState))
                {
                    _catalogState = activeState;
                }

                CheatLogger.Info(
                    "Ожидается возврат из каталога.");
            }
            catch
            {
                CancelCatalogReturn();

                throw;
            }
        }

        // ==========================================
        // ПРОВЕРКА ВОЗВРАТА ИЗ КАТАЛОГА
        // ==========================================

        internal static bool UpdateCatalogReturn(
            float dt,
            bool isMapScreen)
        {
            if (_returnCampaign == null)
                return false;

            if (!ReferenceEquals(
                    Campaign.Current,
                    _returnCampaign) ||
                IsOpen)
            {
                CancelCatalogReturn();

                return false;
            }

            if (_isOpening ||
                _isClosing)
            {
                return false;
            }

            GameState activeState =
                GameStateManager.Current?.ActiveState;

            // Ожидаем фактического открытия
            // магазина или экрана набора войск.

            if (_catalogState == null)
            {
                if (IsCatalogState(activeState))
                {
                    _catalogState = activeState;
                }
                else
                {
                    if (dt > 0f)
                    {
                        _catalogOpenTimeout -= dt;
                    }

                    if (_catalogOpenTimeout <= 0f)
                    {
                        CheatLogger.Warning(
                            "Каталог не открылся. " +
                            "Автоматический возврат отменён.");

                        CancelCatalogReturn();
                    }
                }

                return false;
            }

            // Пока ванильный экран активен,
            // чит-меню не открываем.

            if (ReferenceEquals(
                    activeState,
                    _catalogState))
            {
                return false;
            }

            // Не восстанавливаем старый запрос
            // после смены состояния карты.

            if (activeState is MapState &&
                !ReferenceEquals(
                    activeState,
                    _returnMapState))
            {
                CancelCatalogReturn();

                return false;
            }

            // Возвращаемся строго в исходное
            // состояние глобальной карты.

            if (!ReferenceEquals(
                    activeState,
                    _returnMapState) ||
                !isMapScreen)
            {
                return false;
            }

            // Сначала очищаем запрос, чтобы
            // возврат не произошёл повторно.

            CancelCatalogReturn();

            CheatLogger.Info(
                "Возврат из каталога в чит-меню.");

            Open();

            return IsOpen;
        }

        private static bool IsCatalogState(
            GameState state)
        {
            return state is InventoryState ||
                   state is PartyState;
        }

        // ==========================================
        // ОТМЕНА АВТОМАТИЧЕСКОГО ВОЗВРАТА
        // ==========================================

        internal static void CancelCatalogReturn()
        {
            _returnCampaign = null;

            _returnMapState = null;

            _catalogState = null;

            _catalogOpenTimeout = 0f;
        }

        // ==========================================
        // ЗАВЕРШЕНИЕ РАБОТЫ ИНТЕРФЕЙСА
        // ==========================================

        internal static void Shutdown()
        {
            CancelCatalogReturn();

            if (IsOpen ||
                _isOpening)
            {
                Close();
            }
            else
            {
                // Даже если меню уже закрыто,
                // сохраняем ожидающие изменения.

                TryCleanup(
                    "Сохранение настроек",
                    () => CheatSettings.SaveSettings());
            }
        }

        // ==========================================
        // ЗАКРЫТИЕ ЧИТ-МЕНЮ
        // ==========================================

        public static void Close()
        {
            if (_isClosing)
                return;

            if (!IsOpen &&
                !_isOpening)
            {
                return;
            }

            _isClosing = true;

            try
            {
                CancelCatalogReturn();

                // ==================================
                // ЗАПОМИНАНИЕ ВЫБОРА В КАТАЛОГАХ
                // ==================================

                // Сохраняем выбранные фильтры до
                // освобождения старого интерфейса.
                //
                // Ошибка сохранения выбора не должна
                // препятствовать закрытию меню.

                TryCleanup(
                    "Сохранение выбора каталогов",
                    () => _viewModel?.SaveCatalogSelections());

                // Сохраняем локальные ссылки,
                // необходимые для очистки.

                CrownCheatGlobalLayer globalLayer =
                    _globalLayer;

                GauntletMovieIdentifier movie =
                    _movie;

                GameStateManager stateManager =
                    _stateManager;

                bool layerRegistered =
                    _layerRegistered;

                bool stateDisabled =
                    _stateDisabled;

                bool pausedByUs =
                    _isPausedByUs;

                // Сначала исключаем повторное
                // использование старого интерфейса.

                _globalLayer = null;
                _movie = null;
                _viewModel = null;
                _stateManager = null;

                _ownerCampaign = null;
                _ownerState = null;

                _layerRegistered = false;
                _stateDisabled = false;
                _isPausedByUs = false;

                // Ошибка сохранения не должна
                // мешать освобождению интерфейса.

                TryCleanup(
                    "Сохранение настроек",
                    () => CheatSettings.SaveSettings());

                TryCleanup(
                    "Скрытие подсказки",
                    () => InformationManager.HideTooltip());

                // ==================================
                // ОСВОБОЖДЕНИЕ ИНТЕРФЕЙСА
                // ==================================

                if (globalLayer != null)
                {
                    GauntletLayer layer =
                        globalLayer.GauntletLayer;

                    TryCleanup(
                        "Снятие ограничений ввода",
                        () => layer.InputRestrictions
                            .ResetInputRestrictions());

                    TryCleanup(
                        "Отключение фокусного слоя",
                        () => layer.IsFocusLayer = false);

                    TryCleanup(
                        "Снятие фокуса",
                        () => ScreenManager.TryLoseFocus(
                            layer));

                    if (movie != null)
                    {
                        TryCleanup(
                            "Освобождение интерфейса",
                            () => layer.ReleaseMovie(
                                movie));
                    }

                    if (layerRegistered)
                    {
                        TryCleanup(
                            "Удаление глобального слоя",
                            () => ScreenManager.RemoveGlobalLayer(
                                globalLayer,
                                true));
                    }

                    if (stateDisabled &&
                        stateManager != null)
                    {
                        TryCleanup(
                            "Восстановление игрового состояния",
                            () => stateManager
                                .UnregisterActiveStateDisableRequest(
                                    globalLayer));
                    }
                }

                // ==================================
                // ВОССТАНОВЛЕНИЕ ПАУЗЫ
                // ==================================

                // Снимаем только ту паузу,
                // которую установил наш мод.

                if (pausedByUs)
                {
                    TryCleanup(
                        "Снятие паузы",
                        () => MBCommon.UnPauseGameEngine());
                }

                CheatLogger.Info(
                    "Меню закрыто.");
            }
            finally
            {
                _isClosing = false;
            }
        }

        // ==========================================
        // БЕЗОПАСНОЕ ОСВОБОЖДЕНИЕ РЕСУРСОВ
        // ==========================================

        private static void TryCleanup(
            string operation,
            Action action)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Ошибка обработки интерфейса: " +
                    operation,
                    ex);
            }
        }
    }
}