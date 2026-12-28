using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Actions
{
    internal enum DiplomacyOperation
    {
        DeclareWar,
        MakePeace,
        StartAlliance,
        EndAlliance,
        StartTrade,
        EndTrade
    }

    internal static class KingdomDiplomacyAction
    {
        internal sealed class State
        {
            internal bool Valid;
            internal bool CanAct;
            internal bool AtWar;
            internal bool Allied;
            internal bool Trading;
            internal bool AllianceCapacity;
            internal bool TradeCapacity;
            internal string AllianceStatus = "—";
            internal string TradeStatus = "—";

            internal bool Allows(DiplomacyOperation operation)
            {
                if (!Valid || !CanAct)
                    return false;

                switch (operation)
                {
                    case DiplomacyOperation.DeclareWar:
                        return !AtWar;
                    case DiplomacyOperation.MakePeace:
                        return AtWar;
                    case DiplomacyOperation.StartAlliance:
                        return !AtWar && !Allied && AllianceCapacity;
                    case DiplomacyOperation.EndAlliance:
                        return Allied;
                    case DiplomacyOperation.StartTrade:
                        return !AtWar && !Trading && TradeCapacity;
                    case DiplomacyOperation.EndTrade:
                        return Trading;
                    default:
                        return false;
                }
            }
        }

        internal static List<Kingdom> GetKingdoms()
        {
            if (Campaign.Current == null)
                return new List<Kingdom>();

            return Kingdom.All
                .Where(IsAvailable)
                .OrderBy(k => k.Name.ToString())
                .ThenBy(k => k.StringId)
                .ToList();
        }

        private static bool IsAvailable(Kingdom kingdom)
        {
            return kingdom != null &&
                !kingdom.IsEliminated &&
                kingdom.Name != null &&
                kingdom.RulingClan != null;
        }

        private static bool IsPairValid(Kingdom first, Kingdom second)
        {
            return Campaign.Current != null &&
                IsAvailable(first) &&
                IsAvailable(second) &&
                first != second &&
                Kingdom.All.Contains(first) &&
                Kingdom.All.Contains(second);
        }

        private static bool CanActNow()
        {
            return Campaign.Current != null &&
                Hero.MainHero != null &&
                !Hero.MainHero.IsPrisoner &&
                GameStateManager.Current?.ActiveState is MapState &&
                MobileParty.MainParty != null &&
                MobileParty.MainParty.MapEvent == null;
        }

        private static string FormatDuration(CampaignTime end)
        {
            return Math.Max(0d, Math.Ceiling(end.RemainingDaysFromNow))
                .ToString("0") + " дн.";
        }

        private static int CountTradeAgreements(
            ITradeAgreementsCampaignBehavior trade, Kingdom kingdom)
        {
            int count = 0;

            foreach (Kingdom other in Kingdom.All)
            {
                if (other != null && other != kingdom &&
                    !other.IsEliminated &&
                    trade.HasTradeAgreement(kingdom, other, out _))
                {
                    count++;
                }
            }

            return count;
        }

        internal static State Read(Kingdom first, Kingdom second)
        {
            var state = new State();

            if (!IsPairValid(first, second))
                return state;

            var campaign = Campaign.Current;
            var alliance = campaign.GetCampaignBehavior<IAllianceCampaignBehavior>();
            var trade = campaign.GetCampaignBehavior<ITradeAgreementsCampaignBehavior>();

            if (alliance == null || trade == null)
                return state;

            state.AtWar = first.IsAtWarWith(second);
            state.Allied = first.IsAllyWith(second);
            state.Trading = trade.HasTradeAgreement(first, second, out _);

            int allianceLimit = campaign.Models.AllianceModel.MaxNumberOfAlliances;
            state.AllianceCapacity =
                first.AlliedKingdoms.Count < allianceLimit &&
                second.AlliedKingdoms.Count < allianceLimit;

            var tradeModel = campaign.Models.TradeAgreementModel;
            state.TradeCapacity =
                CountTradeAgreements(trade, first) <
                    tradeModel.GetMaximumTradeAgreementCount(first) &&
                CountTradeAgreements(trade, second) <
                    tradeModel.GetMaximumTradeAgreementCount(second);

            state.AllianceStatus = state.Allied
                ? "Действует (" + FormatDuration(
                    alliance.GetAllianceEndDate(first, second)) + ")"
                : !state.AllianceCapacity ? "Достигнут лимит" : "Нет";

            state.TradeStatus = state.Trading
                ? "Действует (" + FormatDuration(
                    trade.GetTradeAgreementEndDate(first, second)) + ")"
                : !state.TradeCapacity ? "Достигнут лимит" : "Нет";

            state.Valid = true;
            state.CanAct = CanActNow();
            return state;
        }

        internal static string Apply(
            Kingdom first, Kingdom second, DiplomacyOperation operation)
        {
            try
            {
                State before = Read(first, second);
                if (!before.Allows(operation))
                    return "Действие недоступно: проверьте состояние отношений, лимиты и положение отряда.";

                var campaign = Campaign.Current;
                var alliance = campaign.GetCampaignBehavior<IAllianceCampaignBehavior>();
                var trade = campaign.GetCampaignBehavior<ITradeAgreementsCampaignBehavior>();

                switch (operation)
                {
                    case DiplomacyOperation.DeclareWar:
                        DeclareWarAction.ApplyByDefault(first, second);
                        break;

                    case DiplomacyOperation.MakePeace:
                        // Штатный мир без ежедневной дани.
                        MakePeaceAction.Apply(first, second);
                        break;

                    case DiplomacyOperation.StartAlliance:
                        alliance.StartAlliance(first, second);
                        break;

                    case DiplomacyOperation.EndAlliance:
                        alliance.EndAlliance(first, second);
                        break;

                    case DiplomacyOperation.StartTrade:
                        trade.MakeTradeAgreement(first, second,
                            campaign.Models.TradeAgreementModel
                                .GetTradeAgreementDurationInYears(first, second));
                        break;

                    case DiplomacyOperation.EndTrade:
                        trade.EndTradeAgreement(first, second);
                        break;
                }

                State after = Read(first, second);
                bool success = after.Valid;

                switch (operation)
                {
                    case DiplomacyOperation.DeclareWar: success &= after.AtWar; break;
                    case DiplomacyOperation.MakePeace: success &= !after.AtWar; break;
                    case DiplomacyOperation.StartAlliance: success &= after.Allied; break;
                    case DiplomacyOperation.EndAlliance: success &= !after.Allied; break;
                    case DiplomacyOperation.StartTrade: success &= after.Trading; break;
                    case DiplomacyOperation.EndTrade: success &= !after.Trading; break;
                }

                return success
                    ? $"{first.Name} — {second.Name}: {GetLabel(operation)} — выполнено."
                    : "Игра не подтвердила изменение. Проверьте текущие отношения.";
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Ошибка дипломатического действия.", ex);
                return "Ошибка дипломатического действия. Проверьте состояние отношений и журнал мода.";
            }
        }

        internal static string GetLabel(DiplomacyOperation operation)
        {
            switch (operation)
            {
                case DiplomacyOperation.DeclareWar: return "Объявить войну";
                case DiplomacyOperation.MakePeace: return "Заключить мир";
                case DiplomacyOperation.StartAlliance: return "Заключить союз";
                case DiplomacyOperation.EndAlliance: return "Расторгнуть союз";
                case DiplomacyOperation.StartTrade: return "Заключить торговое соглашение";
                case DiplomacyOperation.EndTrade: return "Расторгнуть торговое соглашение";
                default: return "Изменить отношения";
            }
        }
    }
}
