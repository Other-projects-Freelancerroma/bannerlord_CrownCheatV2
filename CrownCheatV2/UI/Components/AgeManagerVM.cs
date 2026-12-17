using System;

using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.UI.Components
{
    public sealed class AgeManagerVM : ItemVM
    {
        private string _currentAgeText;

        private string _targetAgeText;

        // ==========================================
        // КОНСТРУКТОР
        // ==========================================

        public AgeManagerVM()
        {
            _name = "Возраст";

            Hero hero = Hero.MainHero;

            int age = hero != null
                ? (int)hero.Age
                : PlayerAgeBehavior.MinimumAge;

            age = Math.Max(
                PlayerAgeBehavior.MinimumAge,
                Math.Min(
                    PlayerAgeBehavior.MaximumAge,
                    age));

            _targetAgeText = age.ToString();

            RefreshCurrentAge();
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsAgeManager => true;

        [DataSourceProperty]
        public override bool IsOption => true;

        // ==========================================
        // ТЕКУЩИЙ ВОЗРАСТ
        // ==========================================

        [DataSourceProperty]
        public string CurrentAgeText
        {
            get => _currentAgeText;

            set
            {
                if (_currentAgeText == value)
                    return;

                _currentAgeText = value;

                OnPropertyChanged(
                    nameof(CurrentAgeText));
            }
        }

        // ==========================================
        // ПОЛЕ РУЧНОГО ВВОДА
        // ==========================================

        [DataSourceProperty]
        public string TargetAgeText
        {
            get => _targetAgeText;

            set
            {
                if (_targetAgeText == value)
                    return;

                _targetAgeText = value;

                OnPropertyChanged(
                    nameof(TargetAgeText));
            }
        }

        // ==========================================
        // ГАЛОЧКА БЕЗ СТАРЕНИЯ
        // ==========================================

        [DataSourceProperty]
        public bool IsNoAging
        {
            get
            {
                return CheatSettings.Get(
                    PlayerAgeBehavior.NoAgingKey);
            }

            set
            {
                PlayerAgeBehavior behavior =
                    PlayerAgeBehavior.GetCurrent();

                if (behavior == null)
                    return;

                behavior.SetNoAging(value);

                OnPropertyChanged(
                    nameof(IsNoAging));

                RefreshCurrentAge();
            }
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ТЕКУЩЕГО ВОЗРАСТА
        // ==========================================

        private void RefreshCurrentAge()
        {
            Hero hero = Hero.MainHero;

            CurrentAgeText = hero != null
                ? "(Текущий: " + (int)hero.Age + ")"
                : "(Нет персонажа)";
        }

        // ==========================================
        // КНОПКА ПРИМЕНИТЬ
        // ==========================================

        public void ExecuteApplyAge()
        {
            // Не меняем возраст непосредственно
            // внутри боевой или другой миссии.

            if (Mission.Current != null)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Изменить возраст можно на глобальной карте.",
                        Colors.Yellow));

                return;
            }

            int age;

            if (!int.TryParse(
                TargetAgeText,
                out age))
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите корректный возраст.",
                        Colors.Red));

                return;
            }

            if (age < PlayerAgeBehavior.MinimumAge ||
                age > PlayerAgeBehavior.MaximumAge)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Допустимый возраст: от 20 до 100 лет.",
                        Colors.Red));

                return;
            }

            PlayerAgeBehavior behavior =
                PlayerAgeBehavior.GetCurrent();

            if (behavior == null ||
                !behavior.ApplyAge(age))
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Не удалось изменить возраст.",
                        Colors.Red));

                return;
            }

            TargetAgeText = age.ToString();

            RefreshCurrentAge();

            InformationManager.DisplayMessage(
                new InformationMessage(
                    "Возраст установлен: " + age + " лет.",
                    Colors.Green));
        }
    }
}