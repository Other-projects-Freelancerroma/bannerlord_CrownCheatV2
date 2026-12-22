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

        public SkillLearningVM()
            : base(
                "Множитель опыта",
                GetOptionNames())
        {
            RefreshSelection();
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsSkillLearning => true;

        [DataSourceProperty]
        public override bool IsSlider => true;

        // ==========================================
        // ВЫПАДАЮЩИЙ СПИСОК
        // ==========================================

        private static IEnumerable<string>
            GetOptionNames()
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
                int index =
                    DropdownSelectedIndex - 1;

                if (index < 0 ||
                    index >= SkillLearningSettings.All.Count)
                {
                    return null;
                }

                return SkillLearningSettings.All[index];
            }
        }

        // ==========================================
        // ОПИСАНИЕ НАСТРОЙКИ
        // ==========================================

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

        // ==========================================
        // ПОЛЗУНОК
        // ==========================================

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

                float clamped = Math.Max(
                    Min,
                    Math.Min(
                        Max,
                        value));

                SetValue(
                    (int)Math.Round(
                        clamped,
                        MidpointRounding.AwayFromZero));
            }
        }

        // ==========================================
        // ПОЛЕ ЧИСЛОВОГО ЗНАЧЕНИЯ
        // ==========================================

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

        // ==========================================
        // ЗАГРУЗКА ВЫБРАННОГО МНОЖИТЕЛЯ
        // ==========================================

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
                                entry.Key,
                                1) != firstValue)
                        {
                            _hasMixedValues = true;

                            break;
                        }
                    }

                    // При разных значениях показываем
                    // нейтральное положение ползунка.
                    // Сами настройки не изменяем.

                    _value = _hasMixedValues
                        ? 1
                        : firstValue;
                }
                else
                {
                    SkillLearningSettings.Entry entry =
                        SelectedEntry;

                    _value = entry != null
                        ? CheatSettings.GetInt(
                            entry.Key,
                            1)
                        : 1;
                }

                Name = _hasMixedValues
                    ? "Множители различаются"
                    : "Множитель опыта";

                OnPropertyChanged(
                    nameof(Min));

                OnPropertyChanged(
                    nameof(Max));

                OnPropertyChanged(
                    nameof(Value));

                OnPropertyChanged(
                    nameof(InputText));
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        // ==========================================
        // ИЗМЕНЕНИЕ МНОЖИТЕЛЯ
        // ==========================================

        private void SetValue(
            int value)
        {
            if (_isRefreshing)
                return;

            int clamped = Math.Max(
                (int)Min,
                Math.Min(
                    (int)Max,
                    value));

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

        // ==========================================
        // СБРОС ВСЕХ МНОЖИТЕЛЕЙ
        // ==========================================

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

        // ==========================================
        // ПОДСКАЗКА
        // ==========================================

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
}