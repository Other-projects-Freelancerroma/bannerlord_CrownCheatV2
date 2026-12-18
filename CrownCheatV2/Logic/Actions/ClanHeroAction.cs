using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.World;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class ClanHeroAction
    {
        public const int MinAge = 20;
        public const int MaxAge = 100;

        public const int MinRelationChange = -100;
        public const int MaxRelationChange = 100;

        public static List<Hero> GetHeroes(bool companions)
        {
            if (Campaign.Current == null ||
                Clan.PlayerClan == null)
            {
                return new List<Hero>();
            }

            Clan clan = Clan.PlayerClan;

            IEnumerable<Hero> source = companions
                ? (IEnumerable<Hero>)clan.Companions
                : clan.Heroes;

            return source
                .Where(h => IsEligible(h, companions))
                .Distinct()
                .OrderBy(h => h.Name.ToString())
                .ThenBy(h => h.StringId)
                .ToList();
        }

        public static bool IsEligible(
            Hero hero,
            bool companions)
        {
            if (Campaign.Current == null
                || Hero.MainHero == null
                || Clan.PlayerClan == null
                || hero == null
                || hero == Hero.MainHero
                || !hero.IsAlive
                || hero.IsChild
                || hero.Name == null)
            {
                return false;
            }

            Clan clan = Clan.PlayerClan;

            if (companions)
                return clan.Companions.Contains(hero);

            return clan.Heroes.Contains(hero)
                && !hero.IsWanderer
                && !clan.Companions.Contains(hero);
        }

        private static bool CanApply(
            Hero hero,
            bool companions)
        {
            if (Campaign.Current == null
                || !(GameStateManager.Current?.ActiveState
                    is MapState))
            {
                ShowMessage(
                    "Изменения доступны на глобальной карте.");

                return false;
            }

            if (!IsEligible(hero, companions))
            {
                ShowMessage(
                    "Выбранный персонаж недоступен.");

                return false;
            }

            return true;
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ВОЗРАСТА
        // ==========================================

        public static void SetAge(
            Hero hero,
            bool companions,
            int age)
        {
            if (!CanApply(hero, companions))
                return;

            if (age < MinAge || age > MaxAge)
            {
                ShowMessage(
                    "Введите возраст от 20 до 100 лет.");

                return;
            }

            try
            {
                hero.SetBirthDay(
                    CampaignTime.Now -
                    CampaignTime.Years(age));

                ShowMessage(
                    hero.Name +
                    ": возраст установлен — " +
                    age + " лет.");
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Не удалось изменить возраст.",
                    exception);

                ShowMessage(
                    "Ошибка изменения возраста. " +
                    "Проверьте журнал мода.");
            }
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ОТНОШЕНИЙ
        // ==========================================

        public static void ChangeRelation(
            Hero hero,
            bool companions,
            int amount)
        {
            if (!CanApply(hero, companions))
                return;

            if (amount < MinRelationChange
                || amount > MaxRelationChange
                || amount == 0)
            {
                ShowMessage(
                    "Введите изменение отношений " +
                    "от -100 до +100, кроме 0.");

                return;
            }

            try
            {
                NoRelationLossPatch.ApplyManualRelation(
                    hero,
                    amount);

                ShowMessage(
                    hero.Name +
                    ": текущие отношения — " +
                    (int)hero.GetRelationWithPlayer() +
                    ".");
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Не удалось изменить отношения.",
                    exception);

                ShowMessage(
                    "Ошибка изменения отношений. " +
                    "Проверьте журнал мода.");
            }
        }

        private static void ShowMessage(string text)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(text));
        }
    }
}