using System;
using System.Collections.Generic;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class BattleLootMissionBehavior
        : MissionBehavior
    {
        private readonly HashSet<Agent> _processedAgents =
            new HashSet<Agent>();

        public override MissionBehaviorType BehaviorType =>
            MissionBehaviorType.Other;

        // ==========================================
        // ПРОВЕРКА ИГРОВОЙ МИССИИ
        // ==========================================

        private bool IsSupportedMission()
        {
            if (Campaign.Current == null ||
                GameNetwork.IsSessionActive)
            {
                return false;
            }

            if (Mission == null ||
                Mission !=
                    TaleWorlds.MountAndBlade.Mission.Current)
            {
                return false;
            }

            return Mission.Mode == MissionMode.Battle ||
                   Mission.Mode == MissionMode.Stealth;
        }

        // ==========================================
        // ОПРЕДЕЛЕНИЕ ГЛАВНОГО ГЕРОЯ
        // ==========================================

        private static Agent GetPlayerAttacker(
            Agent affectorAgent)
        {
            if (affectorAgent == null)
                return null;

            Agent attacker =
                affectorAgent;

            // Учитываем убийства при столкновении
            // со скакуном главного героя.

            if (attacker.IsMount)
            {
                attacker =
                    attacker.RiderAgent;
            }

            if (attacker == null ||
                !attacker.IsHuman)
            {
                return null;
            }

            CharacterObject playerCharacter =
                CharacterObject.PlayerCharacter;

            if (playerCharacter == null)
                return null;

            // Проверяем именно персонажа игрока,
            // а не любого управляемого агента.

            if (attacker.Character != playerCharacter)
                return null;

            return attacker;
        }

        // ==========================================
        // УБИЙСТВО ПРОТИВНИКА
        // ==========================================

        public override void OnAgentRemoved(
            Agent affectedAgent,
            Agent affectorAgent,
            AgentState agentState,
            KillingBlow blow)
        {
            base.OnAgentRemoved(
                affectedAgent,
                affectorAgent,
                agentState,
                blow);

            if (!CheatSettings.Get(
                    BattleLootBehavior.SettingKey))
            {
                return;
            }

            if (!IsSupportedMission())
                return;

            // Только убитые.
            // Оглушённые, раненые и сбежавшие
            // противники не учитываются.

            if (agentState != AgentState.Killed)
                return;

            if (affectedAgent == null ||
                !affectedAgent.IsHuman ||
                affectorAgent == null)
            {
                return;
            }

            try
            {
                Agent playerAttacker =
                    GetPlayerAttacker(
                        affectorAgent);

                if (playerAttacker == null)
                    return;

                if (affectedAgent == playerAttacker)
                    return;

                // Исключаем союзников и своих бойцов.

                if (!affectedAgent.IsEnemyOf(
                        playerAttacker))
                {
                    return;
                }

                MobileParty mainParty =
                    MobileParty.MainParty;

                if (mainParty == null)
                    return;

                MapEvent mapEvent =
                    mainParty.MapEvent;

                if (mapEvent == null)
                    return;

                Equipment equipment =
                    affectedAgent.SpawnEquipment;

                if (equipment == null)
                    return;

                BattleLootBehavior lootBehavior =
                    Campaign.Current.GetCampaignBehavior
                        <BattleLootBehavior>();

                if (lootBehavior == null)
                    return;

                // Защита от повторной обработки
                // одного и того же агента.

                if (!_processedAgents.Add(
                        affectedAgent))
                {
                    return;
                }

                CharacterObject victimCharacter =
                    affectedAgent.Character
                        as CharacterObject;

                Hero victimHero =
                    victimCharacter != null
                        ? victimCharacter.HeroObject
                        : null;

                lootBehavior.RecordEquipment(
                    mapEvent,
                    equipment,
                    victimHero);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Ошибка регистрации личного трофея.",
                    exception);
            }
        }
    }
}