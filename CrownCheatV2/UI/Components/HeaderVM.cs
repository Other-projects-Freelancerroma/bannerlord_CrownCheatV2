using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public class HeaderVM : ItemVM
    {
        private readonly string _description;

        public HeaderVM(string name)
            : this(name, null)
        {
        }

        public HeaderVM(string name, string description)
        {
            _name = name;
            _description = description;
        }

        [DataSourceProperty]
        public override bool IsHeader => true;

        public override void ExecuteBeginHint()
        {
            if (!string.IsNullOrEmpty(_description))
            {
                InformationManager.ShowTooltip(
                    typeof(string), _description);
            }
        }

        public override void ExecuteEndHint()
        {
            if (!string.IsNullOrEmpty(_description))
                InformationManager.HideTooltip();
        }
    }
}
