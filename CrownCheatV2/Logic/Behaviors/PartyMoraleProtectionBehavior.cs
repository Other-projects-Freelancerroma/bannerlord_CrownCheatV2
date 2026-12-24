using System;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class PartyMoraleProtectionBehavior : CampaignBehaviorBase
    {
        private const float UninitializedFloor = -1f;

        // Только примитивное значение, отдельное для каждой кампании.
        private float _floor = UninitializedFloor;
        private bool _ready;

        internal bool IsReady => _ready;

        internal static PartyMoraleProtectionBehavior GetCurrent()
        {
            return Campaign.Current?.GetCampaignBehavior<PartyMoraleProtectionBehavior>();
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent
                .AddNonSerializedListener(this, OnSessionLaunched);

            CampaignEvents.HourlyTickEvent
                .AddNonSerializedListener(this, Refresh);

            CampaignEvents.OnBeforeSaveEvent
                .AddNonSerializedListener(this, Refresh);
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData(
                "CrownCheatV2_PartyMoraleFloor",
                ref _floor);

            if (float.IsNaN(_floor) ||
                float.IsInfinity(_floor) ||
                _floor < 0f || _floor > 100f)
            {
                _floor = UninitializedFloor;
            }
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            _ready = true;
            Refresh();
        }

        // Вызывается после изменения галочки или профиля.
        internal void OnSettingChanged()
        {
            _floor = UninitializedFloor;
            Refresh();
        }

        // Запоминает только фактически рассчитанную мораль
        // личного отряда, не переписывая игровые бонусы.
        internal float Observe(float vanillaMorale)
        {
            if (float.IsNaN(vanillaMorale) ||
                float.IsInfinity(vanillaMorale))
            {
                return _floor;
            }

            float actualMorale =
                Math.Max(0f, Math.Min(100f, vanillaMorale));

            if (_floor < actualMorale)
                _floor = actualMorale;

            return _floor;
        }

        private void Refresh()
        {
            if (!_ready)
                return;

            if (!CheatSettings.Get(CheatKeys.PartyNoMoraleLoss))
            {
                _floor = UninitializedFloor;
                return;
            }

            // Патчи модели War Sails устанавливаются
            // после выхода на глобальную карту.
            if (!PatchManager.IsPartyMoraleProtectionAvailable)
                return;

            MobileParty party = MobileParty.MainParty;

            if (party == null || !party.IsActive || party.Party == null)
                return;

            // Вычисление Morale вызывает защищённую модель.
            // Ничего не записываем в RecentEventsMorale.
            Observe(party.Morale);
        }
    }
}
