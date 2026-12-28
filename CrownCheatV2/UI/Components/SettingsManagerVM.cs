using System;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.UI.ViewModels;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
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

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Smithing,
                    "Кузница"));

            CheatCounts.Add(
                new SettingsCountVM(
                    CheatTabId.Catalog,
                    "Предметы"));

            RefreshCounts();
        }

        [DataSourceProperty]
        public override bool IsSettingsManager => true;

        [DataSourceProperty]
        public MBBindingList<SettingsCountVM> CheatCounts
        {
            get;
        }

        [DataSourceProperty]
        public string ActiveConfigurationText =>
            _activeConfigurationText;

        [DataSourceProperty]
        public string TotalCountText =>
            _totalCountText;

        [DataSourceProperty]
        public string BreakdownText =>
            _breakdownText;

        [DataSourceProperty]
        public bool HasUnavailable =>
            _hasUnavailable;

        [DataSourceProperty]
        public string UnavailableText =>
            _unavailableText;

        [DataSourceProperty]
        public bool IsConfirming =>
            _isConfirming;

        [DataSourceProperty]
        public bool ShowResetButton =>
            !_isConfirming;

        [DataSourceProperty]
        public string StatusText =>
            _statusText;

        [DataSourceProperty]
        public bool HasStatus =>
            !string.IsNullOrEmpty(
                _statusText);

        internal void RefreshCounts()
        {
            var definitions =
                CheatRegistry.All
                    .Where(definition => !definition.IsParameterOnly)
                    .ToList();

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

            int clanActive = ClanAgeProtection.ActiveCount;
            int clanTotal = ClanAgeProtection.TotalCount;

            totalToggles += clanTotal;
            activeToggles += clanActive;

            _totalCountText =
                (active.Count + clanActive) + " / " +
                (definitions.Count + clanTotal);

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

                if (row.TabId == CheatTabId.Clan)
                {
                    enabled += clanActive;
                    total += clanTotal;
                }

                row.SetCounts(
                    enabled,
                    total);
            }

            int unavailable = active.Count(
                definition =>
                    !definition.IsAvailable) +
                    ClanAgeProtection.UnavailableCount;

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

        private void RefreshActiveConfiguration()
        {
            try
            {
                _activeConfigurationText =
                    ClanAgeProtection.ActiveCount > 0
                        ? "Изменённая"
                        : CheatProfileStorage.GetCurrentConfigurationName();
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

            ActiveConfigurationChanged?.Invoke();
        }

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

        private void SetStatus(string text)
        {
            _statusText = text;

            OnPropertyChanged(
                nameof(StatusText));

            OnPropertyChanged(
                nameof(HasStatus));
        }

        public void ExecuteReset()
        {
            SetStatus(null);

            SetConfirmation(true);
        }

        public void ExecuteCancelReset()
        {
            SetConfirmation(false);
        }

        public void ExecuteConfirmReset()
        {
            if (!_isConfirming)
                return;

            SetConfirmation(false);

            try
            {
                bool clanSaved = ClanAgeProtection.ResetAll();
                bool globalSaved = CheatSettings.ResetAll();
                bool saved = clanSaved && globalSaved;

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