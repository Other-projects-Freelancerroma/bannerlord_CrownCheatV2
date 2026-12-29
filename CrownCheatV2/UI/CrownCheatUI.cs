using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TaleWorlds.GauntletUI.BaseTypes;
using Stopwatch = System.Diagnostics.Stopwatch;

using CrownCheatV2.Settings;
using CrownCheatV2.Core;
using CrownCheatV2.UI.ViewModels;
using CrownCheatV2.UI.Widgets;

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

        // Только скролл главного окна мода. Позиции хранятся
        // в памяти для текущей кампании, независимо от настроек читов.
        private static readonly ConditionalWeakTable<
            Campaign, Dictionary<CheatTabId, float>> ScrollPositions =
                new ConditionalWeakTable<Campaign, Dictionary<CheatTabId, float>>();

        private static ScrollablePanel _menuScroll;
        private static Widget _favoriteCollectionWheelArea;
        private static bool _favoriteCollectionWheelFailed;
        private static NotesEditorWidget _notesEditor;
        private static bool _notesEditorAttempted;
        private static bool _scrollPending;
        private static int _scrollWaitFrames;
        private static int _scrollAttempts;
        private static float _scrollTarget;
        private static float _countRefreshTimer;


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
        // ПРОКРУТКА И СЧЁТЧИКИ ВКЛАДОК
        // ==========================================

        private static Dictionary<CheatTabId, float> GetScrollPositions()
        {
            return _ownerCampaign == null ? null :
                ScrollPositions.GetValue(_ownerCampaign,
                    campaign => new Dictionary<CheatTabId, float>());
        }

        private static Widget FindWidget(Widget widget, string id)
        {
            if (widget == null)
                return null;
            if (widget.Id == id)
                return widget;

            for (int i = 0; i < widget.ChildCount; i++)
            {
                Widget found = FindWidget(widget.GetChild(i), id);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static void EnsureNotesEditor()
        {
            if (_notesEditorAttempted || _viewModel == null ||
                !_viewModel.IsNotesSelected || !_viewModel.Notes.HasNote ||
                _movie?.Movie?.RootWidget == null)
                return;

            _notesEditorAttempted = true;
            try
            {
                Widget host = FindWidget(_movie.Movie.RootWidget, "NotesEditorHost");
                var style = FindWidget(host, "NotesEditorStyle") as TextWidget;
                if (host == null || style == null)
                    throw new InvalidOperationException("Не найден шаблон редактора заметок.");

                // Создаём только свой виджет, без глобальной регистрации
                // типов и без изменения фабрики Gauntlet.
                NotesEditorWidget.EnsureKnownToGauntlet();
                var editor = new NotesEditorWidget(host.Context, _viewModel.Notes,
                    style.ReadOnlyBrush);
                host.AddChild(editor);
                _notesEditor = editor;
            }
            catch (Exception ex)
            {
                _viewModel.Notes.ReportEditorError(
                    "Не удалось открыть редактор заметок. Текст не изменён.", ex);
            }
        }

        private static ScrollablePanel FindMenuScroll(Widget widget)
        {
            if (widget == null)
                return null;

            if (widget.Id == "CrownCheatMainScroll" &&
                widget is ScrollablePanel scroll)
                return scroll;

            for (int i = 0; i < widget.ChildCount; i++)
            {
                ScrollablePanel found = FindMenuScroll(widget.GetChild(i));
                if (found != null)
                    return found;
            }

            return null;
        }

        internal static void CaptureMenuScroll(CheatTabId tab)
        {
            // При быстром переключении не сохраняем временное
            // положение предыдущего содержимого вместо нового.
            if (_scrollPending || _menuScroll?.VerticalScrollbar == null)
                return;

            ScrollbarWidget scrollbar = _menuScroll.VerticalScrollbar;
            float position = scrollbar.ValueFloat;
            if (float.IsNaN(position) || float.IsInfinity(position))
                return;

            var positions = GetScrollPositions();
            if (positions != null)
                positions[tab] = Math.Max(0f, position);
        }

        internal static void QueueMenuScroll(CheatTabId tab, bool reset = false)
        {
            var positions = GetScrollPositions();
            _scrollTarget = 0f;
            if (positions != null)
            {
                if (reset)
                    positions.Remove(tab);
                else
                    positions.TryGetValue(tab, out _scrollTarget);
            }

            _menuScroll?.ResetTweenSpeed();

            // Gauntlet должен сначала измерить новое содержимое.
            // Не используем диапазон старой вкладки.
            _scrollWaitFrames = 2;
            _scrollAttempts = 20;
            _scrollPending = true;
        }

        // Считываем колесо только в своём открытом окне и только над
        // верхней полосой избранного. Никаких глобальных обработчиков,
        // синтетических событий или изменений ванильного скролла.
        private static void UpdateFavoriteCollectionWheel()
        {
            if (_favoriteCollectionWheelFailed || _viewModel == null ||
                !_viewModel.IsFavoritesSelected || !_viewModel.CanSelectCollection ||
                !_viewModel.CanScrollFavoriteCollections ||
                _globalLayer == null || ScreenManager.FocusedLayer != _globalLayer.GauntletLayer)
                return;

            try
            {
                var root = _movie?.Movie?.RootWidget;
                if (root == null) return;

                _favoriteCollectionWheelArea = _favoriteCollectionWheelArea ??
                    FindWidget(root, "FavoriteCollectionWheelArea");
                Widget area = _favoriteCollectionWheelArea;
                if (area == null || !area.IsRecursivelyVisible() ||
                    area.Size.X <= 0f || area.Size.Y <= 0f)
                    return;

                var events = area.EventManager;
                if (events == null) return;

                float delta = events.DeltaMouseScroll;
                if (float.IsNaN(delta) || float.IsInfinity(delta) || Math.Abs(delta) < 0.001f)
                    return;

                var mouse = events.MousePosition;
                var position = area.GlobalPosition;
                if (mouse.X < position.X || mouse.X >= position.X + area.Size.X ||
                    mouse.Y < position.Y || mouse.Y >= position.Y + area.Size.Y)
                    return;

                // Не прокручиваем коллекции, если эту область перекрыл
                // другой элемент интерфейса (например, раскрытый список).
                Widget hovered = events.HoveredWidget;
                if (hovered != null)
                {
                    while (hovered != null && !ReferenceEquals(hovered, area))
                        hovered = hovered.ParentWidget;
                    if (hovered == null) return;
                }

                _viewModel.ScrollFavoriteCollections(delta < 0f ? 1 : -1);
            }
            catch (Exception ex)
            {
                // Горизонтальный ползунок остаётся работоспособным, даже
                // если обработка колеса недоступна на этой версии игры.
                _favoriteCollectionWheelFailed = true;
                CheatLogger.Error("Не удалось прокрутить коллекции избранного колесом мыши.", ex);
            }
        }

        internal static void UpdateMenuPresentation(float dt)
        {
            if (_viewModel == null)
                return;

            UpdateFavoriteCollectionWheel();
            _viewModel.Notes.Tick(dt);
            if (_viewModel.IsNotesSelected)
            {
                _scrollPending = false;
                EnsureNotesEditor();
            }
            else
                _notesEditor?.ReleaseFocus();

            _countRefreshTimer -= Math.Max(0f, dt);
            if (_countRefreshTimer <= 0f)
            {
                _countRefreshTimer = 0.25f;
                _viewModel.RefreshTabCounts();
            }

            if (!_scrollPending)
                return;

            try
            {
                if (_scrollWaitFrames > 0)
                {
                    _scrollWaitFrames--;
                    return;
                }

                _menuScroll = _menuScroll ??
                    FindMenuScroll(_movie?.Movie?.RootWidget);

                ScrollbarWidget scrollbar = _menuScroll?.VerticalScrollbar;
                if (scrollbar == null || _menuScroll.ClipRect == null ||
                    _menuScroll.InnerPanel == null ||
                    _menuScroll.ClipRect.Size.Y <= 0f)
                {
                    if (--_scrollAttempts <= 0)
                        _scrollPending = false;
                    return;
                }

                // После пересчёта высоты возможен меньший диапазон.
                float contentHeight = _menuScroll.InnerPanel.Size.Y +
                    _menuScroll.InnerPanel.ScaledMarginTop +
                    _menuScroll.InnerPanel.ScaledMarginBottom;
                float viewportHeight = _menuScroll.ClipRect.Size.Y;
                float expectedMax = Math.Max(1f, contentHeight - viewportHeight);
                bool hasScrollableContent =
                    Math.Floor(contentHeight) > Math.Ceiling(viewportHeight);

                // MaxValue пересчитывается штатным OnLateUpdate.
                // Ждём, пока он соответствует новой геометрии.
                if (hasScrollableContent &&
                    Math.Abs(scrollbar.MaxValue - expectedMax) > 2f &&
                    --_scrollAttempts > 0)
                    return;

                float value = hasScrollableContent
                    ? Math.Max(scrollbar.MinValue, Math.Min(scrollbar.MaxValue, _scrollTarget))
                    : scrollbar.MinValue;

                // Штатные публичные API Gauntlet; без обращения
                // к приватным полям и без патчей игровых окон.
                _menuScroll.ResetTweenSpeed();
                scrollbar.ValueFloat = value;
                _menuScroll.SetVerticalScrollTarget(value, 0f);
                _scrollPending = false;
            }
            catch (Exception ex)
            {
                _scrollPending = false;
                CheatLogger.Error("Не удалось восстановить прокрутку меню.", ex);
            }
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

                TryCleanup("Сохранение заметок", () => _viewModel?.Notes.Flush());

                TryCleanup("Сохранение прокрутки", () =>
                {
                    if (_viewModel != null && !_viewModel.IsNotesSelected)
                        CaptureMenuScroll(_viewModel.SelectedTabId);
                });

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
                _menuScroll = null;
                _favoriteCollectionWheelArea = null;
                _favoriteCollectionWheelFailed = false;
                _notesEditor = null;
                _notesEditorAttempted = false;
                _scrollPending = false;
                _countRefreshTimer = 0f;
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