using System;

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
        private static CrownCheatGlobalLayer _globalLayer;

        private static GauntletMovieIdentifier _movie;

        private static CrownCheatViewModel _viewModel;

        private static GameStateManager _stateManager;

        private static bool _isPausedByUs;

        private static bool _layerRegistered;

        private static bool _stateDisabled;

        // ==========================================
        // АВТОМАТИЧЕСКИЙ ВОЗВРАТ ИЗ КАТАЛОГОВ
        // ==========================================

        private static Campaign _returnCampaign;

        private static MapState _returnMapState;

        private static GameState _catalogState;

        private static float _catalogOpenTimeout;

        private const float CatalogOpenTimeout = 3f;

        public static bool IsOpen => _globalLayer != null;

        // ==========================================
        // ОТКРЫТИЕ ЧИТ-МЕНЮ
        // ==========================================

        public static void Open()
        {
            if (IsOpen)
                return;

            CancelCatalogReturn();

            try
            {
                _viewModel = new CrownCheatViewModel();

                _globalLayer = new CrownCheatGlobalLayer(
                    "CrownCheatV2Layer",
                    250);

                GauntletLayer layer =
                    _globalLayer.GauntletLayer;

                layer.IsFocusLayer = true;

                _movie = layer.LoadMovie(
                    "CrownCheatV2Panel",
                    _viewModel);

                if (_movie == null)
                {
                    throw new InvalidOperationException(
                        "Не удалось загрузить CrownCheatV2Panel.");
                }

                layer.InputRestrictions.SetInputRestrictions(
                    true,
                    InputUsageMask.All);

                _layerRegistered = true;

                ScreenManager.AddGlobalLayer(
                    _globalLayer,
                    true);

                ScreenManager.TrySetFocus(layer);

                _stateManager =
                    GameStateManager.Current;

                if (_stateManager != null)
                {
                    _stateDisabled = true;

                    _stateManager.RegisterActiveStateDisableRequest(
                        _globalLayer);
                }

                if (!MBCommon.IsPaused)
                {
                    _isPausedByUs = true;

                    MBCommon.PauseGameEngine();
                }

                CheatLogger.Info("Меню открыто.");
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Ошибка открытия меню.",
                    ex);

                Close();

                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "CrownCheat V2: ошибка открытия меню.",
                        Colors.Red));
            }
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
            // его фокус перед открытием экрана игры.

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

                // Если экран уже открылся,
                // сразу запоминаем его состояние.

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
            // Если каталог не открывали,
            // никаких дополнительных действий.

            if (_returnCampaign == null)
                return false;

            if (Campaign.Current !=
                    _returnCampaign ||
                IsOpen)
            {
                CancelCatalogReturn();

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
                            "Каталог не открылся. "
                            + "Автоматический возврат отменён.");

                        CancelCatalogReturn();
                    }
                }

                return false;
            }

            // Не открываем меню, пока ванильный
            // экран ещё остаётся активным.

            if (ReferenceEquals(
                    activeState,
                    _catalogState))
            {
                return false;
            }

            // При смене состояния карты не
            // восстанавливаем старый запрос.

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
            return state is InventoryState
                || state is PartyState;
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
        // ЗАКРЫТИЕ ЧИТ-МЕНЮ
        // ==========================================

        public static void Close()
        {
            CheatSettings.SaveSettings();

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

            _globalLayer = null;
            _movie = null;
            _viewModel = null;
            _stateManager = null;

            _layerRegistered = false;
            _stateDisabled = false;
            _isPausedByUs = false;

            TryCleanup(
                "Скрытие подсказки",
                () => InformationManager.HideTooltip());

            if (globalLayer != null)
            {
                GauntletLayer layer =
                    globalLayer.GauntletLayer;

                TryCleanup(
                    "Снятие ограничений ввода",
                    () => layer.InputRestrictions
                        .ResetInputRestrictions());

                TryCleanup(
                    "Снятие фокуса",
                    () => ScreenManager.TryLoseFocus(layer));

                if (movie != null)
                {
                    TryCleanup(
                        "Освобождение интерфейса",
                        () => layer.ReleaseMovie(movie));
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

            if (pausedByUs)
            {
                TryCleanup(
                    "Снятие паузы",
                    () => MBCommon.UnPauseGameEngine());
            }

            CheatLogger.Info("Меню закрыто.");
        }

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
                    "Ошибка закрытия меню: " + operation,
                    ex);
            }
        }
    }
}