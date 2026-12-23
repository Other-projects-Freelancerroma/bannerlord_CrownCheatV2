using System;

using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.Objects;
using NavalDLC.Missions.Objects.UsableMachines;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalPlayerControl
    {
        // ==========================================
        // ПРОВЕРКА МОРСКОГО СРАЖЕНИЯ
        // ==========================================

        internal static bool IsNavalBattle()
        {
            if (Campaign.Current == null)
                return false;

            if (GameNetwork.IsSessionActive ||
                GameNetwork.IsClientOrReplay)
            {
                return false;
            }

            Mission mission = Mission.Current;

            if (mission == null ||
                mission.IsMissionEnding ||
                !mission.IsDeploymentFinished)
            {
                return false;
            }

            MobileParty mainParty =
                MobileParty.MainParty;

            return mainParty != null &&
                   mainParty.MapEvent != null &&
                   mainParty.MapEvent.IsNavalMapEvent;
        }

        // ==========================================
        // ГЛАВНЫЙ ГЕРОЙ
        // ==========================================

        internal static Agent GetPlayerHero()
        {
            Agent player = Agent.Main;

            if (player == null ||
                !player.IsHuman ||
                !player.IsActive() ||
                !player.IsPlayerControlled ||
                player.Mission != Mission.Current)
            {
                return null;
            }

            CharacterObject playerCharacter =
                CharacterObject.PlayerCharacter;

            return playerCharacter != null &&
                   player.Character == playerCharacter
                ? player
                : null;
        }

        // ==========================================
        // ПРИНАДЛЕЖНОСТЬ КОРАБЛЯ
        // ==========================================

        internal static bool IsPersonalShip(
            MissionShip missionShip)
        {
            if (missionShip == null)
                return false;

            MobileParty mainParty =
                MobileParty.MainParty;

            if (mainParty == null)
                return false;

            Ship campaignShip =
                missionShip.ShipOrigin as Ship;

            return campaignShip != null &&
                   campaignShip.Owner == mainParty.Party;
        }

        // ==========================================
        // ЛИЧНОЕ УПРАВЛЕНИЕ ШТУРВАЛОМ
        // ==========================================

        internal static bool IsHeroAtHelm(
            MissionShip ship)
        {
            if (!IsNavalBattle() ||
                !IsPersonalShip(ship))
            {
                return false;
            }

            if (ship.IsSinking ||
                ship.BeingAbandoned ||
                !ship.IsPlayerControlled)
            {
                return false;
            }

            if (!ReferenceEquals(
                    ship.ShipsLogic?.PlayerControlledShip,
                    ship))
            {
                return false;
            }

            Agent player = GetPlayerHero();

            if (player == null)
                return false;

            return ReferenceEquals(
                ship.ShipControllerMachine?.PilotAgent,
                player);
        }

        // ==========================================
        // ПОИСК КОРАБЛЯ ОРУДИЯ
        // ==========================================

        internal static MissionShip FindWeaponShip(
            ShipBallista weapon)
        {
            if (weapon == null)
                return null;

            Mission mission = Mission.Current;

            if (mission == null)
                return null;

            NavalShipsLogic logic =
                mission.GetMissionBehavior<NavalShipsLogic>();

            if (logic == null)
                return null;

            MissionShip controlledShip =
                logic.PlayerControlledShip;

            if (controlledShip != null &&
                ReferenceEquals(
                    controlledShip.ShipSiegeWeapon,
                    weapon))
            {
                return controlledShip;
            }

            foreach (MissionShip ship in logic.AllShips)
            {
                if (ship != null &&
                    ReferenceEquals(
                        ship.ShipSiegeWeapon,
                        weapon))
                {
                    return ship;
                }
            }

            return null;
        }

        // ==========================================
        // ЛИЧНОЕ УПРАВЛЕНИЕ ОРУДИЕМ
        // ==========================================

        internal static bool IsHeroOperatingWeapon(
            ShipBallista weapon)
        {
            if (weapon == null ||
                !IsNavalBattle())
            {
                return false;
            }

            Agent player = GetPlayerHero();

            if (player == null)
                return false;

            bool directUse =
                ReferenceEquals(
                    weapon.PilotAgent,
                    player);

            bool remoteUse =
                weapon.PlayerForceUse;

            if (!directUse && !remoteUse)
                return false;

            MissionShip ship =
                FindWeaponShip(weapon);

            if (!IsPersonalShip(ship) ||
                ship.IsSinking ||
                ship.BeingAbandoned)
            {
                return false;
            }

            // ГГ непосредственно стоит
            // за корабельным орудием.

            if (directUse)
                return true;

            // ГГ находится за штурвалом
            // и лично прицеливается из орудия.

            return remoteUse &&
                   IsHeroAtHelm(ship);
        }
    }
}