using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting;
using TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting.Refinement;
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

        internal static void Install(Harmony harmony)
        {
            Type behavior = typeof(CraftingCampaignBehavior);
            Type vm = typeof(CraftingVM);

            MethodInfo updateMaterialCosts = RequireMethod(
                vm, "UpdateCurrentMaterialCosts");

            _updateMaterialCosts =
                (Action<CraftingVM>)Delegate.CreateDelegate(
                    typeof(Action<CraftingVM>), updateMaterialCosts);

            // Свободная ковка и выполнение заказов.
            harmony.Patch(
                RequireMethod(behavior, "CreateCraftedWeaponInternal",
                    typeof(bool), typeof(Hero),
                    typeof(WeaponDesign), typeof(ItemModifier)),
                prefix: Patch(nameof(CreateWeaponPrefix)),
                finalizer: Patch(nameof(CreateWeaponFinalizer)));

            harmony.Patch(
                RequireMethod(behavior, "SpendMaterials",
                    typeof(WeaponDesign)),
                prefix: Patch(nameof(SpendMaterialsPrefix)));

            // Переплавка и переработка.
            harmony.Patch(
                RequireMethod(behavior, "DoSmelting",
                    typeof(Hero), typeof(EquipmentElement)),
                transpiler: Patch(nameof(SmeltingTranspiler)));

            harmony.Patch(
                RequireMethod(behavior, "DoRefinement",
                    typeof(Hero), typeof(Crafting.RefiningFormula)),
                transpiler: Patch(nameof(RefinementTranspiler)));

            // Ванильные проверки и отображение стоимости.
            harmony.Patch(updateMaterialCosts,
                postfix: Patch(nameof(UpdateMaterialCostsPostfix)));

            harmony.Patch(
                RequireMethod(vm, "HaveMaterialsNeeded"),
                prefix: Patch(nameof(HaveMaterialsNeededPrefix)));

            harmony.Patch(
                RequireMethod(vm, "UpdateCraftingHero",
                    typeof(CraftingAvailableHeroItemVM)),
                postfix: Patch(nameof(UpdateCraftingHeroPostfix)));

            harmony.Patch(
                RequireMethod(typeof(RefinementActionItemVM),
                    "UpdateInputAvailabilities"),
                postfix: Patch(nameof(RefinementAvailabilityPostfix)));
        }

        private static HarmonyMethod Patch(string name)
        {
            return new HarmonyMethod(
                RequireNamedMethod(typeof(SmithingMaterialsPatch), name));
        }

        private static bool IsEnabledFor(Hero hero)
        {
            return Campaign.Current != null &&
                   hero != null &&
                   hero == Hero.MainHero &&
                   CheatSettings.Get(SettingKey);
        }

        // КОВКА

        private static void CreateWeaponPrefix(
            Hero __1, out bool __state)
        {
            __state = _freeCrafting;
            _freeCrafting = IsEnabledFor(__1);
        }

        private static void CreateWeaponFinalizer(bool __state)
        {
            _freeCrafting = __state;
        }

        private static bool SpendMaterialsPrefix()
        {
            return !_freeCrafting;
        }

        // ПЕРЕПЛАВКА И ПЕРЕРАБОТКА

        private static IEnumerable<CodeInstruction> SmeltingTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceMaterialChanges(instructions, 1);
        }

        private static IEnumerable<CodeInstruction> RefinementTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceMaterialChanges(instructions, 4);
        }

        private static IEnumerable<CodeInstruction> ReplaceMaterialChanges(
            IEnumerable<CodeInstruction> instructions, int expected)
        {
            MethodInfo original = RequireMethod(
                typeof(ItemRoster), "AddToCounts",
                typeof(ItemObject), typeof(int));

            MethodInfo replacement = RequireNamedMethod(
                typeof(SmithingMaterialsPatch), nameof(ApplyMaterialChange));

            var result = new List<CodeInstruction>();
            int count = 0;

            foreach (CodeInstruction instruction in instructions)
            {
                if ((instruction.opcode == OpCodes.Call ||
                     instruction.opcode == OpCodes.Callvirt) &&
                    Equals(instruction.operand, original))
                {
                    if (instruction.blocks.Count != 0)
                    {
                        throw new InvalidOperationException(
                            "Unexpected smithing exception block.");
                    }

                    // В обоих методах Hero является первым аргументом
                    // после this. Добавляем его к вызову обёртки.
                    var loadHero = new CodeInstruction(OpCodes.Ldarg_1);
                    loadHero.labels.AddRange(instruction.labels);
                    instruction.labels.Clear();

                    result.Add(loadHero);
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    count++;
                }

                result.Add(instruction);
            }

            // При изменении игрового метода патч должен отказаться
            // от установки, а не изменять неизвестную логику.
            if (count != expected)
            {
                throw new InvalidOperationException(
                    "Unexpected smithing material calls: " +
                    count + " / " + expected);
            }

            return result;
        }

        private static int ApplyMaterialChange(
            ItemRoster roster, ItemObject item, int amount, Hero hero)
        {
            if (amount < 0 && IsEnabledFor(hero))
                return 0;

            return roster.AddToCounts(item, amount);
        }

        // ИНТЕРФЕЙС КУЗНИЦЫ

        private static void UpdateMaterialCostsPostfix(CraftingVM __instance)
        {
            if (!IsEnabledFor(__instance.CurrentCraftingHero?.Hero) ||
                __instance.PlayerCurrentMaterials == null)
                return;

            if (__instance.IsInRefinementMode)
            {
                var formula = __instance.Refinement?.CurrentSelectedAction?.RefineFormula;

                if (formula == null)
                    return;

                // Показываем реальные выходные материалы.
                // Не используем только обнуление отрицательного итога:
                // один материал может входить и в сырьё, и в результат.
                foreach (CraftingResourceItemVM resource
                         in __instance.PlayerCurrentMaterials)
                {
                    int output = 0;

                    if (formula.OutputCount > 0 &&
                        resource.ResourceMaterial == formula.Output)
                        output += formula.OutputCount;

                    if (formula.Output2Count > 0 &&
                        resource.ResourceMaterial == formula.Output2)
                        output += formula.Output2Count;

                    resource.ResourceChangeAmount = output;
                }

                return;
            }

            if (!__instance.IsInCraftingMode &&
                !__instance.IsInSmeltingMode)
                return;

            foreach (CraftingResourceItemVM resource
                     in __instance.PlayerCurrentMaterials)
            {
                if (__instance.IsInCraftingMode ||
                    resource.ResourceChangeAmount < 0)
                {
                    resource.ResourceChangeAmount = 0;
                }
            }
        }

        private static void HaveMaterialsNeededPrefix(CraftingVM __instance)
        {
            if (__instance.CurrentCraftingHero != null &&
                __instance.PlayerCurrentMaterials != null)
            {
                _updateMaterialCosts(__instance);
            }
        }

        private static void UpdateCraftingHeroPostfix(CraftingVM __instance)
        {
            if (__instance.CurrentCraftingHero != null &&
                __instance.PlayerCurrentMaterials != null)
            {
                _updateMaterialCosts(__instance);
            }
        }

        private static void RefinementAvailabilityPostfix(
            RefinementActionItemVM __instance, ref bool __result)
        {
            if (Campaign.Current == null || !CheatSettings.Get(SettingKey))
                return;

            var behavior = Campaign.Current
                .GetCampaignBehavior<ICraftingCampaignBehavior>();

            if (!IsEnabledFor(behavior?.GetActiveCraftingHero()))
                return;

            // Разрешаем только формулы, уже предоставленные игрой.
            // Перки и список рецептов остаются ванильными.
            foreach (CraftingResourceItemVM resource in __instance.InputMaterials)
            {
                resource.IsResourceAvailable = true;
            }

            __result = true;
        }
    }
}
