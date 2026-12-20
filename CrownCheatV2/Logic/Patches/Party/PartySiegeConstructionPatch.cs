using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartySiegeConstructionPatch
    {
        internal const string SettingKey =
            CheatKeys.PartyInstantSiegeEngines;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo target = AccessTools.DeclaredMethod(
                typeof(DefaultSiegeEventModel),
                "GetConstructionProgressPerHour",
                new[]
                {
                    typeof(SiegeEngineType),
                    typeof(SiegeEvent),
                    typeof(ISiegeEventSide)
                });

            if (target == null)
            {
                throw new MissingMethodException(
                    typeof(DefaultSiegeEventModel).FullName,
                    "GetConstructionProgressPerHour");
            }

            MethodInfo postfix = AccessTools.DeclaredMethod(
                typeof(PartySiegeConstructionPatch),
                nameof(ConstructionPostfix));

            if (postfix == null)
            {
                throw new MissingMethodException(
                    typeof(PartySiegeConstructionPatch).FullName,
                    nameof(ConstructionPostfix));
            }

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(postfix));
        }

        // ==========================================
        // МОМЕНТАЛЬНОЕ СТРОИТЕЛЬСТВО
        // ==========================================

        private static void ConstructionPostfix(
            SiegeEngineType __0,
            SiegeEvent __1,
            ISiegeEventSide __2,
            ref float __result)
        {
            if (!CheatSettings.Get(SettingKey))
                return;

            if (Campaign.Current == null ||
                __0 == null ||
                __1 == null ||
                __2 == null)
            {
                return;
            }

            PartyBase mainParty = PartyBase.MainParty;

            if (mainParty == null)
                return;

            // Ускоряем строительство исключительно
            // на стороне, в которой участвует игрок.
            if (!__2.HasInvolvedPartyForEventType(
                mainParty,
                MapEvent.BattleTypes.Siege))
            {
                return;
            }

            double deltaHours =
                CampaignTime.DeltaTime.ToHours;

            if (deltaHours <= 0d ||
                double.IsNaN(deltaHours) ||
                double.IsInfinity(deltaHours))
            {
                return;
            }

            // Рассчитываем скорость, достаточную для
            // завершения строительства за один игровой шаг.
            // Двойной запас исключает недострой из-за
            // погрешностей вычислений.
            double requiredProgress = 2d / deltaHours;

            if (double.IsNaN(requiredProgress) ||
                double.IsInfinity(requiredProgress) ||
                requiredProgress > float.MaxValue)
            {
                return;
            }

            // Не уменьшаем скорость, если ванильная
            // игра уже рассчитала большее значение.
            __result = Math.Max(
                __result,
                (float)requiredProgress);
        }
    }
}