using System;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using CrownCheatV2.UI.ViewModels;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    // ==========================================
    // СТРОКА СЧЁТЧИКА ВКЛАДКИ
    // ==========================================

    public sealed class SettingsCountVM : ViewModel
    {
        private string _countText;

        internal CheatTabId TabId { get; }

        [DataSourceProperty]
        public string Name { get; }

        [DataSourceProperty]
        public string CountText
        {
            get => _countText;

            private set
            {
                if (_countText == value)
                    return;

                _countText = value;

                OnPropertyChanged(
                    nameof(CountText));
            }
        }

        internal SettingsCountVM(
            CheatTabId tabId,
            string name)
        {
            TabId = tabId;
            Name = name;

            _countText = "0 / 0";
        }

        internal void SetCounts(
            int active,
            int total)
        {
            CountText = active + " / " + total;
        }
    }

    // ==========================================
    // УПРАВЛЕНИЕ НАСТРОЙКАМИ
    // ==========================================

    public sealed class SettingsManagerVM : ItemVM
    {
        private string _totalCountText;
        private string _breakdownText;
        private string _unavailableText;
        private string _statusText;
        private string _activeConfigurationText;

        private bool _hasUnavailable;
        private bool _isConfirming;

        internal event Action ActiveConfigurationChanged;

        // ======================================
        // КОНСТРУКТОР
        // ======================================

        public SettingsManagerVM()
        {
            CheatCounts =
                new MBBindingList<SettingsCountVM>();

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Player,
                    "Персонаж"));

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Party,
                    "Отряд"));

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Clan,
                    "Клан"));

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Kingdom,
                    "Королевство"));

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.World,
                    "Окружение"));

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Battle,
                    "Битва"));

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Naval,
                    "Флот"));

            RefreshCounts();
        }

        // ======================================
        // ТИП ЭЛЕМЕНТА
        // ======================================

        [DataSourceProperty]
        public override bool IsSettingsManager => true;

        // ======================================
        // СПИСОК ВКЛАДОК
        // ======================================

        [DataSourceProperty]
        public MBBindingList<SettingsCountVM> CheatCounts
        {
            get;
        }

        // ======================================
        // ТЕКУЩАЯ КОНФИГУРАЦИЯ
        // ======================================

        [DataSourceProperty]
        public string ActiveConfigurationText =>
            _activeConfigurationText;

        // ======================================
        // ОБЩИЕ СЧЁТЧИКИ
        // ======================================

        [DataSourceProperty]
        public string TotalCountText =>
            _totalCountText;

        [DataSourceProperty]
        public string BreakdownText =>
            _breakdownText;

        // ======================================
        // НЕДОСТУПНЫЕ ЧИТЫ
        // ======================================

        [DataSourceProperty]
        public bool HasUnavailable =>
            _hasUnavailable;

        [DataSourceProperty]
        public string UnavailableText =>
            _unavailableText;

        // ======================================
        // ПОДТВЕРЖДЕНИЕ СБРОСА
        // ======================================

        [DataSourceProperty]
        public bool IsConfirming =>
            _isConfirming;

        [DataSourceProperty]
        public bool ShowResetButton =>
            !_isConfirming;

        // ======================================
        // СООБЩЕНИЕ О РЕЗУЛЬТАТЕ
        // ======================================

        [DataSourceProperty]
        public string StatusText =>
            _statusText;

        [DataSourceProperty]
        public bool HasStatus =>
            !string.IsNullOrEmpty(
                _statusText);

        // ======================================
        // ОБНОВЛЕНИЕ СЧЁТЧИКОВ
        // ======================================

        internal void RefreshCounts()
        {
            var definitions =
                CheatRegistry.All;

            var active = definitions
                .Where(
                    definition =>
                        definition.IsActive())
                .ToList();

            int totalToggles = definitions.Count(
                definition => !definition.IsSlider);

            int totalSliders = definitions.Count(
                definition => definition.IsSlider);

            int activeToggles = active.Count(
                definition => !definition.IsSlider);

            int activeSliders = active.Count(
                definition => definition.IsSlider);

            _totalCountText =
                active.Count + " / " +
                definitions.Count;

            _breakdownText =
                "Галочки: " +
                activeToggles + " / " +
                totalToggles +
                "    Ползунки: " +
                activeSliders + " / " +
                totalSliders;

            foreach (SettingsCountVM row in CheatCounts)
            {
                int total = definitions.Count(
                    definition =>
                        definition.Tab == row.TabId);

                int enabled = active.Count(
                    definition =>
                        definition.Tab == row.TabId);

                row.SetCounts(
                    enabled,
                    total);
            }

            // Включённые, но недоступные
            // или частично подключённые читы.

            int unavailable = active.Count(
                definition =>
                    !definition.IsAvailable);

            _hasUnavailable = unavailable > 0;

            _unavailableText =
                "Включено, но недоступно полностью: " +
                unavailable;

            OnPropertyChanged(
                nameof(TotalCountText));

            OnPropertyChanged(
                nameof(BreakdownText));

            OnPropertyChanged(
                nameof(HasUnavailable));

            OnPropertyChanged(
                nameof(UnavailableText));

            RefreshActiveConfiguration();
        }

        // ======================================
        // ОБНОВЛЕНИЕ ТЕКУЩЕЙ КОНФИГУРАЦИИ
        // ======================================

        private void RefreshActiveConfiguration()
        {
            try
            {
                _activeConfigurationText =
                    CheatProfileStorage
                        .GetCurrentConfigurationName();
            }
            catch (Exception ex)
            {
                _activeConfigurationText =
                    "Не удалось определить";

                CheatLogger.Error(
                    "Ошибка определения текущей конфигурации.",
                    ex);
            }

            OnPropertyChanged(
                nameof(ActiveConfigurationText));

            // Уведомляем блок конфигураций
            // об изменении текущего состояния.

            ActiveConfigurationChanged?.Invoke();
        }

        // ======================================
        // СОСТОЯНИЕ ПОДТВЕРЖДЕНИЯ
        // ======================================

        private void SetConfirmation(bool value)
        {
            if (_isConfirming == value)
                return;

            _isConfirming = value;

            OnPropertyChanged(
                nameof(IsConfirming));

            OnPropertyChanged(
                nameof(ShowResetButton));
        }

        // ======================================
        // ОБНОВЛЕНИЕ СООБЩЕНИЯ
        // ======================================

        private void SetStatus(string text)
        {
            _statusText = text;

            OnPropertyChanged(
                nameof(StatusText));

            OnPropertyChanged(
                nameof(HasStatus));
        }

        // ======================================
        // ЗАПРОС СБРОСА
        // ======================================

        public void ExecuteReset()
        {
            SetStatus(null);

            SetConfirmation(true);
        }

        // ======================================
        // ОТМЕНА СБРОСА
        // ======================================

        public void ExecuteCancelReset()
        {
            SetConfirmation(false);
        }

        // ======================================
        // ПОДТВЕРЖДЕНИЕ СБРОСА
        // ======================================

        public void ExecuteConfirmReset()
        {
            if (!_isConfirming)
                return;

            SetConfirmation(false);

            try
            {
                bool saved =
                    CheatSettings.ResetAll();

                RefreshCounts();

                if (saved)
                {
                    SetStatus(
                        "Все читы отключены. " +
                        "Настройки сохранены.");

                    InformationManager.DisplayMessage(
                        new InformationMessage(
                            "CrownCheat V2: все читы отключены.",
                            Colors.Green));
                }
                else
                {
                    SetStatus(
                        "Читы отключены, но файл настроек " +
                        "пока не сохранён.");

                    InformationManager.DisplayMessage(
                        new InformationMessage(
                            "CrownCheat V2: ошибка сохранения настроек.",
                            Colors.Yellow));
                }
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Ошибка сброса читов.",
                    ex);

                RefreshCounts();

                SetStatus(
                    "Ошибка сброса. " +
                    "Проверьте журнал мода.");
            }
        }
    }
}