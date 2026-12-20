using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Patches.Player;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PlayerIllnessOptionVM : ItemVM
    {
        private const string DescriptionText =
            "Главный герой не заболевает смертельной " +
            "болезнью от старости. Уже начавшаяся " +
            "болезнь прекращается. Возраст продолжает " +
            "увеличиваться по обычным правилам. " +
            "Не защищает от других причин смерти.";

        // ==========================================
        // КОНСТРУКТОР
        // ==========================================

        public PlayerIllnessOptionVM(
            string name)
        {
            _name = name;
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsOption => true;

        [DataSourceProperty]
        public override bool IsToggle => true;

        // ==========================================
        // СОСТОЯНИЕ ГАЛОЧКИ
        // ==========================================

        [DataSourceProperty]
        public bool IsOn
        {
            get
            {
                return CheatSettings.Get(
                    CheatKeys.PlayerNoFatalIllness);
            }

            set
            {
                if (IsOn == value)
                    return;

                CheatSettings.Set(
                    CheatKeys.PlayerNoFatalIllness,
                    value);

                // При включении прекращаем
                // уже начавшуюся смертельную болезнь.

                if (value)
                {
                    PlayerIllnessPatch
                        .ClearExistingIllness();
                }

                OnPropertyChanged(
                    nameof(IsOn));
            }
        }

        // ==========================================
        // ПОДСКАЗКА
        // ==========================================

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                DescriptionText);
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}