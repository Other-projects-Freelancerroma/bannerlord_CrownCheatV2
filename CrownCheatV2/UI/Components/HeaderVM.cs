using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public class HeaderVM : ItemVM
    {
        public HeaderVM(string name)
        {
            _name = name;
        }

        [DataSourceProperty]
        public override bool IsHeader => true;
    }
}