using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Settings;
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
            MethodInfo original = AccessTools.DeclaredMethod(
                typeof(Mission),
                "RegisterBlow",
                new Type[]
                {
                    typeof(Agent),
                    typeof(Agent),
                    typeof(WeakGameEntity),
                    typeof(Blow),
                    typeof(AttackCollisionData).MakeByRefType(),
                    typeof(MissionWeapon).MakeByRefType(),
                    typeof(CombatLogData).MakeByRefType()
                });

            if (original == null)
            {
                throw new MissingMethodException(
                    typeof(Mission).FullName,
                    "RegisterBlow");
            }

            MethodInfo prefix = AccessTools.DeclaredMethod(
                typeof(BattleOneHitKillPatch),
                nameof(RegisterBlowPrefix));

            if (prefix == null)
            {
                throw new MissingMethodException(
                    typeof(BattleOneHitKillPatch).FullName,
                    nameof(RegisterBlowPrefix));
            }

            harmony.Patch(
                original,
                prefix: new HarmonyMethod(prefix));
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
        // ПРОВЕРКА ВРАЖЕСКОЙ ЦЕЛИ
        // ==========================================

        private static bool IsEnemyTarget(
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

            if (!victim.IsHuman &&
                !victim.IsMount)
            {
                return false;
            }

            if (victim.CurrentMortalityState !=
                Agent.MortalityState.Mortal)
            {
                return false;
            }

            Agent target = victim;

            // Для верхового животного определяем
            // принадлежность по его всаднику.

            if (victim.IsMount)
            {
                Agent rider = victim.RiderAgent;

                if (rider != null)
                {
                    target = rider;
                }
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

        private static bool IsPersonalWeapon(Blow blow)
        {
            if (!blow.WeaponRecord.HasWeapon())
                return false;

            WeaponClass weaponClass =
                blow.WeaponRecord.WeaponClass;

            switch (weaponClass)
            {
                case WeaponClass.Undefined:
                case WeaponClass.SmallShield:
                case WeaponClass.LargeShield:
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
        // ПРОВЕРКА ИСТОЧНИКА СНАРЯДА
        // ==========================================

        private static bool IsPersonalMissile(
            Mission mission,
            Agent attacker,
            int missileIndex)
        {
            if (missileIndex < 0)
                return false;

            // Используем штатный список снарядов.
            // Нам не нужно обращаться к приватному
            // словарю движка через Reflection.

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

                // Осадные орудия и корабельные баллисты
                // передают объект, который снаряд
                // должен игнорировать после выстрела.
                //
                // Обычное ручное оружие передаёт null.

                if (missile.MissionObjectToIgnore != null)
                    return false;

                return true;
            }

            // Если источник неизвестен,
            // сохраняем ванильный урон.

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
            // Усиливаем только реально рассчитанный
            // положительный урон.

            if (!blow.DamageCalculated ||
                blow.InflictedDamage <= 0)
            {
                return false;
            }

            // Только попадания по живым агентам,
            // а не по воротам, кораблям и объектам.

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

            // Не усиливаем удары ногами,
            // щитами и альтернативные атаки.

            if (collisionData.IsAlternativeAttack)
                return false;

            // Не вмешиваемся в повреждение щитов
            // и блокирование метательных снарядов.

            if (collisionData.AttackBlockedWithShield ||
                collisionData.CollidedWithShieldOnBack ||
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

            if (!IsPersonalWeapon(blow))
                return false;

            // Для стрелкового и метательного оружия
            // дополнительно исключаем снаряды
            // осадных и корабельных орудий.

            if (collisionData.IsMissile)
            {
                return IsPersonalMissile(
                    mission,
                    attacker,
                    collisionData
                        .AffectorWeaponSlotOrMissileIndex);
            }

            // Для ближнего боя требуется
            // успешное попадание по агенту.

            return collisionResult ==
                   CombatCollisionResult.StrikeAgent;
        }

        // ==========================================
        // УБИЙСТВО С ОДНОГО УДАРА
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

            if (!IsEnemyTarget(attacker, victim))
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

            // Достаточно нанести урон,
            // соответствующий оставшемуся здоровью.
            //
            // Не используем огромные множители.

            int requiredDamage =
                (int)Math.Ceiling(health);

            if (b.InflictedDamage >= requiredDamage)
                return;

            int additionalDamage =
                requiredDamage - b.InflictedDamage;

            b.InflictedDamage = requiredDamage;

            // Согласовываем боевой журнал
            // с фактически увеличенным уроном.
            //
            // Ванильный RegisterBlow самостоятельно
            // определит смертельность попадания.

            combatLogData.ModifiedDamage +=
                additionalDamage;

            // Оригинальный метод продолжает работу.
            //
            // Не вызываем Agent.Die().
            // Не изменяем здоровье напрямую.
            // Не меняем тип оружия и тип урона.
            // Не изменяем урон по объектам и щитам.
        }
    }
}