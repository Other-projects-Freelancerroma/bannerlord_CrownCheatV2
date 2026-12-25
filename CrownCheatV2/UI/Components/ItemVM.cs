using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public abstract class ItemVM : ViewModel
    {
        protected string _name;

        // ==========================================
        // ОСНОВНЫЕ СВОЙСТВА
        // ==========================================

        [DataSourceProperty]
        public string Name
        {
            get => _name;

            set
            {
                if (_name != value)
                {
                    _name = value;

                    OnPropertyChanged(
                        nameof(Name));
                }
            }
        }

        [DataSourceProperty]
        public virtual bool IsEnabled => true;

        // ==========================================
        // УНИВЕРСАЛЬНЫЕ ЭЛЕМЕНТЫ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsHeader => false;

        [DataSourceProperty]
        public virtual bool IsToggle => false;

        [DataSourceProperty]
        public virtual bool IsSlider => false;

        [DataSourceProperty]
        public virtual bool IsInput => false;

        [DataSourceProperty]
        public virtual bool IsActionButton => false;

        // ==========================================
        // ПЕРСОНАЖ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsAgeManager => false;

        [DataSourceProperty]
        public virtual bool IsSkillAdder => false;

        [DataSourceProperty]
        public virtual bool IsSkillAction => false;

        [DataSourceProperty]
        public virtual bool IsSkillLearning => false;

        // ==========================================
        // ОТРЯД
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsPersonalGarrison => false;

        [DataSourceProperty]
        public virtual bool IsPersonalPrisonerStorage => false;

        [DataSourceProperty]
        public virtual bool IsTroopRecruiter => false;

        [DataSourceProperty]
        public virtual bool IsWandererRecruiter => false;

        // ==========================================
        // КЛАН
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsCompanionAgeManager => false;

        [DataSourceProperty]
        public virtual string SelectorLabel =>
            "Член клана";

        // ==========================================
        // КОРОЛЕВСТВО
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsSettlementTransfer => false;

        // ==========================================
        // ОКРУЖЕНИЕ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsCrimeManager => false;

        [DataSourceProperty]
        public virtual bool IsLordRelationManager => false;

        [DataSourceProperty]
        public virtual bool IsNotableRelationManager => false;

        [DataSourceProperty]
        public virtual bool IsCharacterDeathManager => false;

        // ==========================================
        // ФЛОТ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsShipRecruiter => false;

        [DataSourceProperty]
        public virtual bool IsPersonalShipReserve => false;

        // ==========================================
        // ПРЕДМЕТЫ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsPersonalStash => false;

        [DataSourceProperty]
        public virtual bool IsPersonalTreasury => false;

        [DataSourceProperty]
        public virtual bool IsItemCatalog => false;

        // ==========================================
        // НАСТРОЙКИ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsSettingsManager => false;

        [DataSourceProperty]
        public virtual bool IsProfileManager => false;

        // ==========================================
        // ВСПЛЫВАЮЩИЕ ПОДСКАЗКИ
        // ==========================================

        public virtual void ExecuteBeginHint()
        {
        }

        public virtual void ExecuteEndHint()
        {
        }
    }
}