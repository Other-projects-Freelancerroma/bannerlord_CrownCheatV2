using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleCleavePatch
    {
        public const string SettingKey =
            CheatKeys.PlayerCleave;

        public const string PartyKey =
            CheatKeys.PartyCleave;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo updateMomentum = RequireMethod(
                typeof(MissionCombatMechanicsHelper),
                "UpdateMomentumRemaining",
                typeof(float).MakeByRefType(),
                typeof(Blow).MakeByRefType(),
                typeof(AttackCollisionData).MakeByRefType(),
                typeof(Agent),
                typeof(Agent),
                typeof(MissionWeapon).MakeByRefType(),
                typeof(bool));

            MethodInfo collisionReaction = RequireMethod(
                typeof(MissionCombatMechanicsHelper),
                "DecideWeaponCollisionReaction",
                typeof(Blow).MakeByRefType(),
                typeof(AttackCollisionData).MakeByRefType(),
                typeof(Agent),
                typeof(Agent),
                typeof(MissionWeapon).MakeByRefType(),
                typeof(bool),
                typeof(bool),
                typeof(float),
                typeof(MeleeCollisionReaction).MakeByRefType());

            harmony.Patch(
                updateMomentum,
                prefix: CreatePatch(
                    typeof(BattleCleavePatch),
                    nameof(UpdateMomentumPrefix)),
                postfix: CreatePatch(
                    typeof(BattleCleavePatch),
                    nameof(UpdateMomentumPostfix)));

            harmony.Patch(
                collisionReaction,
                postfix: CreatePatch(
                    typeof(BattleCleavePatch),
                    nameof(CollisionReactionPostfix)));
        }

        // ==========================================
        // ПРОВЕРКА РАССЕЧЕНИЯ
        // ==========================================

        private static bool CanCleave(
            Agent attacker,
            Agent victim,
            in Blow blow,
            in AttackCollisionData collisionData,
            in MissionWeapon attackerWeapon)
        {
            bool playerEnabled = CheatSettings.Get(SettingKey);
            bool partyEnabled = CheatSettings.Get(PartyKey);

            if (!playerEnabled && !partyEnabled)
                return false;

            if (Campaign.Current == null ||
                GameNetwork.IsSessionActive)
            {
                return false;
            }

            Mission mission = Mission.Current;

            if (mission == null ||
                attacker == null ||
                victim == null)
            {
                return false;
            }

            if (attacker == victim)
            {
                return false;
            }

            if (attacker.Mission != mission ||
                victim.Mission != mission)
            {
                return false;
            }

            // ГГ и отряд имеют независимые настройки.
            // Для отряда используется общая проверка,
            // исключающая соревнования и вражеские команды.

            if (BattlePartyProtectionBehavior.IsPlayerHero(attacker))
            {
                if (!playerEnabled || attacker != Agent.Main)
                    return false;
            }
            else if (!partyEnabled ||
                     !BattlePartyProtectionBehavior.IsPartyMember(attacker))
            {
                return false;
            }

            // Только реальные противники.
            // Учитываем также вражеских скакунов.

            Agent enemy = victim;

            if (victim.IsMount &&
                victim.RiderAgent != null)
            {
                enemy = victim.RiderAgent;
            }

            if (!attacker.IsEnemyOf(enemy))
                return false;

            if (!victim.IsHuman &&
                !victim.IsMount)
            {
                return false;
            }

            // Не вмешиваемся в неуязвимых агентов.

            if (victim.CurrentMortalityState !=
                Agent.MortalityState.Mortal)
            {
                return false;
            }

            // Только успешные попадания по телу.
            // Не усиливаем урон щитам и сооружениям.

            if (!collisionData.IsColliderAgent ||
                collisionData.CollisionResult !=
                    CombatCollisionResult.StrikeAgent)
            {
                return false;
            }

            if (collisionData.AttackBlockedWithShield ||
                collisionData.CollidedWithShieldOnBack ||
                collisionData.MissileBlockedWithWeapon)
            {
                return false;
            }

            if (collisionData.IsMissile ||
                collisionData.IsFallDamage ||
                collisionData.IsHorseCharge ||
                collisionData.IsAlternativeAttack)
            {
                return false;
            }

            // Только взмахи оружием.
            // Колющие и таранные атаки не затрагиваем.

            if (collisionData.StrikeType !=
                    (int)StrikeType.Swing ||
                blow.StrikeType != StrikeType.Swing)
            {
                return false;
            }

            if (attacker.IsDoingPassiveAttack)
                return false;

            if (blow.InflictedDamage < 0)
                return false;

            // При отдельном включении рассечения сохраняем
            // ванильное требование положительного урона.
            // Если одновременно включён ванхит этого бойца,
            // состоявшееся попадание с нулевым уроном тоже
            // может продолжить взмах по прежним правилам.

            if (blow.InflictedDamage == 0)
            {
                string oneHitKey =
                    BattlePartyProtectionBehavior.IsPlayerHero(attacker)
                        ? BattleOneHitKillPatch.PlayerKey
                        : BattleOneHitKillPatch.PartyKey;

                if (!CheatSettings.Get(oneHitKey) ||
                    mission.DisableDying ||
                    !blow.DamageCalculated ||
                    !(blow.BaseMagnitude > 0f) ||
                    float.IsInfinity(blow.BaseMagnitude))
                {
                    return false;
                }
            }

            if (attackerWeapon.IsEmpty)
                return false;

            WeaponComponentData usage =
                attackerWeapon.CurrentUsageItem;

            if (usage == null ||
                !usage.IsMeleeWeapon)
            {
                return false;
            }

            // Исключаем столкновения частями тела
            // вместо непосредственно оружия.

            if (MissionCombatMechanicsHelper.HitWithAnotherBone(
                in collisionData,
                attacker,
                in attackerWeapon))
            {
                return false;
            }

            return true;
        }

        // ==========================================
        // СОХРАНЕНИЕ ИМПУЛЬСА
        // ==========================================

        private static void UpdateMomentumPrefix(
            ref float momentumRemaining,
            out float __state)
        {
            // Запоминаем реальный остаток импульса
            // до выполнения ванильного расчёта.

            __state = momentumRemaining;
        }

        private static void UpdateMomentumPostfix(
            ref float momentumRemaining,
            in Blow b,
            in AttackCollisionData collisionData,
            Agent attacker,
            Agent victim,
            in MissionWeapon attackerWeapon,
            bool isCrushThrough,
            float __state)
        {
            // Не вмешиваемся в первоначальный
            // расчёт пробития блока.

            if (isCrushThrough)
                return;

            if (!CanCleave(
                attacker,
                victim,
                in b,
                in collisionData,
                in attackerWeapon))
            {
                return;
            }

            if (__state <= 0f ||
                float.IsNaN(__state) ||
                float.IsInfinity(__state))
            {
                return;
            }

            // Не создаём дополнительную энергию удара.
            // Лишь предотвращаем её потерю после
            // успешного попадания по противнику.

            if (momentumRemaining < __state)
            {
                momentumRemaining = __state;
            }

            if (b.InflictedDamage == 0)
            {
                BattleOneHitKillPatch.LogHitDiagnostic(
                    Mission.Current, attacker, victim, in b, in collisionData,
                    "Cleave", "momentum", b.InflictedDamage,
                    "before=" + __state + " after=" + momentumRemaining);
            }
        }

        // ==========================================
        // ПРОДОЛЖЕНИЕ ВЗМАХА
        // ==========================================

        private static void CollisionReactionPostfix(
            in Blow registeredBlow,
            in AttackCollisionData collisionData,
            Agent attacker,
            Agent defender,
            in MissionWeapon attackerWeapon,
            float momentumRemaining,
            ref MeleeCollisionReaction colReaction)
        {
            if (!CanCleave(
                attacker,
                defender,
                in registeredBlow,
                in collisionData,
                in attackerWeapon))
            {
                return;
            }

            if (momentumRemaining <= 0f)
            {
                if (registeredBlow.InflictedDamage == 0)
                {
                    BattleOneHitKillPatch.LogHitDiagnostic(
                        Mission.Current, attacker, defender, in registeredBlow,
                        in collisionData, "Cleave", "no-momentum", 0);
                }
                return;
            }

            // Если игра уже разрешила продолжение
            // проверки столкновений, не вмешиваемся.

            if (colReaction ==
                    MeleeCollisionReaction.ContinueChecking ||
                colReaction ==
                    MeleeCollisionReaction.SlicedThrough)
            {
                if (registeredBlow.InflictedDamage == 0)
                {
                    BattleOneHitKillPatch.LogHitDiagnostic(
                        Mission.Current, attacker, defender, in registeredBlow,
                        in collisionData, "Cleave", "already-continues", 0,
                        "reaction=" + colReaction);
                }
                return;
            }

            // Не затрагиваем специальные реакции,
            // которые не относятся к обычной
            // остановке оружия.

            if (colReaction !=
                    MeleeCollisionReaction.Stuck &&
                colReaction !=
                    MeleeCollisionReaction.Bounced)
            {
                if (registeredBlow.InflictedDamage == 0)
                {
                    BattleOneHitKillPatch.LogHitDiagnostic(
                        Mission.Current, attacker, defender, in registeredBlow,
                        in collisionData, "Cleave", "reaction-unchanged", 0,
                        "reaction=" + colReaction);
                }
                return;
            }

            // Используем штатную реакцию рассечения.

            colReaction =
                MeleeCollisionReaction.SlicedThrough;

            if (registeredBlow.InflictedDamage == 0)
            {
                BattleOneHitKillPatch.LogHitDiagnostic(
                    Mission.Current, attacker, defender, in registeredBlow,
                    in collisionData, "Cleave", "sliced-through", 0,
                    "momentum=" + momentumRemaining);
            }
        }
    }
}