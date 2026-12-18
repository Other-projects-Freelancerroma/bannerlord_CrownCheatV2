using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class CompanionRecruitAction
    {
        public static List<Hero> GetFreeWanderers()
        {
            if (Campaign.Current == null)
                return new List<Hero>();

            return Hero.AllAliveHeroes
                .Where(IsAvailable)
                .OrderBy(h => h.Name.ToString())
                .ThenBy(h => h.StringId)
                .ToList();
        }

        public static bool IsAvailable(Hero hero)
        {
            return hero != null
                && hero.IsWanderer
                && hero.IsActive
                && !hero.IsDead
                && !hero.IsPrisoner
                && hero.CompanionOf == null
                && hero.Clan == null
                && hero.PartyBelongedTo == null
                && hero.Name != null;
        }

        public static void Recruit(Hero hero)
        {
            if (Campaign.Current == null
                || Hero.MainHero == null
                || !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage(
                    "Нанимать спутников можно на глобальной карте.");

                return;
            }

            Clan clan = Clan.PlayerClan;
            MobileParty party = MobileParty.MainParty;

            if (clan == null
                || party == null
                || !party.IsActive
                || Hero.MainHero.IsPrisoner
                || party.MapEvent != null)
            {
                ShowMessage(
                    "Найм недоступен во время сражения или в плену.");

                return;
            }

            if (!IsAvailable(hero))
            {
                ShowMessage(
                    "Странник больше не доступен для найма.");

                return;
            }

            try
            {
                if (hero.CurrentSettlement != null)
                {
                    LeaveSettlementAction.ApplyForCharacterOnly(hero);
                }

                hero.SetHasMet();

                AddCompanionAction.Apply(clan, hero);

                AddHeroToPartyAction.Apply(
                    hero,
                    party,
                    false);

                ShowMessage(
                    hero.Name + " — принят в отряд.");

                CheatLogger.Info(
                    "Companion recruited: " + hero.StringId);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Не удалось завершить найм спутника.",
                    exception);

                ShowMessage(
                    "Ошибка найма. Проверьте отряд "
                    + "и журнал CrownCheatV2.");
            }
        }

        private static void ShowMessage(string text)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(text));
        }
    }
}