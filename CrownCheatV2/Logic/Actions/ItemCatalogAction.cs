using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.UI;
using CrownCheatV2.UI.Patches;

using Helpers;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Actions
{
    internal static class ItemCatalogAction
    {
        public const int DefaultCount = 10;
        public const int MaxCount = 100;

        // ==========================================
        // ВСЕ ПРЕДМЕТЫ ИГРЫ
        // ==========================================

        internal static List<ItemObject> GetAllItems()
        {
            if (Game.Current == null)
                return new List<ItemObject>();

            return Game.Current.ObjectManager
                .GetObjectTypeList<ItemObject>()
                .Where(item => item != null)
                .ToList();
        }

        // ==========================================
        // КУЗНЕЧНЫЕ МАТЕРИАЛЫ
        // ==========================================

        internal static HashSet<ItemObject>
            GetCraftingMaterials()
        {
            var result = new HashSet<ItemObject>();

            if (Campaign.Current == null)
                return result;

            var model =
                Campaign.Current.Models.SmithingModel;

            if (model == null)
                return result;

            for (int i = 0;
                 i < (int)CraftingMaterials.NumCraftingMats;
                 i++)
            {
                ItemObject item =
                    model.GetCraftingMaterialItem(
                        (CraftingMaterials)i);

                if (item != null)
                    result.Add(item);
            }

            return result;
        }

        // ==========================================
        // ДОПУСТИМЫЕ МОДИФИКАТОРЫ ПРЕДМЕТА
        // ==========================================

        internal static IEnumerable<ItemModifier>
            GetModifiers(ItemObject item)
        {
            ItemModifierGroup group =
                item?.ItemComponent?.ItemModifierGroup;

            if (group == null)
                yield break;

            // Специальная группа стартовой
            // экипировки спутников.

            if (group.StringId == "companion")
                yield break;

            foreach (ItemModifier modifier
                     in group.ItemModifiers)
            {
                if (modifier != null)
                    yield return modifier;
            }
        }

        // ==========================================
        // ДОСТУПНЫЕ УРОВНИ КАЧЕСТВА
        // ==========================================

        internal static HashSet<ItemQuality>
            GetAvailableQualities(
                IEnumerable<ItemObject> items)
        {
            var result = new HashSet<ItemQuality>();

            foreach (ItemObject item in items)
            {
                if (item == null)
                    continue;

                result.Add(ItemQuality.Common);

                foreach (ItemModifier modifier
                         in GetModifiers(item))
                {
                    result.Add(modifier.ItemQuality);
                }
            }

            return result;
        }

        // ==========================================
        // СОЗДАНИЕ ВЕРСИЙ ПРЕДМЕТА
        // ==========================================

        private static IEnumerable<EquipmentElement>
            GetItemVariants(
                ItemObject item,
                ItemQuality? quality)
        {
            if (item == null)
                yield break;

            // null означает все варианты качества.
            // Common включает обычный предмет.

            if (!quality.HasValue ||
                quality.Value == ItemQuality.Common)
            {
                yield return new EquipmentElement(item);
            }

            foreach (ItemModifier modifier
                     in GetModifiers(item).Distinct())
            {
                if (quality.HasValue &&
                    modifier.ItemQuality != quality.Value)
                {
                    continue;
                }

                yield return new EquipmentElement(
                    item,
                    modifier);
            }
        }

        // ==========================================
        // ОТКРЫТИЕ КАТАЛОГА
        // ==========================================

        internal static void Open(
            IEnumerable<ItemObject> items,
            int count,
            ItemQuality? quality)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                MobileParty.MainParty == null ||
                !(GameStateManager.Current?.ActiveState
                    is MapState))
            {
                ShowMessage(
                    "Магазин доступен на глобальной карте.");

                return;
            }

            if (!CampaignCheats.IsPartySuitableToUseCheat(
                    PartyBase.MainParty,
                    false))
            {
                ShowMessage(
                    "Сейчас открыть магазин невозможно.");

                return;
            }

            if (count < 1 || count > MaxCount)
            {
                ShowMessage(
                    "Введите количество от 1 до " +
                    MaxCount + ".");

                return;
            }

            try
            {
                List<ItemObject> selectedItems =
                    items
                        .Where(item => item != null)
                        .Distinct()
                        .ToList();

                if (selectedItems.Count == 0)
                {
                    ShowMessage(
                        "По выбранным фильтрам " +
                        "предметы не найдены.");

                    return;
                }

                // Создаём временный каталог.
                // Инвентарь игрока пока не изменяем.

                ItemRoster roster = new ItemRoster();

                int variantCount = 0;

                foreach (ItemObject item in selectedItems)
                {
                    foreach (EquipmentElement element
                             in GetItemVariants(item, quality))
                    {
                        roster.AddToCounts(
                            element,
                            count);

                        variantCount++;
                    }
                }

                if (variantCount == 0)
                {
                    ShowMessage(
                        "Предметы выбранного качества " +
                        "не найдены.");

                    return;
                }

                InformationManager.HideTooltip();

                // Открываем штатный игровой инвентарь
                // с последующим возвратом в чит-меню.

                CrownCheatUI.OpenCatalog(
                    () =>
                    {
                        InventoryScreenHelper.OpenScreenAsReceiveItems(
                            roster,
                            new TextObject("Магазин предметов"),
                            null);

                        CatalogDiscardWarningPatch.RegisterCatalog(roster);
                    });

                CheatLogger.Info(
                    "Item catalog opened. Variants: " +
                    variantCount +
                    ", count per variant: " + count +
                    ", quality: " +
                    (quality.HasValue
                        ? quality.Value.ToString()
                        : "All"));
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to open item catalog.",
                    exception);

                ShowMessage(
                    "Не удалось открыть магазин. " +
                    "Подробности в журнале CrownCheatV2.");
            }
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}