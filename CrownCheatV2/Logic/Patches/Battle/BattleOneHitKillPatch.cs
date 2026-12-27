using System;
using System.Reflection;

using HarmonyLib;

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

            // Неверховые животные всегда получают ванильный урон.
            if (!victim.IsHuman && !victim.IsMount)
                return false;

            Agent target = victim;

            // Ванхит применяется только к верховым животным
            // с текущим вражеским всадником.
            // Любая лошадь без всадника получает ванильный урон.

            if (victim.IsMount)
            {
                Agent rider = victim.RiderAgent;

                if (rider == null)
                    return false;

                target = rider;
            }

            Team attackerTeam = attacker.Team;
            Team victimTeam = target.Team;

            if (attackerTeam == null ||
                victimTeam == null)
            {
                return false;
            }

            if (attackerTeam == victimTeam)
                return false;

            return attackerTeam.IsEnemyOf(
                victimTeam);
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
                    blow.InflictedDamage <= 0 ||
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

            // Обычное оружие по-прежнему требует
            // положительного рассчитанного урона.

            if (blow.InflictedDamage > 0)
                return true;

            // Для кулаков и альтернативных атак
            // допускаем нулевой итоговый урон,
            // если игра зарегистрировала реальный
            // удар с положительной силой.
            //
            // Отменённые попадания не усиливаем.

            if (!isAlternativeAttack &&
                !isUnarmedHit)
            {
                return false;
            }

            return blow.BaseMagnitude > 0f &&
                   !float.IsInfinity(
                       blow.BaseMagnitude);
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
                return;

            if (!IsValidWeaponHit(
                __instance,
                attacker,
                b,
                collisionData))
            {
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
            // здоровью противника.

            int requiredDamage =
                (int)Math.Ceiling(health);

            if (b.InflictedDamage >= requiredDamage)
                return;

            int additionalDamage =
                requiredDamage - b.InflictedDamage;

            b.InflictedDamage = requiredDamage;

            // Согласовываем боевой журнал.

            combatLogData.ModifiedDamage +=
                additionalDamage;

            // Тип атаки и тип урона не меняем.
            // Игра самостоятельно определяет
            // смерть или оглушение противника.
        }
    }
}