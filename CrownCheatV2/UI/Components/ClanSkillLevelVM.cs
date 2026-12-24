using System;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ClanSkillLevelVM : SkillActionVM
    {
        private readonly Func<Hero> _getHero;
        private readonly Action _refresh;

        internal ClanSkillLevelVM(Func<Hero> getHero, Action refresh)
            : base("Уровень навыка")
        {
            _getHero = getHero;
            _refresh = refresh;
            InputText = "150";
        }

        [DataSourceProperty]
        public override bool IsSkillAdder => true;

        [DataSourceProperty]
        public override string SkillActionButtonText => "Применить";

        public override void ExecuteSkillAction()
        {
            if (!int.TryParse(InputText, out int level) ||
                level < 0 || level > 330)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "Введите уровень от 0 до 330."));
                return;
            }

            string result = HeroDevelopmentAction.SetSkillLevel(
                _getHero(), SelectedSkill, level);

            InformationManager.DisplayMessage(new InformationMessage(result));
            _refresh();
        }
    }

    public sealed class ClanSkillRowVM : ViewModel
    {
        internal ClanSkillRowVM(string group, string name, int level)
        {
            GroupName = group;
            Name = name;
            LevelText = level.ToString();
        }

        [DataSourceProperty]
        public string GroupName { get; }

        [DataSourceProperty]
        public string Name { get; }

        [DataSourceProperty]
        public string LevelText { get; }
    }
}