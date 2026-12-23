using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using NavalDLC.Missions.Objects.UsableMachines;

using TaleWorlds.MountAndBlade;

using static CrownCheatV2.Core.HarmonyPatchHelper;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalShipWeaponReloadPatch
    {
        public const string SettingKey =
            CheatKeys.NavalShipWeaponReloadSpeed;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(
            Harmony harmony)
        {
            MethodInfo reloadSpeed =
                RequireMethod(
                    typeof(RangedSiegeWeapon),
                    "get_ReloadSpeedMultiplier");

            harmony.Patch(
                reloadSpeed,
                postfix: CreatePatch(
                    typeof(NavalShipWeaponReloadPatch),
                    nameof(ReloadSpeedPostfix)));
        }

        // ==========================================
        // СКОРОСТЬ ПЕРЕЗАРЯДКИ
        // ==========================================

        private static void ReloadSpeedPostfix(
            RangedSiegeWeapon __instance,
            ref float __result)
        {
            int multiplier =
                CheatSettings.GetInt(SettingKey);

            if (multiplier <= 1)
                return;

            // Исключаем сухопутные баллисты
            // и остальные осадные орудия.

            ShipBallista weapon =
                __instance as ShipBallista;

            if (weapon == null)
                return;

            if (!NavalPlayerControl
                    .IsHeroOperatingWeapon(weapon))
            {
                return;
            }

            // Умножаем штатную скорость
            // перезарядки корабельного орудия.
            //
            // Сохраняются ванильные требования
            // к экипажу и боеприпасам.

            __result *= multiplier;
        }
    }
}