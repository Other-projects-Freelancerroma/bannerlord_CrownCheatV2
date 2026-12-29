using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace CrownCheatV2.Logic.Actions
{
    internal static class PartyWoundAction
    {
        // ==========================================
        // ОГЛУШЕНИЕ ЛИЧНОГО ОТРЯДА
        // ==========================================

        internal static void Execute()
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                GameNetwork.IsSessionActive)
            {
                return;
            }

            // Разрешаем действие только
            // на глобальной карте.

            if (Mission.Current != null ||
                !(ScreenManager.TopScreen is MapScreen))
            {
                ShowMessage(
                    "Оглушение отряда доступно " +
                    "только на глобальной карте.",
                    Colors.Yellow);

                return;
            }

            MobileParty party = MobileParty.MainParty;

            if (party == null ||
                !party.IsActive ||
                Hero.MainHero.IsPrisoner)
            {
                return;
            }

            // Не изменяем состав раненых
            // во время незавершённого столкновения,
            // автобитвы или другого боевого события.

            if (party.MapEvent != null)
            {
                ShowMessage(
                    "Сначала завершите текущее " +
                    "боевое столкновение.",
                    Colors.Yellow);

                return;
            }

            TroopRoster roster = party.MemberRoster;

            if (roster == null)
                return;

            int woundedCount = 0;

            // ======================================
            // ПЕРЕВОД БОЙЦОВ В РАНЕНЫЕ
            // ======================================

            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement element =
                    roster.GetElementCopyAtIndex(i);

                CharacterObject character =
                    element.Character;

                if (character == null)
                    continue;

                // Герои имеют индивидуальное здоровье.
                // Не изменяем их WoundedNumber напрямую.

                if (character.IsHero)
                {
                    Hero hero = character.HeroObject;

                    if (hero == null ||
                        hero == Hero.MainHero ||
                        !hero.IsAlive ||
                        hero.IsPrisoner ||
                        hero.PartyBelongedTo != party ||
                        hero.IsWounded ||
                        element.Number <= 0)
                    {
                        continue;
                    }

                    // Штатный setter здоровья обновляет
                    // состояние героя и ростер автоматически.
                    // Не устанавливаем отметки о смерти.

                    hero.HitPoints = 1;

                    if (hero.IsWounded)
                        woundedCount++;

                    continue;
                }

                int healthyCount =
                    element.Number -
                    element.WoundedNumber;

                // Уже раненых бойцов не трогаем.

                if (healthyCount <= 0)
                    continue;

                // Штатный метод игрового ростера.
                //
                // Численность: без изменений.
                // Раненые: прибавляем здоровых бойцов.
                // Опыт бойцов: без изменений.

                roster.AddToCountsAtIndex(
                    i,
                    0,
                    healthyCount,
                    0,
                    false);

                woundedCount += healthyCount;
            }

            // ======================================
            // СООБЩЕНИЕ О РЕЗУЛЬТАТЕ
            // ======================================

            if (woundedCount <= 0)
            {
                ShowMessage(
                    "В отряде нет здоровых бойцов для оглушения.",
                    Colors.Yellow);

                return;
            }

            ShowMessage(
                "Переведено в раненые: " +
                woundedCount +
                ". Главный герой и пленные не затронуты.",
                Colors.Green);
        }

        // ==========================================
        // ИГРОВЫЕ СООБЩЕНИЯ
        // ==========================================

        private static void ShowMessage(
            string message,
            Color color)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(
                    message,
                    color));
        }
    }
}