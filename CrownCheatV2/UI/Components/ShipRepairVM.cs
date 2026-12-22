using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ShipRepairVM : ItemVM
    {
        public ShipRepairVM()
        {
            _name = "Починить все корабли";
        }

        [DataSourceProperty]
        public override bool IsActionButton => true;

        public void ExecuteAction()
        {
            ShipRepairAction.RepairAll();
        }
    }
}