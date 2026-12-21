using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.Smithing
{
    internal static class SmithingStaminaPatch
    {
        private const string SettingKey =
            CheatKeys.SmithingInfiniteStamina;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo energyPostfix = RequireMethod(
                typeof(SmithingStaminaPatch),
                nameof(EnergyCostPostfix),
                typeof(Hero),
                typeof(int).MakeByRefType());

            MethodInfo[] targets =
            {
                RequireMethod(
                    typeof(DefaultSmithingModel),
                    "GetEnergyCostForSmithing",
                    typeof(ItemObject),
                    typeof(Hero)),

                RequireMethod(
                    typeof(DefaultSmithingModel),
                    "GetEnergyCostForSmelting",
                    typeof(ItemObject),
                    typeof(Hero)),

                RequireMethod(
                    typeof(DefaultSmithingModel),
                    "GetEnergyCostForRefining",
                    typeof(Crafting.RefiningFormula).MakeByRefType(),
                    typeof(Hero))
            };

            foreach (MethodInfo target in targets)
            {
                harmony.Patch(
                    target,
                    postfix: new HarmonyMethod(energyPostfix));
            }

            harmony.Patch(
                RequireMethod(
                    typeof(CraftingVM),
                    "HaveEnergy"),

                postfix: new HarmonyMethod(
                    RequireMethod(
                        typeof(SmithingStaminaPatch),
                        nameof(HaveEnergyPostfix),
                        typeof(CraftingVM),
                        typeof(bool).MakeByRefType())));
        }

        // ==========================================
        // ПРОВЕРКА ГЛАВНОГО ГЕРОЯ
        // ==========================================

        private static bool IsEnabledFor(Hero hero)
        {
            return Campaign.Current != null &&
                   hero != null &&
                   hero == Hero.MainHero &&
                   CheatSettings.Get(SettingKey);
        }

        // ==========================================
        // РАСХОД ВЫНОСЛИВОСТИ
        // ==========================================

        private static void EnergyCostPostfix(
            Hero __1,
            ref int __result)
        {
            if (IsEnabledFor(__1))
            {
                __result = 0;
            }
        }

        // ==========================================
        // ПРОВЕРКА НАЛИЧИЯ ВЫНОСЛИВОСТИ
        // ==========================================

        private static void HaveEnergyPostfix(
            CraftingVM __instance,
            ref bool __result)
        {
            Hero hero =
                __instance.CurrentCraftingHero?.Hero;

            if (IsEnabledFor(hero))
            {
                __result = true;
            }
        }
    }
}