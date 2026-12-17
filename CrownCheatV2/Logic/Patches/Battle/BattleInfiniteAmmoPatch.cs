using System;
using System.Reflection;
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

        // Защита от повторного вызова нашего
        // патча при восстановлении боеприпасов.

        [ThreadStatic]
        private static bool _restoringAmount;

        private struct AmmoState
        {
            public bool ShouldRestore;

            public short PreviousAmount;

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

            harmony.Patch(
                amountChange,
                prefix: GetPatch(
                    nameof(WeaponAmountPrefix)),
                postfix: GetPatch(
                    nameof(WeaponAmountPostfix)));
        }

        // ==========================================
        // ПРОВЕРКА ВЛАДЕЛЬЦА БОЕПРИПАСОВ
        // ==========================================

        private static bool HasInfiniteAmmo(
            Agent agent)
        {
            if (agent == null ||
                !agent.IsHuman ||
                !agent.IsActive())
            {
                return false;
            }

            if (Campaign.Current == null ||
                GameNetwork.IsSessionActive)
            {
                return false;
            }

            Mission mission = Mission.Current;

            if (mission == null ||
                agent.Mission != mission)
            {
                return false;
            }

            // Не вмешиваемся в первоначальное
            // распределение боеприпасов.

            if (mission.Mode != MissionMode.Battle &&
                mission.Mode != MissionMode.Stealth)
            {
                return false;
            }

            // ======================================
            // ГЛАВНЫЙ ГЕРОЙ
            // ======================================

            if (BattlePartyProtectionBehavior
                .IsPlayerHero(agent))
            {
                return CheatSettings.Get(PlayerKey);
            }

            // ======================================
            // ЛИЧНЫЙ ОТРЯД
            // ======================================

            if (!CheatSettings.Get(PartyKey))
                return false;

            return BattlePartyProtectionBehavior
                .IsPartyMember(agent);
        }

        // ==========================================
        // ПРОВЕРКА СЛОТА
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
        // ТИПЫ ЛИЧНЫХ БОЕПРИПАСОВ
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

        // ==========================================
        // ПРОВЕРКА РАСХОДУЕМОГО ОРУЖИЯ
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
                !usage.IsConsumable)
            {
                return false;
            }

            if (!IsSupportedAmmo(
                usage.WeaponClass))
            {
                return false;
            }

            EquipmentIndex wieldedIndex =
                agent.GetPrimaryWieldedItemIndex();

            if (!IsWeaponSlot(wieldedIndex))
                return false;

            // ======================================
            // СТРЕЛЫ, БОЛТЫ И ДРУГИЕ БОЕПРИПАСЫ
            // ======================================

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

                // Проверяем, что расходуемые
                // боеприпасы соответствуют оружию,
                // которое используется сейчас.

                return wieldedUsage.AmmoClass ==
                       usage.WeaponClass;
            }

            // ======================================
            // МЕТАТЕЛЬНОЕ ОРУЖИЕ
            // ======================================

            // Дротики, гарпуны, метательные топоры,
            // ножи и камни восстанавливаем только
            // в слоте используемого оружия.

            return usage.IsRangedWeapon &&
                   wieldedIndex == slotIndex;
        }

        // ==========================================
        // СОХРАНЕНИЕ КОЛИЧЕСТВА ДО РАСХОДА
        // ==========================================

        private static void WeaponAmountPrefix(
            Agent __instance,
            EquipmentIndex slotIndex,
            short amount,
            out AmmoState __state)
        {
            __state = default(AmmoState);

            if (_restoringAmount)
                return;

            if (!HasInfiniteAmmo(__instance))
                return;

            if (!IsWeaponSlot(slotIndex))
                return;

            if (__instance.Equipment == null)
                return;

            MissionWeapon weapon =
                __instance.Equipment[slotIndex];

            if (!CanRestoreSlot(
                __instance,
                slotIndex,
                weapon))
            {
                return;
            }

            if (weapon.Amount <= 0 ||
                amount < 0)
            {
                return;
            }

            // Обрабатываем обычное расходование
            // одной единицы боеприпасов.
            //
            // Массовое изменение количества
            // предметов оставляем игре.

            if (weapon.Amount != amount + 1)
                return;

            __state.ShouldRestore = true;

            __state.PreviousAmount =
                weapon.Amount;

            __state.Item =
                weapon.Item;
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ БОЕПРИПАСОВ
        // ==========================================

        private static void WeaponAmountPostfix(
            Agent __instance,
            EquipmentIndex slotIndex,
            short amount,
            AmmoState __state)
        {
            if (!__state.ShouldRestore)
                return;

            if (_restoringAmount)
                return;

            if (!HasInfiniteAmmo(__instance))
                return;

            if (__instance.Equipment == null)
                return;

            MissionWeapon weapon =
                __instance.Equipment[slotIndex];

            // Не создаём новые предметы
            // и не восстанавливаем пустые слоты.

            if (weapon.IsEmpty ||
                weapon.Item != __state.Item)
            {
                return;
            }

            // Проверяем, что исходный метод
            // действительно уменьшил количество.

            if (weapon.Amount != amount)
                return;

            if (weapon.Amount >=
                __state.PreviousAmount)
            {
                return;
            }

            try
            {
                _restoringAmount = true;

                // Штатный метод движка.
                // Не изменяет количество заряженных
                // снарядов внутри лука или арбалета.

                __instance.SetWeaponAmountInSlot(
                    slotIndex,
                    __state.PreviousAmount,
                    false);
            }
            finally
            {
                _restoringAmount = false;
            }
        }

        // ==========================================
        // СЛУЖЕБНЫЕ МЕТОДЫ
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
                    typeof(BattleInfiniteAmmoPatch)
                        .FullName,
                    name);
            }

            return new HarmonyMethod(method);
        }
    }
}