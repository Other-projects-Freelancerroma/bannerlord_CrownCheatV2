using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;

namespace CrownCheatV2.Logic.Actions
{
    internal static class CrimeRatingResetAction
    {
        // ==========================================
        // ПРОВЕРКА КАМПАНИИ
        // ==========================================

        private static bool IsAvailable()
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null;
        }

        // ==========================================
        // ПОЛУЧЕНИЕ ФРАКЦИЙ
        // ==========================================

        private static List<IFaction> GetCrimeFactions()
        {
            if (!IsAvailable())
                return new List<IFaction>();

            return Kingdom.All
                .Cast<IFaction>()
                .Concat(
                    Clan.NonBanditFactions.Cast<IFaction>())
                .Where(
                    faction =>
                        faction != null &&
                        faction.MainHeroCrimeRating > 0f)
                .Distinct()
                .ToList();
        }

        // ==========================================
        // ОБЩИЙ ПРЕСТУПНЫЙ РЕЙТИНГ
        // ==========================================

        public static float GetTotalCrimeRating()
        {
            return GetCrimeFactions()
                .Sum(
                    faction =>
                        faction.MainHeroCrimeRating);
        }

        // ==========================================
        // СБРОС ПРЕСТУПНОГО РЕЙТИНГА
        // ==========================================

        public static int ClearAll()
        {
            if (!IsAvailable())
                return 0;

            List<IFaction> factions =
                GetCrimeFactions();

            int clearedCount = 0;

            foreach (IFaction faction in factions)
            {
                float currentCrime =
                    faction.MainHeroCrimeRating;

                if (currentCrime <= 0f)
                    continue;

                // Используем штатное игровое действие.
                //
                // Последний аргумент отключает
                // отдельное уведомление для каждой
                // фракции.

                ChangeCrimeRatingAction.Apply(
                    faction,
                    -currentCrime,
                    false);

                if (faction.MainHeroCrimeRating <= 0f)
                {
                    clearedCount++;
                }
            }

            return clearedCount;
        }
    }
}