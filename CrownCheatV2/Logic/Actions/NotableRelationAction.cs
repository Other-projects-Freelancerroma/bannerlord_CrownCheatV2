using System;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.World;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class NotableRelationAction
    {
        public const int MinRelationChange = -100;
        public const int MaxRelationChange = 100;

        // ==========================================
        // ПРОВЕРКА ПЕРСОНАЖА
        // ==========================================

        public static bool IsEligible(Hero hero)
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null &&
                   Clan.PlayerClan != null &&
                   hero != null &&
                   hero != Hero.MainHero &&
                   hero.IsAlive &&
                   hero.IsNotable &&
                   !hero.IsChild &&
                   hero.Name != null &&
                   hero.HeroState != Hero.CharacterStates.Disabled &&
                   hero.HeroState != Hero.CharacterStates.NotSpawned;
        }

        public static bool IsSupportedSettlement(Settlement settlement)
        {
            return settlement != null &&
                   (settlement.IsTown || settlement.IsVillage);
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ОТНОШЕНИЙ
        // ==========================================

        public static void ChangeRelation(
            Hero hero,
            int amount)
        {
            if (Campaign.Current == null ||
                !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage(
                    "Изменение отношений доступно на глобальной карте.");

                return;
            }

            if (!IsEligible(hero))
            {
                ShowMessage(
                    "Выбранный персонаж недоступен.");

                return;
            }

            if (amount < MinRelationChange ||
                amount > MaxRelationChange ||
                amount == 0)
            {
                ShowMessage(
                    "Введите изменение отношений " +
                    "от -100 до +100, кроме 0.");

                return;
            }

            try
            {
                // Используем штатное игровое действие
                // через предусмотренное исключение
                // для ручного изменения отношений.
                //
                // Благодаря этому отрицательные
                // значения работают даже при
                // включённой защите отношений.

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
                    "Не удалось изменить отношения с влиятельным лицом.",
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