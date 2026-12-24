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
    internal static class PrisonerPersuasionAction
    {
        internal static void Execute()
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                Hero.MainHero.IsPrisoner ||
                MobileParty.MainParty == null ||
                !MobileParty.MainParty.IsActive ||
                MobileParty.MainParty.MapEvent != null ||
                !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage(
                    "Уговорить пленников можно только на глобальной карте вне битвы.");
                return;
            }

            try
            {
                MobileParty party = MobileParty.MainParty;
                TroopRoster roster = party.PrisonRoster;

                if (roster == null || roster.TotalRegulars <= 0)
                {
                    ShowMessage("В отряде нет обычных пленников.");
                    return;
                }

                var model =
                    Campaign.Current.Models.PrisonerRecruitmentCalculationModel;

                // Сначала рассчитываем необходимое согласие,
                // не меняя состав или состояние пленников.
                var targets =
                    new List<KeyValuePair<CharacterObject, int>>();

                long total = 0;

                for (int i = 0; i < roster.Count; i++)
                {
                    TroopRosterElement element =
                        roster.GetElementCopyAtIndex(i);

                    CharacterObject character = element.Character;

                    if (character == null ||
                        character.IsHero ||
                        element.Number <= 0)
                    {
                        continue;
                    }

                    int cost =
                        model.GetConformityNeededToRecruitPrisoner(character);

                    long required = (long)cost * element.Number;

                    if (cost <= 0 || required > int.MaxValue)
                    {
                        throw new InvalidOperationException(
                            "Invalid prisoner conformity: " + character.StringId);
                    }

                    // Не уменьшаем уже накопленное согласие.
                    int target = Math.Max(element.Xp, (int)required);

                    targets.Add(
                        new KeyValuePair<CharacterObject, int>(character, target));

                    total += element.Number;
                }

                if (total == 0)
                {
                    ShowMessage("В отряде нет обычных пленников.");
                    return;
                }

                long ready = 0;

                foreach (var target in targets)
                {
                    int index = roster.FindIndexOfTroop(target.Key);

                    if (index < 0)
                        throw new InvalidOperationException("Prisoner roster changed.");

                    // Штатное поле согласия в ростере пленников.
                    // Численность и количество раненых неизменны.
                    if (roster.GetElementXp(index) < target.Value)
                    {
                        roster.SetElementXp(index, target.Value);
                    }

                    // Проверяем результат через игровую модель.
                    ready += model.CalculateRecruitableNumber(
                        party.Party, target.Key);
                }

                ShowMessage(
                    "Готовы вступить в отряд: " + ready + " из " + total +
                    ". Нанимайте их в меню отряда.");

                CheatLogger.Info(
                    "Prisoner persuasion: " + ready + "/" + total);
            }
            catch (Exception exception)
            {
                CheatLogger.Error("Prisoner persuasion failed.", exception);
                ShowMessage(
                    "Не удалось уговорить всех пленников. Проверьте состав отряда.");
            }
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}
