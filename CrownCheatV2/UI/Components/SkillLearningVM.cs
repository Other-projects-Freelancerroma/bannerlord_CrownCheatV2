using System;
using System.Collections.Generic;
using System.Globalization;
using CrownCheatV2.Settings;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SkillLearningVM : DropdownVM
    {
        private int _value = 1;

        private bool _hasMixedValues;

        private bool _isRefreshing;

        private string _activeSkillSummary = string.Empty;

        public SkillLearningVM()
            : base("Множитель опыта", GetOptionNames())
        {
            ActiveSkillMultipliers =
                new MBBindingList<ActiveSkillMultiplierVM>();

            RefreshSelection();
        }

        [DataSourceProperty]
        public override bool IsSkillLearning => true;

        [DataSourceProperty]
        public override bool IsSlider => true;

        [DataSourceProperty]
        public MBBindingList<ActiveSkillMultiplierVM>
            ActiveSkillMultipliers
        { get; }

        [DataSourceProperty]
        public string ActiveSkillSummary =>
            _activeSkillSummary;

        private static IEnumerable<string> GetOptionNames()
        {
            yield return "Все навыки";

            foreach (SkillLearningSettings.Entry entry
                in SkillLearningSettings.All)
            {
                yield return entry.Name;
            }
        }

        [DataSourceProperty]
        public float SkillDropdownHeight =>
            DropdownLayout.GetHeight(
                DropdownOptions.Count);

        [DataSourceProperty]
        public override int DropdownSelectedIndex
        {
            get => base.DropdownSelectedIndex;

            set
            {
                int previousIndex =
                    base.DropdownSelectedIndex;

                base.DropdownSelectedIndex = value;

                if (previousIndex !=
                    base.DropdownSelectedIndex)
                {
                    RefreshSelection();
                }
            }
        }

        private bool IsAllSelected =>
            DropdownSelectedIndex == 0;

        private SkillLearningSettings.Entry SelectedEntry
        {
            get
            {
                int index = DropdownSelectedIndex - 1;

                if (index < 0 ||
                    index >= SkillLearningSettings.All.Count)
                {
                    return null;
                }

                return SkillLearningSettings.All[index];
            }
        }

        private CheatDefinition GetSelectedDefinition()
        {
            SkillLearningSettings.Entry entry =
                SelectedEntry ??
                SkillLearningSettings.All[0];

            CheatRegistry.TryGet(
                entry.Key,
                out CheatDefinition definition);

            return definition;
        }

        [DataSourceProperty]
        public float Min =>
            GetSelectedDefinition().MinValue;

        [DataSourceProperty]
        public float Max =>
            GetSelectedDefinition().MaxValue;

        [DataSourceProperty]
        public bool IsDiscrete => true;

        [DataSourceProperty]
        public float Value
        {
            get => _value;

            set
            {
                if (_isRefreshing ||
                    float.IsNaN(value) ||
                    float.IsInfinity(value))
                {
                    return;
                }

                float clamped =
                    Math.Max(Min, Math.Min(Max, value));

                SetValue(
                    (int)Math.Round(
                        clamped,
                        MidpointRounding.AwayFromZero));
            }
        }

        [DataSourceProperty]
        public string InputText
        {
            get =>
                _value.ToString(
                    CultureInfo.InvariantCulture);

            set
            {
                if (_isRefreshing)
                    return;

                if (int.TryParse(
                    value,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int parsed))
                {
                    SetValue(parsed);
                }

                if (value != InputText)
                {
                    OnPropertyChanged(
                        nameof(InputText));
                }
            }
        }

        private void RefreshSelection()
        {
            _isRefreshing = true;

            try
            {
                _hasMixedValues = false;

                if (IsAllSelected)
                {
                    int firstValue =
                        CheatSettings.GetInt(
                            SkillLearningSettings.All[0].Key,
                            1);

                    foreach (SkillLearningSettings.Entry entry
                        in SkillLearningSettings.All)
                    {
                        if (CheatSettings.GetInt(
                            entry.Key, 1) != firstValue)
                        {
                            _hasMixedValues = true;
                            break;
                        }
                    }

                    _value = _hasMixedValues
                        ? 1
                        : firstValue;
                }
                else
                {
                    SkillLearningSettings.Entry entry =
                        SelectedEntry;

                    _value = entry != null
                        ? CheatSettings.GetInt(entry.Key, 1)
                        : 1;
                }

                Name = _hasMixedValues
                    ? "Множители различаются"
                    : "Множитель опыта";

                OnPropertyChanged(nameof(Min));
                OnPropertyChanged(nameof(Max));
                OnPropertyChanged(nameof(Value));
                OnPropertyChanged(nameof(InputText));

                RefreshActiveMultipliers();
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        private void RefreshActiveMultipliers()
        {
            List<ActiveSkillMultiplierVM> active =
                new List<ActiveSkillMultiplierVM>();

            int firstMultiplier = 0;

            bool allEqual = true;

            int totalCount =
                SkillLearningSettings.All.Count;

            foreach (SkillLearningSettings.Entry entry
                in SkillLearningSettings.All)
            {
                int multiplier =
                    CheatSettings.GetInt(entry.Key, 1);

                if (multiplier <= 1)
                    continue;

                if (active.Count == 0)
                {
                    firstMultiplier = multiplier;
                }
                else if (multiplier != firstMultiplier)
                {
                    allEqual = false;
                }

                active.Add(
                    new ActiveSkillMultiplierVM(
                        entry.Name,
                        multiplier));
            }

            int activeCount = active.Count;

            string summary = activeCount == 0
                ? "Активных множителей нет"
                : $"Активные множители: {activeCount} / {totalCount}";

            if (_activeSkillSummary != summary)
            {
                _activeSkillSummary = summary;

                OnPropertyChanged(
                    nameof(ActiveSkillSummary));
            }

            if (activeCount > 0 &&
                activeCount == totalCount &&
                allEqual)
            {
                active.Clear();

                active.Add(
                    new ActiveSkillMultiplierVM(
                        "Все навыки",
                        firstMultiplier));
            }

            bool unchanged =
                ActiveSkillMultipliers.Count ==
                active.Count;

            if (unchanged)
            {
                for (int i = 0; i < active.Count; i++)
                {
                    if (ActiveSkillMultipliers[i].Name !=
                        active[i].Name ||
                        ActiveSkillMultipliers[i].MultiplierText !=
                        active[i].MultiplierText)
                    {
                        unchanged = false;
                        break;
                    }
                }
            }

            if (unchanged)
                return;

            ActiveSkillMultipliers.Clear();

            foreach (ActiveSkillMultiplierVM item in active)
            {
                ActiveSkillMultipliers.Add(item);
            }
        }

        private void SetValue(int value)
        {
            if (_isRefreshing)
                return;

            int clamped =
                Math.Max(
                    (int)Min,
                    Math.Min((int)Max, value));

            if (_value == clamped)
                return;

            if (IsAllSelected)
            {
                foreach (SkillLearningSettings.Entry entry
                    in SkillLearningSettings.All)
                {
                    CheatSettings.SetInt(
                        entry.Key,
                        clamped);
                }
            }
            else
            {
                SkillLearningSettings.Entry entry =
                    SelectedEntry;

                if (entry == null)
                    return;

                CheatSettings.SetInt(
                    entry.Key,
                    clamped);
            }

            RefreshSelection();
        }

        public void ExecuteResetSkillLearning()
        {
            foreach (SkillLearningSettings.Entry entry
                in SkillLearningSettings.All)
            {
                CheatSettings.SetInt(
                    entry.Key,
                    1);
            }

            RefreshSelection();
        }

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                "Увеличивает опыт выбранного навыка " +
                "при штатном обучении главного героя. " +
                "Значение 1 — ванильное обучение. " +
                "Не изменяет предел обучения, " +
                "очки внимания и атрибуты. " +
                "Ручное добавление опыта " +
                "не умножается.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }

    public sealed class ActiveSkillMultiplierVM : ViewModel
    {
        public ActiveSkillMultiplierVM(
            string name,
            int multiplier)
        {
            Name = name ?? string.Empty;

            MultiplierText =
                "×" + multiplier.ToString(
                    CultureInfo.InvariantCulture);
        }

        [DataSourceProperty]
        public string Name { get; }

        [DataSourceProperty]
        public string MultiplierText { get; }
    }
}