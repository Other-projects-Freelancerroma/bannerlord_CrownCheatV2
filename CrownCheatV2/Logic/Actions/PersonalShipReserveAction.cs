using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;

using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class PersonalShipReserveAction
    {
        public static List<Ship> GetActiveShips()
        {
            MobileParty party = MobileParty.MainParty;

            return party == null
                ? new List<Ship>()
                : party.Ships.Where(ship => ship != null).ToList();
        }

        public static List<Ship> GetReserveShips()
        {
            var reserve = PersonalShipReserveBehavior.GetCurrent();

            return reserve == null
                ? new List<Ship>()
                : reserve.Ships.Where(ship => ship != null).ToList();
        }

        private static bool CanAccess(
            out MobileParty party,
            out PersonalShipReserveBehavior reserve)
        {
            party = MobileParty.MainParty;
            reserve = PersonalShipReserveBehavior.GetCurrent();

            if (party == null || reserve == null ||
                !ShipRecruitAction.CanRecruit() ||
                party.MapEvent != null ||
                party.SiegeEvent != null ||
                party.IsInNavalAutoTravel ||
                party.Army != null)
            {
                Message("Резерв флота сейчас недоступен.");
                return false;
            }

            if (!party.IsCurrentlyAtSea &&
                (party.Anchor == null || party.Anchor.IsMovingToPoint))
            {
                Message("Дождитесь завершения перемещения флота.");
                return false;
            }

            return true;
        }

        private static bool CanRemoveAtSea(MobileParty party, Ship ship)
        {
            if (!party.IsCurrentlyAtSea)
                return true;

            List<Ship> remaining = party.Ships
                .Where(other => other != null && other != ship)
                .ToList();

            if (remaining.Count == 0)
            {
                Message("Нельзя убрать последний корабль в море.");
                return false;
            }

            int people = party.Party.NumberOfAllMembers +
                party.Party.NumberOfPrisoners;
            double crewCapacity = remaining.Sum(other =>
                (double)other.TotalCrewCapacity);
            double cargoCapacity = remaining.Sum(other =>
                (double)other.InventoryCapacity);

            if (crewCapacity < people)
            {
                Message("На оставшихся кораблях не хватит места для людей.");
                return false;
            }

            if (cargoCapacity < party.TotalWeightCarried)
            {
                Message("На оставшихся кораблях не хватит места для груза.");
                return false;
            }

            return true;
        }

        public static void Store(Ship ship)
        {
            if (!CanAccess(out MobileParty party, out var reserve))
                return;

            if (ship == null)
            {
                Message("Выберите корабль активного флота.");
                return;
            }

            if (ship.Owner != party.Party ||
                !party.Ships.Contains(ship) || reserve.Ships.Contains(ship))
            {
                Message("Корабль больше недоступен. Обновите список.");
                return;
            }

            if (ship.IsUsedByQuest)
            {
                Message("Сюжетный корабль нельзя убрать в резерв.");
                return;
            }

            if (!CanRemoveAtSea(party, ship))
                return;

            // Сохраняем ссылку до смены владельца.
            // Даже при исключении в игровом событии объект не потеряется.
            reserve.Ships.Add(ship);
            bool error = false;

            try
            {
                ChangeShipOwnerAction.ApplyByTemporarilyRemovingShipsFromPlayer(ship);
            }
            catch (Exception exception)
            {
                error = true;
                CheatLogger.Error("Failed to store ship.", exception);
            }

            if (ship.Owner != null)
            {
                // Корабль остался у владельца: в резерве его быть не должно.
                reserve.Ships.Remove(ship);
                Message("Перенос корабля отменён.");
                return;
            }

            if (party.Ships.Contains(ship))
            {
                CheatLogger.Warning("Ship reserve: inconsistent owner and fleet list.");
                Message("Перенос требует проверки. Проверьте флот и журнал мода.");
                return;
            }

            try
            {
                if (!party.IsCurrentlyAtSea && party.Ships.Count == 0 &&
                    party.Anchor != null)
                {
                    party.Anchor.ResetPosition();
                }

                party.SetNavalVisualAsDirty();
            }
            catch (Exception exception)
            {
                error = true;
                CheatLogger.Error("Failed to refresh fleet after storing ship.", exception);
            }

            Message(error
                ? "Корабль в резерве. Проверьте флот и журнал мода."
                : ship.Name + " — отправлен в резерв.");
        }

        public static void Retrieve(Ship ship)
        {
            if (!CanAccess(out MobileParty party, out var reserve))
                return;

            if (ship == null)
            {
                Message("Выберите корабль из резерва.");
                return;
            }

            if (TryRetrieve(party, reserve, ship))
                Message(ship.Name + " — возвращён во флот.");
        }

        private static bool TryRetrieve(
            MobileParty party,
            PersonalShipReserveBehavior reserve,
            Ship ship)
        {
            if (ship == null || !reserve.Ships.Contains(ship) ||
                ship.Owner != null || party.Ships.Contains(ship))
            {
                Message("Корабль больше недоступен для возвращения.");
                return false;
            }

            Settlement anchorSettlement = null;

            if (!party.IsCurrentlyAtSea && !party.Anchor.IsValid)
            {
                anchorSettlement = ShipRecruitAction.FindAnchorSettlement(party);

                if (anchorSettlement == null)
                {
                    Message("Не найден порт для стоянки флота.");
                    return false;
                }
            }

            bool error = false;

            try
            {
                ChangeShipOwnerAction.ApplyByGivingBackShipsToPlayer(ship);
            }
            catch (Exception exception)
            {
                error = true;
                CheatLogger.Error("Failed to retrieve ship.", exception);
            }

            if (ship.Owner != party.Party || !party.Ships.Contains(ship))
            {
                Message("Возврат не подтверждён. Корабль сохранён в резерве.");
                return false;
            }

            // Убираем из резерва только после подтверждения владельца и состава флота.
            reserve.Ships.Remove(ship);

            try
            {
                if (anchorSettlement != null && !party.Anchor.IsValid)
                    party.Anchor.Settlement = anchorSettlement;

                party.SetNavalVisualAsDirty();
            }
            catch (Exception exception)
            {
                error = true;
                CheatLogger.Error("Failed to refresh fleet after retrieving ship.", exception);
            }

            if (error)
            {
                Message("Корабль возвращён. Проверьте флот и журнал мода.");
                return false;
            }

            return true;
        }

        public static void RetrieveAll()
        {
            if (!CanAccess(out MobileParty party, out var reserve))
                return;

            List<Ship> ships = reserve.Ships.ToList();

            if (ships.Count == 0)
            {
                Message("Резерв флота пуст.");
                return;
            }

            if (ships.Any(ship => ship == null || ship.Owner != null ||
                party.Ships.Contains(ship)) || ships.Distinct().Count() != ships.Count)
            {
                Message("Проверка состава резерва не пройдена.");
                return;
            }

            foreach (Ship ship in ships)
            {
                if (!TryRetrieve(party, reserve, ship))
                    break;
            }

            Message("Возвращено кораблей: " +
                ships.Count(ship => ship.Owner == party.Party && party.Ships.Contains(ship)) +
                " из " + ships.Count + ".");
        }

        private static void Message(string text)
        {
            InformationManager.DisplayMessage(new InformationMessage(text));
        }
    }
}
