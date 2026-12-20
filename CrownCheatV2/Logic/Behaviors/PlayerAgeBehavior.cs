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

        // ==========================================
        // РЕГИСТРАЦИЯ СОБЫТИЙ
        // ==========================================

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

        // ==========================================
        // СОХРАНЕНИЕ
        // ==========================================

        public override void SyncData(
            IDataStore dataStore)
        {
            // Собственные данные в сохранение
            // не записываем.
        }

        // ==========================================
        // ПОЛУЧЕНИЕ ТЕКУЩЕГО BEHAVIOR
        // ==========================================

        internal static PlayerAgeBehavior GetCurrent()
        {
            if (Campaign.Current == null)
                return null;

            return Campaign.Current
                .GetCampaignBehavior<PlayerAgeBehavior>();
        }

        // ==========================================
        // ЗАГРУЗКА КАМПАНИИ
        // ==========================================

        private void OnSessionLaunched(
            CampaignGameStarter starter)
        {
            _trackedHero = null;
            _hasFrozenAge = false;

            Refresh();
        }

        // ==========================================
        // ЕЖЕЧАСНОЕ ОБНОВЛЕНИЕ
        // ==========================================

        private void OnHourlyTick()
        {
            Refresh();
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ПЕРЕД СОХРАНЕНИЕМ
        // ==========================================

        private void OnBeforeSave()
        {
            Refresh();
        }

        // ==========================================
        // ОБЩЕЕ ОБНОВЛЕНИЕ
        // ==========================================

        private void Refresh()
        {
            RefreshAge();

            if (PatchManager.IsPlayerIllnessAvailable)
            {
                PlayerIllnessPatch.ClearExistingIllness();
            }
        }

        // ==========================================
        // ЗАМОРОЗКА ВОЗРАСТА
        // ==========================================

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

            // При смене главного героя
            // не переносим возраст предыдущего.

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

            // Если старение отключено самой игрой,
            // дополнительное вмешательство не требуется.

            if (CampaignOptions.IsLifeDeathCycleDisabled)
            {
                _hasFrozenAge = false;

                return;
            }

            // При первом включении запоминаем
            // фактический возраст персонажа.
            // Сохраняем точность вплоть до игровых тиков.

            if (!_hasFrozenAge)
            {
                CaptureCurrentAge(hero);
            }

            CampaignTime newBirthday =
                CampaignTime.Now - _frozenAge;

            // Вызываем игровой метод только
            // при необходимости изменения даты.

            if (hero.BirthDay != newBirthday)
            {
                hero.SetBirthDay(newBirthday);
            }
        }

        // ==========================================
        // ЗАПОМИНАНИЕ ТЕКУЩЕГО ВОЗРАСТА
        // ==========================================

        private void CaptureCurrentAge(Hero hero)
        {
            _trackedHero = hero;

            _frozenAge =
                CampaignTime.Now - hero.BirthDay;

            _hasFrozenAge = true;
        }

        // ==========================================
        // ВКЛЮЧЕНИЕ И ВЫКЛЮЧЕНИЕ ЗАМОРОЗКИ
        // ==========================================

        internal void SetNoAging(bool enabled)
        {
            bool oldValue =
                CheatSettings.Get(NoAgingKey);

            if (oldValue == enabled)
                return;

            // Перед отключением сохраняем точный
            // замороженный возраст на текущий момент.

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

        // ==========================================
        // РУЧНАЯ УСТАНОВКА ВОЗРАСТА
        // ==========================================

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

            // Если заморозка включена,
            // запоминаем новый установленный возраст.

            if (CheatSettings.Get(NoAgingKey))
            {
                CaptureCurrentAge(hero);
            }

            return true;
        }
    }
}