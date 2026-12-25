using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Settings;
using CrownCheatV2.UI;

using SandBox.Missions.MissionLogics;
using SandBox.Missions.MissionLogics.Arena;
using SandBox.Missions.MissionLogics.Hideout;
using SandBox.Tournaments.MissionLogics;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

using static CrownCheatV2.Core.HarmonyPatchHelper;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleMassDefeatPatch
    {
        public const string SettingKey = CheatKeys.PlayerMassDefeat;

        private enum CombatKind
        {
            None,
            Battle,
            Hideout,
            Tournament,
            Practice,
            Duel
        }

        // Контекст действует только на время собственного
        // синхронного удара, а не всей миссии.
        [ThreadStatic]
        private static HitContext _current;

        // Сохраняем защиту при отложенной обработке
        // состояния агента. Ключи не удерживают агентов.
        private static readonly ConditionalWeakTable<Agent, HitContext>
            PendingWounds = new ConditionalWeakTable<Agent, HitContext>();

        private sealed class HitContext
        {
            public Mission Mission;
            public Agent Attacker;
            public Agent Victim;
            public bool ForceWound;
            public int Damage;
            public DamageTypes DamageType;
            public HeroDeveloper PlayerDeveloper;
        }

        internal static void Install(Harmony harmony)
        {
            RequireMethod(
                typeof(Mission), "KillAgentCheat", typeof(Agent));

            harmony.Patch(
                RequireMethod(
                    typeof(Agent), "HandleBlow",
                    typeof(Blow).MakeByRefType(),
                    typeof(AttackCollisionData).MakeByRefType()),
                prefix: CreatePatch(
                    typeof(BattleMassDefeatPatch),
                    nameof(HandleBlowPrefix)));

            harmony.Patch(
                RequireMethod(
                    typeof(Mission), "GetAgentState",
                    typeof(Agent), typeof(Agent),
                    typeof(DamageTypes), typeof(WeaponFlags)),
                postfix: CreatePatch(
                    typeof(BattleMassDefeatPatch),
                    nameof(GetAgentStatePostfix)));

            harmony.Patch(
                RequireMethod(
                    typeof(Mission), "OnAgentRemoved",
                    typeof(Agent), typeof(Agent),
                    typeof(AgentState), typeof(KillingBlow)),
                prefix: CreatePatch(
                    typeof(BattleMassDefeatPatch),
                    nameof(OnAgentRemovedPrefix)));

            // Перекрываем обе штатные точки начисления XP
            // только у главного героя во время нашего удара.
            // Это также покрывает прямое начисление через
            // AgentOrigin и боевые контроллеры арены.
            var noXp = CreatePatch(
                typeof(BattleMassDefeatPatch),
                nameof(PlayerExperiencePrefix));

            noXp.priority = Priority.First;

            harmony.Patch(
                RequireMethod(
                    typeof(HeroDeveloper), "AddSkillXp",
                    typeof(SkillObject), typeof(float),
                    typeof(bool), typeof(bool)),
                prefix: noXp);

            harmony.Patch(
                RequireMethod(
                    typeof(HeroDeveloper), "GainRawXp",
                    typeof(float), typeof(bool)),
                prefix: noXp);
        }

        internal static void HandleHotkey()
        {
            if (!PatchManager.IsBattleMassDefeatAvailable ||
                !CheatSettings.Get(SettingKey))
                return;

            if (!Input.IsKeyPressed(InputKey.F10) ||
                !(Input.IsKeyDown(InputKey.LeftControl) ||
                  Input.IsKeyDown(InputKey.RightControl)))
                return;

            if (CrownCheatUI.IsOpen ||
                MBCommon.IsPaused ||
                !(ScreenManager.TopScreen is MissionScreen))
                return;

            try
            {
                Mission mission = Mission.Current;
                Agent attacker = mission?.MainAgent;

                if (!IsSupported(mission, attacker))
                    return;

                CombatKind kind = GetCombatKind(mission);

                if (kind == CombatKind.None)
                    return;

                Execute(mission, attacker, kind);
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Ошибка мгновенного поражения врагов.", ex);

                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Мгновенное поражение остановлено. " +
                        "Проверьте журнал мода."));
            }
        }

        private static bool IsSupported(Mission mission, Agent attacker)
        {
            return _current == null &&
                   Campaign.Current != null &&
                   Hero.MainHero?.HeroDeveloper != null &&
                   !GameNetwork.IsSessionActive &&
                   mission != null &&
                   mission == Mission.Current &&
                   !mission.IsMissionEnding &&
                   !mission.DisableDying &&
                   attacker != null &&
                   attacker.IsActive() &&
                   attacker.IsPlayerControlled &&
                   attacker.Mission == mission &&
                   BattlePartyProtectionBehavior.IsPlayerHero(attacker) &&
                   attacker.Team != null &&
                   attacker.Team.IsValid;
        }

        // Сначала проверяем специальные миссии: раунд
        // турнира или арены может иметь режим Battle.
        private static CombatKind GetCombatKind(Mission mission)
        {
            MissionMode mode = mission.Mode;

            if (mode != MissionMode.Battle &&
                mode != MissionMode.Tournament &&
                mode != MissionMode.Duel &&
                mode != MissionMode.Stealth)
                return CombatKind.None;

            var tournament =
                mission.GetMissionBehavior<TournamentBehavior>();

            if (tournament != null)
            {
                return (mode == MissionMode.Battle ||
                        mode == MissionMode.Tournament) &&
                       tournament.IsPlayerParticipating &&
                       !tournament.IsPlayerEliminated
                    ? CombatKind.Tournament
                    : CombatKind.None;
            }

            // Не поддерживаем неизвестный турнирный
            // контроллер без проверяемого участия игрока.
            if (mode == MissionMode.Tournament)
                return CombatKind.None;

            var practice =
                mission.GetMissionBehavior<ArenaPracticeFightMissionController>();

            if (practice != null && practice.IsPlayerPracticing)
                return mode == MissionMode.Battle
                    ? CombatKind.Practice
                    : CombatKind.None;

            if (mode == MissionMode.Duel ||
                mission.GetMissionBehavior<ArenaDuelMissionController>() != null ||
                mission.GetMissionBehavior<ArenaDuelMissionBehavior>() != null)
            {
                return mode == MissionMode.Battle ||
                       mode == MissionMode.Duel
                    ? CombatKind.Duel
                    : CombatKind.None;
            }

            if (mission.GetMissionBehavior<HideoutMissionController>() != null ||
                mission.GetMissionBehavior<HideoutAmbushMissionController>() != null)
            {
                return mode == MissionMode.Battle ||
                       mode == MissionMode.Stealth
                    ? CombatKind.Hideout
                    : CombatKind.None;
            }

            // Стандартные битвы, осады, морские сражения
            // и прочие реальные боевые события кампании.
            if ((mode == MissionMode.Battle ||
                 mode == MissionMode.Stealth) &&
                mission.GetMissionBehavior<BattleAgentLogic>() != null)
                return CombatKind.Battle;

            return CombatKind.None;
        }

        private static bool IsCompetition(CombatKind kind)
        {
            return kind == CombatKind.Tournament ||
                   kind == CombatKind.Practice ||
                   kind == CombatKind.Duel;
        }

        private static bool IsTarget(
            Mission mission, Agent attacker, Agent agent, CombatKind kind)
        {
            if (agent == null ||
                agent == attacker ||
                agent.Mission != mission ||
                !agent.IsHuman ||
                !agent.IsActive() ||
                agent.CurrentMortalityState != Agent.MortalityState.Mortal ||
                attacker.Team == null ||
                !attacker.Team.IsValid ||
                agent.Team == null ||
                !agent.Team.IsValid ||
                agent.Team == attacker.Team ||
                !(agent.Character is CharacterObject))
                return false;

            // В соревнованиях BattleSideEnum и принадлежность
            // к личному отряду не определяют противника.
            // Используем только реальную враждебность команд.
            if (!attacker.Team.IsEnemyOf(agent.Team) &&
                !agent.Team.IsEnemyOf(attacker.Team))
                return false;

            // В реальном бою дополнительно исключаем
            // известных бойцов личного отряда.
            if (!IsCompetition(kind))
            {
                PartyBase playerParty = PartyBase.MainParty;

                if (playerParty != null &&
                    agent.Origin != null &&
                    agent.Origin.BattleCombatant == playerParty)
                    return false;
            }

            float hp = agent.Health;

            return hp > 0f &&
                   hp < int.MaxValue &&
                   !float.IsNaN(hp) &&
                   !float.IsInfinity(hp);
        }

        private static DamageTypes GetDamageType(Agent attacker)
        {
            MissionWeapon heldWeapon = attacker.WieldedWeapon;

            if (heldWeapon.IsEmpty)
                return DamageTypes.Blunt;

            WeaponComponentData weapon = heldWeapon.CurrentUsageItem;

            if (weapon == null)
                return DamageTypes.Blunt;

            SkillObject skill = weapon.RelevantSkill;

            if (skill == DefaultSkills.Bow ||
                skill == DefaultSkills.Crossbow)
                return DamageTypes.Pierce;

            DamageTypes type =
                skill == DefaultSkills.Throwing ||
                weapon.SwingDamage <= 0
                    ? weapon.ThrustDamageType
                    : weapon.SwingDamageType;

            return type == DamageTypes.Cut ||
                   type == DamageTypes.Pierce ||
                   type == DamageTypes.Blunt
                ? type
                : DamageTypes.Blunt;
        }

        private static void Execute(
            Mission mission, Agent attacker, CombatKind kind)
        {
            bool competition = IsCompetition(kind);
            MissionMode startingMode = mission.Mode;
            DamageTypes damageType = GetDamageType(attacker);
            HeroDeveloper developer = Hero.MainHero.HeroDeveloper;

            // Удаление агента может изменить Mission.Agents.
            var targets = new List<Agent>();

            foreach (Agent agent in mission.Agents)
            {
                if (IsTarget(mission, attacker, agent, kind))
                    targets.Add(agent);
            }

            int defeated = 0;
            int forceWound = 0;

            foreach (Agent victim in targets)
            {
                // Не продолжаем действие в следующем раунде,
                // новой фазе логова или после смены миссии.
                if (!IsSupported(mission, attacker) ||
                    mission.Mode != startingMode ||
                    GetCombatKind(mission) != kind)
                    break;

                if (!IsTarget(mission, attacker, victim, kind))
                    continue;

                var character = (CharacterObject)victim.Character;

                var hit = new HitContext
                {
                    Mission = mission,
                    Attacker = attacker,
                    Victim = victim,
                    ForceWound = competition || character.IsHero,
                    Damage = (int)Math.Ceiling(victim.Health),
                    DamageType = competition || character.IsHero
                        ? DamageTypes.Blunt
                        : damageType,
                    PlayerDeveloper = developer
                };

                if (hit.ForceWound)
                {
                    PendingWounds.Remove(victim);
                    PendingWounds.Add(victim, hit);
                }

                _current = hit;

                try
                {
                    // Штатное локальное действие, не
                    // переключающее глобальный cheat_mode.
                    mission.KillAgentCheat(victim);
                }
                finally
                {
                    _current = null;

                    // При неуспешном ударе не защищаем
                    // этот объект от будущих обычных атак.
                    if (victim.IsActive() && victim.Health > 0f)
                        PendingWounds.Remove(victim);
                }

                if (victim.IsActive() && victim.Health > 0f)
                    continue;

                defeated++;

                if (hit.ForceWound)
                    forceWound++;
            }

            InformationManager.DisplayMessage(
                new InformationMessage(
                    $"Противников выведено из строя: {defeated}."));

            CheatLogger.Info(
                $"Battle mass defeat: mode={startingMode}; " +
                $"kind={kind}; targets={targets.Count}; " +
                $"defeated={defeated}; forcedWound={forceWound}.");
        }

        private static bool ShouldWound(Mission mission, Agent victim)
        {
            if (victim == null)
                return false;

            HitContext hit = _current;

            if (hit != null &&
                hit.ForceWound &&
                hit.Mission == mission &&
                hit.Victim == victim)
                return true;

            return PendingWounds.TryGetValue(victim, out hit) &&
                   hit.Mission == mission &&
                   hit.ForceWound &&
                   (!victim.IsActive() || victim.Health <= 0f);
        }

        private static void HandleBlowPrefix(
            Agent __instance, ref Blow b)
        {
            HitContext hit = _current;

            if (hit == null ||
                hit.Victim != __instance ||
                b.OwnerId != hit.Attacker.Index)
                return;

            b.InflictedDamage = hit.Damage;
            b.DamageType = hit.DamageType;
        }

        private static void GetAgentStatePostfix(
            Mission __instance, Agent agent, ref AgentState __result)
        {
            if (__result == AgentState.Killed &&
                ShouldWound(__instance, agent))
                __result = AgentState.Unconscious;
        }

        private static void OnAgentRemovedPrefix(
            Mission __instance,
            Agent affectedAgent,
            ref AgentState agentState)
        {
            if (agentState == AgentState.Killed &&
                ShouldWound(__instance, affectedAgent))
                agentState = AgentState.Unconscious;

            if (affectedAgent != null)
                PendingWounds.Remove(affectedAgent);
        }

        private static bool PlayerExperiencePrefix(
            HeroDeveloper __instance)
        {
            HitContext hit = _current;

            if (hit == null ||
                !ReferenceEquals(__instance, hit.PlayerDeveloper))
                return true;

            return false;
        }
    }
}
