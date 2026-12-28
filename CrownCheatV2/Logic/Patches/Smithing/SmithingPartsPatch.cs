using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting.WeaponDesign;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.Smithing
{
    internal static class SmithingPartsPatch
    {
        private static MethodInfo _original;
        private static MethodInfo _replacement;

        internal static void Install(Harmony harmony)
        {
            _original = RequireMethod(
                typeof(ICraftingCampaignBehavior),
                "IsOpened", typeof(CraftingPiece), typeof(CraftingTemplate));

            _replacement = RequireMethod(typeof(SmithingPartsPatch),
                nameof(IsOpenedForDesigner), typeof(ICraftingCampaignBehavior),
                typeof(CraftingPiece), typeof(CraftingTemplate));

            var designer = typeof(WeaponDesignVM);

            // Первый метод используется для построения списка и выбора деталей,
            // второй — для подсчёта доступных деталей в интерфейсе.
            var targets = new[]
            {
                RequireMethod(designer, "InitializeDefaultFromLogic"),
                RequireMethod(designer, "IsPieceUnlocked",
                    typeof(CraftingPiece), typeof(CraftingTemplate))
            };

            var transpiler = new HarmonyMethod(RequireNamedMethod(
                typeof(SmithingPartsPatch), nameof(ReplaceDesignerCheck)));

            foreach (MethodInfo method in targets)
                harmony.Patch(method, transpiler: transpiler);
        }

        // Не перехватываем CraftingCampaignBehavior.IsOpened глобально.
        // AddResearchPoints и OpenNewPart получают настоящие сведения
        // об изучении деталей, даже когда галочка включена.
        private static bool IsOpenedForDesigner(
            ICraftingCampaignBehavior behavior,
            CraftingPiece piece,
            CraftingTemplate template)
        {
            if (behavior.IsOpened(piece, template))
                return true;

            return Campaign.Current != null &&
                   CheatSettings.Get(CheatKeys.SmithingAllPartsAvailable) &&
                   piece != null && template != null &&
                   !piece.IsHiddenOnDesigner &&
                   !string.IsNullOrEmpty(piece.MeshName);
        }

        private static IEnumerable<CodeInstruction> ReplaceDesignerCheck(
            IEnumerable<CodeInstruction> instructions,
            MethodBase original)
        {
            var result = new List<CodeInstruction>(instructions);
            int replacements = 0;

            foreach (CodeInstruction instruction in result)
            {
                if ((instruction.opcode != OpCodes.Callvirt &&
                     instruction.opcode != OpCodes.Call) ||
                    !(instruction.operand is MethodInfo called) ||
                    !called.Equals(_original))
                    continue;

                // Тот же стек аргументов: behavior, piece, template.
                instruction.opcode = OpCodes.Call;
                instruction.operand = _replacement;
                replacements++;
            }

            // При изменении игрового метода группа патчей не устанавливается.
            if (replacements != 1)
                throw new InvalidOperationException(
                    "Smithing designer compatibility check failed: " +
                    original.Name + ". Expected: 1, found: " + replacements);

            return result;
        }
    }
}
