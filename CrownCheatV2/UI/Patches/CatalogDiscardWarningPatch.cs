using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

using HarmonyLib;

using CrownCheatV2.Core;
using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;

namespace CrownCheatV2.UI.Patches
{
    internal static class CatalogDiscardWarningPatch
    {
        private sealed class CatalogState
        {
            public readonly InventoryState Screen;
            public readonly ItemRoster Roster;
            public readonly Dictionary<EquipmentElement, int> InitialCounts;

            public CatalogState(InventoryState screen, ItemRoster roster)
            {
                Screen = screen;
                Roster = roster;
                InitialCounts = new Dictionary<EquipmentElement, int>();

                for (int i = 0; i < roster.Count; i++)
                {
                    ItemRosterElement element = roster.GetElementCopyAtIndex(i);

                    if (element.Amount <= 0 || element.EquipmentElement.IsEmpty)
                        continue;

                    EquipmentElement equipment = element.EquipmentElement;
                    InitialCounts.TryGetValue(equipment, out int count);
                    InitialCounts[equipment] = checked(count + element.Amount);
                }
            }
        }

        // Записи не удерживают закрытый инвентарь в памяти.
        private static readonly ConditionalWeakTable<InventoryLogic, CatalogState>
            States = new ConditionalWeakTable<InventoryLogic, CatalogState>();

        internal static void Install(Harmony harmony)
        {
            MethodInfo target = RequireMethod(typeof(SPInventoryVM), "HandleDone");

            harmony.Patch(
                target,
                transpiler: CreatePatch(
                    typeof(CatalogDiscardWarningPatch),
                    nameof(HandleDoneTranspiler)));
        }

        // Вызывается исключительно после открытия нашего магазина.
        internal static void RegisterCatalog(ItemRoster roster)
        {
            if (!PatchManager.IsCatalogDiscardWarningAvailable ||
                Campaign.Current == null || roster == null)
            {
                return;
            }

            try
            {
                InventoryState state = GameStateManager.Current?.ActiveState
                    as InventoryState;
                InventoryLogic logic = state?.InventoryLogic;

                if (logic == null || logic.IsTrading ||
                    !ReferenceEquals(logic.GetElementsInRoster(
                        InventoryLogic.InventorySide.OtherInventory), roster))
                {
                    return;
                }

                // Сохраняем исходные количества до действий игрока.
                CatalogState catalog = new CatalogState(state, roster);
                States.Remove(logic);
                States.Add(logic, catalog);
            }
            catch (Exception exception)
            {
                // При ошибке сохраняем штатное подтверждение.
                CheatLogger.Error("Не удалось отметить инвентарь чит-магазина.", exception);
            }
        }

        private static IEnumerable<CodeInstruction> HandleDoneTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            MethodInfo original = RequireMethod(
                typeof(InventoryLogic),
                "GetElementCountOnSide",
                typeof(InventoryLogic.InventorySide));
            MethodInfo replacement = RequireMethod(
                typeof(CatalogDiscardWarningPatch),
                nameof(GetDiscardCount),
                typeof(InventoryLogic),
                typeof(InventoryLogic.InventorySide));

            int index = -1;
            int matches = 0;

            for (int i = 1; i < codes.Count; i++)
            {
                if (codes[i].opcode != OpCodes.Callvirt ||
                    !Equals(codes[i].operand, original))
                {
                    continue;
                }

                if (i < 3 || codes[i - 1].opcode != OpCodes.Ldc_I4_0 ||
                    codes[i - 2].opcode != OpCodes.Ldfld ||
                    !(codes[i - 2].operand is FieldInfo field) ||
                    field.Name != "_inventoryLogic" ||
                    field.FieldType != typeof(InventoryLogic) ||
                    codes[i - 3].opcode != OpCodes.Ldarg_0)
                {
                    throw new InvalidOperationException("Catalog warning IL pattern mismatch.");
                }

                index = i;
                matches++;
            }

            if (matches != 1)
            {
                throw new InvalidOperationException(
                    "Catalog warning IL match count: " + matches);
            }

            // Меняем только один вызов, сохраняя метки и блоки IL.
            codes[index].opcode = OpCodes.Call;
            codes[index].operand = replacement;
            return codes;
        }

        private static int GetDiscardCount(
            InventoryLogic logic,
            InventoryLogic.InventorySide side)
        {
            // Сначала штатное значение, в том числе для всех других окон.
            int vanillaCount = logic.GetElementCountOnSide(side);

            if (vanillaCount == 0 || side != InventoryLogic.InventorySide.OtherInventory ||
                !States.TryGetValue(logic, out CatalogState catalog))
            {
                return vanillaCount;
            }

            try
            {
                InventoryState state = GameStateManager.Current?.ActiveState
                    as InventoryState;

                if (Campaign.Current == null || logic.IsTrading ||
                    !ReferenceEquals(state, catalog.Screen) ||
                    !ReferenceEquals(state.InventoryLogic, logic))
                {
                    return vanillaCount;
                }

                IReadOnlyList<ItemRosterElement> roster = logic.GetElementsInRoster(side);

                if (!ReferenceEquals(roster, catalog.Roster))
                    return vanillaCount;

                // Если слева появился новый предмет или увеличилось
                // количество исходного предмета, игрок может потерять
                // собственное имущество. Оставляем подтверждение.
                for (int i = 0; i < roster.Count; i++)
                {
                    ItemRosterElement element = roster[i];

                    if (element.Amount <= 0)
                        continue;

                    if (!catalog.InitialCounts.TryGetValue(
                            element.EquipmentElement, out int initialCount) ||
                        element.Amount > initialCount)
                    {
                        return vanillaCount;
                    }
                }

                // Слева остались только непринятые копии каталога.
                // Возвращаем ноль исключительно для проверки предупреждения.
                // Реальные инвентари и логика закрытия не меняются.
                return 0;
            }
            catch (Exception exception)
            {
                CheatLogger.Error("Ошибка проверки выбрасываемых предметов каталога.", exception);
                return vanillaCount;
            }
        }
    }
}
