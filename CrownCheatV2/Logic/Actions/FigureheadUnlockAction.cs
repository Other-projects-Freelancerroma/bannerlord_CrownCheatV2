using System;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace CrownCheatV2.Logic.Actions
{
    internal static class FigureheadUnlockAction
    {
        public static void UnlockAll()
        {
            Campaign campaign = Campaign.Current;

            if (campaign == null ||
                Hero.MainHero == null ||
                !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage(
                    "Открывать носовые фигуры можно " +
                    "на глобальной карте.");

                return;
            }

            PartyBase playerParty = PartyBase.MainParty;

            if (playerParty == null ||
                !CampaignCheats.IsPartySuitableToUseCheat(
                    playerParty,
                    false))
            {
                ShowMessage(
                    "Открытие носовых фигур сейчас недоступно.");

                return;
            }

            int openedCount = 0;

            try
            {
                // Получаем все зарегистрированные
                // носовые фигуры игры.

                var figureheads =
                    MBObjectManager.Instance
                        .GetObjectTypeList<Figurehead>();

                foreach (Figurehead figurehead in figureheads)
                {
                    if (figurehead == null)
                        continue;

                    // Пропускаем уже открытые фигуры.

                    if (campaign.UnlockedFigureheadsByMainHero
                        .Contains(figurehead))
                    {
                        continue;
                    }

                    // Используем штатный механизм игры.

                    campaign.UnlockFigurehead(figurehead);

                    openedCount++;
                }

                ShowMessage(
                    openedCount > 0
                        ? "Открыто носовых фигур: " + openedCount
                        : "Все носовые фигуры уже открыты.");

                CheatLogger.Info(
                    "Figureheads unlocked: " + openedCount);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to unlock figureheads.",
                    exception);

                ShowMessage(
                    "Не удалось завершить открытие " +
                    "носовых фигур. Открыто до ошибки: " +
                    openedCount +
                    ". Подробности в журнале CrownCheatV2.");
            }
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}