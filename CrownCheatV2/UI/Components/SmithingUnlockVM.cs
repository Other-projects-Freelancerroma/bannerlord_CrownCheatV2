using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SmithingUnlockVM : ItemVM
    {
        public SmithingUnlockVM()
        {
            _name = "Открыть все детали оружия";
        }

        [DataSourceProperty]
        public override bool IsActionButton => true;

        public void ExecuteAction()
        {
            SmithingUnlockAction.UnlockAll();
        }
    }
}