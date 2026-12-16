using System;
using CrownCheatV2.Core;
using CrownCheatV2.UI.ViewModels;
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

        public static bool IsOpen => _globalLayer != null;

        public static void Open()
        {
            if (IsOpen)
                return;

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

                _stateManager = GameStateManager.Current;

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

        public static void Close()
        {
            CrownCheatGlobalLayer globalLayer = _globalLayer;

            GauntletMovieIdentifier movie = _movie;

            GameStateManager stateManager = _stateManager;

            bool layerRegistered = _layerRegistered;

            bool stateDisabled = _stateDisabled;

            bool pausedByUs = _isPausedByUs;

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

                if (stateDisabled && stateManager != null)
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