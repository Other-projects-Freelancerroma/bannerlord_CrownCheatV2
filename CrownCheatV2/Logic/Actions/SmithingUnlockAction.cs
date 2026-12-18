using System;
using System.Collections.Generic;
using System.Reflection;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class SmithingUnlockAction
    {
        public static void UnlockAll()
        {
            if (Campaign.Current == null
                || Hero.MainHero == null
                || !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage(
                    "Открывать детали можно на глобальной карте.");

                return;
            }

            int openedCount = 0;

            try
            {
                CraftingCampaignBehavior behavior =
                    Campaign.Current
                        .GetCampaignBehavior<ICraftingCampaignBehavior>()
                    as CraftingCampaignBehavior;

                if (behavior == null)
                {
                    throw new InvalidOperationException(
                        "CraftingCampaignBehavior is unavailable.");
                }

                MethodInfo openPart = typeof(CraftingCampaignBehavior)
                    .GetMethod(
                        "OpenPart",
                        BindingFlags.Instance | BindingFlags.NonPublic,
                        null,
                        new Type[]
                        {
                            typeof(CraftingPiece),
                            typeof(CraftingTemplate),
                            typeof(bool)
                        },
                        null);

                if (openPart == null
                    || openPart.ReturnType != typeof(void))
                {
                    throw new MissingMethodException(
                        "CraftingCampaignBehavior",
                        "OpenPart");
                }

                var pending =
                    new List<KeyValuePair<CraftingTemplate, CraftingPiece>>();

                foreach (CraftingTemplate template in CraftingTemplate.All)
                {
                    if (template == null)
                        continue;

                    foreach (CraftingPiece piece in template.Pieces)
                    {
                        if (piece == null
                            || piece.IsHiddenOnDesigner
                            || behavior.IsOpened(piece, template))
                        {
                            continue;
                        }

                        pending.Add(
                            new KeyValuePair<CraftingTemplate, CraftingPiece>(
                                template,
                                piece));
                    }
                }

                foreach (var entry in pending)
                {
                    if (behavior.IsOpened(entry.Value, entry.Key))
                        continue;

                    openPart.Invoke(
                        behavior,
                        new object[]
                        {
                            entry.Value,
                            entry.Key,
                            false
                        });

                    openedCount++;
                }

                ShowMessage(
                    openedCount > 0
                        ? "Открыто деталей оружия: " + openedCount
                        : "Все доступные детали оружия уже открыты.");

                CheatLogger.Info(
                    "Smithing parts unlocked: " + openedCount);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Не удалось завершить открытие деталей оружия.",
                    exception);

                ShowMessage(
                    "Не удалось завершить открытие деталей. "
                    + "Обработано до ошибки: " + openedCount
                    + ". Подробности в журнале CrownCheatV2.");
            }
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}