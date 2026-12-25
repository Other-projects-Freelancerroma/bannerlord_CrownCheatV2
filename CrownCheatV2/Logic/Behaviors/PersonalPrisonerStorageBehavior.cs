using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class PersonalPrisonerStorageBehavior : CampaignBehaviorBase
    {
        private const string SaveKey =
            "CrownCheatV2_PersonalPrisonerStorage";

        private TroopRoster _prisoners =
            TroopRoster.CreateDummyTroopRoster();

        internal TroopRoster Prisoners => _prisoners;

        public PersonalPrisonerStorageBehavior()
            : base("CrownCheatV2_PersonalPrisonerStorageBehavior")
        {
        }

        internal static PersonalPrisonerStorageBehavior GetCurrent()
        {
            return Campaign.Current
                ?.GetCampaignBehavior<PersonalPrisonerStorageBehavior>();
        }

        public override void RegisterEvents()
        {
            // Хранилище не является игровым отрядом или темницей.
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData(SaveKey, ref _prisoners);

            if (_prisoners == null)
                _prisoners = TroopRoster.CreateDummyTroopRoster();
        }

        internal void ReplacePrisoners(TroopRoster prisoners)
        {
            _prisoners = prisoners;
        }
    }
}
