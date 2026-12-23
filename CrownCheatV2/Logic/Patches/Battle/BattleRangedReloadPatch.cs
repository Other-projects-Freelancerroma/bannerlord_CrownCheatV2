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
        // ПРОВЕРКА АРБАЛЕТА
        // ==========================================

        private static bool IsWieldingCrossbow(
            Agent agent)
        {
            MissionWeapon weapon =
                agent.WieldedWeapon;

            if (weapon.IsEmpty)
                return false;

            WeaponComponentData usage =
                weapon.CurrentUsageItem;

            return usage != null &&
                   usage.IsRangedWeapon &&
                   usage.WeaponClass == WeaponClass.Crossbow;
        }

        // ==========================================
        // СКОРОСТЬ ПЕРЕЗАРЯДКИ АРБАЛЕТА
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
                !IsPlayerHero(agent, mission) ||
                !IsWieldingCrossbow(agent))
            {
                return;
            }

            // Умножаем уже рассчитанную игрой
            // скорость перезарядки с учётом
            // навыков и изученных умений.

            __instance.ReloadSpeed *= multiplier;

            // Скорость подготовки к выстрелу,
            // время прицеливания, точность, урон
            // и остальные параметры не изменяются.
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

            bool enabled =
                multiplier > 1 &&
                IsSupportedMode(__instance) &&
                IsPlayerHero(player, __instance) &&
                IsWieldingCrossbow(player);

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
            // переходе на арбалет
            // или смене управляемого агента.

            if (state.Player == player &&
                state.Multiplier == multiplier)
            {
                return;
            }

            state.Player = player;
            state.Multiplier = multiplier;

            player.UpdateAgentStats();
        }
    }
}