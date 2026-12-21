using System;
using System.Runtime.CompilerServices;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    internal static class CatalogSelectionMemory
    {
        // ==========================================
        // СОСТОЯНИЕ МАГАЗИНА
        // ==========================================

        private sealed class ItemCatalogState
        {
            public string Category;
            public string Type;
            public string Tier;
            public string Culture;
            public string Quality;
            public string Count;
        }

        // ==========================================
        // СОСТОЯНИЕ НАБОРА ВОЙСК
        // ==========================================

        private sealed class TroopCatalogState
        {
            public string Category;
            public string Origin;
            public string CultureId;
            public string Count;
        }

        // ==========================================
        // СОСТОЯНИЕ КАМПАНИИ
        // ==========================================

        private sealed class CampaignState
        {
            public ItemCatalogState ItemCatalog;
            public TroopCatalogState TroopCatalog;
        }

        private static readonly ConditionalWeakTable<
            Campaign, CampaignState> States =
                new ConditionalWeakTable<
                    Campaign, CampaignState>();

        // ==========================================
        // ЗАПОМИНАНИЕ ВЫБОРА
        // ==========================================

        internal static void Capture(
            Campaign campaign,
            MBBindingList<ItemVM> items)
        {
            if (campaign == null || items == null)
                return;

            foreach (ItemVM item in items)
            {
                if (item is ItemCatalogVM itemCatalog)
                {
                    CampaignState state = States.GetValue(
                        campaign,
                        key => new CampaignState());

                    state.ItemCatalog = CaptureItemCatalog(
                        itemCatalog);
                }
                else if (item is TroopRecruiterVM troopCatalog)
                {
                    CampaignState state = States.GetValue(
                        campaign,
                        key => new CampaignState());

                    state.TroopCatalog = CaptureTroopCatalog(
                        troopCatalog);
                }
            }
        }

        private static ItemCatalogState CaptureItemCatalog(
            ItemCatalogVM vm)
        {
            return new ItemCatalogState
            {
                Category = vm.SelectedCategoryName,
                Type = vm.SelectedTypeName,
                Tier = vm.SelectedTierName,
                Culture = vm.SelectedCultureName,
                Quality = vm.SelectedQualityName,

                Count = NormalizeCount(
                    vm.CountText,
                    ItemCatalogAction.DefaultCount,
                    ItemCatalogAction.MaxCount)
            };
        }

        private static TroopCatalogState CaptureTroopCatalog(
            TroopRecruiterVM vm)
        {
            string cultureId = null;

            int index = vm.SelectedCultureIndex;

            if (index >= 0 &&
                index < vm.CultureOptions.Count)
            {
                cultureId = vm.CultureOptions[index]
                    .Culture?.StringId;
            }

            return new TroopCatalogState
            {
                Category = vm.SelectedCategoryName,
                Origin = vm.SelectedCultureName,
                CultureId = cultureId,

                Count = NormalizeCount(
                    vm.CountText,
                    TroopRecruitAction.DefaultCount,
                    TroopRecruitAction.MaxCount)
            };
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ ВЫБОРА
        // ==========================================

        internal static void Restore(
            Campaign campaign,
            MBBindingList<ItemVM> items)
        {
            if (campaign == null || items == null)
                return;

            if (!States.TryGetValue(
                campaign,
                out CampaignState state))
            {
                return;
            }

            foreach (ItemVM item in items)
            {
                if (item is ItemCatalogVM itemCatalog &&
                    state.ItemCatalog != null)
                {
                    RestoreItemCatalog(
                        itemCatalog,
                        state.ItemCatalog);
                }
                else if (item is TroopRecruiterVM troopCatalog &&
                         state.TroopCatalog != null)
                {
                    RestoreTroopCatalog(
                        troopCatalog,
                        state.TroopCatalog);
                }
            }
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ МАГАЗИНА
        // ==========================================

        private static void RestoreItemCatalog(
            ItemCatalogVM vm,
            ItemCatalogState state)
        {
            // Сначала категория, затем зависимый
            // от неё список типов.

            bool categoryRestored = RestoreOption(
                vm.CategoryOptions.Count,
                index => vm.CategoryOptions[index].Name,
                state.Category,
                index => vm.SelectedCategoryIndex = index);

            if (categoryRestored)
            {
                RestoreOption(
                    vm.TypeOptions.Count,
                    index => vm.TypeOptions[index].Name,
                    state.Type,
                    index => vm.SelectedTypeIndex = index);
            }

            // Уровень и культура.

            RestoreOption(
                vm.TierOptions.Count,
                index => vm.TierOptions[index].Name,
                state.Tier,
                index => vm.SelectedTierIndex = index);

            RestoreOption(
                vm.CultureOptions.Count,
                index => vm.CultureOptions[index].Name,
                state.Culture,
                index => vm.SelectedCultureIndex = index);

            // Качество восстанавливаем последним,
            // после обновления всех фильтров.

            if (vm.CanSelectQuality)
            {
                RestoreOption(
                    vm.QualityOptions.Count,
                    index => vm.QualityOptions[index].Name,
                    state.Quality,
                    index => vm.SelectedQualityIndex = index);
            }

            vm.CountText = NormalizeCount(
                state.Count,
                ItemCatalogAction.DefaultCount,
                ItemCatalogAction.MaxCount);
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ НАБОРА ВОЙСК
        // ==========================================

        private static void RestoreTroopCatalog(
            TroopRecruiterVM vm,
            TroopCatalogState state)
        {
            bool categoryRestored = RestoreOption(
                vm.CategoryOptions.Count,
                index => vm.CategoryOptions[index].Name,
                state.Category,
                index => vm.SelectedCategoryIndex = index);

            if (categoryRestored)
            {
                int originIndex = -1;

                // Для культур сначала ищем
                // совпадение по игровому идентификатору.

                if (!string.IsNullOrEmpty(state.CultureId))
                {
                    for (int i = 0;
                         i < vm.CultureOptions.Count;
                         i++)
                    {
                        RecruitCultureVM option =
                            vm.CultureOptions[i];

                        if (option.Culture?.StringId ==
                                state.CultureId &&
                            option.Name == state.Origin)
                        {
                            originIndex = i;
                            break;
                        }
                    }
                }

                // Для остальных вариантов используем имя.

                if (originIndex < 0)
                {
                    originIndex = FindOption(
                        vm.CultureOptions.Count,
                        index => vm.CultureOptions[index].Name,
                        state.Origin);
                }

                if (originIndex >= 0)
                    vm.SelectedCultureIndex = originIndex;
            }

            vm.CountText = NormalizeCount(
                state.Count,
                TroopRecruitAction.DefaultCount,
                TroopRecruitAction.MaxCount);
        }

        // ==========================================
        // ПОИСК И ВОССТАНОВЛЕНИЕ ВАРИАНТА
        // ==========================================

        private static bool RestoreOption(
            int count,
            Func<int, string> getName,
            string savedName,
            Action<int> select)
        {
            int index = FindOption(
                count,
                getName,
                savedName);

            if (index < 0)
                return false;

            select(index);

            return true;
        }

        private static int FindOption(
            int count,
            Func<int, string> getName,
            string savedName)
        {
            if (string.IsNullOrEmpty(savedName))
                return -1;

            for (int i = 0; i < count; i++)
            {
                if (string.Equals(
                    getName(i),
                    savedName,
                    StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        // ==========================================
        // ПРОВЕРКА КОЛИЧЕСТВА
        // ==========================================

        private static string NormalizeCount(
            string text,
            int defaultCount,
            int maxCount)
        {
            if (!int.TryParse(text, out int count) ||
                count < 1 ||
                count > maxCount)
            {
                return defaultCount.ToString();
            }

            return count.ToString();
        }
    }
}