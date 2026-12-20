using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleBlockPenetrationPatch
    {
        public const string SettingKey =
            CheatKeys.PlayerCrushThrough;

        private static AccessTools.StructFieldRef<
            AttackCollisionData, bool> _backShieldFlag;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo defendMethod = RequireMethod(
                typeof(MissionCombatMechanicsHelper),
                "GetDefendCollisionResults");

            MethodInfo meleeMethod = RequireMethod(
                typeof(Mission),
                "MeleeHitCallback");

            MethodInfo missileMethod = RequireMethod(
                typeof(Mission),
                "MissileHitCallback");

            MethodBody missileBody =
                missileMethod.GetMethodBody();

            if (missileBody == null ||
                missileBody.LocalVariables.Count < 2 ||
                missileBody.LocalVariables[1].LocalType !=
                    typeof(Mission.Missile))
            {
                throw new InvalidOperationException(
                    "MissileHitCallback local variables mismatch.");
            }

            // Проверяем существование поля щита на спине.

            FieldInfo backShieldField = AccessTools.DeclaredField(
                typeof(AttackCollisionData),
                "_collidedWithShieldOnBack");

            if (backShieldField == null ||
                backShieldField.FieldType != typeof(bool) ||
                backShieldField.IsStatic ||
                backShieldField.IsInitOnly)
            {
                throw new InvalidOperationException(
                    "Back shield field mismatch.");
            }

            // Создаём типизированный доступ к полю структуры.
            // Reflection при каждом попадании не используется.

            _backShieldFlag =
                AccessTools.StructFieldRefAccess<
                    AttackCollisionData, bool>(
                        backShieldField);

            // Штатное пробитие активного блока.

            harmony.Patch(
                defendMethod,
                postfix: GetPatch(
                    nameof(DefendCollisionPostfix)));

            // Попадание оружием в щит на спине.

            harmony.Patch(
                meleeMethod,
                prefix: GetPatch(
                    nameof(BackShieldPrefix)),
                finalizer: GetPatch(
                    nameof(BackShieldFinalizer)));

            // Стрелковое и метательное оружие.

            harmony.Patch(
                missileMethod,
                prefix: GetPatch(
                    nameof(BackShieldPrefix)),
                transpiler: GetPatch(
                    nameof(MissileHitTranspiler)),
                finalizer: GetPatch(
                    nameof(BackShieldFinalizer)));
        }

        // ==========================================
        // ПРОВЕРКА АТАКУЮЩЕГО И ЦЕЛИ
        // ==========================================

        private static bool CanPenetrate(
            Agent attacker,
            Agent victim)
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

            if (attacker == victim)
                return false;

            if (attacker.Mission != mission ||
                victim.Mission != mission)
            {
                return false;
            }

            if (!attacker.IsHuman ||
                !victim.IsHuman ||
                !victim.IsActive())
            {
                return false;
            }

            Hero player = Hero.MainHero;

            if (player == null ||
                attacker.Character != player.CharacterObject)
            {
                return false;
            }

            if (!attacker.IsEnemyOf(victim))
                return false;

            return true;
        }

        // ==========================================
        // ПРОБИТИЕ БЛОКА В БЛИЖНЕМ БОЮ
        // ==========================================

        private static void DefendCollisionPostfix(
            Agent attackerAgent,
            Agent defenderAgent,
            CombatCollisionResult collisionResult,
            int attackerWeaponSlotIndex,
            bool isAlternativeAttack,
            ref float attackerStunPeriod,
            ref bool crushedThrough,
            ref bool chamber)
        {
            if (!CanPenetrate(
                attackerAgent,
                defenderAgent))
            {
                return;
            }

            if (isAlternativeAttack ||
                attackerWeaponSlotIndex < 0)
            {
                return;
            }

            if (collisionResult !=
                    CombatCollisionResult.Blocked &&
                collisionResult !=
                    CombatCollisionResult.Parried &&
                collisionResult !=
                    CombatCollisionResult.ChamberBlocked)
            {
                return;
            }

            // Используем штатное пробитие блока.

            crushedThrough = true;

            chamber = false;

            attackerStunPeriod = 0f;
        }

        // ==========================================
        // ПРОВЕРКА ОРУЖИЯ БЛИЖНЕГО БОЯ
        // ==========================================

        private static bool IsPersonalMeleeWeapon(
            Agent attacker,
            int weaponSlot)
        {
            if (attacker == null)
                return false;

            if (weaponSlot < 0 ||
                weaponSlot >=
                    (int)EquipmentIndex.NumAllWeaponSlots)
            {
                return false;
            }

            MissionWeapon weapon =
                attacker.Equipment[weaponSlot];

            if (weapon.IsEmpty)
                return false;

            WeaponComponentData usage =
                weapon.CurrentUsageItem;

            if (usage == null)
                return false;

            switch (usage.WeaponClass)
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
        // ПРОВЕРКА ЛИЧНОГО СНАРЯДА ГГ
        // ==========================================

        private static bool IsPersonalMissile(
            Mission.Missile missile,
            Agent attacker)
        {
            if (missile == null ||
                attacker == null)
            {
                return false;
            }

            if (missile.ShooterAgent != attacker)
                return false;

            // Исключаем осадные и корабельные орудия.

            if (missile.MissionObjectToIgnore != null)
                return false;

            MissionWeapon weapon = missile.Weapon;

            if (weapon.IsEmpty)
                return false;

            WeaponComponentData usage =
                weapon.CurrentUsageItem;

            if (usage == null)
                return false;

            switch (usage.WeaponClass)
            {
                case WeaponClass.Arrow:
                case WeaponClass.Bolt:
                case WeaponClass.Javelin:
                case WeaponClass.ThrowingAxe:
                case WeaponClass.ThrowingKnife:
                case WeaponClass.Stone:
                case WeaponClass.SlingStone:

                    return true;

                default:

                    return false;
            }
        }

        private static bool IsPersonalMissile(
            Agent attacker,
            int missileIndex)
        {
            Mission mission = Mission.Current;

            if (mission == null ||
                missileIndex < 0)
            {
                return false;
            }

            foreach (Mission.Missile missile
                     in mission.MissilesList)
            {
                if (missile == null ||
                    missile.Index != missileIndex)
                {
                    continue;
                }

                return IsPersonalMissile(
                    missile,
                    attacker);
            }

            return false;
        }

        // ==========================================
        // ПРОБИТИЕ ЩИТА НА СПИНЕ
        // ==========================================

        private static void BackShieldPrefix(
            Mission __instance,
            Agent attacker,
            Agent victim,
            ref AttackCollisionData collisionData,
            out bool __state)
        {
            __state = false;

            // Быстрая проверка.
            // Обычные попадания не изменяем.

            if (!collisionData.CollidedWithShieldOnBack)
                return;

            if (__instance == null ||
                __instance != Mission.Current)
            {
                return;
            }

            if (!CanPenetrate(attacker, victim))
                return;

            if (!collisionData.IsColliderAgent)
                return;

            // Активные щиты и блоки обрабатываются
            // существующими патчами.

            if (collisionData.AttackBlockedWithShield ||
                collisionData.MissileBlockedWithWeapon)
            {
                return;
            }

            // Не вмешиваемся в падения, столкновения
            // с лошадьми, удары ногами и щитами.

            if (collisionData.IsFallDamage ||
                collisionData.IsHorseCharge ||
                collisionData.IsAlternativeAttack)
            {
                return;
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
                return;
            }

            int weaponIndex =
                collisionData
                    .AffectorWeaponSlotOrMissileIndex;

            if (collisionData.IsMissile)
            {
                if (!IsPersonalMissile(
                    attacker,
                    weaponIndex))
                {
                    return;
                }
            }
            else
            {
                if (collisionResult !=
                    CombatCollisionResult.StrikeAgent)
                {
                    return;
                }

                if (!IsPersonalMeleeWeapon(
                    attacker,
                    weaponIndex))
                {
                    return;
                }
            }

            // Временно исключаем защиту щита на спине.
            //
            // Игра самостоятельно рассчитает:
            // - базовый урон;
            // - защиту брони;
            // - бонусы оружия;
            // - перки;
            // - скрытую атаку;
            // - реакцию противника.
            //
            // Ванхит и рассечение смогут обработать
            // это попадание как обычный удар.

            _backShieldFlag(ref collisionData) = false;

            __state = true;
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ ПРИЗНАКА СТОЛКНОВЕНИЯ
        // ==========================================

        private static void BackShieldFinalizer(
            ref AttackCollisionData collisionData,
            bool __state)
        {
            if (!__state)
                return;

            // Восстанавливаем только исходный флаг.
            //
            // Рассчитанный урон, здоровье противника
            // и остальные результаты не изменяем.
            //
            // Finalizer выполняется также при исключении.

            _backShieldFlag(ref collisionData) = true;
        }

        // ==========================================
        // ПРОБИТИЕ АКТИВНОГО ЩИТА СНАРЯДОМ
        // ==========================================

        private static bool ResolveShieldPenetration(
            bool vanillaResult,
            Mission.Missile missile,
            Agent attacker,
            Agent victim)
        {
            if (vanillaResult)
                return true;

            if (!CanPenetrate(attacker, victim))
                return false;

            if (!IsPersonalMissile(missile, attacker))
                return false;

            // Урон щиту уже рассчитан оригинальным
            // игровым методом.
            //
            // Разрешаем дальнейший полёт снаряда.

            return true;
        }

        // ==========================================
        // ПРОБИТИЕ БЛОКА СНАРЯДА ОРУЖИЕМ
        // ==========================================

        private static Mission.MissileCollisionReaction
            ResolveWeaponPenetration(
                Mission.MissileCollisionReaction
                    vanillaReaction,
                Mission.Missile missile,
                Agent attacker,
                Agent victim)
        {
            if (!CanPenetrate(attacker, victim))
                return vanillaReaction;

            if (!IsPersonalMissile(missile, attacker))
                return vanillaReaction;

            return Mission.MissileCollisionReaction
                .PassThrough;
        }

        // ==========================================
        // ТОЧЕЧНОЕ ИЗМЕНЕНИЕ IL
        // ==========================================

        private static IEnumerable<CodeInstruction>
            MissileHitTranspiler(
                IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes =
                new List<CodeInstruction>(instructions);

            MethodInfo shieldReplacement = RequireMethod(
                typeof(BattleBlockPenetrationPatch),
                nameof(ResolveShieldPenetration));

            MethodInfo weaponReplacement = RequireMethod(
                typeof(BattleBlockPenetrationPatch),
                nameof(ResolveWeaponPenetration));

            int shieldIndex = -1;
            int weaponIndex = -1;

            int shieldMatches = 0;
            int weaponMatches = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                // ==================================
                // ВАНИЛЬНОЕ УСЛОВИЕ ПРОБИТИЯ ЩИТА
                // ==================================

                if (i + 5 < codes.Count &&
                    IsCallNamed(
                        codes[i],
                        "ShouldMissilePassThroughAfterShieldBreak"))
                {
                    bool validPattern =
                        IsFalseBranch(codes[i + 1]) &&
                        codes[i + 2].opcode ==
                            OpCodes.Ldc_I4_1 &&
                        IsLocalStore(codes[i + 3]) &&
                        IsLocalLoad(codes[i + 4]) &&
                        IsFalseBranch(codes[i + 5]) &&
                        Equals(
                            codes[i + 3].operand,
                            codes[i + 4].operand);

                    if (validPattern)
                    {
                        shieldIndex = i + 4;

                        shieldMatches++;
                    }
                }

                // ==================================
                // БЛОК СНАРЯДА ОРУЖИЕМ
                // ==================================

                if (i + 19 < codes.Count &&
                    IsCallNamed(
                        codes[i],
                        "get_MissileBlockedWithWeapon"))
                {
                    bool validPattern =
                        IsFalseBranch(codes[i + 1]) &&
                        IsCallNamed(
                            codes[i + 14],
                            "GetAttackCollisionResults") &&
                        codes[i + 15].opcode ==
                            OpCodes.Pop &&
                        codes[i + 16].opcode ==
                            OpCodes.Ldc_I4_2 &&
                        IsLocalStore(codes[i + 17]);

                    if (validPattern)
                    {
                        weaponIndex = i + 16;

                        weaponMatches++;
                    }
                }
            }

            // Защита от изменений IL после
            // обновления игры.

            if (shieldMatches != 1 ||
                weaponMatches != 1 ||
                shieldIndex >= weaponIndex)
            {
                throw new InvalidOperationException(
                    "Block penetration IL mismatch. " +
                    "Shield matches: " + shieldMatches +
                    ", weapon matches: " + weaponMatches);
            }

            InsertPenetrationCall(
                codes,
                weaponIndex,
                weaponReplacement);

            InsertPenetrationCall(
                codes,
                shieldIndex,
                shieldReplacement);

            return codes;
        }

        // ==========================================
        // ВСТАВКА ВЫЗОВА В IL
        // ==========================================

        private static void InsertPenetrationCall(
            List<CodeInstruction> codes,
            int index,
            MethodInfo replacement)
        {
            codes.InsertRange(
                index + 1,
                new[]
                {
                    new CodeInstruction(
                        OpCodes.Ldloc_1),

                    new CodeInstruction(
                        OpCodes.Ldarg_S,
                        (byte)10),

                    new CodeInstruction(
                        OpCodes.Ldarg_S,
                        (byte)11),

                    new CodeInstruction(
                        OpCodes.Call,
                        replacement)
                });
        }

        // ==========================================
        // СЛУЖЕБНЫЕ МЕТОДЫ
        // ==========================================

        private static bool IsCallNamed(
            CodeInstruction instruction,
            string methodName)
        {
            if (instruction.opcode != OpCodes.Call &&
                instruction.opcode != OpCodes.Callvirt)
            {
                return false;
            }

            MethodInfo method =
                instruction.operand as MethodInfo;

            return method != null &&
                   method.Name == methodName;
        }

        private static bool IsFalseBranch(
            CodeInstruction instruction)
        {
            return instruction.opcode ==
                       OpCodes.Brfalse ||
                   instruction.opcode ==
                       OpCodes.Brfalse_S;
        }

        private static bool IsLocalStore(
            CodeInstruction instruction)
        {
            return instruction.opcode ==
                       OpCodes.Stloc ||
                   instruction.opcode ==
                       OpCodes.Stloc_S;
        }

        private static bool IsLocalLoad(
            CodeInstruction instruction)
        {
            return instruction.opcode ==
                       OpCodes.Ldloc ||
                   instruction.opcode ==
                       OpCodes.Ldloc_S;
        }

        private static MethodInfo RequireMethod(
            Type type,
            string name)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(type, name);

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
            return new HarmonyMethod(
                RequireMethod(
                    typeof(BattleBlockPenetrationPatch),
                    name));
        }
    }
}