using System.Runtime.CompilerServices;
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
            public volatile bool IsPlayerPartyMount;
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

            ownership.IsPlayerPartyMount =
                IsOwnPartyTroop(rider);
        }

        // ==========================================
        // ПРОВЕРКА ПРИНАДЛЕЖНОСТИ АГЕНТА
        // ==========================================

        internal static bool IsPartyMember(Agent agent)
        {
            if (agent == null)
                return false;

            if (!agent.IsMount)
                return IsOwnPartyTroop(agent);

            Agent rider = agent.RiderAgent;

            if (rider != null)
                return IsOwnPartyTroop(rider);

            // Лошадь осталась без всадника.
            // Проверяем последнюю известную
            // принадлежность.

            MountOwnership ownership;

            if (MountOwners.TryGetValue(
                agent,
                out ownership))
            {
                return ownership.IsPlayerPartyMount;
            }

            return false;
        }
    }
}