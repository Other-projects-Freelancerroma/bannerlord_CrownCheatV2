using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using SandBox.Missions.MissionLogics;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleNoDeathPatch
    {
        public const string SettingKey =
            CheatKeys.PartyNoDeath;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo getAgentState = RequireMethod(
                typeof(Mission),
                "GetAgentState",
                typeof(Agent),
                typeof(Agent),
                typeof(DamageTypes),
                typeof(WeaponFlags));

            MethodInfo onAgentRemoved = RequireMethod(
                typeof(Mission),
                "OnAgentRemoved",
                typeof(Agent),
                typeof(Agent),
                typeof(AgentState),
                typeof(KillingBlow));

            if (getAgentState.ReturnType != typeof(AgentState))
            {
                throw new InvalidOperationException(
                    "Unexpected GetAgentState return type.");
            }

            if (onAgentRemoved.ReturnType != typeof(void))
            {
                throw new InvalidOperationException(
                    "Unexpected OnAgentRemoved return type.");
            }

            harmony.Patch(
                getAgentState,
                postfix: new HarmonyMethod(
                    RequireMethod(
                        typeof(BattleNoDeathPatch),
                        nameof(GetAgentStatePostfix),
                        typeof(Mission),
                        typeof(Agent),
                        typeof(AgentState).MakeByRefType())));

            harmony.Patch(
                onAgentRemoved,
                prefix: new HarmonyMethod(
                    RequireMethod(
                        typeof(BattleNoDeathPatch),
                        nameof(OnAgentRemovedPrefix),
                        typeof(Mission),
                        typeof(Agent),
                        typeof(AgentState).MakeByRefType())));
        }

        // ==========================================
        // ПРОВЕРКА ПРИМЕНИМОСТИ ЧИТА
        // ==========================================

        private static bool ShouldProtect(
            Mission mission,
            Agent agent)
        {
            if (!CheatSettings.Get(SettingKey))
                return false;

            if (Campaign.Current == null)
                return false;

            if (GameNetwork.IsSessionActive)
                return false;

            if (mission == null ||
                mission != Mission.Current ||
                mission.IsMissionEnding)
            {
                return false;
            }

            if (agent == null ||
                !agent.IsHuman ||
                agent.Mission != mission)
            {
                return false;
            }

            // Проверяем наличие реального
            // боевого события кампании.

            MobileParty mainParty = MobileParty.MainParty;

            if (mainParty == null ||
                mainParty.MapEvent == null)
            {
                return false;
            }

            // Проверяем стандартную обработку
            // потерь в боевой миссии.

            if (mission.GetMissionBehavior<BattleAgentLogic>() == null)
                return false;

            // Исключаем главного героя.
            // Спутники остаются под защитой,
            // даже если игрок управляет спутником.

            CharacterObject playerCharacter =
                CharacterObject.PlayerCharacter;

            if (playerCharacter == null ||
                agent.Character == playerCharacter)
            {
                return false;
            }

            // Проверяем принадлежность бойца
            // непосредственно личному отряду игрока.

            PartyBase playerParty = PartyBase.MainParty;

            if (playerParty == null ||
                agent.Origin == null)
            {
                return false;
            }

            return agent.Origin.BattleCombatant == playerParty;
        }

        // ==========================================
        // ОПРЕДЕЛЕНИЕ СОСТОЯНИЯ БОЙЦА
        // ==========================================

        private static void GetAgentStatePostfix(
            Mission __instance,
            Agent agent,
            ref AgentState __result)
        {
            if (__result != AgentState.Killed)
                return;

            if (!ShouldProtect(__instance, agent))
                return;

            __result = AgentState.Unconscious;
        }

        // ==========================================
        // ОКОНЧАТЕЛЬНАЯ ОБРАБОТКА ПОТЕРЬ
        // ==========================================

        private static void OnAgentRemovedPrefix(
            Mission __instance,
            Agent affectedAgent,
            ref AgentState agentState)
        {
            if (agentState != AgentState.Killed)
                return;

            if (!ShouldProtect(
                __instance,
                affectedAgent))
            {
                return;
            }

            agentState = AgentState.Unconscious;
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