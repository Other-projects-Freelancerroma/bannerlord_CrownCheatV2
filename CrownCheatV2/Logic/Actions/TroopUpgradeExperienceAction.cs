using System;
using System.Collections.Generic;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class TroopUpgradeExperienceAction
    {
        private sealed class UpgradePlan
        {
            internal CharacterObject Character;
            internal int Number;
            internal int RequiredXp;
        }

        internal static void Execute()
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                !Hero.MainHero.IsAlive ||
                Hero.MainHero.IsPrisoner ||
                !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage(
                    "Подготовить бойцов к повышению можно только " +
                    "на глобальной карте вне битвы.");
                return;
            }

            MobileParty party = MobileParty.MainParty;

            if (party == null || !party.IsActive || party.MapEvent != null)
            {
                ShowMessage("Сначала завершите текущее боевое столкновение.");
                return;
            }

            try
            {
                TroopRoster roster = party.MemberRoster;

                if (roster == null || roster.TotalRegulars <= 0)
                {
                    ShowMessage("В отряде нет обычных бойцов.");
                    return;
                }

                var model = Campaign.Current.Models.PartyTroopUpgradeModel;
                var plans = new List<UpgradePlan>();

                // Сначала рассчитываем опыт для всех подходящих групп.
                // Состав отряда и ранения не изменяем.
                long skipped = 0;

                for (int i = 0; i < roster.Count; i++)
                {
                    TroopRosterElement element = roster.GetElementCopyAtIndex(i);
                    CharacterObject character = element.Character;

                    if (character == null ||
                        character.IsHero ||
                        element.Number <= 0)
                    {
                        continue;
                    }

                    CharacterObject[] targets = character.UpgradeTargets;

                    if (targets == null || targets.Length == 0 ||
                        !model.IsTroopUpgradeable(party.Party, character))
                        continue;

                    // Используем стоимость наиболее дорогой следующей
                    // ветки, чтобы опыт позволял выбрать любую из них.
                    // Это также предел, который использует OnXpChanged.
                    int maxCost = 0;

                    for (int targetIndex = 0;
                         targetIndex < targets.Length;
                         targetIndex++)
                    {
                        CharacterObject target = targets[targetIndex];

                        if (target == null || target.Level < character.Level)
                            continue;

                        int cost = character.GetUpgradeXpCost(
                            party.Party, targetIndex);

                        if (cost > maxCost)
                            maxCost = cost;
                    }

                    if (maxCost <= 0)
                    {
                        skipped += element.Number;
                        continue;
                    }

                    // Number включает раненых бойцов.
                    long required = (long)maxCost * element.Number;

                    if (required > int.MaxValue)
                    {
                        skipped += element.Number;
                        CheatLogger.Warning(
                            "Troop upgrade XP exceeds roster limit: " +
                            character.StringId);
                        continue;
                    }

                    plans.Add(new UpgradePlan
                    {
                        Character = character,
                        Number = element.Number,
                        RequiredXp = (int)required
                    });
                }

                if (plans.Count == 0)
                {
                    ShowMessage(skipped > 0
                        ? "Не удалось рассчитать опыт для повышения бойцов."
                        : "В отряде нет обычных бойцов, которым доступно повышение.");
                    return;
                }

                long ready = 0;
                long addedXp = 0;

                foreach (UpgradePlan plan in plans)
                {
                    int index = roster.FindIndexOfTroop(plan.Character);

                    if (index < 0 ||
                        roster.GetElementCopyAtIndex(index).Number != plan.Number)
                    {
                        skipped += plan.Number;
                        continue;
                    }

                    int previousXp = roster.GetElementXp(index);

                    // Никогда не уменьшаем уже накопленный опыт.
                    if (previousXp < plan.RequiredXp)
                        roster.SetElementXp(index, plan.RequiredXp);

                    int actualXp = roster.GetElementXp(index);

                    if (actualXp >= plan.RequiredXp)
                        ready += plan.Number;
                    else
                        skipped += plan.Number;

                    addedXp += Math.Max(0L, (long)actualXp - previousXp);
                }

                string message =
                    "Достаточно опыта для повышения: " + ready +
                    " бойцов. Повышайте их в меню отряда.";

                if (skipped > 0)
                    message += " Не подготовлено: " + skipped + ".";

                ShowMessage(message);

                CheatLogger.Info(
                    "Troop upgrade XP: ready=" + ready +
                    "; skipped=" + skipped +
                    "; added XP=" + addedXp);
            }
            catch (Exception exception)
            {
                CheatLogger.Error("Troop upgrade XP failed.", exception);
                ShowMessage(
                    "Не удалось завершить подготовку бойцов к повышению. " +
                    "Проверьте опыт в меню отряда.");
            }
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}
