using CrownCheatV2.Settings;
using HarmonyLib;

using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.NavalPhysics;
using NavalDLC.Missions.Objects;
using NavalDLC.Missions.ShipActuators;

using System;
using System.Runtime.CompilerServices;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

using static CrownCheatV2.Core.HarmonyPatchHelper;
using static TaleWorlds.Engine.GameEntityPhysicsExtensions;

using ShipPhysics = NavalDLC.Missions.NavalPhysics.NavalPhysics;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalShipHandlingPatch
    {
        public const string SpeedKey =
            CheatKeys.NavalShipSpeed;

        public const string ManeuverabilityKey =
            CheatKeys.NavalShipManeuverability;

        public const string SailHandlingKey =
            CheatKeys.NavalShipSailHandling;

        private const float MaxExtraAcceleration = 3f;

        private const float MaxExtraAngularAcceleration = 2f;

        private const float MaxAssistedAngularSpeed = 1.2f;

        private const float MaxAngularDragCompensation = 4f;

        private const float MaxAnimationDeltaTime = 0.2f;

        private static volatile MissionShip _motionShip;

        private sealed class ShipState
        {
            public volatile float RowerThrust;
            public volatile float SailCommand;
            public volatile float RudderCommand;

            public volatile float SpeedFactor = 1f;

            public float ExtraAcceleration;
        }

        private static readonly
            ConditionalWeakTable<MissionShip, ShipState> States =
                new ConditionalWeakTable<MissionShip, ShipState>();

        private static readonly
            ConditionalWeakTable<SailVisual, MissionShip> SailOwners =
                new ConditionalWeakTable<SailVisual, MissionShip>();

        // ==========================================
        // РЕГИСТРАЦИЯ ХОДОВЫХ ХАРАКТЕРИСТИК
        // ==========================================

        internal static void InstallPropulsion(
            Harmony harmony)
        {
            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipActuators),
                    "FixedUpdateRowers"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(RowersPrefix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipActuators),
                    "ComputeAverageOarTipPointForwardVelocities"),
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(OarVelocityPostfix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipActuators),
                    "FixedUpdateSails"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailsPrefix)),
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailsPostfix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipPhysics),
                    "ComputeDragForces"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(DragPrefix)),
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(DragPostfix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipPhysics),
                    "OnFixedTick"),
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(MotionPostfix)));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ МАНЕВРЕННОСТИ
        // ==========================================

        internal static void InstallManeuverability(
            Harmony harmony)
        {
            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipActuators),
                    "OnParallelFixedTick"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(RudderInputPrefix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(ShipPhysics),
                    "OnFixedTick"),
                postfix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(ManeuverabilityPostfix)));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ УПРАВЛЕНИЯ ПАРУСАМИ
        // ==========================================

        internal static void InstallSailHandling(
            Harmony harmony)
        {
            harmony.Patch(
                RequireNamedMethod(
                    typeof(MissionSail),
                    "UpdateSailSetting"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailDeltaTimePrefix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(MissionSail),
                    "UpdateSailRotationVisual"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailDeltaTimePrefix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(MissionSail),
                    "FixedUpdateSailRotation"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailDeltaTimePrefix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(MissionSail),
                    "UpdateSailVisuals"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(RegisterSailVisualPrefix)));

            harmony.Patch(
                RequireNamedMethod(
                    typeof(SailVisual),
                    "CheckFoldAnimationState"),
                prefix: CreatePatch(
                    typeof(NavalShipHandlingPatch),
                    nameof(SailAnimationPrefix)));
        }

        // ==========================================
        // ПРОВЕРКА УПРАВЛЯЕМОГО КОРАБЛЯ
        // ==========================================

        private static bool IsDirectlyControlled(
            MissionShip ship)
        {
            return ship != null &&
                   ship.IsPlayerControlled &&
                   ReferenceEquals(
                       ship.ShipsLogic?.PlayerControlledShip,
                       ship);
        }

        private static bool IsControlledShip(
            MissionShip ship)
        {
            if (!IsDirectlyControlled(ship))
                return false;

            if (ship.IsSinking ||
                ship.BeingAbandoned)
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

            Ship campaignShip =
                ship.ShipOrigin as Ship;

            return campaignShip != null &&
                   campaignShip.Owner == mainParty.Party;
        }

        private static MissionShip GetControlledShip()
        {
            Mission mission = Mission.Current;

            if (mission == null)
                return null;

            NavalShipsLogic logic =
                mission.GetMissionBehavior<NavalShipsLogic>();

            MissionShip ship =
                logic?.PlayerControlledShip;

            return IsControlledShip(ship)
                ? ship
                : null;
        }

        private static bool IsMotionSafe(
            MissionShip ship)
        {
            if (ship == null ||
                ship.Physics == null ||
                !ship.Physics.IsInitialized ||
                ship.Physics.IsAnchored)
            {
                return false;
            }

            // Не усиливаем движение корабля,
            // физически соединённого с другим кораблём.

            if (ship.ComputeActiveShipAttachmentCount() > 0)
                return false;

            MatrixFrame frame =
                ship.GameEntity.GetBodyWorldTransform();

            return frame.rotation.u.z > 0.65f;
        }

        // ==========================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // ==========================================

        private static ShipState GetState(
            MissionShip ship)
        {
            return States.GetValue(
                ship,
                key => new ShipState());
        }

        private static float GetMultiplier(
            string settingKey)
        {
            int value =
                CheatSettings.GetInt(settingKey);

            // Допустимый диапазон определяется
            // исключительно через CheatRegistry.
            //
            // CheatSettings уже нормализует
            // значение при загрузке и изменении.
            //
            // Значения 0 и 1 соответствуют
            // ванильному множителю 1.

            return Math.Max(1, value);
        }

        private static float Clamp(
            float value,
            float min,
            float max)
        {
            return Math.Max(
                min,
                Math.Min(max, value));
        }

        private static bool IsFinite(
            float value)
        {
            return !float.IsNaN(value) &&
                   !float.IsInfinity(value);
        }

        private static float Dot(
            Vec3 first,
            Vec3 second)
        {
            return first.x * second.x +
                   first.y * second.y +
                   first.z * second.z;
        }

        private static Vec3 GetForward(
            MissionShip ship)
        {
            MatrixFrame frame =
                ship.GameEntity.GetBodyWorldTransform();

            return frame.rotation.f;
        }

        private static Vec3 GetHorizontalForward(
            MissionShip ship)
        {
            Vec3 forward = GetForward(ship);

            forward.z = 0f;

            float length = (float)Math.Sqrt(
                forward.x * forward.x +
                forward.y * forward.y);

            if (length < 0.001f)
                return Vec3.Zero;

            forward.x /= length;
            forward.y /= length;

            return forward;
        }

        // ==========================================
        // РАСЧЁТНАЯ СКОРОСТЬ
        // ==========================================

        private static float GetSpeedFactor(
            MissionShip ship)
        {
            if (ship == null ||
                !ReferenceEquals(_motionShip, ship) ||
                !IsDirectlyControlled(ship) ||
                ship.IsSinking ||
                ship.BeingAbandoned)
            {
                return 1f;
            }

            return States.TryGetValue(
                ship,
                out ShipState state)
                    ? state.SpeedFactor
                    : 1f;
        }

        private static Vec3 ScaleForwardVelocity(
            Vec3 velocity,
            MissionShip ship,
            float factor)
        {
            if (factor <= 1f)
                return velocity;

            Vec3 forward = GetForward(ship);

            float forwardSpeed =
                Dot(velocity, forward);

            // Не изменяем расчётную скорость
            // при движении задним ходом.

            if (forwardSpeed <= 0f)
                return velocity;

            float difference =
                forwardSpeed -
                forwardSpeed / factor;

            return velocity -
                   forward * difference;
        }

        // ==========================================
        // ВЁСЛА
        // ==========================================

        private static void RowersPrefix(
            MissionShip ____ownerMissionShip,
            ref ShipActuatorRecord __1,
            ref float __3)
        {
            MissionShip ship = ____ownerMissionShip;

            if (!IsDirectlyControlled(ship))
                return;

            ShipState state = GetState(ship);

            state.RowerThrust = __1.RowerThrust;

            state.SailCommand = Math.Max(
                __1.SquareSailSetting,
                __1.LateenSailSetting);

            if (__1.RowerThrust <= 0f)
                return;

            float factor = GetSpeedFactor(ship);

            if (factor > 1f && __3 > 0f)
                __3 /= factor;
        }

        private static void OarVelocityPostfix(
            MissionShip ____ownerMissionShip,
            ref ValueTuple<float, float> __result)
        {
            MissionShip ship = ____ownerMissionShip;

            float factor = GetSpeedFactor(ship);

            if (factor <= 1f)
                return;

            if (!States.TryGetValue(
                    ship,
                    out ShipState state) ||
                state.RowerThrust <= 0f)
            {
                return;
            }

            float forwardSpeed = Dot(
                ship.Physics.LinearVelocity,
                GetForward(ship));

            if (forwardSpeed <= 0f)
                return;

            float difference =
                forwardSpeed -
                forwardSpeed / factor;

            __result.Item1 -= difference;
            __result.Item2 -= difference;
        }

        // ==========================================
        // ПАРУСА — РАСЧЁТ ТЯГИ
        // ==========================================

        private static void SailsPrefix(
            MissionShip ____ownerMissionShip,
            ref Vec3 __2,
            out Vec3 __state)
        {
            __state = __2;

            float factor =
                GetSpeedFactor(____ownerMissionShip);

            if (factor <= 1f)
                return;

            __2 = ScaleForwardVelocity(
                __2,
                ____ownerMissionShip,
                factor);
        }

        private static void SailsPostfix(
            ref Vec3 __2,
            Vec3 __state)
        {
            __2 = __state;
        }

        // ==========================================
        // СОПРОТИВЛЕНИЕ ВОДЫ
        // ==========================================

        private static void DragPrefix(
            ShipPhysics __instance,
            ref Vec3 __1,
            out Vec3 __state)
        {
            __state = __1;

            MissionShip ship = _motionShip;

            if (ship == null ||
                !ReferenceEquals(
                    ship.Physics,
                    __instance))
            {
                return;
            }

            float factor = GetSpeedFactor(ship);

            if (factor <= 1f)
                return;

            __1 = ScaleForwardVelocity(
                __1,
                ship,
                factor);
        }

        private static void DragPostfix(
            ref Vec3 __1,
            Vec3 __state)
        {
            __1 = __state;
        }

        // ==========================================
        // СКОРОСТЬ, РАЗГОН И ТОРМОЖЕНИЕ
        // ==========================================

        private static void MotionPostfix(
            ShipPhysics __instance,
            float fixedDt,
            ShipForceRecord ____shipForceRecord,
            ShipPhysics.DragForceComputationResult
                ____dragComputationResult)
        {
            MissionShip ship = GetControlledShip();

            if (ship == null)
            {
                _motionShip = null;
                return;
            }

            if (!ReferenceEquals(
                    ship.Physics,
                    __instance))
            {
                return;
            }

            ShipState state = GetState(ship);

            if (!IsMotionSafe(ship) ||
                fixedDt <= 0f)
            {
                state.SpeedFactor = 1f;
                state.ExtraAcceleration = 0f;

                _motionShip = null;

                return;
            }

            if (!ReferenceEquals(
                    _motionShip,
                    ship))
            {
                state.SpeedFactor = 1f;
                state.ExtraAcceleration = 0f;

                _motionShip = ship;
            }

            bool braking =
                state.RowerThrust < -0.01f;

            bool rowingForward =
                state.RowerThrust > 0.01f &&
                (____shipForceRecord.HasLeftOarForces ||
                 ____shipForceRecord.HasRightOarForces);

            bool sailingForward =
                state.SailCommand > 0.01f &&
                ship.SailHitPoints > 0f &&
                ____shipForceRecord.HasSailForces;

            bool movingForward =
                !braking &&
                (rowingForward || sailingForward);

            // Единый множитель ходовых характеристик:
            // предельная скорость, разгон и торможение.

            float multiplier =
                GetMultiplier(SpeedKey);

            float targetSpeedFactor =
                movingForward
                    ? multiplier
                    : 1f;

            if (multiplier <= 1f)
            {
                state.SpeedFactor = 1f;
            }
            else
            {
                float blend =
                    Clamp(
                        fixedDt * 3f,
                        0f,
                        1f);

                state.SpeedFactor +=
                    (targetSpeedFactor -
                     state.SpeedFactor) * blend;
            }

            if (multiplier <= 1f ||
                (!movingForward && !braking))
            {
                state.ExtraAcceleration = 0f;
                return;
            }

            Vec3 forward =
                GetHorizontalForward(ship);

            float mass = __instance.Mass;

            if (!IsFinite(mass) ||
                mass <= 0f)
            {
                return;
            }

            float forwardSpeed = Dot(
                __instance.LinearVelocity,
                forward);

            // Усиливаем торможение только
            // пока корабль движется вперёд.
            // Задний ход остаётся ванильным.

            if (braking && forwardSpeed <= 0.05f)
            {
                state.ExtraAcceleration = 0f;
                return;
            }

            float netForce =
                GetLongitudinalForce(
                    ____shipForceRecord,
                    ____dragComputationResult,
                    forward);

            float nativeAcceleration =
                netForce / mass;

            if (!IsFinite(nativeAcceleration))
            {
                state.ExtraAcceleration = 0f;
                return;
            }

            if ((movingForward &&
                 nativeAcceleration <= 0f) ||
                (braking &&
                 nativeAcceleration >= 0f))
            {
                state.ExtraAcceleration = 0f;
                return;
            }

            float targetExtra =
                nativeAcceleration *
                (multiplier - 1f);

            // Физическое ограничение дополнительной силы.
            // Не является ограничением множителя чита.

            targetExtra = Clamp(
                targetExtra,
                -MaxExtraAcceleration,
                MaxExtraAcceleration);

            // Не допускаем резкого перехода
            // от дополнительного разгона
            // к дополнительному торможению.

            if (Math.Sign(state.ExtraAcceleration) !=
                Math.Sign(targetExtra))
            {
                state.ExtraAcceleration = 0f;
            }

            float accelerationBlend =
                Clamp(
                    fixedDt * 5f,
                    0f,
                    1f);

            state.ExtraAcceleration +=
                (targetExtra -
                 state.ExtraAcceleration) *
                accelerationBlend;

            float extraAcceleration =
                Math.Sign(targetExtra) *
                Math.Min(
                    Math.Abs(state.ExtraAcceleration),
                    Math.Abs(targetExtra));

            if (braking)
            {
                // Дополнительная сила не должна
                // мгновенно разворачивать движение.

                float remainingSpeed =
                    Math.Max(
                        0f,
                        forwardSpeed +
                        nativeAcceleration * fixedDt);

                float maxBrakeAcceleration =
                    remainingSpeed / fixedDt;

                extraAcceleration = Math.Max(
                    extraAcceleration,
                    -maxBrakeAcceleration);
            }

            if (Math.Abs(extraAcceleration) < 0.001f)
                return;

            Vec3 extraForce =
                forward *
                (extraAcceleration * mass);

            __instance.ApplyForceToDynamicBody(
                extraForce,
                ForceMode.Force);
        }

        // ==========================================
        // РЕЗУЛЬТИРУЮЩАЯ ПРОДОЛЬНАЯ СИЛА
        // ==========================================

        private static float SumForces(
            MBReadOnlyList<ShipForce> forces,
            Vec3 forward)
        {
            if (forces == null)
                return 0f;

            float result = 0f;

            foreach (ShipForce force in forces)
            {
                if (force.IsApplicable)
                {
                    result += Dot(
                        force.Force,
                        forward);
                }
            }

            return result;
        }

        private static float GetLongitudinalForce(
            ShipForceRecord forces,
            ShipPhysics.DragForceComputationResult drag,
            Vec3 forward)
        {
            float result =
                SumForces(
                    forces.LeftOarForces,
                    forward);

            result += SumForces(
                forces.RightOarForces,
                forward);

            result += SumForces(
                forces.SailForces,
                forward);

            if (forces.RudderForce.IsApplicable)
            {
                result += Dot(
                    forces.RudderForce.Force,
                    forward);
            }

            result += Dot(
                drag.LongitudinalDragForceGlobal,
                forward);

            result += Dot(
                drag.LateralDragForceGlobal,
                forward);

            result += Dot(
                drag.DriftForceFromAngularDragGlobal,
                forward);

            return result;
        }

        // ==========================================
        // ПОЛУЧЕНИЕ КОМАНДЫ ПОВОРОТА
        // ==========================================

        private static void RudderInputPrefix(
            MissionShip ____ownerMissionShip,
            ref ShipActuatorRecord __1)
        {
            if (!IsDirectlyControlled(
                    ____ownerMissionShip))
            {
                return;
            }

            GetState(
                ____ownerMissionShip)
                    .RudderCommand =
                        __1.RudderRotation;
        }

        // ==========================================
        // МАНЕВРЕННОСТЬ
        // ==========================================

        private static void ManeuverabilityPostfix(
            ShipPhysics __instance,
            ShipForceRecord ____shipForceRecord,
            ShipPhysics.DragForceComputationResult
                ____dragComputationResult)
        {
            float multiplier =
                GetMultiplier(ManeuverabilityKey);

            if (multiplier <= 1f)
                return;

            MissionShip ship =
                GetControlledShip();

            if (ship == null ||
                !ReferenceEquals(
                    ship.Physics,
                    __instance) ||
                !IsMotionSafe(ship))
            {
                return;
            }

            ShipState state =
                GetState(ship);

            float command =
                state.RudderCommand;

            if (!IsFinite(command) ||
                Math.Abs(command) < 0.01f)
            {
                return;
            }

            float inertia =
                __instance.MassSpaceInertia.z;

            if (!IsFinite(inertia) ||
                inertia <= 0f)
            {
                return;
            }

            float angularSpeed =
                __instance.AngularVelocity.z;

            if (!IsFinite(angularSpeed))
                return;

            // Направление поворота определяется
            // непосредственно командой игрока.
            //
            // Наличие поступательного движения
            // для этого не требуется.

            float turnDirection =
                -Math.Sign(command);

            float inputStrength = Clamp(
                Math.Abs(command),
                0f,
                1f);

            float targetAngularSpeed =
                MaxAssistedAngularSpeed *
                (multiplier / 10f) *
                inputStrength;

            float directedAngularSpeed =
                angularSpeed * turnDirection;

            float speedError =
                targetAngularSpeed -
                directedAngularSpeed;

            if (speedError <= 0f)
                return;

            // Плавно уменьшаем ускорение
            // при приближении к целевой скорости.

            float accelerationLimit =
                0.25f +
                (MaxExtraAngularAcceleration - 0.25f) *
                ((multiplier - 1f) / 9f);

            float requestedAcceleration = Clamp(
                speedError * 3f,
                0f,
                accelerationLimit);

            // Компенсируем сопротивление воды
            // вращению вокруг вертикальной оси.

            float angularDrag =
                ____dragComputationResult
                    .AngularDragTorqueGlobal.z;

            if (!IsFinite(angularDrag))
                angularDrag = 0f;

            float dragAcceleration = Clamp(
                -angularDrag *
                turnDirection /
                inertia,
                0f,
                MaxAngularDragCompensation);

            // Учитываем помощь штатного руля,
            // но не требуем наличия его силы.

            float nativeYawTorque = 0f;

            ShipForce rudder =
                ____shipForceRecord.RudderForce;

            if (rudder.IsApplicable)
            {
                MatrixFrame frame =
                    __instance.GetGlobalMassFrame();

                Vec3 localLever =
                    rudder.LocalPosition -
                    __instance.LocalCenterOfMass;

                Vec3 globalLever =
                    frame.rotation.TransformToParent(
                        localLever);

                nativeYawTorque =
                    globalLever.x * rudder.Force.y -
                    globalLever.y * rudder.Force.x;

                if (!IsFinite(nativeYawTorque))
                    nativeYawTorque = 0f;
            }

            float nativeAcceleration =
                nativeYawTorque *
                turnDirection /
                inertia;

            float fade = Clamp(
                speedError / 0.1f,
                0f,
                1f);

            float extraAcceleration = Clamp(
                requestedAcceleration +
                dragAcceleration * fade -
                Math.Max(
                    0f,
                    nativeAcceleration),
                0f,
                accelerationLimit +
                MaxAngularDragCompensation);

            float extraTorque =
                inertia *
                extraAcceleration *
                turnDirection;

            if (!IsFinite(extraTorque) ||
                Math.Abs(extraTorque) < 0.001f)
            {
                return;
            }

            // Дополнительный вращающий момент
            // применяется только вокруг
            // вертикальной оси.
            //
            // Поступательная скорость,
            // координаты, боковая сила
            // и крен напрямую не изменяются.

            Vec3 torque =
                new Vec3(
                    0f,
                    0f,
                    extraTorque);

            __instance.ApplyTorque(
                torque,
                ForceMode.Force);
        }

        // ==========================================
        // ФИЗИЧЕСКОЕ УПРАВЛЕНИЕ ПАРУСАМИ
        // ==========================================

        private static void SailDeltaTimePrefix(
            MissionShip ____ownerShip,
            ref float __0)
        {
            float multiplier =
                GetMultiplier(SailHandlingKey);

            if (multiplier <= 1f ||
                !IsControlledShip(____ownerShip))
            {
                return;
            }

            __0 = Math.Min(
                __0 * multiplier,
                MaxAnimationDeltaTime);
        }

        // ==========================================
        // СВЯЗЬ ВИЗУАЛЬНОГО ПАРУСА С КОРАБЛЁМ
        // ==========================================

        private static void RegisterSailVisualPrefix(
            MissionShip ____ownerShip,
            SailVisual ____sailVisual)
        {
            if (____ownerShip == null ||
                ____sailVisual == null)
            {
                return;
            }

            if (SailOwners.TryGetValue(
                    ____sailVisual,
                    out MissionShip existingOwner))
            {
                if (ReferenceEquals(
                        existingOwner,
                        ____ownerShip))
                {
                    return;
                }

                SailOwners.Remove(
                    ____sailVisual);
            }

            SailOwners.GetValue(
                ____sailVisual,
                visual => ____ownerShip);
        }

        // ==========================================
        // ВИЗУАЛЬНОЕ РАСКРЫТИЕ И СВОРАЧИВАНИЕ
        // ==========================================

        private static void SailAnimationPrefix(
            SailVisual __instance,
            ref float __0)
        {
            float multiplier =
                GetMultiplier(SailHandlingKey);

            if (multiplier <= 1f)
                return;

            if (!SailOwners.TryGetValue(
                    __instance,
                    out MissionShip ship))
            {
                return;
            }

            if (!IsControlledShip(ship))
                return;

            __0 = Math.Min(
                __0 * multiplier,
                MaxAnimationDeltaTime);
        }
    }
}