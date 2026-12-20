using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleCleavePatch
    {
        public const string SettingKey =
            CheatKeys.PlayerCleave;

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
                prefix: GetPatch(
                    nameof(UpdateMomentumPrefix)),
                postfix: GetPatch(
                    nameof(UpdateMomentumPostfix)));

            harmony.Patch(
                collisionReaction,
                postfix: GetPatch(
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
            if (!CheatSettings.Get(SettingKey))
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

            if (attacker == victim ||
                attacker != Agent.Main)
            {
                return false;
            }

            if (attacker.Mission != mission ||
                victim.Mission != mission)
            {
                return false;
            }

            Hero player = Hero.MainHero;

            if (player == null ||
                attacker.Character != player.CharacterObject)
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

            if (blow.InflictedDamage <= 0)
                return false;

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
                return;

            // Если игра уже разрешила продолжение
            // проверки столкновений, не вмешиваемся.

            if (colReaction ==
                    MeleeCollisionReaction.ContinueChecking ||
                colReaction ==
                    MeleeCollisionReaction.SlicedThrough)
            {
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
                return;
            }

            // Используем штатную реакцию рассечения.

            colReaction =
                MeleeCollisionReaction.SlicedThrough;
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
                    typeof(BattleCleavePatch),
                    name);

            if (method == null)
            {
                throw new MissingMethodException(
                    typeof(BattleCleavePatch).FullName,
                    name);
            }

            return new HarmonyMethod(method);
        }
    }
}