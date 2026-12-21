using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using NavalDLC.Missions.Objects;
using NavalDLC.Missions.NavalPhysics;
using NavalDLC.Missions.ShipActuators;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalShipHandlingPatch
    {
        public const string PropulsionKey =
            CheatKeys.NavalShipPropulsion;

        public const string ManeuverabilityKey =
            CheatKeys.NavalShipManeuverability;

        public const string SailHandlingKey =
            CheatKeys.NavalShipSailHandling;

        // ==========================================
        // РЕГИСТРАЦИЯ ТЯГИ
        // ==========================================

        internal static void InstallPropulsion(
            Harmony harmony)
        {
            MethodInfo rowersMethod = RequireNamedMethod(
                typeof(ShipActuators),
                "FixedUpdateRowers");

            MethodInfo sailsMethod = RequireNamedMethod(
                typeof(ShipActuators),
                "FixedUpdateSails");

            harmony.Patch(
                rowersMethod,
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(RowersPostfix)));

            harmony.Patch(
                sailsMethod,
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailsPostfix)));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ МАНЕВРЕННОСТИ
        // ==========================================

        internal static void InstallManeuverability(
            Harmony harmony)
        {
            MethodInfo original = RequireNamedMethod(
                typeof(ShipActuators),
                "FixedUpdateRudder");

            harmony.Patch(
                original,
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(RudderPostfix)));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ УПРАВЛЕНИЯ ПАРУСАМИ
        // ==========================================

        internal static void InstallSailHandling(
            Harmony harmony)
        {
            MethodInfo settingMethod = RequireNamedMethod(
                typeof(MissionSail),
                "UpdateSailSetting");

            MethodInfo rotationMethod = RequireNamedMethod(
                typeof(MissionSail),
                "FixedUpdateSailRotation");

            harmony.Patch(
                settingMethod,
                transpiler: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailSettingTranspiler)));

            harmony.Patch(
                rotationMethod,
                transpiler: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailRotationTranspiler)));
        }

        // ==========================================
        // ПРОВЕРКА УПРАВЛЯЕМОГО КОРАБЛЯ
        // ==========================================

        private static bool IsControlledShip(
            MissionShip ship)
        {
            if (ship == null)
                return false;

            // Проверяем непосредственное управление,
            // а не принадлежность корабля игроку.

            if (!ship.IsPlayerControlled)
                return false;

            if (!ReferenceEquals(
                ship.ShipsLogic?.PlayerControlledShip,
                ship))
            {
                return false;
            }

            if (ship.IsSinking ||
                ship.BeingAbandoned)
            {
                return false;
            }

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

            if (mainParty == null ||
                mainParty.MapEvent == null ||
                !mainParty.MapEvent.IsNavalMapEvent)
            {
                return false;
            }

            // Дополнительно ограничиваем действие
            // кораблями личного отряда.

            Ship campaignShip =
                ship.ShipOrigin as Ship;

            if (campaignShip == null)
                return false;

            return campaignShip.Owner ==
                   mainParty.Party;
        }

        // ==========================================
        // ПОЛУЧЕНИЕ МНОЖИТЕЛЯ
        // ==========================================

        private static float GetMultiplier(
            string settingKey,
            MissionShip ship)
        {
            int value = CheatSettings.GetInt(
                settingKey);

            // 0 и 1 — ванильные характеристики.

            if (value <= 1)
                return 1f;

            if (!IsControlledShip(ship))
                return 1f;

            return value;
        }

        // ==========================================
        // УСИЛЕНИЕ ГОРИЗОНТАЛЬНОЙ СИЛЫ
        // ==========================================

        private static void ScaleForce(
            ref ShipForce force,
            float multiplier)
        {
            // Усиливаем горизонтальные компоненты.
            //
            // Вертикальную составляющую
            // намеренно не изменяем.

            force.Force.x *= multiplier;
            force.Force.y *= multiplier;
        }

        private static void ScaleForces(
            MBList<ShipForce> forces,
            float multiplier)
        {
            if (forces == null ||
                multiplier <= 1f)
            {
                return;
            }

            for (int i = 0;
                 i < forces.Count;
                 i++)
            {
                ShipForce force = forces[i];

                ScaleForce(
                    ref force,
                    multiplier);

                forces[i] = force;
            }
        }

        // ==========================================
        // ТЯГА ВЁСЕЛ
        // ==========================================

        private static void RowersPostfix(
            MissionShip ____ownerMissionShip,
            MBList<ShipForce> ____leftOarForces,
            MBList<ShipForce> ____rightOarForces)
        {
            float multiplier = GetMultiplier(
                PropulsionKey,
                ____ownerMissionShip);

            if (multiplier <= 1f)
                return;

            ScaleForces(
                ____leftOarForces,
                multiplier);

            ScaleForces(
                ____rightOarForces,
                multiplier);
        }

        // ==========================================
        // ТЯГА ПАРУСОВ
        // ==========================================

        private static void SailsPostfix(
            MissionShip ____ownerMissionShip,
            MBList<ShipForce> ____sailForces)
        {
            float multiplier = GetMultiplier(
                PropulsionKey,
                ____ownerMissionShip);

            if (multiplier <= 1f)
                return;

            ScaleForces(
                ____sailForces,
                multiplier);
        }

        // ==========================================
        // МАНЕВРЕННОСТЬ
        // ==========================================

        private static void RudderPostfix(
            MissionShip ____ownerMissionShip,
            ref ShipForce ____rudderShipForce)
        {
            float multiplier = GetMultiplier(
                ManeuverabilityKey,
                ____ownerMissionShip);

            if (multiplier <= 1f)
                return;

            ScaleForce(
                ref ____rudderShipForce,
                multiplier);
        }

        // ==========================================
        // СКОРОСТЬ УПРАВЛЕНИЯ ПАРУСАМИ
        // ==========================================

        private static float ScaleSailRate(
            float vanillaRate,
            MissionShip ship)
        {
            float multiplier = GetMultiplier(
                SailHandlingKey,
                ship);

            return vanillaRate * multiplier;
        }

        // ==========================================
        // СВОРАЧИВАНИЕ И РАЗВОРАЧИВАНИЕ
        // ==========================================

        private static IEnumerable<CodeInstruction>
            SailSettingTranspiler(
                IEnumerable<CodeInstruction> instructions)
        {
            return InsertSailRateMultiplier(
                instructions,
                "get_FurlUnfurlSpeedFactor");
        }

        // ==========================================
        // ПОВОРОТ ПАРУСОВ
        // ==========================================

        private static IEnumerable<CodeInstruction>
            SailRotationTranspiler(
                IEnumerable<CodeInstruction> instructions)
        {
            return InsertSailRateMultiplier(
                instructions,
                "get_SailRotationSpeedFactor");
        }

        // ==========================================
        // ТОЧЕЧНОЕ ИЗМЕНЕНИЕ СКОРОСТИ ПАРУСОВ
        // ==========================================

        private static IEnumerable<CodeInstruction>
            InsertSailRateMultiplier(
                IEnumerable<CodeInstruction> instructions,
                string getterName)
        {
            List<CodeInstruction> codes =
                new List<CodeInstruction>(instructions);

            FieldInfo ownerField =
                AccessTools.DeclaredField(
                    typeof(MissionSail),
                    "_ownerShip");

            if (ownerField == null ||
                ownerField.FieldType != typeof(MissionShip) ||
                ownerField.IsStatic)
            {
                throw new InvalidOperationException(
                    "MissionSail owner ship field mismatch.");
            }

            MethodInfo multiplierMethod =
                RequireNamedMethod(
                    typeof(NavalShipHandlingPatch),
                    nameof(ScaleSailRate));

            int insertIndex = -1;
            int matches = 0;

            for (int i = 0;
                 i + 2 < codes.Count;
                 i++)
            {
                if (!IsCallNamed(
                    codes[i],
                    getterName))
                {
                    continue;
                }

                // Ванильная формула:
                //
                // 1 + бонус корабля
                //
                // Умножаем только готовый коэффициент.

                if (codes[i + 1].opcode !=
                        OpCodes.Add ||
                    codes[i + 2].opcode !=
                        OpCodes.Mul)
                {
                    continue;
                }

                insertIndex = i + 2;

                matches++;
            }

            if (matches != 1)
            {
                throw new InvalidOperationException(
                    "Sail handling IL mismatch: " +
                    getterName +
                    ". Matches: " +
                    matches);
            }

            codes.InsertRange(
                insertIndex,
                new[]
                {
                    new CodeInstruction(
                        OpCodes.Ldarg_0),

                    new CodeInstruction(
                        OpCodes.Ldfld,
                        ownerField),

                    new CodeInstruction(
                        OpCodes.Call,
                        multiplierMethod)
                });

            return codes;
        }

        // ==========================================
        // ПРОВЕРКА ВЫЗОВА МЕТОДА
        // ==========================================

        private static bool IsCallNamed(
            CodeInstruction instruction,
            string methodName)
        {
            if (instruction.opcode != OpCodes.Call &&
                instruction.opcode != OpCodes.Callvirt)
            {
                return false;
            }

            MethodInfo method =
                instruction.operand as MethodInfo;

            return method != null &&
                   method.Name == methodName &&
                   method.ReturnType == typeof(float);
        }
    }
}