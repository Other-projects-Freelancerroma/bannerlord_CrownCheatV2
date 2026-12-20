using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleSiegeAmmoPatch
    {
        public const string SettingKey =
            CheatKeys.PartyInfiniteShipAmmo;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo consumeAmmo = RequireMethod(
                typeof(RangedSiegeWeapon),
                "ConsumeAmmo");

            MethodInfo transpiler = RequireMethod(
                typeof(BattleSiegeAmmoPatch),
                nameof(ConsumeAmmoTranspiler),
                typeof(IEnumerable<CodeInstruction>));

            if (consumeAmmo.ReturnType != typeof(void))
            {
                throw new InvalidOperationException(
                    "Unexpected ConsumeAmmo return type.");
            }

            harmony.Patch(
                consumeAmmo,
                transpiler: new HarmonyMethod(transpiler));
        }

        // ==========================================
        // ПРОВЕРКА ПРИМЕНИМОСТИ ЧИТА
        // ==========================================

        private static bool ShouldPreventConsumption(
            RangedSiegeWeapon weapon)
        {
            if (!CheatSettings.Get(SettingKey))
                return false;

            if (Campaign.Current == null)
                return false;

            if (GameNetwork.IsSessionActive ||
                GameNetwork.IsClientOrReplay)
            {
                return false;
            }

            Mission mission = Mission.Current;

            if (mission == null)
                return false;

            // Продолжаем защищать боеприпасы
            // после определения победителя,
            // пока игрок находится на поле боя.

            if (mission.CurrentState !=
                Mission.State.Continuing)
            {
                return false;
            }

            // Не вмешиваемся непосредственно
            // в процедуру завершения миссии.

            if (mission.MissionIsEnding)
                return false;

            MobileParty mainParty = MobileParty.MainParty;

            if (mainParty == null ||
                mainParty.MapEvent == null)
            {
                return false;
            }

            if (weapon == null)
                return false;

            Team playerTeam = mission.PlayerTeam;

            if (playerTeam == null)
                return false;

            BattleSideEnum playerSide = playerTeam.Side;

            if (playerSide != BattleSideEnum.Attacker &&
                playerSide != BattleSideEnum.Defender)
            {
                return false;
            }

            Agent pilot = weapon.PilotAgent;

            if (pilot != null &&
                pilot.Team == null)
            {
                return false;
            }

            // Проверяем сторону орудия.
            // Учитываются как атакующие,
            // так и обороняющиеся.

            return weapon.Side == playerSide;
        }

        // ==========================================
        // РАСХОД БОЕПРИПАСОВ
        // ==========================================

        private static int GetAmmoConsumption(
            RangedSiegeWeapon weapon)
        {
            return ShouldPreventConsumption(weapon)
                ? 0
                : 1;
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ИГРОВОГО РАСХОДА
        // ==========================================

        private static IEnumerable<CodeInstruction>
            ConsumeAmmoTranspiler(
                IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> result =
                new List<CodeInstruction>(instructions);

            MethodInfo ammoSetter = RequireMethod(
                typeof(RangedSiegeWeapon),
                "set_AmmoCount",
                typeof(int));

            MethodInfo getConsumption = RequireMethod(
                typeof(BattleSiegeAmmoPatch),
                nameof(GetAmmoConsumption),
                typeof(RangedSiegeWeapon));

            int matchIndex = -1;
            int matches = 0;

            for (int i = 0; i < result.Count - 2; i++)
            {
                if (result[i].opcode != OpCodes.Ldc_I4_1)
                    continue;

                if (result[i + 1].opcode != OpCodes.Sub)
                    continue;

                if (result[i + 2].opcode != OpCodes.Call &&
                    result[i + 2].opcode != OpCodes.Callvirt)
                {
                    continue;
                }

                MethodInfo calledMethod =
                    result[i + 2].operand as MethodInfo;

                if (calledMethod == null ||
                    !calledMethod.Equals(ammoSetter))
                {
                    continue;
                }

                matchIndex = i;
                matches++;
            }

            // Проверяем ожидаемую структуру IL.
            // При изменении игровой реализации
            // патч не должен устанавливаться.

            if (matches != 1)
            {
                throw new InvalidOperationException(
                    "Siege ammo IL mismatch. " +
                    "Expected: 1, found: " +
                    matches);
            }

            // Ванильная операция:
            // AmmoCount = AmmoCount - 1;
            //
            // Новая операция:
            // AmmoCount =
            //     AmmoCount - GetAmmoConsumption(this);

            result[matchIndex].opcode =
                OpCodes.Ldarg_0;

            result[matchIndex].operand = null;

            result.Insert(
                matchIndex + 1,
                new CodeInstruction(
                    OpCodes.Call,
                    getConsumption));

            return result;
        }

        // ==========================================
        // ПРОВЕРКА ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static MethodInfo RequireMethod(
            Type type,
            string name,
            params Type[] parameters)
        {
            MethodInfo method = AccessTools.DeclaredMethod(
                type,
                name,
                parameters);

            if (method == null)
            {
                throw new MissingMethodException(
                    type.FullName,
                    name);
            }

            return method;
        }
    }
}