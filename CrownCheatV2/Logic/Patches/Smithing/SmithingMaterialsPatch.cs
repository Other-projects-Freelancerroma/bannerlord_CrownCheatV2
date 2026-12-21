using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.Smithing
{
    internal static class SmithingMaterialsPatch
    {
        private const string SettingKey =
            CheatKeys.SmithingNoMaterialCost;

        [ThreadStatic]
        private static bool _freeCrafting;

        private static Action<CraftingVM> _updateMaterialCosts;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo createWeapon = RequireMethod(
                typeof(CraftingCampaignBehavior),
                "CreateCraftedWeaponInternal",
                typeof(bool),
                typeof(Hero),
                typeof(WeaponDesign),
                typeof(ItemModifier));

            MethodInfo spendMaterials = RequireMethod(
                typeof(CraftingCampaignBehavior),
                "SpendMaterials",
                typeof(WeaponDesign));

            MethodInfo updateMaterialCosts = RequireMethod(
                typeof(CraftingVM),
                "UpdateCurrentMaterialCosts");

            _updateMaterialCosts =
                (Action<CraftingVM>)Delegate.CreateDelegate(
                    typeof(Action<CraftingVM>),
                    updateMaterialCosts);

            harmony.Patch(
                createWeapon,

                prefix: new HarmonyMethod(
                    AccessTools.Method(
                        typeof(SmithingMaterialsPatch),
                        nameof(CreateWeaponPrefix))),

                finalizer: new HarmonyMethod(
                    AccessTools.Method(
                        typeof(SmithingMaterialsPatch),
                        nameof(CreateWeaponFinalizer))));

            harmony.Patch(
                spendMaterials,

                prefix: new HarmonyMethod(
                    AccessTools.Method(
                        typeof(SmithingMaterialsPatch),
                        nameof(SpendMaterialsPrefix))));

            harmony.Patch(
                updateMaterialCosts,

                postfix: new HarmonyMethod(
                    AccessTools.Method(
                        typeof(SmithingMaterialsPatch),
                        nameof(UpdateMaterialCostsPostfix))));

            harmony.Patch(
                RequireMethod(
                    typeof(CraftingVM),
                    "HaveMaterialsNeeded"),

                prefix: new HarmonyMethod(
                    AccessTools.Method(
                        typeof(SmithingMaterialsPatch),
                        nameof(HaveMaterialsNeededPrefix))));

            harmony.Patch(
                RequireMethod(
                    typeof(CraftingVM),
                    "UpdateCraftingHero",
                    typeof(CraftingAvailableHeroItemVM)),

                postfix: new HarmonyMethod(
                    AccessTools.Method(
                        typeof(SmithingMaterialsPatch),
                        nameof(UpdateCraftingHeroPostfix))));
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
        // СОЗДАНИЕ ОРУЖИЯ
        // ==========================================

        private static void CreateWeaponPrefix(
            Hero __1,
            out bool __state)
        {
            __state = _freeCrafting;

            _freeCrafting = IsEnabledFor(__1);
        }

        private static void CreateWeaponFinalizer(
            bool __state)
        {
            _freeCrafting = __state;
        }

        // ==========================================
        // РАСХОД МАТЕРИАЛОВ
        // ==========================================

        private static bool SpendMaterialsPrefix()
        {
            return !_freeCrafting;
        }

        // ==========================================
        // СТОИМОСТЬ МАТЕРИАЛОВ В ИНТЕРФЕЙСЕ
        // ==========================================

        private static void UpdateMaterialCostsPostfix(
            CraftingVM __instance)
        {
            if (!__instance.IsInCraftingMode)
                return;

            Hero hero =
                __instance.CurrentCraftingHero?.Hero;

            if (!IsEnabledFor(hero))
                return;

            if (__instance.PlayerCurrentMaterials == null)
                return;

            foreach (CraftingResourceItemVM resource
                     in __instance.PlayerCurrentMaterials)
            {
                resource.ResourceChangeAmount = 0;
            }
        }

        // ==========================================
        // ПРОВЕРКА НАЛИЧИЯ МАТЕРИАЛОВ
        // ==========================================

        private static void HaveMaterialsNeededPrefix(
            CraftingVM __instance)
        {
            if (!__instance.IsInCraftingMode)
                return;

            if (__instance.CurrentCraftingHero == null)
                return;

            _updateMaterialCosts(__instance);
        }

        // ==========================================
        // СМЕНА ПЕРСОНАЖА В КУЗНИЦЕ
        // ==========================================

        private static void UpdateCraftingHeroPostfix(
            CraftingVM __instance)
        {
            if (!__instance.IsInCraftingMode)
                return;

            if (__instance.CurrentCraftingHero == null)
                return;

            _updateMaterialCosts(__instance);
        }
    }
}