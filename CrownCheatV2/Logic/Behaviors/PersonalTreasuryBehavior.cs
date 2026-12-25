using TaleWorlds.CampaignSystem;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class PersonalTreasuryBehavior : CampaignBehaviorBase
    {
        private const string SaveKey =
            "CrownCheatV2_PersonalTreasury_v1";

        private long _balance;

        internal long Balance => _balance;

        public PersonalTreasuryBehavior()
            : base("CrownCheatV2_PersonalTreasuryBehavior")
        {
        }

        internal static PersonalTreasuryBehavior GetCurrent()
        {
            return Campaign.Current
                ?.GetCampaignBehavior<PersonalTreasuryBehavior>();
        }

        public override void RegisterEvents()
        {
            // Никаких периодических пересчётов,
            // доходов или расходов.
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Старое сохранение не содержит ключ:
            // начальный баланс равен нулю.

            if (dataStore.IsLoading)
                _balance = 0L;

            dataStore.SyncData(
                SaveKey,
                ref _balance);

            if (_balance < 0L)
                _balance = 0L;
        }

        // Вызывается после проверки
        // и изменения кошелька.

        internal void CommitBalance(long balance)
        {
            _balance = balance;
        }
    }
}