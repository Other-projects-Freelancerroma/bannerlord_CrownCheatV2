using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class SettlementTransferAction
    {
        public static List<Settlement> GetSettlements(string search)
        {
            if (Campaign.Current == null)
                return new List<Settlement>();

            string query = (search ?? "").Trim();

            return Settlement.All
                .Where(s => s != null
                    && (s.IsTown || s.IsCastle)
                    && s.Town != null
                    && s.Name != null
                    && (query.Length == 0
                        || s.Name.ToString().IndexOf(
                            query,
                            StringComparison.CurrentCultureIgnoreCase) >= 0))
                .OrderBy(s => s.Name.ToString())
                .ThenBy(s => s.StringId)
                .ToList();
        }

        public static List<Kingdom> GetKingdoms()
        {
            if (Campaign.Current == null)
                return new List<Kingdom>();

            return Kingdom.All
                .Where(k => k != null
                    && !k.IsEliminated
                    && k.Name != null)
                .OrderBy(k => k.Name.ToString())
                .ThenBy(k => k.StringId)
                .ToList();
        }

        public static bool IsEligibleClan(
            Clan clan,
            Kingdom kingdom)
        {
            if (Campaign.Current == null
                || clan == null
                || clan.IsEliminated
                || clan.IsBanditFaction
                || clan.IsUnderMercenaryService
                || clan.Kingdom != kingdom)
            {
                return false;
            }

            // Вне королевства разрешаем передачу
            // только собственному клану.

            if (kingdom == null && clan != Clan.PlayerClan)
                return false;

            if (kingdom != null && kingdom.IsEliminated)
                return false;

            Hero leader = clan.Leader;

            return leader != null
                && leader.IsAlive
                && !leader.IsChild
                && leader.Clan == clan;
        }

        public static List<Clan> GetClans(Kingdom kingdom)
        {
            if (Campaign.Current == null)
                return new List<Clan>();

            if (kingdom == null)
            {
                Clan player = Clan.PlayerClan;

                return IsEligibleClan(player, null)
                    ? new List<Clan> { player }
                    : new List<Clan>();
            }

            return Clan.All
                .Where(c => IsEligibleClan(c, kingdom)
                    && c.Name != null)
                .OrderBy(c => c.Name.ToString())
                .ThenBy(c => c.StringId)
                .ToList();
        }

        public static bool CanTransfer(
            Settlement settlement,
            Clan recipient,
            Kingdom kingdom,
            Clan expectedOwner,
            out string error)
        {
            error = null;

            if (Campaign.Current == null
                || Hero.MainHero == null
                || !(GameStateManager.Current?.ActiveState is MapState)
                || MobileParty.MainParty == null
                || MobileParty.MainParty.MapEvent != null
                || Hero.MainHero.IsPrisoner)
            {
                error =
                    "Передача доступна на глобальной карте, " +
                    "вне боя и плена.";
            }
            else if (settlement == null
                || !(settlement.IsTown || settlement.IsCastle)
                || settlement.Town == null)
            {
                error = "Выберите город или замок.";
            }
            else if (settlement.OwnerClan == null
                || settlement.OwnerClan != expectedOwner)
            {
                error =
                    "Владелец поселения изменился или не назначен.";
            }
            else if (settlement.IsUnderSiege
                || settlement.Party?.MapEvent != null)
            {
                error =
                    "Нельзя передавать поселение во время осады или боя.";
            }
            else if (settlement.Town.IsOwnerUnassigned)
            {
                error =
                    "Дождитесь завершения распределения поселения.";
            }
            else if (!IsEligibleClan(recipient, kingdom))
            {
                error =
                    "Выбранный клан больше не доступен для передачи.";
            }
            else if (settlement.OwnerClan == recipient)
            {
                error =
                    "Этот клан уже владеет поселением.";
            }

            return error == null;
        }

        public static void Transfer(
            Settlement settlement,
            Clan recipient,
            Kingdom kingdom,
            Clan expectedOwner)
        {
            if (!CanTransfer(
                settlement,
                recipient,
                kingdom,
                expectedOwner,
                out string error))
            {
                ShowMessage(error);
                return;
            }

            try
            {
                ChangeOwnerOfSettlementAction.ApplyByDefault(
                    recipient.Leader,
                    settlement);

                if (settlement.OwnerClan == recipient)
                {
                    ShowMessage(
                        settlement.Name +
                        " передано клану " +
                        recipient.Name + ".");

                    CheatLogger.Info(
                        "Settlement transferred: " +
                        settlement.StringId +
                        " -> " +
                        recipient.StringId);
                }
                else
                {
                    ShowMessage(
                        "Игра не подтвердила смену владельца.");
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Не удалось передать поселение.",
                    exception);

                ShowMessage(
                    "Ошибка передачи. Проверьте владельца " +
                    "поселения и журнал мода.");
            }
        }

        public static void ShowMessage(string text)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(text));
        }
    }
}