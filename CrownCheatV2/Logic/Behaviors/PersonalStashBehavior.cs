using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class PersonalStashBehavior : CampaignBehaviorBase
    {
        private const string SaveKey =
            "CrownCheatV2_PersonalStash";

        private ItemRoster _stash = new ItemRoster();

        internal ItemRoster Stash => _stash;

        public PersonalStashBehavior()
            : base("CrownCheatV2_PersonalStashBehavior")
        {
        }

        // Склад принадлежит конкретной кампании.

        internal static PersonalStashBehavior GetCurrent()
        {
            return Campaign.Current
                ?.GetCampaignBehavior<PersonalStashBehavior>();
        }

        public override void RegisterEvents()
        {
            // Периодическое обновление не требуется.
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData(SaveKey, ref _stash);

            // Старые сохранения могут не содержать склад.

            if (_stash == null)
                _stash = new ItemRoster();
        }

        internal void CompleteTakeAll(ItemRoster emptyStash)
        {
            _stash = emptyStash;
        }
    }
}