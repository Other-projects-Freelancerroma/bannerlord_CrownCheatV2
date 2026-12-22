using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using CrownCheatV2.Settings;

using HarmonyLib;

using NavalDLC.GameComponents;
using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.Objects;
using NavalDLC.Missions.Objects.UsableMachines;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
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

        [ThreadStatic]
        private static HitContext _currentHit;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(
            Harmony harmony)
        {
            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipBallista),
                    "ShootProjectileAux"),
                postfix: CreatePatch(
                    typeof(NavalShipWeaponOneHitPatch),
                    nameof(ProjectilePostfix)));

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
        // ПРОВЕРКА МОРСКОГО СРАЖЕНИЯ
        // ==========================================

        private static bool IsNavalBattle()
        {
            if (Campaign.Current == null)
                return false;

            if (GameNetwork.IsSessionActive ||
                GameNetwork.IsClientOrReplay)
            {
                return false;
            }

            Mission mission =
                Mission.Current;

            if (mission == null ||
                mission.IsMissionEnding ||
                !mission.IsDeploymentFinished)
            {
                return false;
            }

            MobileParty mainParty =
                MobileParty.MainParty;

            return mainParty != null &&
                   mainParty.MapEvent != null &&
                   mainParty.MapEvent.IsNavalMapEvent;
        }

        // ==========================================
        // ПРОВЕРКА ПРИНАДЛЕЖНОСТИ КОРАБЛЯ
        // ==========================================

        private static bool IsPersonalShip(
            MissionShip missionShip)
        {
            if (missionShip == null)
                return false;

            MobileParty mainParty =
                MobileParty.MainParty;

            if (mainParty == null)
                return false;

            Ship ship =
                missionShip.ShipOrigin as Ship;

            return ship != null &&
                   ship.Owner == mainParty.Party;
        }

        // ==========================================
        // РЕГИСТРАЦИЯ ВЫСТРЕЛА ГГ
        // ==========================================

        private static void ProjectilePostfix(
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

            // Исключаем устаревшие данные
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

            if (!IsNavalBattle())
                return;

            Agent shooter =
                __result.ShooterAgent;

            if (shooter == null ||
                !ReferenceEquals(
                    shooter,
                    Agent.Main))
            {
                return;
            }

            if (!IsPersonalShip(____ship))
                return;

            // Не проверяем положение игрока
            // за штурвалом: ГГ в этот момент
            // непосредственно управляет орудием.

            ConcurrentDictionary<int, ShotRecord> records =
                Shots.GetOrCreateValue(logic);

            records[__result.Index] =
                new ShotRecord
                {
                    Shooter = shooter,
                    SourceShip = ____ship
                };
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

            if (!IsNavalBattle())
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

            // Используем штатную проверку
            // снаряда корабельного орудия.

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

            if (!IsPersonalShip(
                    record.SourceShip))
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

            // Урон от тарана обрабатывается
            // отдельным независимым читом.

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

            // Увеличиваем итоговый урон
            // до оставшейся прочности корпуса.
            //
            // Потопление и прочие события
            // обрабатываются штатной логикой.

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