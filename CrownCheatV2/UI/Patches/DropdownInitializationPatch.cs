using System;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;

using HarmonyLib;

using TaleWorlds.GauntletUI;

namespace CrownCheatV2.UI.Patches
{
    internal static class DropdownInitializationPatch
    {
        private const string DropdownIdPrefix =
            "CrownCheat";

        private const string DropdownIdSuffix =
            "Dropdown";

        private const float InitializationDuration =
            0.5f;

        private sealed class OpeningState
        {
            public float RemainingTime =
                InitializationDuration;
        }

        private static readonly
            ConditionalWeakTable<
                AnimatedDropdownWidget,
                OpeningState> States =
            new ConditionalWeakTable<
                AnimatedDropdownWidget,
                OpeningState>();

        internal static void Install(Harmony harmony)
        {
            Type widgetType =
                typeof(AnimatedDropdownWidget);

            MethodInfo target =
                AccessTools.DeclaredMethod(
                    widgetType,
                    "OnLateUpdate",
                    new[] { typeof(float) });

            MethodInfo prefix =
                AccessTools.DeclaredMethod(
                    typeof(DropdownInitializationPatch),
                    nameof(OnLateUpdatePrefix));

            FieldInfo positionField =
                AccessTools.DeclaredField(
                    widgetType,
                    "_dropdownOpenPosition");

            FieldInfo openField =
                AccessTools.DeclaredField(
                    widgetType,
                    "_isOpen");

            if (target == null ||
                prefix == null ||
                positionField == null ||
                positionField.FieldType != typeof(Vector2) ||
                openField == null ||
                openField.FieldType != typeof(bool))
            {
                throw new InvalidOperationException(
                    "Dropdown widget compatibility check failed.");
            }

            harmony.Patch(
                target,
                prefix: new HarmonyMethod(prefix));
        }

        private static void OnLateUpdatePrefix(
            AnimatedDropdownWidget __instance,
            float __0,
            bool ____isOpen,
            ref Vector2 ____dropdownOpenPosition)
        {
            if (__instance == null)
                return;

            // Работаем только с выпадающими
            // списками CrownCheatV2.

            string id = __instance.Id;

            if (string.IsNullOrEmpty(id)
                || !id.StartsWith(
                    DropdownIdPrefix,
                    StringComparison.Ordinal)
                || !id.EndsWith(
                    DropdownIdSuffix,
                    StringComparison.Ordinal))
            {
                return;
            }

            // Если список закрыли, завершаем
            // период первоначальной инициализации.

            if (!____isOpen)
            {
                if (States.TryGetValue(
                    __instance,
                    out OpeningState closedState))
                {
                    closedState.RemainingTime = 0f;
                }

                return;
            }

            if (__instance.DropdownClipWidget == null)
                return;

            OpeningState state =
                States.GetValue(
                    __instance,
                    widget => new OpeningState());

            if (state.RemainingTime <= 0f)
                return;

            // Синхронизируем исходную позицию списка
            // с его фактической позицией во время
            // первоначального построения интерфейса.

            ____dropdownOpenPosition =
                __instance.DropdownClipWidget
                    .AreaRect.TopLeft;

            float deltaTime = __0;

            if (deltaTime <= 0f ||
                float.IsNaN(deltaTime) ||
                float.IsInfinity(deltaTime))
            {
                deltaTime = 1f / 60f;
            }

            deltaTime = Math.Min(deltaTime, 0.05f);

            state.RemainingTime =
                Math.Max(
                    0f,
                    state.RemainingTime - deltaTime);
        }
    }
}