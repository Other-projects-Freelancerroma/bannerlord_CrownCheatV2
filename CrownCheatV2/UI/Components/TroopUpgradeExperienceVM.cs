using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    internal sealed class TroopUpgradeExperienceVM : ItemVM
    {
        public TroopUpgradeExperienceVM()
        {
            _name = "Подготовить всех к повышению";
        }

        [DataSourceProperty]
        public override bool IsActionButton => true;

        public void ExecuteAction()
        {
            TroopUpgradeExperienceAction.Execute();
        }

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                "Начисляет недостающий опыт всем обычным бойцам " +
                "личного отряда, включая раненых. Герои и бойцы " +
                "без дальнейших повышений не затрагиваются. " +
                "Повышение, его стоимость и требования остаются ванильными.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}
