using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class PersonalGarrisonBehavior : CampaignBehaviorBase
    {
        private const string SaveKey =
            "CrownCheatV2_PersonalGarrison";

        private TroopRoster _reserve =
            TroopRoster.CreateDummyTroopRoster();

        internal TroopRoster Reserve => _reserve;

        public PersonalGarrisonBehavior()
            : base("CrownCheatV2_PersonalGarrisonBehavior")
        {
        }

        internal static PersonalGarrisonBehavior GetCurrent()
        {
            return Campaign.Current
                ?.GetCampaignBehavior<PersonalGarrisonBehavior>();
        }

        public override void RegisterEvents()
        {
            // Резерв не является игровым отрядом.
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData(SaveKey, ref _reserve);

            if (_reserve == null)
                _reserve = TroopRoster.CreateDummyTroopRoster();
        }

        internal void ReplaceReserve(TroopRoster reserve)
        {
            _reserve = reserve;
        }
    }
}