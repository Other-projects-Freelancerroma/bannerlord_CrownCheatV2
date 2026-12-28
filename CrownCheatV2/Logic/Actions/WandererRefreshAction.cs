using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class WandererRefreshAction
    {
        // Штатный метод ежедневного пополнения пула.
        // Если сигнатура изменится, ничего не удаляем.
        private static readonly MethodInfo SpawnMethod =
            typeof(CompanionsCampaignBehavior).GetMethod(
                "TrySpawnNewCompanion",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);

        private static CompanionsCampaignBehavior GetBehavior()
        {
            return Campaign.Current?.GetCampaignBehavior<CompanionsCampaignBehavior>();
        }

        internal static bool IsAvailable =>
            SpawnMethod != null &&
            SpawnMethod.ReturnType == typeof(void) &&
            GetBehavior() != null;

        internal static bool CanRun()
        {
            if (Campaign.Current == null || Hero.MainHero == null)
                return false;

            var party = MobileParty.MainParty;
            return !Hero.MainHero.IsPrisoner &&
                   party != null && party.IsActive &&
                   party.MapEvent == null &&
                   party.SiegeEvent == null &&
                   GameStateManager.Current?.ActiveState is MapState &&
                   IsAvailable;
        }

        internal static bool CanReplace(Hero hero)
        {
            if (Campaign.Current == null || Hero.MainHero == null ||
                !CompanionRecruitAction.IsAvailable(hero) ||
                hero == Hero.MainHero ||
                hero.IsHumanPlayerCharacter ||
                hero.IsLord || hero.IsNotable ||
                hero.IsMinorFactionHero ||
                hero.PartyBelongedToAsPrisoner != null ||
                hero.GovernorOf != null ||
                hero.Spouse != null || hero.Children.Count > 0 ||
                hero.Father != null || hero.Mother != null ||
                hero.DeathMark != KillCharacterAction.KillCharacterActionDetail.None ||
                hero.Issue != null)
                return false;

            // Как и ванильная ротация, не трогаем странников
            // в поселении, в котором сейчас находится игрок.
            var settlement = hero.CurrentSettlement ?? hero.StayingInSettlement;
            if (settlement != null &&
                (settlement == Hero.MainHero.CurrentSettlement ||
                 settlement.SiegeEvent != null))
                return false;

            var quests = Campaign.Current.QuestManager;
            if (quests == null || quests.IsQuestGiver(hero))
                return false;

            foreach (var quest in quests.Quests)
            {
                if (quest.IsOngoing && quest.IsTracked(hero))
                    return false;
            }

            return hero.CanDie(KillCharacterAction.KillCharacterActionDetail.Lost);
        }

        internal static List<Hero> GetCandidates()
        {
            if (!IsAvailable)
                return new List<Hero>();

            try
            {
                return CompanionRecruitAction.GetFreeWanderers()
                    .Where(CanReplace).Distinct().ToList();
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Ошибка проверки странников.", ex);
                return new List<Hero>();
            }
        }

        internal static void Replace(IReadOnlyList<Hero> requested)
        {
            if (!CanRun() || requested == null || requested.Count == 0)
            {
                Show("Обновление странников недоступно.");
                return;
            }

            var campaign = Campaign.Current;
            var behavior = GetBehavior();
            int removed = 0;
            int skipped = 0;

            try
            {
                var oldWanderers = new HashSet<Hero>(
                    Hero.AllAliveHeroes.Where(h => h.IsWanderer));

                // Проверяем весь снимок до первого изменения мира.
                var candidates = requested.Distinct().Where(CanReplace).ToList();
                skipped = requested.Count - candidates.Count;

                foreach (Hero hero in candidates)
                {
                    if (Campaign.Current != campaign || !CanRun() ||
                        !CanReplace(hero))
                    {
                        skipped++;
                        continue;
                    }

                    // Та же причина Lost, что и у естественного ухода.
                    // Без принудительного обхода CanDie и без уведомления о смерти.
                    KillCharacterAction.ApplyByRemove(hero, false, false);
                    if (hero.IsDead)
                        removed++;
                    else
                        skipped++;
                }

                // Не создаём героев вручную, не меняем коллекции и лимит.
                // Метод игры может ничего не создать, если нет места или шаблона.
                for (int i = 0; i < removed; i++)
                {
                    if (Campaign.Current != campaign || !CanRun())
                        break;
                    SpawnMethod.Invoke(behavior, null);
                }

                int created = Hero.AllAliveHeroes.Count(h =>
                    h.IsWanderer && !oldWanderers.Contains(h));

                Show($"Странники: покинули мир — {removed}, " +
                     $"создано — {created}, пропущено — {skipped}. " +
                     "Оставшиеся вакансии заполнит игра.");
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Ошибка обновления странников.", ex);
                Show($"Обновление остановлено. Покинули мир: {removed}. " +
                     "Проверьте журнал мода. Игра продолжит штатное пополнение.");
            }
        }

        private static void Show(string message)
        {
            InformationManager.DisplayMessage(new InformationMessage(message));
        }
    }
}
