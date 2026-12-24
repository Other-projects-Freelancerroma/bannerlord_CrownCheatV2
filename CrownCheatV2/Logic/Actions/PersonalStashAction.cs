using System;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.UI;

using Helpers;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class PersonalStashAction
    {
        internal static ItemRoster GetStash()
        {
            return PersonalStashBehavior.GetCurrent()?.Stash;
        }

        // Доступ только в подходящем состоянии кампании.

        internal static bool CanAccess()
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null &&
                   !Hero.MainHero.IsPrisoner &&
                   MobileParty.MainParty != null &&
                   PartyBase.MainParty != null &&
                   PartyBase.MainParty.ItemRoster != null &&
                   GameStateManager.Current?.ActiveState is MapState &&
                   GetStash() != null &&
                   CampaignCheats.IsPartySuitableToUseCheat(
                       PartyBase.MainParty,
                       false);
        }

        internal static long GetItemCount()
        {
            ItemRoster stash = GetStash();

            long count = 0;

            if (stash != null)
            {
                foreach (ItemRosterElement element in stash)
                    count += element.Amount;
            }

            return count;
        }

        internal static double GetTotalWeight()
        {
            ItemRoster stash = GetStash();

            double weight = 0;

            if (stash != null)
            {
                foreach (ItemRosterElement element in stash)
                {
                    weight += element.GetRosterElementWeight();
                }
            }

            return weight;
        }

        // Открываем ванильный сундук с нашим ItemRoster.

        internal static void Open()
        {
            if (!CanAccess())
            {
                ShowMessage("Сейчас склад недоступен.");
                return;
            }

            try
            {
                ItemRoster stash = GetStash();

                InformationManager.HideTooltip();

                CrownCheatUI.OpenCatalog(
                    () => InventoryScreenHelper
                        .OpenScreenAsStash(stash));
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to open personal stash.",
                    exception);

                ShowMessage(
                    "Не удалось открыть личный склад.");
            }
        }

        // Перенос всего содержимого со склада в отряд.

        internal static void TakeAll()
        {
            if (!CanAccess())
            {
                ShowMessage("Сейчас склад недоступен.");
                return;
            }

            PersonalStashBehavior behavior =
                PersonalStashBehavior.GetCurrent();

            ItemRoster stash = behavior.Stash;
            ItemRoster inventory = PartyBase.MainParty.ItemRoster;

            if (stash.Count == 0)
                return;

            long movedCount = GetItemCount();

            ItemRoster backup = null;
            bool transferStarted = false;

            try
            {
                // Проверяем перенос на временной копии.

                backup = new ItemRoster(inventory);
                ItemRoster expected = new ItemRoster(backup);
                ItemRoster emptyStash = new ItemRoster();

                foreach (ItemRosterElement element in stash)
                {
                    if (element.EquipmentElement.Item == null ||
                        element.Amount <= 0)
                    {
                        throw new InvalidOperationException(
                            "Invalid personal stash item.");
                    }

                    int amount = GetAmount(expected, element);

                    if (amount > int.MaxValue - element.Amount)
                    {
                        throw new OverflowException(
                            "Too many items in one stack.");
                    }

                    expected.Add(element);

                    if (GetAmount(expected, element) !=
                        amount + element.Amount)
                    {
                        throw new InvalidOperationException(
                            "Personal stash transfer validation failed.");
                    }
                }

                // Используем только существующие предметы и
                // штатный метод ItemRoster.Add.

                transferStarted = true;

                foreach (ItemRosterElement element in stash)
                    inventory.Add(element);

                VerifyInventory(inventory, expected);

                // Очищаем склад только после успешной проверки.

                behavior.CompleteTakeAll(emptyStash);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Personal stash transfer failed.",
                    exception);

                if (transferStarted)
                {
                    try
                    {
                        // Восстанавливаем исходное содержимое.
                        // Сам склад при ошибке остаётся нетронутым.

                        inventory.Clear();

                        foreach (ItemRosterElement element in backup)
                            inventory.Add(element);

                        VerifyInventory(inventory, backup);
                    }
                    catch (Exception rollbackException)
                    {
                        CheatLogger.Error(
                            "Personal stash transfer rollback failed.",
                            rollbackException);

                        ShowMessage(
                            "Ошибка восстановления инвентаря. " +
                            "Не сохраняйте игру и загрузите последнее сохранение.");
                        return;
                    }
                }

                ShowMessage(
                    "Перенос отменён. Предметы остались на складе.");
                return;
            }

            CheatLogger.Info(
                "Personal stash emptied. Items: " + movedCount);

            ShowMessage(
                "Со склада забрано предметов: " + movedCount + ".");
        }

        private static void VerifyInventory(
            ItemRoster inventory,
            ItemRoster expected)
        {
            if (inventory.Count != expected.Count)
            {
                throw new InvalidOperationException(
                    "Unexpected inventory stack count.");
            }

            foreach (ItemRosterElement element in expected)
            {
                if (GetAmount(inventory, element) != element.Amount)
                {
                    throw new InvalidOperationException(
                        "Unexpected inventory item count.");
                }
            }
        }

        private static int GetAmount(
            ItemRoster roster,
            ItemRosterElement element)
        {
            int index = roster.FindIndexOfElement(
                element.EquipmentElement);

            return index < 0
                ? 0
                : roster.GetElementNumber(index);
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}