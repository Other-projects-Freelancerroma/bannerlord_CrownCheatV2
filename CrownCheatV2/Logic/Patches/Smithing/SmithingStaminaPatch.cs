using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.Smithing
{
    internal static class SmithingStaminaPatch
    {
        private const string SettingKey =
            CheatKeys.SmithingInfiniteStamina;

        internal static void Install(Harmony harmony)
        {
            Type model = typeof(DefaultSmithingModel);
            Type behavior = typeof(CraftingCampaignBehavior);

            MethodInfo[] energyTargets =
            {
                RequireMethod(model, "GetEnergyCostForSmithing",
                    typeof(ItemObject), typeof(Hero)),

                RequireMethod(model, "GetEnergyCostForSmelting",
                    typeof(ItemObject), typeof(Hero)),

                RequireMethod(model, "GetEnergyCostForRefining",
                    typeof(Crafting.RefiningFormula).MakeByRefType(),
                    typeof(Hero))
            };

            foreach (MethodInfo target in energyTargets)
            {
                harmony.Patch(target,
                    postfix: Patch(nameof(EnergyCostPostfix)));
            }

            // Проверка допуска к операции, в том числе при нуле энергии.
            harmony.Patch(
                RequireMethod(typeof(CraftingVM), "HaveEnergy"),
                postfix: Patch(nameof(HaveEnergyPostfix)));

            // Защита фактического списания только в этих операциях.
            MethodInfo[] operationTargets =
            {
                RequireMethod(behavior, "CreateCraftedWeaponInternal",
                    typeof(bool), typeof(Hero),
                    typeof(WeaponDesign), typeof(ItemModifier)),

                RequireMethod(behavior, "DoSmelting",
                    typeof(Hero), typeof(EquipmentElement)),

                RequireMethod(behavior, "DoRefinement",
                    typeof(Hero), typeof(Crafting.RefiningFormula))
            };

            foreach (MethodInfo target in operationTargets)
            {
                harmony.Patch(target,
                    transpiler: Patch(nameof(StaminaTranspiler)));
            }
        }

        private static HarmonyMethod Patch(string name)
        {
            return new HarmonyMethod(
                RequireNamedMethod(typeof(SmithingStaminaPatch), name));
        }

        private static bool IsEnabledFor(Hero hero)
        {
            return Campaign.Current != null &&
                   hero != null &&
                   hero == Hero.MainHero &&
                   CheatSettings.Get(SettingKey);
        }

        private static void EnergyCostPostfix(Hero __1, ref int __result)
        {
            if (IsEnabledFor(__1))
                __result = 0;
        }

        private static void HaveEnergyPostfix(
            CraftingVM __instance, ref bool __result)
        {
            if (IsEnabledFor(__instance.CurrentCraftingHero?.Hero))
                __result = true;
        }

        private static IEnumerable<CodeInstruction> StaminaTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo original = RequireMethod(
                typeof(CraftingCampaignBehavior), "SetHeroCraftingStamina",
                typeof(Hero), typeof(int));

            MethodInfo replacement = RequireNamedMethod(
                typeof(SmithingStaminaPatch), nameof(ApplyOperationStamina));

            var result = new List<CodeInstruction>();
            int count = 0;

            foreach (CodeInstruction instruction in instructions)
            {
                if ((instruction.opcode == OpCodes.Call ||
                     instruction.opcode == OpCodes.Callvirt) &&
                    Equals(instruction.operand, original))
                {
                    // Статическая обёртка принимает тот же стек:
                    // this, Hero и значение выносливости.
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    count++;
                }

                result.Add(instruction);
            }

            if (count != 1)
            {
                throw new InvalidOperationException(
                    "Unexpected smithing stamina calls: " + count);
            }

            return result;
        }

        private static void ApplyOperationStamina(
            CraftingCampaignBehavior behavior, Hero hero, int value)
        {
            if (IsEnabledFor(hero))
                return;

            behavior.SetHeroCraftingStamina(hero, value);
        }
    }
}
