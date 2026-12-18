using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class FigureheadUnlockVM : ItemVM
    {
        public FigureheadUnlockVM()
        {
            _name = "Открыть все носовые фигуры";
        }

        [DataSourceProperty]
        public override bool IsActionButton => true;

        public void ExecuteAction()
        {
            FigureheadUnlockAction.UnlockAll();
        }
    }
}