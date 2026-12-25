using System.Runtime.CompilerServices;

using SandBox.Missions.MissionLogics.Arena;
using SandBox.Tournaments.MissionLogics;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class BattlePartyProtectionBehavior
        : MissionBehavior
    {
        private sealed class MountOwnership
        {
            public volatile MountOwnerData Owner;
        }

        private sealed class MountOwnerData
        {
            public readonly bool IsPlayerPartyMount;

            public readonly bool IsPlayerHeroMount;

            public readonly Team RiderTeam;

            public MountOwnerData(
                bool isPlayerPartyMount,
                bool isPlayerHeroMount,
                Team riderTeam)
            {
                IsPlayerPartyMount = isPlayerPartyMount;
                IsPlayerHeroMount = isPlayerHeroMount;
                RiderTeam = riderTeam;
            }
        }

        private static readonly
            ConditionalWeakTable<Agent, MountOwnership>
            MountOwners =
                new ConditionalWeakTable<Agent, MountOwnership>();

        public override MissionBehaviorType BehaviorType =>
            MissionBehaviorType.Other;

        // ==========================================
        // ПОЯВЛЕНИЕ БОЙЦА
        // ==========================================

        public override void OnAgentBuild(
            Agent agent,
            Banner banner)
        {
            base.OnAgentBuild(agent, banner);

            RememberMount(agent);
        }

        // ==========================================
        // ПОСАДКА НА ЛОШАДЬ
        // ==========================================

        public override void OnAgentMount(Agent agent)
        {
            base.OnAgentMount(agent);

            RememberMount(agent);
        }

        // ==========================================
        // ГЛАВНЫЙ ГЕРОЙ
        // ==========================================

        internal static bool IsPlayerHero(Agent agent)
        {
            if (Campaign.Current == null ||
                agent == null ||
                !agent.IsHuman)
            {
                return false;
            }

            Hero player = Hero.MainHero;

            if (player == null ||
                player.CharacterObject == null)
            {
                return false;
            }

            // Проверяем именно главного героя,
            // а не текущего управляемого агента.
            //
            // При передаче управления спутнику
            // персональные читы ГГ не переносятся.

            return agent.Character ==
                   player.CharacterObject;
        }

        // ==========================================
        // ПРОВЕРКА СОРЕВНОВАТЕЛЬНЫХ МИССИЙ
        // ==========================================

        private static bool IsCompetitiveMission(
            Mission mission)
        {
            if (mission == null)
                return false;

            // Штатный турнирный режим.

            if (mission.Mode == MissionMode.Tournament)
                return true;

            // Некоторые турнирные поединки
            // переключаются в режим Battle.
            //
            // Проверяем сам компонент турнира.

            if (mission.GetMissionBehavior<
                    TournamentBehavior>() != null)
            {
                return true;
            }

            // Обычные дуэли на арене.

            if (mission.GetMissionBehavior<
                    ArenaDuelMissionController>() != null)
            {
                return true;
            }

            // Дуэли на арене в рамках заданий.

            if (mission.GetMissionBehavior<
                    ArenaDuelMissionBehavior>() != null)
            {
                return true;
            }

            // Тренировочные бои.
            //
            // Проверяем именно активную тренировку,
            // а не простое нахождение на арене.

            ArenaPracticeFightMissionController practice =
                mission.GetMissionBehavior<
                    ArenaPracticeFightMissionController>();

            return practice != null &&
                   practice.IsPlayerPracticing;
        }

        // ==========================================
        // ПРОВЕРКА ВРАЖЕСКОЙ КОМАНДЫ
        // ==========================================

        private static bool IsEnemyTeam(
            Mission mission,
            Team team)
        {
            if (mission == null ||
                team == null ||
                !team.IsValid)
            {
                return false;
            }

            Team playerTeam = mission.PlayerTeam;

            // Если команда игрока ещё не назначена,
            // не меняем прежнюю логику принадлежности
            // бойца к отряду.

            if (playerTeam == null ||
                !playerTeam.IsValid)
            {
                return false;
            }

            if (team == playerTeam)
                return false;

            return team.IsEnemyOf(playerTeam) ||
                   playerTeam.IsEnemyOf(team);
        }

        // ==========================================
        // ПРИМЕНИМОСТЬ ЧИТОВ ОТРЯДА
        // ==========================================

        private static bool CanApplyPartyCheats(
            Mission mission,
            Team team)
        {
            if (IsCompetitiveMission(mission))
                return false;

            if (IsEnemyTeam(mission, team))
                return false;

            return true;
        }

        // ==========================================
        // ПРИНАДЛЕЖНОСТЬ БОЙЦА К ОТРЯДУ
        // ==========================================

        private static bool IsOwnPartyTroop(Agent agent)
        {
            if (agent == null || !agent.IsHuman)
                return false;

            if (IsPlayerHero(agent))
                return false;

            PartyBase playerParty = PartyBase.MainParty;

            if (playerParty == null ||
                agent.Origin == null)
            {
                return false;
            }

            return agent.Origin.BattleCombatant ==
                   playerParty;
        }

        // ==========================================
        // ПРИНАДЛЕЖНОСТЬ ЛОШАДИ
        // ==========================================

        private static void RememberMount(Agent rider)
        {
            if (Campaign.Current == null ||
                GameNetwork.IsSessionActive)
            {
                return;
            }

            if (rider == null || !rider.IsHuman)
                return;

            Agent mount = rider.MountAgent;

            if (mount == null)
                return;

            MountOwnership ownership =
                MountOwners.GetValue(
                    mount,
                    key => new MountOwnership());

            // Запоминаем принадлежность всадника
            // к личному отряду и его боевую команду.
            //
            // Данные заменяются вместе, чтобы
            // принадлежность и команда не расходились.

            ownership.Owner =
                new MountOwnerData(
                    IsOwnPartyTroop(rider),
                    IsPlayerHero(rider),
                    rider.Team);
        }

        // ==========================================
        // ПОСЛЕДНИЙ ИЗВЕСТНЫЙ ВСАДНИК
        // ==========================================

        internal static bool TryGetLastMountRider(
            Agent mount,
            out Team riderTeam,
            out bool wasPlayerHeroMount)
        {
            riderTeam = null;
            wasPlayerHeroMount = false;

            if (mount == null ||
                !mount.IsMount ||
                !MountOwners.TryGetValue(
                    mount,
                    out MountOwnership ownership))
            {
                return false;
            }

            // Читаем единую неизменяемую запись.
            MountOwnerData owner = ownership.Owner;

            if (owner == null)
                return false;

            riderTeam = owner.RiderTeam;
            wasPlayerHeroMount = owner.IsPlayerHeroMount;

            return true;
        }

        // ==========================================
        // ПРОВЕРКА ПРИНАДЛЕЖНОСТИ АГЕНТА
        // ==========================================

        internal static bool IsPartyMember(Agent agent)
        {
            if (Campaign.Current == null ||
                GameNetwork.IsSessionActive ||
                agent == null)
            {
                return false;
            }

            Mission mission = Mission.Current;

            if (mission == null ||
                agent.Mission != mission)
            {
                return false;
            }

            // ======================================
            // БОЕЦ ИЛИ СПУТНИК
            // ======================================

            if (!agent.IsMount)
            {
                if (!IsOwnPartyTroop(agent))
                    return false;

                return CanApplyPartyCheats(
                    mission,
                    agent.Team);
            }

            // ======================================
            // ЛОШАДЬ СО ВСАДНИКОМ
            // ======================================

            Agent rider = agent.RiderAgent;

            if (rider != null)
            {
                if (!IsOwnPartyTroop(rider))
                    return false;

                return CanApplyPartyCheats(
                    mission,
                    rider.Team);
            }

            // ======================================
            // ЛОШАДЬ БЕЗ ВСАДНИКА
            // ======================================

            // Проверяем последнюю известную
            // принадлежность лошади.

            if (!MountOwners.TryGetValue(
                    agent,
                    out MountOwnership ownership))
            {
                return false;
            }

            MountOwnerData owner = ownership.Owner;

            if (owner == null ||
                !owner.IsPlayerPartyMount)
            {
                return false;
            }

            // Последняя известная команда всадника
            // также должна соответствовать условиям
            // применения читов личного отряда.

            return CanApplyPartyCheats(
                mission,
                owner.RiderTeam);
        }
    }
}