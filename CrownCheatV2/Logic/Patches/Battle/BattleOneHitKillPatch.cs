using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleOneHitKillPatch
    {
        public const string PlayerKey =
            CheatKeys.PlayerOneHitKill;

        public const string PartyKey =
            CheatKeys.PartyOneHitKill;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo original = RequireMethod(
                typeof(Mission),
                "RegisterBlow",
                typeof(Agent),
                typeof(Agent),
                typeof(WeakGameEntity),
                typeof(Blow),
                typeof(AttackCollisionData).MakeByRefType(),
                typeof(MissionWeapon).MakeByRefType(),
                typeof(CombatLogData).MakeByRefType());

            harmony.Patch(
                original,
                prefix: CreatePatch(
                    typeof(BattleOneHitKillPatch),
                    nameof(RegisterBlowPrefix)));
        }

        // ==========================================
        // ПРОВЕРКА АТАКУЮЩЕГО
        // ==========================================

        private static bool IsEnabledForAttacker(
            Agent attacker)
        {
            if (attacker == null ||
                !attacker.IsHuman)
            {
                return false;
            }

            // Главный герой имеет отдельную настройку.

            if (BattlePartyProtectionBehavior
                .IsPlayerHero(attacker))
            {
                return CheatSettings.Get(PlayerKey);
            }

            // Бойцы и спутники личного отряда.

            if (!CheatSettings.Get(PartyKey))
                return false;

            return BattlePartyProtectionBehavior
                .IsPartyMember(attacker);
        }

        // ==========================================
        // ПРОВЕРКА ДОПУСТИМОЙ ЦЕЛИ
        // ==========================================

        private static bool IsValidTarget(
            Agent attacker,
            Agent victim)
        {
            if (attacker == null ||
                victim == null ||
                attacker == victim)
            {
                return false;
            }

            if (!victim.IsActive())
                return false;

            if (victim.CurrentMortalityState !=
                Agent.MortalityState.Mortal)
            {
                return false;
            }

            // Любой активный смертный Agent допустим:
            // человек или животное, в том числе без всадника
            // и без признака IsMount.
            //
            // Принадлежность к команде не проверяем.
            // Разрешённость попадания определяет сама игра.
            // Неживые объекты исключены проверкой IsColliderAgent
            // в IsValidWeaponHit.
            return true;
        }

        // ==========================================
        // ПРОВЕРКА РУЧНОГО ОРУЖИЯ
        // ==========================================

        private static bool IsPersonalWeapon(
            Blow blow,
            bool isAlternativeAttack)
        {
            if (!blow.WeaponRecord.HasWeapon())
                return false;

            WeaponClass weaponClass =
                blow.WeaponRecord.WeaponClass;

            switch (weaponClass)
            {
                case WeaponClass.SmallShield:
                case WeaponClass.LargeShield:

                    // Щит допустим как источник
                    // альтернативной атаки.

                    return isAlternativeAttack;

                case WeaponClass.Undefined:
                case WeaponClass.Banner:
                case WeaponClass.Boulder:
                case WeaponClass.BallistaBoulder:
                case WeaponClass.BallistaStone:

                    return false;

                default:

                    return true;
            }
        }

        // ==========================================
        // ПРОВЕРКА УДАРА БЕЗ ОРУЖИЯ
        // ==========================================

        private static bool IsUnarmedHit(
            Agent attacker,
            Blow blow,
            AttackCollisionData collisionData)
        {
            if (collisionData.IsMissile ||
                blow.WeaponRecord.HasWeapon())
            {
                return false;
            }

            int weaponSlot =
                collisionData
                    .AffectorWeaponSlotOrMissileIndex;

            // Отрицательный индекс означает
            // отсутствие оружия.

            if (weaponSlot < 0)
                return true;

            if (weaponSlot >=
                (int)EquipmentIndex.NumAllWeaponSlots)
            {
                return false;
            }

            return attacker.Equipment[weaponSlot]
                .IsEmpty;
        }

        // ==========================================
        // ПРОВЕРКА ИСТОЧНИКА СНАРЯДА
        // ==========================================

        private static bool IsPersonalMissile(
            Mission mission,
            Agent attacker,
            int missileIndex)
        {
            if (missileIndex < 0)
                return false;

            foreach (Mission.Missile missile
                     in mission.MissilesList)
            {
                if (missile == null ||
                    missile.Index != missileIndex)
                {
                    continue;
                }

                if (missile.ShooterAgent != attacker)
                    return false;

                // Исключаем осадные и корабельные
                // орудия.

                if (missile.MissionObjectToIgnore != null)
                    return false;

                return true;
            }

            return false;
        }

        // ==========================================
        // ПРОВЕРКА ПОПАДАНИЯ
        // ==========================================

        private static bool IsValidWeaponHit(
            Mission mission,
            Agent attacker,
            Blow blow,
            AttackCollisionData collisionData)
        {
            if (!blow.DamageCalculated ||
                blow.InflictedDamage < 0)
            {
                return false;
            }

            // Только попадания по агентам.
            // Объекты не затрагиваем.

            if (!collisionData.IsColliderAgent)
                return false;

            // Падения и столкновения с лошадьми
            // остаются ванильными.

            if (collisionData.IsFallDamage ||
                blow.IsFallDamage ||
                collisionData.IsHorseCharge)
            {
                return false;
            }

            // Не усиливаем урон по активным щитам
            // и заблокированным снарядам.
            //
            // Щит на спине считается дополнительной
            // бронёй, а не активным блоком.
            //
            // Попадание в щит на спине может
            // обрабатываться ванхитом как обычное
            // попадание по бойцу.

            if (collisionData.AttackBlockedWithShield ||
                collisionData.MissileBlockedWithWeapon)
            {
                return false;
            }

            CombatCollisionResult collisionResult =
                collisionData.CollisionResult;

            if (collisionResult ==
                    CombatCollisionResult.Blocked ||
                collisionResult ==
                    CombatCollisionResult.Parried ||
                collisionResult ==
                    CombatCollisionResult.ChamberBlocked ||
                collisionResult ==
                    CombatCollisionResult.HitWorld)
            {
                return false;
            }

            // ======================================
            // СТРЕЛКОВОЕ И МЕТАТЕЛЬНОЕ ОРУЖИЕ
            // ======================================

            if (collisionData.IsMissile)
            {
                if (collisionData.IsAlternativeAttack ||
                    !HasValidHitMagnitude(blow) ||
                    !IsPersonalWeapon(blow, false))
                {
                    return false;
                }

                return IsPersonalMissile(
                    mission,
                    attacker,
                    collisionData
                        .AffectorWeaponSlotOrMissileIndex);
            }

            // ======================================
            // БЛИЖНИЙ БОЙ
            // ======================================

            if (collisionResult !=
                CombatCollisionResult.StrikeAgent)
            {
                return false;
            }

            bool isAlternativeAttack =
                collisionData.IsAlternativeAttack;

            bool isUnarmedHit = IsUnarmedHit(
                attacker,
                blow,
                collisionData);

            bool isPersonalWeapon = IsPersonalWeapon(
                blow,
                isAlternativeAttack);

            // Разрешаем:
            // - обычное ручное оружие;
            // - кулаки;
            // - пинки;
            // - альтернативные атаки без оружия;
            // - удары щитом и оружием из блока.

            if (!isPersonalWeapon &&
                !isUnarmedHit &&
                !(isAlternativeAttack &&
                  !blow.WeaponRecord.HasWeapon()))
            {
                return false;
            }

            return HasValidHitMagnitude(blow);
        }

        // ==========================================
        // СИЛА СОСТОЯВШЕГОСЯ ПОПАДАНИЯ
        // ==========================================

        private static bool HasValidHitMagnitude(Blow blow)
        {
            // Сохраняем обработку всех прежних
            // попаданий с положительным уроном.
            if (blow.InflictedDamage > 0)
                return true;

            // Любое допустимое оружие, кулаки и
            // альтернативные атаки могут дать 0 урона
            // после расчёта защиты.
            //
            // Отменённые удары с нулевой силой
            // не превращаем в ванхит.
            return blow.InflictedDamage == 0 &&
                   blow.BaseMagnitude > 0f &&
                   !float.IsInfinity(blow.BaseMagnitude);
        }

        // ==========================================
        // ВРЕМЕННАЯ ДИАГНОСТИКА
        // ==========================================

        private sealed class DiagnosticBudget
        {
            public int ZeroApplied;
            public int ZeroRejected;
            public int Ordinary;
            public int Cleave;
        }

        private static readonly ConditionalWeakTable<Mission, DiagnosticBudget>
            DiagnosticBudgets = new ConditionalWeakTable<Mission, DiagnosticBudget>();

        internal static void LogHitDiagnostic(
            Mission mission,
            Agent attacker,
            Agent victim,
            in Blow blow,
            in AttackCollisionData collisionData,
            string source,
            string outcome,
            int resultingDamage,
            string details = null)
        {
            // Диагностика не должна менять боевую логику
            // даже при проблеме с журналом.
            try
            {
                if (mission == null || attacker == null || victim == null)
                    return;

                bool zero = blow.InflictedDamage == 0;
                bool cleave = source == "Cleave";

                if (cleave && !zero)
                    return;

                DiagnosticBudget budget = DiagnosticBudgets.GetValue(
                    mission, _ => new DiagnosticBudget());

                // Отдельные лимиты, чтобы обычные удары не
                // вытеснили редкие нулевые попадания.
                if (cleave)
                {
                    if (Interlocked.Increment(ref budget.Cleave) > 40)
                        return;
                }
                else if (zero)
                {
                    if (outcome == "apply")
                    {
                        if (Interlocked.Increment(ref budget.ZeroApplied) > 40)
                            return;
                    }
                    else if (Interlocked.Increment(ref budget.ZeroRejected) > 40)
                        return;
                }
                else if (Interlocked.Increment(ref budget.Ordinary) > 12)
                {
                    return;
                }

                string weapon = blow.WeaponRecord.HasWeapon()
                    ? blow.WeaponRecord.WeaponClass.ToString()
                    : "Unarmed";

                CheatLogger.Info(
                    "[BattleHitDiag] source=" + source +
                    " result=" + outcome +
                    " attacker=" + attacker.Index +
                    " player=" + BattlePartyProtectionBehavior.IsPlayerHero(attacker) +
                    " victim=" + victim.Index +
                    " human=" + victim.IsHuman +
                    " mount=" + victim.IsMount +
                    " mortality=" + victim.CurrentMortalityState +
                    " health=" + victim.Health +
                    " weapon=" + weapon +
                    " strike=" + blow.StrikeType +
                    " damage=" + blow.InflictedDamage +
                    " resultDamage=" + resultingDamage +
                    " magnitude=" + blow.BaseMagnitude +
                    " armor=" + blow.AbsorbedByArmor +
                    " calculated=" + blow.DamageCalculated +
                    " collision=" + collisionData.CollisionResult +
                    " colliderAgent=" + collisionData.IsColliderAgent +
                    " shield=" + collisionData.AttackBlockedWithShield +
                    " backShield=" + collisionData.CollidedWithShieldOnBack +
                    " weaponBlock=" + collisionData.MissileBlockedWithWeapon +
                    " missile=" + collisionData.IsMissile +
                    " alternative=" + collisionData.IsAlternativeAttack +
                    " horseCharge=" + collisionData.IsHorseCharge +
                    " fall=" + (collisionData.IsFallDamage || blow.IsFallDamage) +
                    (details == null ? "" : " " + details));
            }
            catch
            {
                // Не вмешиваемся в игру при ошибке диагностики.
            }
        }

        // ==========================================
        // ВАНХИТ
        // ==========================================

        private static void RegisterBlowPrefix(
            Mission __instance,
            Agent attacker,
            Agent victim,
            ref Blow b,
            ref AttackCollisionData collisionData,
            ref CombatLogData combatLogData)
        {
            if (Campaign.Current == null)
                return;

            if (GameNetwork.IsSessionActive)
                return;

            if (__instance == null ||
                Mission.Current != __instance)
            {
                return;
            }

            if (__instance.DisableDying)
                return;

            if (attacker == null ||
                victim == null)
            {
                return;
            }

            if (attacker.Mission != __instance ||
                victim.Mission != __instance)
            {
                return;
            }

            if (!IsEnabledForAttacker(attacker))
                return;

            if (!IsValidTarget(attacker, victim))
            {
                LogHitDiagnostic(__instance, attacker, victim, in b,
                    in collisionData, "OneHit", "target-rejected", b.InflictedDamage);
                return;
            }

            if (!IsValidWeaponHit(
                __instance,
                attacker,
                b,
                collisionData))
            {
                LogHitDiagnostic(__instance, attacker, victim, in b,
                    in collisionData, "OneHit", "hit-rejected", b.InflictedDamage);
                return;
            }

            float health = victim.Health;

            if (float.IsNaN(health) ||
                float.IsInfinity(health) ||
                health <= 0f ||
                health >= int.MaxValue)
            {
                return;
            }

            // Урон соответствует оставшемуся
            // здоровью цели.

            int requiredDamage =
                (int)Math.Ceiling(health);

            if (b.InflictedDamage >= requiredDamage)
            {
                LogHitDiagnostic(__instance, attacker, victim, in b,
                    in collisionData, "OneHit", "already-lethal", b.InflictedDamage);
                return;
            }

            // Временная диагностика: фиксируем исходные данные
            // до изменения рассчитанного урона.
            LogHitDiagnostic(__instance, attacker, victim, in b,
                in collisionData, "OneHit", "apply", requiredDamage);

            int additionalDamage =
                requiredDamage - b.InflictedDamage;

            b.InflictedDamage = requiredDamage;

            // Согласовываем боевой журнал.

            combatLogData.ModifiedDamage +=
                additionalDamage;

            // Тип атаки и тип урона не меняем.
            // Игра самостоятельно определяет
            // смерть или оглушение цели.
        }
    }
}