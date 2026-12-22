using System;

using CrownCheatV2.Settings;

using HarmonyLib;

using NavalDLC.GameComponents;
using NavalDLC.Missions.Objects;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.MountAndBlade;

using static CrownCheatV2.Core.HarmonyPatchHelper;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalShipRamOneHitPatch
    {
        public const string SettingKey =
            CheatKeys.NavalShipRamOneHit;

        // ==========================================
        // КОНТЕКСТ ТАРАНА
        // ==========================================

        private sealed class RamContext
        {
            public Ship Attacker;
            public Ship Target;
        }

        [ThreadStatic]
        private static RamContext _currentRam;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(
            Harmony harmony)
        {
            harmony.Patch(
                RequireNamedMethod(
                    typeof(MissionShip),
                    "DealCollisionDamage"),
                prefix: CreatePatch(
                    typeof(NavalShipRamOneHitPatch),
                    nameof(CollisionPrefix)),
                finalizer: CreatePatch(
                    typeof(NavalShipRamOneHitPatch),
                    nameof(CollisionFinalizer)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(NavalDLCCampaignShipDamageModel),
                    "GetShipDamage"),
                postfix: CreatePatch(
                    typeof(NavalShipRamOneHitPatch),
                    nameof(ShipDamagePostfix)));
        }

        // ==========================================
        // ПРОВЕРКА ПРИМЕНИМОСТИ ЧИТА
        // ==========================================

        private static bool CanApply(
            MissionShip attacker,
            MissionShip target)
        {
            if (!CheatSettings.Get(SettingKey))
                return false;

            if (attacker == null ||
                target == null ||
                ReferenceEquals(attacker, target))
            {
                return false;
            }

            if (Campaign.Current == null)
                return false;

            if (GameNetwork.IsSessionActive ||
                GameNetwork.IsClientOrReplay)
            {
                return false;
            }

            Mission mission = Mission.Current;

            if (mission == null ||
                mission.IsMissionEnding ||
                !mission.IsDeploymentFinished)
            {
                return false;
            }

            MobileParty mainParty =
                MobileParty.MainParty;

            if (mainParty == null ||
                mainParty.MapEvent == null ||
                !mainParty.MapEvent.IsNavalMapEvent)
            {
                return false;
            }

            // Проверяем непосредственное
            // управление кораблём игроком.

            if (!attacker.IsPlayerControlled ||
                !ReferenceEquals(
                    attacker.ShipsLogic?.PlayerControlledShip,
                    attacker))
            {
                return false;
            }

            if (attacker.IsSinking ||
                attacker.BeingAbandoned ||
                target.IsSinking)
            {
                return false;
            }

            // Проверяем принадлежность корабля
            // именно личному отряду игрока.

            Ship campaignShip =
                attacker.ShipOrigin as Ship;

            if (campaignShip == null ||
                campaignShip.Owner != mainParty.Party)
            {
                return false;
            }

            // Исключаем союзников и нейтральные цели.

            if (attacker.Team == null ||
                target.Team == null)
            {
                return false;
            }

            return attacker.Team.IsEnemyOf(
                target.Team);
        }

        // ==========================================
        // ОПРЕДЕЛЕНИЕ НАСТОЯЩЕГО ТАРАНА
        // ==========================================

        private static void CollisionPrefix(
            MissionShip __instance,
            MissionShip hitterShip,
            bool isRamDamage,
            float damage,
            out RamContext __state)
        {
            // Сохраняем предыдущий контекст,
            // чтобы корректно обрабатывать
            // вложенные вызовы.

            __state = _currentRam;

            _currentRam = null;

            // Обычные столкновения не изменяем.

            if (!isRamDamage ||
                damage <= 0f ||
                float.IsNaN(damage) ||
                float.IsInfinity(damage))
            {
                return;
            }

            if (!CanApply(
                    hitterShip,
                    __instance))
            {
                return;
            }

            Ship attacker =
                hitterShip.ShipOrigin as Ship;

            Ship target =
                __instance.ShipOrigin as Ship;

            if (attacker == null ||
                target == null)
            {
                return;
            }

            _currentRam = new RamContext
            {
                Attacker = attacker,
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
            RamContext context =
                _currentRam;

            if (context == null)
                return;

            if (!CheatSettings.Get(SettingKey))
                return;

            if (!ReferenceEquals(
                    context.Target,
                    ship) ||
                !ReferenceEquals(
                    context.Attacker,
                    rammingShip))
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

            // Увеличиваем итоговый урон до
            // оставшейся прочности корпуса.
            //
            // Штатные механизмы повреждения,
            // потопления и игровые события
            // продолжают работать самостоятельно.

            __result = Math.Max(
                __result,
                hitPoints);
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ КОНТЕКСТА
        // ==========================================

        private static Exception CollisionFinalizer(
            Exception __exception,
            RamContext __state)
        {
            _currentRam = __state;

            return __exception;
        }
    }
}