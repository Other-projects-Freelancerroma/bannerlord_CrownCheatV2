using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    internal sealed class PrisonerPersuasionVM : ItemVM
    {
        public PrisonerPersuasionVM()
        {
            _name = "Уговорить всех пленников";
        }

        [DataSourceProperty]
        public override bool IsActionButton => true;

        public void ExecuteAction()
        {
            PrisonerPersuasionAction.Execute();
        }

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                "Все обычные пленники личного отряда, включая бандитов, " +
                "становятся готовы к найму. Лорды не затрагиваются. " +
                "Найм выполняется вручную через меню отряда. " +
                "Доступно на глобальной карте вне битвы.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}
