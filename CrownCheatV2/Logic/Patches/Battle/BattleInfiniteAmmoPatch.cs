using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using HarmonyLib;

using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleInfiniteAmmoPatch
    {
        public const string PlayerKey =
            "Player_InfiniteAmmo";

        public const string PartyKey =
            "Party_InfiniteAmmo";

        private const float RefreshInterval = 0.2f;

        [ThreadStatic]
        private static bool _restoringAmount;

        private static readonly
            ConditionalWeakTable<Mission, RefreshState>
            MissionStates =
                new ConditionalWeakTable<Mission, RefreshState>();

        private sealed class RefreshState
        {
            public float Timer;

            public bool PlayerEnabled;

            public bool PartyEnabled;
        }

        private struct AmmoState
        {
            public bool ShouldRestore;

            public short MaximumAmount;

            public ItemObject Item;
        }

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo amountChange = RequireMethod(
                typeof(Agent),
                "OnWeaponAmountChange",
                typeof(EquipmentIndex),
                typeof(short));

            MethodInfo missionTick = RequireMethod(
                typeof(Mission),
                "OnTick",
                typeof(float),
                typeof(float),
                typeof(bool),
                typeof(bool));

            harmony.Patch(
                amountChange,
                prefix: GetPatch(
                    nameof(WeaponAmountPrefix)),
                postfix: GetPatch(
                    nameof(WeaponAmountPostfix)));

            harmony.Patch(
                missionTick,
                prefix: GetPatch(
                    nameof(MissionTickPrefix)));
        }

        // ==========================================
        // ПРОВЕРКА МИССИИ
        // ==========================================

        private static bool IsSupportedMission(
            Mission mission)
        {
            if (Campaign.Current == null ||
                GameNetwork.IsSessionActive)
            {
                return false;
            }

            if (mission == null ||
                mission != Mission.Current)
            {
                return false;
            }

            // Не проверяем MissionEnded.
            //
            // Этот флаг устанавливается уже после
            // определения результата сражения,
            // даже если игрок ещё находится
            // на поле боя.
            //
            // Пополняем боеприпасы до момента
            // фактического завершения миссии.

            if (mission.CurrentState !=
                Mission.State.Continuing)
            {
                return false;
            }

            // Не изменяем экипировку во время
            // непосредственной обработки завершения.

            if (mission.MissionIsEnding)
                return false;

            return mission.Mode == MissionMode.Battle ||
                   mission.Mode == MissionMode.Stealth;
        }

        // ==========================================
        // ПРОВЕРКА ПРИНАДЛЕЖНОСТИ АГЕНТА
        // ==========================================

        private static bool HasInfiniteAmmo(
            Agent agent,
            bool playerEnabled,
            bool partyEnabled)
        {
            if (agent == null ||
                !agent.IsHuman ||
                !agent.IsActive())
            {
                return false;
            }

            if (agent.Mission != Mission.Current)
                return false;

            // Главный герой имеет отдельную настройку.

            if (BattlePartyProtectionBehavior
                .IsPlayerHero(agent))
            {
                return playerEnabled;
            }

            // Только бойцы собственного отряда.

            return partyEnabled &&
                   BattlePartyProtectionBehavior
                       .IsPartyMember(agent);
        }

        private static bool HasInfiniteAmmo(Agent agent)
        {
            if (agent == null ||
                !IsSupportedMission(agent.Mission))
            {
                return false;
            }

            bool playerEnabled =
                CheatSettings.Get(PlayerKey);

            bool partyEnabled =
                CheatSettings.Get(PartyKey);

            return HasInfiniteAmmo(
                agent,
                playerEnabled,
                partyEnabled);
        }

        // ==========================================
        // ПРОВЕРКА СЛОТА ОРУЖИЯ
        // ==========================================

        private static bool IsWeaponSlot(
            EquipmentIndex slotIndex)
        {
            return slotIndex >=
                   EquipmentIndex.WeaponItemBeginSlot &&
                   slotIndex <
                   EquipmentIndex.NumAllWeaponSlots;
        }

        // ==========================================
        // ПОДДЕРЖИВАЕМЫЕ БОЕПРИПАСЫ
        // ==========================================

        private static bool IsSupportedAmmo(
            WeaponClass weaponClass)
        {
            switch (weaponClass)
            {
                case WeaponClass.Arrow:
                case WeaponClass.Bolt:
                case WeaponClass.Javelin:
                case WeaponClass.ThrowingAxe:
                case WeaponClass.ThrowingKnife:
                case WeaponClass.Stone:
                case WeaponClass.SlingStone:

                    return true;

                default:

                    return false;
            }
        }

        private static bool IsSupportedConsumable(
            MissionWeapon weapon)
        {
            if (weapon.IsEmpty ||
                !weapon.IsAnyConsumable())
            {
                return false;
            }

            // Проверяем все режимы использования.
            // Это необходимо для оружия, которое
            // можно одновременно метать и использовать
            // в ближнем бою.

            for (int i = 0; i < weapon.WeaponsCount; i++)
            {
                WeaponComponentData usage =
                    weapon.GetWeaponComponentDataForUsage(i);

                if (usage == null ||
                    !usage.IsConsumable)
                {
                    continue;
                }

                if (IsSupportedAmmo(usage.WeaponClass))
                    return true;
            }

            return false;
        }

        // ==========================================
        // БЕЗОПАСНОЕ УСТАНОВЛЕНИЕ КОЛИЧЕСТВА
        // ==========================================

        private static void RestoreAmount(
            Agent agent,
            EquipmentIndex slotIndex,
            short amount)
        {
            if (_restoringAmount)
                return;

            try
            {
                _restoringAmount = true;

                agent.SetWeaponAmountInSlot(
                    slotIndex,
                    amount,
                    false);
            }
            finally
            {
                _restoringAmount = false;
            }
        }

        // ==========================================
        // ПОЛНОЕ ПОПОЛНЕНИЕ БОЕПРИПАСОВ
        // ==========================================

        private static void RefillAgentAmmo(Agent agent)
        {
            if (agent == null ||
                agent.Equipment == null)
            {
                return;
            }

            for (
                EquipmentIndex slot =
                    EquipmentIndex.WeaponItemBeginSlot;

                slot < EquipmentIndex.NumAllWeaponSlots;

                slot++)
            {
                MissionWeapon weapon =
                    agent.Equipment[slot];

                if (!IsSupportedConsumable(weapon))
                    continue;

                short maximumAmount =
                    weapon.ModifiedMaxAmount;

                if (maximumAmount <= 0 ||
                    weapon.Amount >= maximumAmount)
                {
                    continue;
                }

                RestoreAmount(
                    agent,
                    slot,
                    maximumAmount);
            }
        }

        // ==========================================
        // ПОПОЛНЕНИЕ ПРИ ВКЛЮЧЕНИИ ЧИТА
        // И ПЕРИОДИЧЕСКАЯ ПРОВЕРКА
        // ==========================================

        private static void MissionTickPrefix(
            Mission __instance,
            float dt)
        {
            if (!IsSupportedMission(__instance))
                return;

            bool playerEnabled =
                CheatSettings.Get(PlayerKey);

            bool partyEnabled =
                CheatSettings.Get(PartyKey);

            RefreshState state =
                MissionStates.GetValue(
                    __instance,
                    mission => new RefreshState());

            bool activated =
                (playerEnabled && !state.PlayerEnabled) ||
                (partyEnabled && !state.PartyEnabled);

            state.PlayerEnabled = playerEnabled;

            state.PartyEnabled = partyEnabled;

            if (!playerEnabled && !partyEnabled)
            {
                state.Timer = 0f;

                return;
            }

            state.Timer += dt;

            // При включении не ждём истечения таймера.

            if (!activated &&
                state.Timer < RefreshInterval)
            {
                return;
            }

            state.Timer = 0f;

            foreach (Agent agent in __instance.Agents)
            {
                if (!HasInfiniteAmmo(
                        agent,
                        playerEnabled,
                        partyEnabled))
                {
                    continue;
                }

                RefillAgentAmmo(agent);
            }
        }

        // ==========================================
        // ПРОВЕРКА РАСХОДА БОЕПРИПАСОВ
        // ==========================================

        private static bool CanRestoreSlot(
            Agent agent,
            EquipmentIndex slotIndex,
            MissionWeapon weapon)
        {
            if (weapon.IsEmpty)
                return false;

            WeaponComponentData usage =
                weapon.CurrentUsageItem;

            if (usage == null ||
                !usage.IsConsumable ||
                !IsSupportedAmmo(usage.WeaponClass))
            {
                return false;
            }

            EquipmentIndex wieldedIndex =
                agent.GetPrimaryWieldedItemIndex();

            if (!IsWeaponSlot(wieldedIndex))
                return false;

            // Стрелы и арбалетные болты.

            if (usage.IsAmmo)
            {
                MissionWeapon wieldedWeapon =
                    agent.Equipment[wieldedIndex];

                if (wieldedWeapon.IsEmpty)
                    return false;

                WeaponComponentData wieldedUsage =
                    wieldedWeapon.CurrentUsageItem;

                if (wieldedUsage == null ||
                    !wieldedUsage.IsRangedWeapon)
                {
                    return false;
                }

                return wieldedUsage.AmmoClass ==
                       usage.WeaponClass;
            }

            // Метательное оружие.

            return usage.IsRangedWeapon &&
                   wieldedIndex == slotIndex;
        }

        // ==========================================
        // ПЕРЕД ВАНИЛЬНЫМ СПИСАНИЕМ
        // ==========================================

        private static void WeaponAmountPrefix(
            Agent __instance,
            EquipmentIndex slotIndex,
            short amount,
            out AmmoState __state)
        {
            __state = default(AmmoState);

            if (_restoringAmount ||
                !HasInfiniteAmmo(__instance) ||
                !IsWeaponSlot(slotIndex) ||
                __instance.Equipment == null)
            {
                return;
            }

            MissionWeapon weapon =
                __instance.Equipment[slotIndex];

            if (!CanRestoreSlot(
                    __instance,
                    slotIndex,
                    weapon))
            {
                return;
            }

            if (weapon.Amount <= 0 || amount < 0)
                return;

            // Реальный расход одной единицы.

            if (weapon.Amount != amount + 1)
                return;

            short maximumAmount =
                weapon.ModifiedMaxAmount;

            if (maximumAmount <= amount)
                return;

            __state.ShouldRestore = true;

            __state.MaximumAmount = maximumAmount;

            __state.Item = weapon.Item;
        }

        // ==========================================
        // ПОСЛЕ ВАНИЛЬНОГО СПИСАНИЯ
        // ==========================================

        private static void WeaponAmountPostfix(
            Agent __instance,
            EquipmentIndex slotIndex,
            short amount,
            AmmoState __state)
        {
            if (!__state.ShouldRestore ||
                _restoringAmount ||
                !HasInfiniteAmmo(__instance) ||
                __instance.Equipment == null)
            {
                return;
            }

            MissionWeapon weapon =
                __instance.Equipment[slotIndex];

            // Не восстанавливаем выброшенное
            // или заменённое оружие.

            if (weapon.IsEmpty ||
                weapon.Item != __state.Item)
            {
                return;
            }

            if (weapon.Amount != amount ||
                weapon.Amount >= __state.MaximumAmount)
            {
                return;
            }

            RestoreAmount(
                __instance,
                slotIndex,
                __state.MaximumAmount);
        }

        // ==========================================
        // ПОИСК ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static MethodInfo RequireMethod(
            Type type,
            string name,
            params Type[] parameters)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(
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

        private static HarmonyMethod GetPatch(
            string name)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(
                    typeof(BattleInfiniteAmmoPatch),
                    name);

            if (method == null)
            {
                throw new MissingMethodException(
                    typeof(BattleInfiniteAmmoPatch).FullName,
                    name);
            }

            return new HarmonyMethod(method);
        }
    }
}