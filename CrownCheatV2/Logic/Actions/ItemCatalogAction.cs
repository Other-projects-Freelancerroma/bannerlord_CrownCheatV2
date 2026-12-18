using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.UI;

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
        // ОТКРЫТИЕ КАТАЛОГА
        // ==========================================

        internal static void Open(
            IEnumerable<ItemObject> items,
            int count)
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

                foreach (ItemObject item in selectedItems)
                {
                    roster.AddToCounts(
                        item,
                        count);
                }

                InformationManager.HideTooltip();

                CrownCheatUI.Close();

                // Открываем штатный игровой инвентарь
                // в режиме получения предметов.

                InventoryScreenHelper.OpenScreenAsReceiveItems(
                    roster,
                    new TextObject("Магазин предметов"),
                    null);

                CheatLogger.Info(
                    "Item catalog opened. Types: " +
                    selectedItems.Count +
                    ", count per type: " + count);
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