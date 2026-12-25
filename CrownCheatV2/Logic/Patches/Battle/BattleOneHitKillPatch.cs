using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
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

            // Вьючное животное может не иметь признака
            // IsMount, если на него нельзя сесть.
            // Для таких животных ванхит ГГ допустим только
            // при подтверждённой принадлежности к противнику.
            if (!victim.IsHuman && !victim.IsMount)
            {
                return BattlePartyProtectionBehavior
                           .IsPlayerHero(attacker) &&
                       IsPackAnimal(victim) &&
                       victim.RiderAgent == null &&
                       IsFreeMountTarget(attacker, victim);
            }

            Agent target = victim;

            // Принадлежность верхового животного
            // определяем по его всаднику.

            if (victim.IsMount)
            {
                Agent rider = victim.RiderAgent;

                if (rider != null)
                {
                    target = rider;
                }
                else if (BattlePartyProtectionBehavior
                    .IsPlayerHero(attacker))
                {
                    // Исключение исключительно для личного
                    // ванхита ГГ: свободные вражеские животные.
                    // Для бойцов отряда оставляем прежнюю
                    // проверку вражеской команды.
                    return IsFreeMountTarget(attacker, victim);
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
        // ПРОВЕРКА ВЬЮЧНОГО ЖИВОТНОГО
        // ==========================================

        private static bool IsPackAnimal(Agent agent)
        {
            if (agent == null || agent.IsHuman ||
                agent.SpawnEquipment == null)
            {
                return false;
            }

            ItemObject animalItem = agent.SpawnEquipment[
                EquipmentIndex.Horse].Item;

            return animalItem != null &&
                   animalItem.HorseComponent != null &&
                   animalItem.HorseComponent.IsPackAnimal;
        }

        // ==========================================
        // ЖИВОТНОЕ БЕЗ ВСАДНИКА — ТОЛЬКО ГГ
        // ==========================================

        private static bool IsFreeMountTarget(
            Agent attacker,
            Agent mount)
        {
            // Собственный скакун и известные животные
            // личного отряда не получают усиленный урон.
            if (mount == attacker.MountAgent ||
                BattlePartyProtectionBehavior.IsPartyMember(mount))
            {
                return false;
            }

            PartyBase playerParty = PartyBase.MainParty;

            if (playerParty != null &&
                mount.Origin != null &&
                mount.Origin.BattleCombatant == playerParty)
            {
                return false;
            }

            Team attackerTeam = attacker.Team;

            if (attackerTeam == null ||
                !attackerTeam.IsValid ||
                attackerTeam.Side == BattleSideEnum.None)
            {
                return false;
            }

            bool wasEnemyMount = false;

            // Если после спешивания команда животного
            // исчезла, используем память о последнем всаднике.
            if (BattlePartyProtectionBehavior.TryGetLastMountRider(
                    mount,
                    out Team riderTeam,
                    out bool wasPlayerHeroMount))
            {
                if (wasPlayerHeroMount ||
                    IsKnownFriendlyCombatTeam(attackerTeam, riderTeam))
                {
                    return false;
                }

                wasEnemyMount =
                    IsKnownEnemyCombatTeam(attackerTeam, riderTeam);
            }

            // Сохраняем ванильный урон по известным
            // дружественным боевым командам.
            if (IsKnownFriendlyCombatTeam(attackerTeam, mount.Team))
                return false;

            // Ванхит только при наличии подтверждённой
            // вражеской принадлежности. Нейтральные животные
            // и животные без известной команды — ванильный урон.
            return wasEnemyMount ||
                   IsKnownEnemyCombatTeam(attackerTeam, mount.Team);
        }

        private static bool IsKnownEnemyCombatTeam(
            Team attackerTeam,
            Team targetTeam)
        {
            return attackerTeam != null &&
                   attackerTeam.IsValid &&
                   attackerTeam.Side != BattleSideEnum.None &&
                   targetTeam != null &&
                   targetTeam.IsValid &&
                   targetTeam.Side != BattleSideEnum.None &&
                   attackerTeam != targetTeam &&
                   attackerTeam.IsEnemyOf(targetTeam);
        }

        private static bool IsKnownFriendlyCombatTeam(
            Team attackerTeam,
            Team targetTeam)
        {
            // Отсутствие команды или нейтральная сторона
            // не подтверждают ни дружбу, ни враждебность.
            if (targetTeam == null ||
                !targetTeam.IsValid ||
                targetTeam.Side == BattleSideEnum.None)
            {
                return false;
            }

            // Если команда ГГ неизвестна, не усиливаем
            // урон по животному известной боевой команды.
            if (attackerTeam == null ||
                !attackerTeam.IsValid)
            {
                return true;
            }

            return attackerTeam == targetTeam ||
                   !attackerTeam.IsEnemyOf(targetTeam);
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