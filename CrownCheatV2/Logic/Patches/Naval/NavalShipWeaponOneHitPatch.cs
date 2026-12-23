using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using CrownCheatV2.Settings;

using HarmonyLib;

using NavalDLC.GameComponents;
using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.Objects;
using NavalDLC.Missions.Objects.UsableMachines;

using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.MountAndBlade;

using static CrownCheatV2.Core.HarmonyPatchHelper;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalShipWeaponOneHitPatch
    {
        public const string SettingKey =
            CheatKeys.NavalShipWeaponOneHit;

        // ==========================================
        // ДАННЫЕ ВЫСТРЕЛА
        // ==========================================

        private sealed class ShotRecord
        {
            public Agent Shooter;

            public MissionShip SourceShip;
        }

        private sealed class HitContext
        {
            public Ship Target;
        }

        private static readonly
            ConditionalWeakTable<
                NavalShipsLogic,
                ConcurrentDictionary<int, ShotRecord>>
                    Shots =
                        new ConditionalWeakTable<
                            NavalShipsLogic,
                            ConcurrentDictionary<int, ShotRecord>>();

        private static readonly
            ConditionalWeakTable<ShipBallista, MissionShip>
                PendingShots =
                    new ConditionalWeakTable<
                        ShipBallista,
                        MissionShip>();

        [ThreadStatic]
        private static MissionShip _helmRequestShip;

        [ThreadStatic]
        private static HitContext _currentHit;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(
            Harmony harmony)
        {
            harmony.Patch(
                RequireMethod(
                    typeof(MissionShip),
                    "ShootBallista"),
                prefix: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(HelmShootPrefix)),
                finalizer: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(HelmShootFinalizer)));

            harmony.Patch(
                RequireMethod(
                    typeof(RangedSiegeWeapon),
                    "Shoot"),
                postfix: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(ShootPostfix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipBallista),
                    "ShootProjectileAux"),
                postfix: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(ProjectilePostfix)));

            harmony.Patch(
                RequireMethod(
                    typeof(RangedSiegeWeapon),
                    "ShootProjectile"),
                finalizer: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(ProjectileFinalizer)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(NavalShipsLogic),
                    "OnMissileRemoved"),
                postfix: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(MissileRemovedPostfix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(MissionShip),
                    "OnHit"),
                prefix: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(ShipHitPrefix)),
                finalizer: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(ShipHitFinalizer)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(NavalDLCCampaignShipDamageModel),
                    "GetShipDamage"),
                postfix: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(ShipDamagePostfix)));
        }

        // ==========================================
        // ЛИЧНЫЙ ВЫСТРЕЛ СО ШТУРВАЛА
        // ==========================================

        private static void HelmShootPrefix(
            MissionShip __instance,
            out MissionShip __state)
        {
            __state = _helmRequestShip;

            _helmRequestShip =
                NavalPlayerControl.IsHeroAtHelm(__instance)
                    ? __instance
                    : null;
        }

        private static Exception HelmShootFinalizer(
            Exception __exception,
            MissionShip __state)
        {
            _helmRequestShip = __state;

            return __exception;
        }

        // ==========================================
        // РЕГИСТРАЦИЯ УСПЕШНОГО НАЧАЛА ВЫСТРЕЛА
        // ==========================================

        private static void ShootPostfix(
            RangedSiegeWeapon __instance,
            bool __result)
        {
            if (!__result)
                return;

            ShipBallista weapon =
                __instance as ShipBallista;

            if (weapon == null)
                return;

            // Каждый успешно начатый выстрел
            // заменяет сведения о предыдущем.

            PendingShots.Remove(weapon);

            if (!NavalPlayerControl.IsNavalBattle())
                return;

            Agent player =
                NavalPlayerControl.GetPlayerHero();

            if (player == null)
                return;

            bool directUse =
                ReferenceEquals(
                    weapon.PilotAgent,
                    player);

            // Выстрел со штурвала должен быть
            // инициирован штатной командой игрока.
            //
            // Обычные запросы выстрела экипажа
            // не создают данный контекст.

            bool helmUse =
                _helmRequestShip != null &&
                ReferenceEquals(
                    _helmRequestShip.ShipSiegeWeapon,
                    weapon);

            if (!directUse && !helmUse)
                return;

            MissionShip sourceShip =
                helmUse
                    ? _helmRequestShip
                    : NavalPlayerControl.FindWeaponShip(weapon);

            if (!NavalPlayerControl
                    .IsPersonalShip(sourceShip))
            {
                return;
            }

            if (sourceShip.IsSinking ||
                sourceShip.BeingAbandoned)
            {
                return;
            }

            PendingShots.Add(
                weapon,
                sourceShip);
        }

        // ==========================================
        // РЕГИСТРАЦИЯ ВЫПУЩЕННОГО СНАРЯДА
        // ==========================================

        private static void ProjectilePostfix(
            ShipBallista __instance,
            Mission.Missile __result,
            MissionShip ____ship)
        {
            if (__result == null ||
                ____ship == null)
            {
                return;
            }

            NavalShipsLogic logic =
                ____ship.ShipsLogic;

            if (logic == null)
                return;

            // Исключаем устаревшие сведения
            // при повторном использовании индекса.

            if (Shots.TryGetValue(
                    logic,
                    out ConcurrentDictionary<int, ShotRecord>
                        existingShots))
            {
                existingShots.TryRemove(
                    __result.Index,
                    out _);
            }

            if (!NavalPlayerControl.IsNavalBattle())
                return;

            if (!PendingShots.TryGetValue(
                    __instance,
                    out MissionShip sourceShip))
            {
                return;
            }

            if (!ReferenceEquals(
                    sourceShip,
                    ____ship))
            {
                return;
            }

            if (!NavalPlayerControl
                    .IsPersonalShip(sourceShip))
            {
                return;
            }

            // Авторство личного выстрела уже
            // определено при его успешном начале.
            //
            // Здесь сохраняем штатного автора
            // снаряда для последующей проверки
            // игрового события попадания.

            Agent shooter =
                __result.ShooterAgent;

            if (shooter == null)
                return;

            ConcurrentDictionary<int, ShotRecord>
                records =
                    Shots.GetOrCreateValue(logic);

            records[__result.Index] =
                new ShotRecord
                {
                    Shooter = shooter,
                    SourceShip = sourceShip
                };
        }

        // ==========================================
        // ЗАВЕРШЕНИЕ ВЫСТРЕЛА
        // ==========================================

        private static Exception ProjectileFinalizer(
            RangedSiegeWeapon __instance,
            Exception __exception)
        {
            ShipBallista weapon =
                __instance as ShipBallista;

            if (weapon != null)
            {
                PendingShots.Remove(weapon);
            }

            return __exception;
        }

        // ==========================================
        // УДАЛЕНИЕ ДАННЫХ СНАРЯДА
        // ==========================================

        private static void MissileRemovedPostfix(
            NavalShipsLogic __instance,
            int __0)
        {
            if (Shots.TryGetValue(
                    __instance,
                    out ConcurrentDictionary<int, ShotRecord>
                        records))
            {
                records.TryRemove(
                    __0,
                    out _);
            }
        }

        // ==========================================
        // ПРОВЕРКА ПОПАДАНИЯ
        // ==========================================

        private static void ShipHitPrefix(
            MissionShip __instance,
            Agent attackerAgent,
            int affectorWeaponSlotOrMissileIndex,
            out HitContext __state)
        {
            __state = _currentHit;

            _currentHit = null;

            if (!CheatSettings.Get(SettingKey))
                return;

            if (!NavalPlayerControl.IsNavalBattle())
                return;

            if (__instance == null ||
                __instance.IsSinking ||
                attackerAgent == null)
            {
                return;
            }

            NavalShipsLogic logic =
                __instance.ShipsLogic;

            if (logic == null)
                return;

            int missileIndex =
                affectorWeaponSlotOrMissileIndex;

            if (!logic.IsMissileFromShipSiegeEngine(
                    missileIndex))
            {
                return;
            }

            if (!Shots.TryGetValue(
                    logic,
                    out ConcurrentDictionary<int, ShotRecord>
                        records))
            {
                return;
            }

            if (!records.TryGetValue(
                    missileIndex,
                    out ShotRecord record))
            {
                return;
            }

            if (!ReferenceEquals(
                    record.Shooter,
                    attackerAgent))
            {
                return;
            }

            if (ReferenceEquals(
                    record.SourceShip,
                    __instance))
            {
                return;
            }

            if (!NavalPlayerControl
                    .IsPersonalShip(record.SourceShip))
            {
                return;
            }

            if (attackerAgent.Team == null ||
                __instance.Team == null)
            {
                return;
            }

            if (!attackerAgent.Team.IsEnemyOf(
                    __instance.Team))
            {
                return;
            }

            Ship target =
                __instance.ShipOrigin as Ship;

            if (target == null)
                return;

            _currentHit =
                new HitContext
                {
                    Target = target
                };
        }

        // ==========================================
        // СМЕРТЕЛЬНЫЙ УРОН КОРПУСУ
        // ==========================================

        private static void ShipDamagePostfix(
            Ship ship,
            Ship rammingShip,
            ref float __result)
        {
            HitContext context =
                _currentHit;

            if (context == null)
                return;

            if (!CheatSettings.Get(SettingKey))
                return;

            // Таран обрабатывается отдельно.

            if (rammingShip != null)
                return;

            if (!ReferenceEquals(
                    context.Target,
                    ship))
            {
                return;
            }

            if (__result <= 0f ||
                float.IsNaN(__result) ||
                float.IsInfinity(__result))
            {
                return;
            }

            float hitPoints =
                ship.HitPoints;

            if (hitPoints <= 0f ||
                float.IsNaN(hitPoints) ||
                float.IsInfinity(hitPoints))
            {
                return;
            }

            // Сохраняем ванильный механизм
            // нанесения урона и потопления.

            __result = Math.Max(
                __result,
                hitPoints);

            _currentHit = null;
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ КОНТЕКСТА
        // ==========================================

        private static Exception ShipHitFinalizer(
            Exception __exception,
            HitContext __state)
        {
            _currentHit = __state;

            return __exception;
        }
    }
}