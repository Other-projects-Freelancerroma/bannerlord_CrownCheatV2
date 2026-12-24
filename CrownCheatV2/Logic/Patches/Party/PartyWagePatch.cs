using System;
using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyWagePatch
    {
        private const string NavalWageTypeName =
            "NavalDLC.GameComponents.NavalDLCPartyWageModel";

        private const string NavalFinanceTypeName =
            "NavalDLC.GameComponents.NavalDLCClanFinanceModel";

        private static readonly HashSet<string> LoggedPaths =
            new HashSet<string>();

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo modelPrefix = RequireMethod(
                typeof(PartyWagePatch),
                nameof(WageModelPrefix),
                typeof(bool),
                typeof(MobileParty),
                typeof(ExplainedNumber).MakeByRefType(),
                typeof(MethodBase));

            MethodInfo totalPrefix = AccessTools.DeclaredMethod(
                typeof(PartyWagePatch),
                nameof(TotalWagePrefix));

            MethodInfo explainedPrefix = AccessTools.DeclaredMethod(
                typeof(PartyWagePatch),
                nameof(TotalWageExplainedPrefix));

            MethodInfo financePrefix = AccessTools.DeclaredMethod(
                typeof(PartyWagePatch),
                nameof(FinanceWagePrefix));

            if (totalPrefix == null ||
                explainedPrefix == null ||
                financePrefix == null)
            {
                throw new MissingMethodException(
                    typeof(PartyWagePatch).FullName,
                    "Wage prefixes");
            }

            Type navalWage = AccessTools.TypeByName(NavalWageTypeName);
            Type navalFinance = AccessTools.TypeByName(NavalFinanceTypeName);

            MethodInfo baseWage =
                RequireWageMethod(typeof(DefaultPartyWageModel));

            MethodInfo baseFinance =
                RequireFinanceMethod(typeof(DefaultClanFinanceModel));

            MethodInfo navalWageMethod = navalWage == null
                ? null
                : RequireWageMethod(navalWage);

            MethodInfo navalFinanceMethod = navalFinance == null
                ? null
                : RequireFinanceMethod(navalFinance);

            MethodInfo total = AccessTools.PropertyGetter(
                typeof(MobileParty),
                nameof(MobileParty.TotalWage));

            MethodInfo explained = AccessTools.PropertyGetter(
                typeof(MobileParty),
                nameof(MobileParty.TotalWageExplained));

            if (total == null ||
                total.ReturnType != typeof(int) ||
                explained == null ||
                explained.ReturnType != typeof(ExplainedNumber))
            {
                throw new MissingMethodException(
                    typeof(MobileParty).FullName,
                    "TotalWage / TotalWageExplained");
            }

            // Модели жалования. Для защищённого отряда
            // возвращаем 0 до вычисления любых коэффициентов.
            harmony.Patch(
                baseWage,
                prefix: new HarmonyMethod(modelPrefix));

            if (navalWageMethod != null)
            {
                harmony.Patch(
                    navalWageMethod,
                    prefix: new HarmonyMethod(modelPrefix));
            }

            // Единые игровые свойства жалования.
            // Их используют сводки, подсказки и финансирование.
            harmony.Patch(
                total,
                prefix: new HarmonyMethod(totalPrefix));

            harmony.Patch(
                explained,
                prefix: new HarmonyMethod(explainedPrefix));

            // Реальный расчёт списания денег и штрафа за неуплату.
            harmony.Patch(
                baseFinance,
                prefix: new HarmonyMethod(financePrefix));

            if (navalFinanceMethod != null)
            {
                harmony.Patch(
                    navalFinanceMethod,
                    prefix: new HarmonyMethod(financePrefix));
            }

            CheatLogger.Info(
                "Wage models installed. Naval wage: " +
                (navalWageMethod != null) +
                "; naval finance: " +
                (navalFinanceMethod != null));
        }

        // ==========================================
        // ИГРОВЫЕ МОДЕЛИ И СВОЙСТВА
        // ==========================================

        private static bool WageModelPrefix(
            bool __2,
            MobileParty __0,
            ref ExplainedNumber __result,
            MethodBase __originalMethod)
        {
            if (!ShouldWaiveWage(__0))
                return true;

            __result = new ExplainedNumber(0f, __2, null);

            LogOnce(__originalMethod.DeclaringType.Name +
                ".GetTotalWage");

            return false;
        }

        private static bool TotalWagePrefix(
            MobileParty __instance,
            ref int __result)
        {
            if (!ShouldWaiveWage(__instance))
                return true;

            __result = 0;

            LogOnce("MobileParty.TotalWage");

            return false;
        }

        private static bool TotalWageExplainedPrefix(
            MobileParty __instance,
            ref ExplainedNumber __result)
        {
            if (!ShouldWaiveWage(__instance))
                return true;

            __result = new ExplainedNumber(0f, true, null);

            LogOnce("MobileParty.TotalWageExplained");

            return false;
        }

        // ==========================================
        // ФАКТИЧЕСКОЕ СПИСАНИЕ ЖАЛОВАНИЯ
        // ==========================================

        private static bool FinanceWagePrefix(
            MobileParty __0,
            bool __2,
            ref int __result,
            MethodBase __originalMethod)
        {
            if (!ShouldWaiveWage(__0))
                return true;

            // При просмотре финансов нельзя изменять состояние.
            // При реальной выплате задолженность по жалованию
            // отсутствует, как и при ванильном нулевом жаловании.
            if (__2)
                __0.HasUnpaidWages = 0f;

            __result = 0;

            LogOnce(__originalMethod.DeclaringType.Name +
                ".CalculatePartyWage/" +
                (__2 ? "withdrawal" : "preview"));

            return false;
        }

        // ==========================================
        // ЧЕТЫРЕ НЕЗАВИСИМЫЕ КАТЕГОРИИ
        // ==========================================

        private static bool ShouldWaiveWage(MobileParty party)
        {
            if (!PatchManager.IsPartyWageAvailable ||
                Campaign.Current == null ||
                Hero.MainHero == null ||
                party == null)
            {
                return false;
            }

            Clan playerClan = Clan.PlayerClan;

            if (playerClan == null || MobileParty.MainParty == null)
                return false;

            if (party == MobileParty.MainParty)
                return CheatSettings.Get(CheatKeys.PartyNoWages);

            if (party.IsCaravan)
            {
                Hero owner = party.Owner;

                return owner != null &&
                       owner.Clan == playerClan &&
                       CheatSettings.Get(CheatKeys.ClanNoCaravanWages);
            }

            if (party.IsGarrison)
            {
                Settlement settlement =
                    party.GarrisonPartyComponent?.Settlement;

                return settlement != null &&
                       (settlement.IsTown || settlement.IsCastle) &&
                       settlement.OwnerClan == playerClan &&
                       CheatSettings.Get(CheatKeys.ClanNoGarrisonWages);
            }

            return party.IsLordParty &&
                   party.ActualClan == playerClan &&
                   CheatSettings.Get(CheatKeys.ClanNoPartyWages);
        }

        // ==========================================
        // ДИАГНОСТИКА И ПРОВЕРКА СИГНАТУР
        // ==========================================

        private static void LogOnce(string path)
        {
            lock (LoggedPaths)
            {
                if (!LoggedPaths.Add(path))
                    return;

                CheatLogger.Info("Wage waived via " + path);
            }
        }

        private static MethodInfo RequireWageMethod(Type type)
        {
            MethodInfo method = RequireMethod(
                type,
                "GetTotalWage",
                typeof(MobileParty),
                typeof(TroopRoster),
                typeof(bool));

            if (method.ReturnType != typeof(ExplainedNumber))
                throw new MissingMethodException(type.FullName, method.Name);

            return method;
        }

        private static MethodInfo RequireFinanceMethod(Type type)
        {
            MethodInfo method = RequireMethod(
                type,
                "CalculatePartyWage",
                typeof(MobileParty),
                typeof(int),
                typeof(bool));

            if (method.ReturnType != typeof(int))
                throw new MissingMethodException(type.FullName, method.Name);

            return method;
        }

        private static MethodInfo RequireMethod(
            Type type,
            string name,
            params Type[] parameters)
        {
            MethodInfo method = AccessTools.DeclaredMethod(
                type,
                name,
                parameters);

            if (method == null)
                throw new MissingMethodException(type.FullName, name);

            return method;
        }
    }
}
