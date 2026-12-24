using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class ShipRecruitAction
    {
        public const int DefaultCount = 1;

        public const int MaxCount = 33;

        // ==========================================
        // КУЛЬТУРЫ
        // ==========================================

        public static List<CultureObject> GetCultures()
        {
            if (Campaign.Current == null)
                return new List<CultureObject>();

            return Kingdom.All
                .Where(kingdom =>
                    kingdom != null &&
                    kingdom.Culture != null)
                .Select(kingdom => kingdom.Culture)
                .Where(culture =>
                    culture.AvailableShipHulls != null &&
                    culture.AvailableShipHulls.Count > 0)
                .GroupBy(culture => culture.StringId)
                .Select(group => group.First())
                .OrderBy(culture => culture.Name.ToString())
                .ToList();
        }

        // ==========================================
        // КАТАЛОГ КОРАБЛЕЙ
        // ==========================================

        public static List<ShipHull> GetShips(
            CultureObject selectedCulture,
            ShipHull.ShipType? selectedClass)
        {
            return GetCultures()
                .Where(culture =>
                    selectedCulture == null ||
                    culture.StringId ==
                    selectedCulture.StringId)
                .SelectMany(culture =>
                    culture.AvailableShipHulls)
                .Where(hull =>
                    hull != null &&
                    !string.IsNullOrEmpty(hull.StringId))
                .Where(hull =>
                    !selectedClass.HasValue ||
                    hull.Type == selectedClass.Value)
                .GroupBy(hull => hull.StringId)
                .Select(group => group.First())
                .OrderBy(hull => hull.Name.ToString())
                .ToList();
        }

        // ==========================================
        // ПРОВЕРКА ДОСТУПНОСТИ
        // ==========================================

        public static bool CanRecruit()
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                Hero.MainHero.IsPrisoner ||
                MobileParty.MainParty == null ||
                PartyBase.MainParty == null)
            {
                return false;
            }

            if (!(GameStateManager.Current?.ActiveState
                is MapState))
            {
                return false;
            }

            return CampaignCheats.IsPartySuitableToUseCheat(
                PartyBase.MainParty,
                false);
        }

        // ==========================================
        // КОЛИЧЕСТВО КОРАБЛЕЙ
        // ==========================================

        public static int GetFleetCount()
        {
            MobileParty party =
                MobileParty.MainParty;

            return party != null
                ? party.Ships.Count
                : 0;
        }

        // ==========================================
        // ПОИСК ПОРТА ДЛЯ НОВОГО ФЛОТА
        // ==========================================

        internal static Settlement FindAnchorSettlement(
            MobileParty party)
        {
            List<Town> allPorts = Town.AllTowns
                .Where(town =>
                    town != null &&
                    town.Settlement != null &&
                    town.Settlement.HasPort)
                .ToList();

            if (allPorts.Count == 0)
                return null;

            List<Town> friendlyPorts = allPorts
                .Where(town =>
                    party.MapFaction != null &&
                    town.MapFaction != null &&
                    !party.MapFaction.IsAtWarWith(
                        town.MapFaction))
                .ToList();

            // В первую очередь используем
            // порты не враждебных государств.
            //
            // Если таких нет, используем
            // любой ближайший доступный порт,
            // как и ванильный консольный чит.

            List<Town> candidates =
                friendlyPorts.Count > 0
                    ? friendlyPorts
                    : allPorts;

            return candidates
                .OrderBy(town =>
                    town.Settlement.PortPosition.Distance(
                        party.Position))
                .First()
                .Settlement;
        }

        // ==========================================
        // ДОБАВЛЕНИЕ КОРАБЛЕЙ
        // ==========================================

        public static void AddShips(
            ShipHull hull,
            int count)
        {
            if (!CanRecruit())
            {
                ShowMessage(
                    "Пополнение флота сейчас недоступно.");

                return;
            }

            if (hull == null ||
                count < 1 ||
                count > MaxCount)
            {
                return;
            }

            MobileParty party =
                MobileParty.MainParty;

            Settlement anchorSettlement = null;

            // Если герой на суше, сохраняем
            // существующее расположение флота.
            //
            // Новый порт назначаем только тогда,
            // когда действительной стоянки ещё нет.

            if (!party.IsCurrentlyAtSea)
            {
                if (party.Anchor == null)
                {
                    ShowMessage(
                        "Не удалось определить стоянку флота.");

                    return;
                }

                if (!party.Anchor.IsValid)
                {
                    anchorSettlement =
                        FindAnchorSettlement(party);

                    if (anchorSettlement == null)
                    {
                        ShowMessage(
                            "Не найден порт для стоянки флота.");

                        return;
                    }
                }
            }

            int previousCount = party.Ships.Count;

            bool failed = false;

            try
            {
                for (int i = 0; i < count; i++)
                {
                    // Штатное создание корабля
                    // с базовыми характеристиками.

                    Ship ship = new Ship(hull);

                    // Используем то же действие,
                    // что и ванильный AddShipToPlayer.

                    ChangeShipOwnerAction.ApplyByLooting(
                        party.Party,
                        ship);

                    // Новый корабль получил владельца.
                    //
                    // При необходимости назначаем
                    // стоянку нового флота.

                    if (anchorSettlement != null &&
                        !party.Anchor.IsValid)
                    {
                        party.Anchor.Settlement =
                            anchorSettlement;
                    }
                }

                party.SetNavalVisualAsDirty();
            }
            catch (Exception exception)
            {
                failed = true;

                CheatLogger.Error(
                    "Failed to recruit ships.",
                    exception);
            }

            int addedCount =
                Math.Max(
                    0,
                    party.Ships.Count - previousCount);

            // Если добавление завершилось частично,
            // не оставляем новый флот без стоянки.

            if (addedCount > 0 &&
                anchorSettlement != null &&
                !party.Anchor.IsValid)
            {
                try
                {
                    party.Anchor.Settlement =
                        anchorSettlement;
                }
                catch (Exception exception)
                {
                    failed = true;

                    CheatLogger.Error(
                        "Failed to assign fleet anchor.",
                        exception);
                }
            }

            if (failed)
            {
                ShowMessage(
                    "Добавлено кораблей: " +
                    addedCount +
                    ". Проверьте флот и журнал CrownCheatV2.");

                return;
            }

            ShowMessage(
                hull.Name +
                " — добавлено кораблей: " +
                addedCount);

            CheatLogger.Info(
                "Ships recruited: " +
                hull.StringId +
                ", count: " +
                addedCount);
        }

        // ==========================================
        // УВЕДОМЛЕНИЯ
        // ==========================================

        private static void ShowMessage(string text)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(text));
        }
    }
}