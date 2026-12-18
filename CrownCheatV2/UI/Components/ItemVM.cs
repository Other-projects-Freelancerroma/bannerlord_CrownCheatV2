using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public abstract class ItemVM : ViewModel
    {
        protected string _name;

        [DataSourceProperty]
        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged(nameof(Name));
                }
            }
        }

        [DataSourceProperty]
        public virtual bool IsHeader => false;

        [DataSourceProperty]
        public virtual bool IsOption => false;

        [DataSourceProperty]
        public virtual bool IsSlider => false;

        [DataSourceProperty]
        public virtual bool IsInput => false;

        [DataSourceProperty]
        public virtual bool IsSkillAdder => false;

        [DataSourceProperty]
        public virtual bool IsPerkResetter => false;

        [DataSourceProperty]
        public virtual bool IsSkillAction
            => IsSkillAdder || IsPerkResetter;

        [DataSourceProperty]
        public virtual bool IsAgeManager => false;

        [DataSourceProperty]
        public virtual bool IsActionButton => false;

        [DataSourceProperty]
        public virtual bool IsCompanionAgeManager => false;

        [DataSourceProperty]
        public virtual bool IsLordRelationManager => false;

        [DataSourceProperty]
        public virtual bool IsTroopRecruiter => false;

        [DataSourceProperty]
        public virtual bool IsWandererRecruiter => false;

        [DataSourceProperty]
        public virtual bool IsBuildingSpeedManager => false;

        [DataSourceProperty]
        public virtual bool IsSettlementFoodManager => false;

        [DataSourceProperty]
        public virtual bool IsSettlementLoyaltyManager => false;

        [DataSourceProperty]
        public virtual bool IsSettlementSecurityManager => false;

        [DataSourceProperty]
        public virtual bool IsSettlementProsperityManager => false;

        [DataSourceProperty]
        public virtual bool IsSettlementMilitiaManager => false;

        [DataSourceProperty]
        public virtual bool IsSettlementTaxManager => false;

        [DataSourceProperty]
        public virtual bool IsQuestManager => false;

        [DataSourceProperty]
        public virtual bool IsCrimeManager => false;

        [DataSourceProperty]
        public virtual bool IsSettlementTransfer => false;

        [DataSourceProperty]
        public virtual bool IsEnabled => true;

        [DataSourceProperty]
        public virtual bool IsToggle => false;

        [DataSourceProperty]
        public virtual string SelectorLabel => "Член клана";

        [DataSourceProperty]
        public virtual bool IsItemCatalog => false;

        public virtual void ExecuteBeginHint()
        {
        }

        public virtual void ExecuteEndHint()
        {
        }
    }
}