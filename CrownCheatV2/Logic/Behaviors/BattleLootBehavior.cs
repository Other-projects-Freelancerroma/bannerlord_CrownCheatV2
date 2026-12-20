using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Behaviors
{
    internal sealed class BattleLootBehavior
        : CampaignBehaviorBase
    {
        public const string SettingKey =
            CheatKeys.PlayerLootKilledEnemies;

        // ==========================================
        // ДАННЫЕ О ТРОФЕЯХ
        // ==========================================

        private struct LootEntry
        {
            public Hero VictimHero;

            public EquipmentElement Equipment;
        }

        private sealed class PendingLoot
        {
            public readonly List<LootEntry> Entries =
                new List<LootEntry>();
        }

        private readonly object _syncRoot =
            new object();

        private readonly
            ConditionalWeakTable<MapEvent, PendingLoot>
            _pendingLoot =
                new ConditionalWeakTable<MapEvent, PendingLoot>();

        // ==========================================
        // ДОСТУПНОСТЬ
        // ==========================================

        internal static bool IsAvailable
        {
            get
            {
                return Campaign.Current != null &&
                       Campaign.Current.GetCampaignBehavior
                           <BattleLootBehavior>() != null;
            }
        }

        // ==========================================
        // РЕГИСТРАЦИЯ СОБЫТИЙ
        // ==========================================

        public override void RegisterEvents()
        {
            CampaignEvents.OnCollectLootsItemsEvent
                .AddNonSerializedListener(
                    this,
                    OnCollectLootItems);
        }

        // ==========================================
        // СОХРАНЕНИЯ
        // ==========================================

        public override void SyncData(IDataStore dataStore)
        {
            // Никакие данные мода не записываются
            // в сохранение кампании.
        }

        // ==========================================
        // ПРОВЕРКА ПРЕДМЕТА
        // ==========================================

        private static bool IsValidLoot(
            EquipmentElement equipment)
        {
            if (equipment.IsEmpty ||
                equipment.Item == null)
            {
                return false;
            }

            // Не вмешиваемся в квестовые предметы.

            if (equipment.IsQuestItem)
                return false;

            // Знамёна имеют отдельную
            // ванильную систему распределения.

            if (equipment.Item.IsBannerItem)
                return false;

            return true;
        }

        // ==========================================
        // ЗАПИСЬ ЭКИПИРОВКИ УБИТОГО ВРАГА
        // ==========================================

        internal void RecordEquipment(
            MapEvent mapEvent,
            Equipment equipment,
            Hero victimHero)
        {
            if (mapEvent == null ||
                equipment == null)
            {
                return;
            }

            lock (_syncRoot)
            {
                PendingLoot pending =
                    _pendingLoot.GetValue(
                        mapEvent,
                        key => new PendingLoot());

                for (
                    EquipmentIndex slot =
                        EquipmentIndex.WeaponItemBeginSlot;

                    slot < EquipmentIndex.NumEquipmentSetSlots;

                    slot++)
                {
                    EquipmentElement element =
                        equipment[slot];

                    if (!IsValidLoot(element))
                        continue;

                    pending.Entries.Add(
                        new LootEntry
                        {
                            VictimHero = victimHero,

                            Equipment = element
                        });
                }
            }
        }

        // ==========================================
        // ПРОВЕРКА СМЕРТИ ИМЕНОВАННОГО ГЕРОЯ
        // ==========================================

        private static bool IsConfirmedCasualty(
            Hero hero)
        {
            // Обычный боец.
            // Его состояние уже проверено в миссии.

            if (hero == null)
                return true;

            // Герой окончательно погиб.

            if (hero.IsDead)
                return true;

            // Смерть зарегистрирована игрой,
            // но ещё не завершена на глобальной карте.

            return hero.DeathMark ==
                   KillCharacterAction
                       .KillCharacterActionDetail
                       .DiedInBattle;
        }

        // ==========================================
        // ПЕРЕДАЧА ТРОФЕЕВ В ВАНИЛЬНУЮ ДОБЫЧУ
        // ==========================================

        private void OnCollectLootItems(
            PartyBase winnerParty,
            ItemRoster gainedLoots)
        {
            if (winnerParty == null ||
                winnerParty != PartyBase.MainParty ||
                gainedLoots == null)
            {
                return;
            }

            MobileParty mainParty =
                MobileParty.MainParty;

            if (mainParty == null)
                return;

            MapEvent mapEvent =
                mainParty.MapEvent;

            if (mapEvent == null)
                return;

            PendingLoot pending;

            lock (_syncRoot)
            {
                if (!_pendingLoot.TryGetValue(
                        mapEvent,
                        out pending))
                {
                    return;
                }

                // Трофеи конкретного сражения
                // обрабатываются только один раз.

                _pendingLoot.Remove(mapEvent);
            }

            try
            {
                ItemRoster guaranteedLoot =
                    new ItemRoster();

                // Формируем полный комплект
                // заработанных игроком трофеев.

                foreach (LootEntry entry in pending.Entries)
                {
                    if (!IsConfirmedCasualty(
                            entry.VictimHero))
                    {
                        continue;
                    }

                    if (!IsValidLoot(entry.Equipment))
                        continue;

                    guaranteedLoot.AddToCounts(
                        entry.Equipment,
                        1);
                }

                int addedItems = 0;

                // Дополняем ванильный список добычи.
                // Уже выпавшие одинаковые предметы
                // учитываются, а не дублируются.

                for (int i = 0;
                     i < guaranteedLoot.Count;
                     i++)
                {
                    ItemRosterElement required =
                        guaranteedLoot.GetElementCopyAtIndex(i);

                    EquipmentElement equipment =
                        required.EquipmentElement;

                    int requiredAmount =
                        required.Amount;

                    int existingIndex =
                        gainedLoots.FindIndexOfElement(
                            equipment);

                    int existingAmount = 0;

                    if (existingIndex >= 0)
                    {
                        existingAmount =
                            gainedLoots.GetElementNumber(
                                existingIndex);
                    }

                    int missingAmount =
                        requiredAmount - existingAmount;

                    if (missingAmount <= 0)
                        continue;

                    gainedLoots.AddToCounts(
                        equipment,
                        missingAmount);

                    addedItems += missingAmount;
                }

                if (addedItems > 0)
                {
                    CheatLogger.Info(
                        "Дополнительные личные трофеи: " +
                        addedItems);
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Ошибка обработки личных трофеев.",
                    exception);
            }
        }
    }
}