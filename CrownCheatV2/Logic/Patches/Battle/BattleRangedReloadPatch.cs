using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleRangedReloadPatch
    {
        public const string SettingKey =
            CheatKeys.PlayerRangedReloadSpeed;

        // ==========================================
        // СОСТОЯНИЕ МИССИИ
        // ==========================================

        private static readonly
            ConditionalWeakTable<Mission, RefreshState>
            MissionStates =
                new ConditionalWeakTable<Mission, RefreshState>();

        private sealed class RefreshState
        {
            public Agent Player;

            public int Multiplier;

            public WeaponClass WeaponClass;
        }

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo updateDrivenProperties =
                RequireMethod(
                    typeof(AgentDrivenProperties),
                    "UpdateDrivenProperties",
                    typeof(Agent));

            MethodInfo missionTick =
                RequireMethod(
                    typeof(Mission),
                    "OnTick",
                    typeof(float),
                    typeof(float),
                    typeof(bool),
                    typeof(bool));

            harmony.Patch(
                updateDrivenProperties,
                postfix: CreatePatch(
                    typeof(BattleRangedReloadPatch),
                    nameof(DrivenPropertiesPostfix)));

            harmony.Patch(
                missionTick,
                prefix: CreatePatch(
                    typeof(BattleRangedReloadPatch),
                    nameof(MissionTickPrefix)));
        }

        // ==========================================
        // МНОЖИТЕЛЬ
        // ==========================================

        private static int GetMultiplier()
        {
            return Math.Max(
                1,
                CheatSettings.GetInt(SettingKey));
        }

        // ==========================================
        // ПРОВЕРКА МИССИИ
        // ==========================================

        private static bool IsActiveMission(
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

            if (mission.CurrentState !=
                Mission.State.Continuing)
            {
                return false;
            }

            return !mission.MissionIsEnding;
        }

        private static bool IsSupportedMode(
            Mission mission)
        {
            return mission.Mode == MissionMode.Battle ||
                   mission.Mode == MissionMode.Stealth;
        }

        // ==========================================
        // ПРОВЕРКА ГЛАВНОГО ГЕРОЯ
        // ==========================================

        private static bool IsPlayerHero(
            Agent agent,
            Mission mission)
        {
            if (agent == null ||
                agent != Agent.Main ||
                agent.Mission != mission ||
                !agent.IsHuman ||
                !agent.IsActive())
            {
                return false;
            }

            CharacterObject playerCharacter =
                CharacterObject.PlayerCharacter;

            return playerCharacter != null &&
                   agent.Character == playerCharacter;
        }

        // ==========================================
        // ПРОВЕРКА ОРУЖИЯ
        // ==========================================

        private static WeaponClass GetWeaponClass(
            Agent agent)
        {
            MissionWeapon weapon =
                agent.WieldedWeapon;

            if (weapon.IsEmpty)
                return WeaponClass.Undefined;

            WeaponComponentData usage =
                weapon.CurrentUsageItem;

            if (usage == null ||
                !usage.IsRangedWeapon)
            {
                return WeaponClass.Undefined;
            }

            return usage.WeaponClass;
        }

        private static bool IsSupportedWeapon(
            WeaponClass weaponClass)
        {
            switch (weaponClass)
            {
                case WeaponClass.Bow:
                case WeaponClass.Crossbow:
                case WeaponClass.Javelin:
                case WeaponClass.ThrowingAxe:
                case WeaponClass.ThrowingKnife:
                case WeaponClass.Stone:
                case WeaponClass.Boulder:
                case WeaponClass.Sling:

                    return true;

                default:

                    return false;
            }
        }

        // ==========================================
        // СКОРОСТЬ СТРЕЛЬБЫ И МЕТАНИЯ
        // ==========================================

        private static void DrivenPropertiesPostfix(
            AgentDrivenProperties __instance,
            Agent agent)
        {
            int multiplier = GetMultiplier();

            if (multiplier <= 1 ||
                agent == null)
            {
                return;
            }

            Mission mission = agent.Mission;

            if (!IsActiveMission(mission) ||
                !IsSupportedMode(mission) ||
                !IsPlayerHero(agent, mission))
            {
                return;
            }

            WeaponClass weaponClass =
                GetWeaponClass(agent);

            if (!IsSupportedWeapon(weaponClass))
                return;

            // Скорость перезарядки и подготовки
            // следующего снаряда.

            __instance.ReloadSpeed *= multiplier;

            // Скорость натяжения лука,
            // подготовки оружия и замаха
            // перед броском.

            __instance.ThrustOrRangedReadySpeedMultiplier
                *= multiplier;

            // Время достижения максимальной
            // точности прицеливания.

            __instance.WeaponBestAccuracyWaitTime
                /= multiplier;

            // Все остальные характеристики
            // остаются ванильными.
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ВО ВРЕМЯ БОЯ
        // ==========================================

        private static void MissionTickPrefix(
            Mission __instance)
        {
            if (!IsActiveMission(__instance))
                return;

            Agent player = Agent.Main;

            int multiplier = GetMultiplier();

            bool supported =
                multiplier > 1 &&
                IsSupportedMode(__instance) &&
                IsPlayerHero(player, __instance);

            WeaponClass weaponClass =
                supported
                    ? GetWeaponClass(player)
                    : WeaponClass.Undefined;

            bool enabled =
                supported &&
                IsSupportedWeapon(weaponClass);

            if (!MissionStates.TryGetValue(
                    __instance,
                    out RefreshState state))
            {
                if (!enabled)
                    return;

                state = MissionStates.GetValue(
                    __instance,
                    mission => new RefreshState());
            }

            // При отключении чита, смене оружия
            // или смене управляемого агента
            // возвращаем ванильные характеристики.

            if (state.Player != null &&
                (!enabled || state.Player != player))
            {
                Agent previousPlayer =
                    state.Player;

                state.Player = null;

                if (previousPlayer.IsActive() &&
                    previousPlayer.Mission == __instance)
                {
                    previousPlayer.UpdateAgentStats();
                }
            }

            if (!enabled)
            {
                MissionStates.Remove(__instance);

                return;
            }

            // Не пересчитываем характеристики
            // на каждом кадре.
            //
            // Обновление выполняется только
            // при изменении настройки,
            // оружия или режима его использования.

            if (state.Player == player &&
                state.Multiplier == multiplier &&
                state.WeaponClass == weaponClass)
            {
                return;
            }

            state.Player = player;
            state.Multiplier = multiplier;
            state.WeaponClass = weaponClass;

            player.UpdateAgentStats();
        }
    }
}