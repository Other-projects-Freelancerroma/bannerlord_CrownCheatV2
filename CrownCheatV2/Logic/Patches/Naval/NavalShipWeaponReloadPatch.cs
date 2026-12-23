using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

using HarmonyLib;

using CrownCheatV2.Settings;

using NavalDLC.Missions.Objects.UsableMachines;

using TaleWorlds.MountAndBlade;

using static CrownCheatV2.Core.HarmonyPatchHelper;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalShipWeaponReloadPatch
    {
        public const string SettingKey =
            CheatKeys.NavalShipWeaponReloadSpeed;

        // ==========================================
        // СОСТОЯНИЕ ОРУДИЯ
        // ==========================================

        private sealed class ReloadState
        {
            public volatile int Multiplier = 1;

            public bool CrewSpeedWasModified;
        }

        private static readonly
            ConditionalWeakTable<ShipBallista, ReloadState>
            WeaponStates =
                new ConditionalWeakTable<
                    ShipBallista,
                    ReloadState>();

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(
            Harmony harmony)
        {
            MethodInfo reloadSpeed =
                RequireMethod(
                    typeof(RangedSiegeWeapon),
                    "get_ReloadSpeedMultiplier");

            MethodInfo ballistaTick =
                RequireMethod(
                    typeof(Ballista),
                    "OnTick",
                    typeof(float));

            MethodInfo ballistaParallelTick =
                RequireMethod(
                    typeof(Ballista),
                    "OnTickParallel",
                    typeof(float));

            harmony.Patch(
                reloadSpeed,
                postfix: CreatePatch(
                    typeof(NavalShipWeaponReloadPatch),
                    nameof(ReloadSpeedPostfix)));

            harmony.Patch(
                ballistaTick,
                prefix: CreatePatch(
                    typeof(NavalShipWeaponReloadPatch),
                    nameof(BallistaTickPrefix)));

            harmony.Patch(
                ballistaParallelTick,
                transpiler: CreatePatch(
                    typeof(NavalShipWeaponReloadPatch),
                    nameof(BallistaParallelTranspiler)));
        }

        // ==========================================
        // ОБНОВЛЕНИЕ СОСТОЯНИЯ ОРУДИЯ
        // ==========================================

        private static void BallistaTickPrefix(
            Ballista __instance)
        {
            ShipBallista weapon =
                __instance as ShipBallista;

            if (weapon == null)
                return;

            int multiplier =
                CheatSettings.GetInt(SettingKey);

            bool enabled =
                multiplier > 1 &&
                NavalPlayerControl
                    .IsHeroOperatingWeapon(weapon);

            // Проверку игрока и принадлежности
            // корабля выполняем в обычном тике.
            //
            // Параллельная обработка анимаций
            // использует уже готовый множитель.

            if (!WeaponStates.TryGetValue(
                    weapon,
                    out ReloadState state))
            {
                if (!enabled)
                    return;

                state = WeaponStates.GetValue(
                    weapon,
                    value => new ReloadState());
            }

            state.Multiplier =
                enabled ? multiplier : 1;
        }

        // ==========================================
        // ПОЛУЧЕНИЕ МНОЖИТЕЛЯ
        // ==========================================

        private static int GetMultiplier(
            Ballista ballista,
            out ReloadState state)
        {
            state = null;

            ShipBallista weapon =
                ballista as ShipBallista;

            if (weapon == null)
                return 1;

            if (!WeaponStates.TryGetValue(
                    weapon,
                    out state))
            {
                return 1;
            }

            return state.Multiplier;
        }

        // ==========================================
        // СКОРОСТЬ МЕХАНИЗМА ОРУДИЯ
        // ==========================================

        private static void ReloadSpeedPostfix(
            RangedSiegeWeapon __instance,
            ref float __result)
        {
            ShipBallista weapon =
                __instance as ShipBallista;

            if (weapon == null)
                return;

            int multiplier =
                GetMultiplier(
                    weapon,
                    out _);

            if (multiplier <= 1)
                return;

            // Ускоряем штатный механизм
            // перезарядки корабельной баллисты.

            __result *= multiplier;
        }

        // ==========================================
        // СКОРОСТЬ АНИМАЦИИ ЗАРЯЖАЮЩЕГО
        // ==========================================

        private static void SetCrewReloadActionSpeed(
            Agent agent,
            int channelNo,
            float vanillaSpeed,
            Ballista ballista)
        {
            int multiplier =
                GetMultiplier(
                    ballista,
                    out ReloadState state);

            float speed = vanillaSpeed;

            if (multiplier > 1)
            {
                speed *= multiplier;
            }

            // Используем исходный игровой вызов
            // изменения скорости анимации.
            //
            // FinalReloadSpeed не изменяем,
            // чтобы не умножать скорость
            // механизма баллисты дважды.

            agent.SetCurrentActionSpeed(
                channelNo,
                speed);

            if (state != null)
            {
                state.CrewSpeedWasModified =
                    multiplier > 1;
            }
        }

        // ==========================================
        // ЗАВЕРШЕНИЕ УКЛАДКИ СНАРЯДА
        // ==========================================

        private static float GetCrewReloadActionProgress(
            Agent agent,
            int channelNo,
            Ballista ballista,
            float vanillaSpeed)
        {
            int multiplier =
                GetMultiplier(
                    ballista,
                    out ReloadState state);

            if (state != null)
            {
                if (multiplier > 1)
                {
                    // Поддерживаем множитель
                    // до завершения последней
                    // фазы укладки снаряда.

                    agent.SetCurrentActionSpeed(
                        channelNo,
                        vanillaSpeed * multiplier);

                    state.CrewSpeedWasModified = true;
                }
                else if (state.CrewSpeedWasModified)
                {
                    // Чит отключён либо игрок
                    // перестал управлять орудием.
                    //
                    // Возвращаем обычную скорость
                    // даже посреди последней
                    // анимации зарядки.

                    agent.SetCurrentActionSpeed(
                        channelNo,
                        vanillaSpeed);

                    state.CrewSpeedWasModified = false;
                }
            }

            // Не подменяем прогресс анимации.
            //
            // Игра самостоятельно определяет,
            // когда зарядка действительно завершена.

            return agent.GetCurrentActionProgress(
                channelNo);
        }

        // ==========================================
        // ТОЧЕЧНОЕ ИЗМЕНЕНИЕ АНИМАЦИЙ
        // ==========================================

        private static IEnumerable<CodeInstruction>
            BallistaParallelTranspiler(
                IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> original =
                new List<CodeInstruction>(instructions);

            MethodInfo setActionSpeed =
                RequireMethod(
                    typeof(Agent),
                    "SetCurrentActionSpeed",
                    typeof(int),
                    typeof(float));

            MethodInfo getActionProgress =
                RequireMethod(
                    typeof(Agent),
                    "GetCurrentActionProgress",
                    typeof(int));

            MethodInfo setCrewSpeed =
                RequireMethod(
                    typeof(NavalShipWeaponReloadPatch),
                    nameof(SetCrewReloadActionSpeed),
                    typeof(Agent),
                    typeof(int),
                    typeof(float),
                    typeof(Ballista));

            MethodInfo getCrewProgress =
                RequireMethod(
                    typeof(NavalShipWeaponReloadPatch),
                    nameof(GetCrewReloadActionProgress),
                    typeof(Agent),
                    typeof(int),
                    typeof(Ballista),
                    typeof(float));

            FieldInfo finalReloadSpeed =
                AccessTools.DeclaredField(
                    typeof(RangedSiegeWeapon),
                    "FinalReloadSpeed");

            if (finalReloadSpeed == null ||
                finalReloadSpeed.FieldType != typeof(float) ||
                finalReloadSpeed.IsStatic)
            {
                throw new InvalidOperationException(
                    "Ballista FinalReloadSpeed field mismatch.");
            }

            if (setActionSpeed.ReturnType != typeof(void) ||
                getActionProgress.ReturnType != typeof(float))
            {
                throw new InvalidOperationException(
                    "Ballista animation methods mismatch.");
            }

            int speedMatches = 0;
            int progressMatches = 0;

            List<CodeInstruction> result =
                new List<CodeInstruction>();

            foreach (CodeInstruction instruction in original)
            {
                bool isCall =
                    instruction.opcode == OpCodes.Call ||
                    instruction.opcode == OpCodes.Callvirt;

                MethodInfo calledMethod =
                    isCall
                        ? instruction.operand as MethodInfo
                        : null;

                // ======================================
                // ВЗЯТИЕ И УКЛАДКА СНАРЯДА
                // ======================================

                if (calledMethod != null &&
                    calledMethod.Equals(setActionSpeed))
                {
                    if (instruction.blocks.Count != 0)
                    {
                        throw new InvalidOperationException(
                            "Unexpected ballista speed IL block.");
                    }

                    speedMatches++;

                    CodeInstruction loadBallista =
                        new CodeInstruction(
                            OpCodes.Ldarg_0);

                    loadBallista.labels.AddRange(
                        instruction.labels);

                    result.Add(loadBallista);

                    result.Add(
                        new CodeInstruction(
                            OpCodes.Call,
                            setCrewSpeed));

                    continue;
                }

                // ======================================
                // ПОСЛЕДНЯЯ ФАЗА УКЛАДКИ
                // ======================================

                if (calledMethod != null &&
                    calledMethod.Equals(getActionProgress))
                {
                    if (instruction.blocks.Count != 0)
                    {
                        throw new InvalidOperationException(
                            "Unexpected ballista progress IL block.");
                    }

                    progressMatches++;

                    CodeInstruction loadBallista =
                        new CodeInstruction(
                            OpCodes.Ldarg_0);

                    loadBallista.labels.AddRange(
                        instruction.labels);

                    result.Add(loadBallista);

                    result.Add(
                        new CodeInstruction(
                            OpCodes.Ldarg_0));

                    result.Add(
                        new CodeInstruction(
                            OpCodes.Ldfld,
                            finalReloadSpeed));

                    result.Add(
                        new CodeInstruction(
                            OpCodes.Call,
                            getCrewProgress));

                    continue;
                }

                result.Add(instruction);
            }

            // Проверяем соответствие игровой
            // реализации ожидаемой структуре.
            //
            // При изменении игры не устанавливаем
            // потенциально несовместимый патч.

            if (speedMatches != 1 ||
                progressMatches != 1)
            {
                throw new InvalidOperationException(
                    "Ballista reload animation IL mismatch. " +
                    "Speed calls: " + speedMatches +
                    "; progress calls: " + progressMatches);
            }

            return result;
        }
    }
}