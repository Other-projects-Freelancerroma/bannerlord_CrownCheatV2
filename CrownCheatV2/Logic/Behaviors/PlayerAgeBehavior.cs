using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Patches.Player;

using TaleWorlds.CampaignSystem;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class PlayerAgeBehavior : CampaignBehaviorBase
    {
        public const string NoAgingKey =
            CheatKeys.PlayerNoAging;

        public const int MinimumAge = 20;
        public const int MaximumAge = 100;

        private Hero _trackedHero;

        private CampaignTime _frozenAge;

        private bool _hasFrozenAge;

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent
                .AddNonSerializedListener(
                    this,
                    OnSessionLaunched);

            CampaignEvents.HourlyTickEvent
                .AddNonSerializedListener(
                    this,
                    OnHourlyTick);

            CampaignEvents.OnBeforeSaveEvent
                .AddNonSerializedListener(
                    this,
                    OnBeforeSave);
        }

        public override void SyncData(
            IDataStore dataStore)
        {
        }

        internal static PlayerAgeBehavior GetCurrent()
        {
            if (Campaign.Current == null)
                return null;

            return Campaign.Current
                .GetCampaignBehavior<PlayerAgeBehavior>();
        }

        private void OnSessionLaunched(
            CampaignGameStarter starter)
        {
            _trackedHero = null;
            _hasFrozenAge = false;

            ClanAgeProtection.Initialize();
            Refresh();
        }

        private void OnHourlyTick()
        {
            Refresh();
        }

        private void OnBeforeSave()
        {
            Refresh();
        }

        private void Refresh()
        {
            RefreshAge();
            ClanAgeProtection.RefreshAll();

            if (PatchManager.IsPlayerIllnessAvailable)
            {
                PlayerIllnessPatch.ClearExistingIllness();
            }
        }

        internal void RefreshAge()
        {
            if (Campaign.Current == null)
                return;

            Hero hero = Hero.MainHero;

            if (hero == null || !hero.IsAlive)
            {
                _trackedHero = null;
                _hasFrozenAge = false;

                return;
            }

            if (_trackedHero != hero)
            {
                _trackedHero = hero;
                _hasFrozenAge = false;
            }

            if (!CheatSettings.Get(NoAgingKey))
            {
                _hasFrozenAge = false;

                return;
            }

            if (CampaignOptions.IsLifeDeathCycleDisabled)
            {
                _hasFrozenAge = false;

                return;
            }

            if (!_hasFrozenAge)
            {
                CaptureCurrentAge(hero);
            }

            CampaignTime newBirthday =
                CampaignTime.Now - _frozenAge;

            if (hero.BirthDay != newBirthday)
            {
                hero.SetBirthDay(newBirthday);
            }
        }

        private void CaptureCurrentAge(Hero hero)
        {
            _trackedHero = hero;

            _frozenAge =
                CampaignTime.Now - hero.BirthDay;

            _hasFrozenAge = true;
        }

        internal void SetNoAging(bool enabled)
        {
            bool oldValue =
                CheatSettings.Get(NoAgingKey);

            if (oldValue == enabled)
                return;

            if (oldValue)
            {
                RefreshAge();
            }

            CheatSettings.Set(
                NoAgingKey,
                enabled);

            _hasFrozenAge = false;

            if (enabled)
            {
                RefreshAge();
            }
        }

        internal bool ApplyAge(int age)
        {
            if (age < MinimumAge ||
                age > MaximumAge)
            {
                return false;
            }

            if (Campaign.Current == null)
                return false;

            Hero hero = Hero.MainHero;

            if (hero == null ||
                !hero.IsAlive)
            {
                return false;
            }

            CampaignTime birthday =
                CampaignTime.Now -
                CampaignTime.Years(age);

            hero.SetBirthDay(birthday);

            _trackedHero = hero;

            _hasFrozenAge = false;

            if (CheatSettings.Get(NoAgingKey))
            {
                CaptureCurrentAge(hero);
            }

            return true;
        }
    }
}