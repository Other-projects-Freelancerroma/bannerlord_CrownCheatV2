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
            CheatKeys.PlayerInfiniteAmmo;

        public const string PartyKey =
            CheatKeys.PartyInfiniteAmmo;

        private const float RefreshInterval = 0.2f;

        [ThreadStatic]
        private static bool _restoringAmount;

        // ==========================================
        // СОСТОЯНИЕ МИССИЙ
        // ==========================================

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

            if (mission.CurrentState !=
                Mission.State.Continuing)
            {
                return false;
            }

            // Не изменяем экипировку во время
            // непосредственного завершения миссии.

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
            if (!playerEnabled &&
                !partyEnabled)
            {
                return false;
            }

            if (agent == null ||
                !agent.IsHuman ||
                !agent.IsActive())
            {
                return false;
            }

            if (agent.Mission != Mission.Current)
                return false;

            // Главный герой имеет отдельную настройку.

            if (playerEnabled &&
                BattlePartyProtectionBehavior
                    .IsPlayerHero(agent))
            {
                return true;
            }

            // IsPartyMember самостоятельно исключает
            // главного героя из числа бойцов отряда.

            return partyEnabled &&
                   BattlePartyProtectionBehavior
                       .IsPartyMember(agent);
        }

        private static bool HasInfiniteAmmo(
            Agent agent)
        {
            if (agent == null)
                return false;

            // Сначала проверяем настройки.
            //
            // Если читы выключены, не выполняем
            // дополнительные проверки миссии.

            bool playerEnabled =
                CheatSettings.Get(PlayerKey);

            bool partyEnabled =
                CheatSettings.Get(PartyKey);

            if (!playerEnabled &&
                !partyEnabled)
            {
                return false;
            }

            if (!IsSupportedMission(
                    agent.Mission))
            {
                return false;
            }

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

        // ==========================================
        // ПРОВЕРКА РЕЖИМОВ ИСПОЛЬЗОВАНИЯ
        // ==========================================

        private static bool HasSupportedAmmoUsage(
            MissionWeapon weapon)
        {
            // Вызывается после проверки того,
            // что предмет не пустой, расходуемый
            // и действительно требует пополнения.

            for (int i = 0; i < weapon.WeaponsCount; i++)
            {
                WeaponComponentData usage =
                    weapon.GetWeaponComponentDataForUsage(i);

                if (usage == null ||
                    !usage.IsConsumable)
                {
                    continue;
                }

                if (IsSupportedAmmo(
                        usage.WeaponClass))
                {
                    return true;
                }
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

        private static void RefillAgentAmmo(
            Agent agent)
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

                // Исключаем пустые слоты
                // и нерасходуемые предметы.

                if (weapon.IsEmpty ||
                    !weapon.IsAnyConsumable())
                {
                    continue;
                }

                short maximumAmount =
                    weapon.ModifiedMaxAmount;

                // Если боеприпасы уже заполнены,
                // не проверяем режимы использования.

                if (maximumAmount <= 0 ||
                    weapon.Amount >= maximumAmount)
                {
                    continue;
                }

                if (!HasSupportedAmmoUsage(weapon))
                    continue;

                RestoreAmount(
                    agent,
                    slot,
                    maximumAmount);
            }
        }

        // ==========================================
        // ПОПОЛНЕНИЕ БОЕПРИПАСОВ ГЛАВНОГО ГЕРОЯ
        // ==========================================

        private static void RefillPlayerAmmo(
            Mission mission)
        {
            // В обычной ситуации получаем главного
            // героя напрямую, без обхода всех агентов.

            Agent playerAgent =
                Agent.Main;

            if (HasInfiniteAmmo(
                    playerAgent,
                    true,
                    false))
            {
                RefillAgentAmmo(
                    playerAgent);

                return;
            }

            // Резервный поиск.
            //
            // Agent.Main не всегда является
            // главным героем, например при передаче
            // управления другому персонажу.

            foreach (Agent agent in mission.Agents)
            {
                if (!HasInfiniteAmmo(
                        agent,
                        true,
                        false))
                {
                    continue;
                }

                RefillAgentAmmo(agent);
            }
        }

        // ==========================================
        // ПОПОЛНЕНИЕ БОЕПРИПАСОВ ОТРЯДА
        // ==========================================

        private static void RefillPartyAmmo(
            Mission mission,
            bool playerEnabled)
        {
            // Обходим агентов только тогда,
            // когда включены боеприпасы отряда.
            //
            // При одновременном включении
            // обоих читов выполняем один обход.

            foreach (Agent agent in mission.Agents)
            {
                if (!HasInfiniteAmmo(
                        agent,
                        playerEnabled,
                        true))
                {
                    continue;
                }

                RefillAgentAmmo(agent);
            }
        }

        // ==========================================
        // СБРОС СОСТОЯНИЯ ПОПОЛНЕНИЯ
        // ==========================================

        private static void ResetRefreshState(
            Mission mission)
        {
            if (mission == null)
                return;

            // Не создаём состояние миссии,
            // если читы никогда не включались.

            if (MissionStates.TryGetValue(
                    mission,
                    out RefreshState state))
            {
                state.Timer = 0f;

                state.PlayerEnabled = false;

                state.PartyEnabled = false;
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
            if (__instance == null)
                return;

            // Читаем обе настройки один раз
            // за обновление миссии.

            bool playerEnabled =
                CheatSettings.Get(PlayerKey);

            bool partyEnabled =
                CheatSettings.Get(PartyKey);

            // Если оба чита выключены,
            // прекращаем дальнейшую обработку.

            if (!playerEnabled &&
                !partyEnabled)
            {
                ResetRefreshState(__instance);

                return;
            }

            if (!IsSupportedMission(__instance))
                return;

            RefreshState state =
                MissionStates.GetValue(
                    __instance,
                    mission => new RefreshState());

            // Определяем включение любого из читов.

            bool activated =
                (playerEnabled && !state.PlayerEnabled) ||
                (partyEnabled && !state.PartyEnabled);

            state.PlayerEnabled = playerEnabled;

            state.PartyEnabled = partyEnabled;

            state.Timer += dt;

            // При включении выполняем пополнение
            // сразу, не ожидая окончания интервала.

            if (!activated &&
                state.Timer < RefreshInterval)
            {
                return;
            }

            state.Timer = 0f;

            // ======================================
            // ВЫБОР СПОСОБА ПОПОЛНЕНИЯ
            // ======================================

            if (partyEnabled)
            {
                // Отряд либо одновременно
                // отряд и главный герой.

                RefillPartyAmmo(
                    __instance,
                    playerEnabled);
            }
            else if (playerEnabled)
            {
                // Только главный герой.
                //
                // При доступном Agent.Main
                // общий обход не выполняется.

                RefillPlayerAmmo(
                    __instance);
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

            // ======================================
            // СТРЕЛЫ И АРБАЛЕТНЫЕ БОЛТЫ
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

                return wieldedUsage.AmmoClass ==
                       usage.WeaponClass;
            }

            // ======================================
            // МЕТАТЕЛЬНОЕ ОРУЖИЕ
            // ======================================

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

            // Сначала выполняем простые проверки.

            if (_restoringAmount ||
                amount < 0 ||
                !IsWeaponSlot(slotIndex))
            {
                return;
            }

            if (!HasInfiniteAmmo(__instance) ||
                __instance.Equipment == null)
            {
                return;
            }

            MissionWeapon weapon =
                __instance.Equipment[slotIndex];

            if (weapon.IsEmpty ||
                weapon.Amount <= 0)
            {
                return;
            }

            // Нас интересует только реальный
            // расход одной единицы боеприпасов.

            if (weapon.Amount != amount + 1)
                return;

            if (!CanRestoreSlot(
                    __instance,
                    slotIndex,
                    weapon))
            {
                return;
            }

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
                !IsWeaponSlot(slotIndex))
            {
                return;
            }

            if (!HasInfiniteAmmo(__instance) ||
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