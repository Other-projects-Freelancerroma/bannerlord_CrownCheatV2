using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class PersonalShipReserveBehavior : CampaignBehaviorBase
    {
        private MBList<Ship> _ships = new MBList<Ship>();

        internal MBList<Ship> Ships => _ships;

        public static PersonalShipReserveBehavior GetCurrent()
        {
            return Campaign.Current?.GetCampaignBehavior<PersonalShipReserveBehavior>();
        }

        public override void RegisterEvents()
        {
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("CrownCheatV2_PersonalShipReserve", ref _ships);

            if (_ships == null)
                _ships = new MBList<Ship>();
        }
    }
}
