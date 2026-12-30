using System;
using System.Collections.Generic;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class ShipRepairAction
    {
        public static void RepairAll()
        {
            // ======================================
            // ПРОВЕРКА ИГРОВОГО СОСТОЯНИЯ
            // ======================================

            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage(
                    "Ремонтировать корабли можно " +
                    "только на глобальной карте.");

                return;
            }

            PartyBase playerParty = PartyBase.MainParty;

            if (playerParty == null ||
                !CampaignCheats.IsPartySuitableToUseCheat(
                    playerParty,
                    false))
            {
                ShowMessage(
                    "Ремонт флота сейчас недоступен.");

                return;
            }

            int repairedShips = 0;
            int repairedHulls = 0;
            int repairedSails = 0;
            int totalShips = 0;

            try
            {
                // ======================================
                // ПОЛУЧЕНИЕ КОРАБЛЕЙ ЛИЧНОГО ФЛОТА
                // ======================================

                var ships = new List<Ship>(
                    playerParty.Ships);

                foreach (Ship ship in ships)
                {
                    if (ship == null ||
                        ship.Owner != playerParty)
                    {
                        continue;
                    }

                    totalShips++;

                    // ======================================
                    // ПРОВЕРКА ПОВРЕЖДЕНИЙ
                    // ======================================

                    bool hullDamaged =
                        ship.HitPoints < ship.MaxHitPoints;

                    bool sailsDamaged =
                        ship.SailHitPoints <
                        ship.MaxSailHitPoints;

                    if (!hullDamaged && !sailsDamaged)
                        continue;

                    // ======================================
                    // ШТАТНЫЙ БЕСПЛАТНЫЙ РЕМОНТ
                    // ======================================

                    // Начиная с War Sails 1.3.8,
                    // штатный ремонт восстанавливает
                    // одновременно корпус и паруса.
                    //
                    // Опыт боцмана начисляется самой игрой.
                    // Прочность вручную не изменяем.

                    RepairShipAction.ApplyForFree(ship);

                    // ======================================
                    // ПОДСЧЁТ РЕЗУЛЬТАТОВ
                    // ======================================

                    if (hullDamaged)
                        repairedHulls++;

                    if (sailsDamaged)
                        repairedSails++;

                    repairedShips++;
                }

                // ======================================
                // РЕЗУЛЬТАТ
                // ======================================

                if (totalShips == 0)
                {
                    ShowMessage(
                        "В личном флоте нет кораблей.");

                    return;
                }

                if (repairedShips == 0)
                {
                    ShowMessage(
                        "Все корабли полностью исправны.");

                    return;
                }

                ShowMessage(
                    "Отремонтировано кораблей: " +
                    repairedShips +
                    ". Корпусов: " +
                    repairedHulls +
                    ". Парусов: " +
                    repairedSails +
                    ".");

                CheatLogger.Info(
                    "Fleet repaired. Ships: " +
                    repairedShips +
                    ", hulls: " +
                    repairedHulls +
                    ", sails: " +
                    repairedSails);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to repair player fleet.",
                    exception);

                ShowMessage(
                    "Не удалось завершить ремонт флота. " +
                    "Подробности в журнале CrownCheatV2.");
            }
        }

        // ======================================
        // ИГРОВЫЕ УВЕДОМЛЕНИЯ
        // ======================================

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}