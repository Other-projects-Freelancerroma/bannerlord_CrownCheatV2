using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Patches.Settlements
{
    internal static class SettlementGrowthPatch
    {
        internal const string FoodKey =
            CheatKeys.ClanExtraTownFood;

        internal const string LoyaltyKey =
            CheatKeys.ClanExtraTownLoyalty;

        internal const string SecurityKey =
            CheatKeys.ClanExtraTownSecurity;

        internal const string ProsperityKey =
            CheatKeys.ClanExtraTownProsperity;

        internal const string MilitiaKey =
            CheatKeys.ClanExtraTownMilitia;

        private static readonly TextObject FoodDescription =
            new TextObject("{=!}CrownCheat: продовольствие");

        private static readonly TextObject LoyaltyDescription =
            new TextObject("{=!}CrownCheat: верность");

        private static readonly TextObject SecurityDescription =
            new TextObject("{=!}CrownCheat: безопасность");

        private static readonly TextObject ProsperityDescription =
            new TextObject("{=!}CrownCheat: благополучие");

        private static readonly TextObject HearthDescription =
            new TextObject("{=!}CrownCheat: очаги деревни");

        private static readonly TextObject MilitiaDescription =
            new TextObject("{=!}CrownCheat: ополчение");

        // ==========================================
        // РЕГИСТРАЦИЯ ПРОДОВОЛЬСТВИЯ
        // ==========================================

        internal static void InstallFood(
            Harmony harmony)
        {
            InstallPostfix(
                harmony,
                typeof(DefaultSettlementFoodModel),
                "CalculateTownFoodStocksChange",
                nameof(FoodPostfix),
                typeof(Town),
                typeof(bool),
                typeof(bool));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ ВЕРНОСТИ
        // ==========================================

        internal static void InstallLoyalty(
            Harmony harmony)
        {
            InstallPostfix(
                harmony,
                typeof(DefaultSettlementLoyaltyModel),
                "CalculateLoyaltyChange",
                nameof(LoyaltyPostfix),
                typeof(Town),
                typeof(bool));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ БЕЗОПАСНОСТИ
        // ==========================================

        internal static void InstallSecurity(
            Harmony harmony)
        {
            InstallPostfix(
                harmony,
                typeof(DefaultSettlementSecurityModel),
                "CalculateSecurityChange",
                nameof(SecurityPostfix),
                typeof(Town),
                typeof(bool));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ БЛАГОПОЛУЧИЯ
        // ==========================================

        internal static void InstallProsperity(
            Harmony harmony)
        {
            InstallPostfix(
                harmony,
                typeof(DefaultSettlementProsperityModel),
                "CalculateProsperityChange",
                nameof(ProsperityPostfix),
                typeof(Town),
                typeof(bool));

            InstallPostfix(
                harmony,
                typeof(DefaultSettlementProsperityModel),
                "CalculateHearthChange",
                nameof(HearthPostfix),
                typeof(Village),
                typeof(bool));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ ОПОЛЧЕНИЯ
        // ==========================================

        internal static void InstallMilitia(
            Harmony harmony)
        {
            InstallPostfix(
                harmony,
                typeof(DefaultSettlementMilitiaModel),
                "CalculateMilitiaChange",
                nameof(MilitiaPostfix),
                typeof(Settlement),
                typeof(bool));
        }

        // ==========================================
        // ПРОДОВОЛЬСТВИЕ
        // ==========================================

        private static void FoodPostfix(
            Town __0,
            ref ExplainedNumber __result)
        {
            if (!IsPlayerTown(__0))
                return;

            AddBonus(
                FoodKey,
                FoodDescription,
                ref __result);
        }

        // ==========================================
        // ВЕРНОСТЬ
        // ==========================================

        private static void LoyaltyPostfix(
            Town __0,
            ref ExplainedNumber __result)
        {
            if (!IsPlayerTown(__0))
                return;

            AddBonus(
                LoyaltyKey,
                LoyaltyDescription,
                ref __result);
        }

        // ==========================================
        // БЕЗОПАСНОСТЬ
        // ==========================================

        private static void SecurityPostfix(
            Town __0,
            ref ExplainedNumber __result)
        {
            if (!IsPlayerTown(__0))
                return;

            AddBonus(
                SecurityKey,
                SecurityDescription,
                ref __result);
        }

        // ==========================================
        // БЛАГОПОЛУЧИЕ
        // ==========================================

        private static void ProsperityPostfix(
            Town __0,
            ref ExplainedNumber __result)
        {
            if (!IsPlayerTown(__0))
                return;

            AddBonus(
                ProsperityKey,
                ProsperityDescription,
                ref __result);
        }

        // ==========================================
        // ОЧАГИ ДЕРЕВЕНЬ
        // ==========================================

        private static void HearthPostfix(
            Village __0,
            ref ExplainedNumber __result)
        {
            if (__0 == null ||
                !IsPlayerSettlement(
                    __0.Settlement))
            {
                return;
            }

            // Деревни получают 20% бонуса
            // благополучия в виде очагов.

            AddBonus(
                ProsperityKey,
                HearthDescription,
                ref __result,
                0.2f);
        }

        // ==========================================
        // ОПОЛЧЕНИЕ
        // ==========================================

        private static void MilitiaPostfix(
            Settlement __0,
            ref ExplainedNumber __result)
        {
            if (!IsPlayerSettlement(__0))
                return;

            AddBonus(
                MilitiaKey,
                MilitiaDescription,
                ref __result);
        }

        // ==========================================
        // ПРОВЕРКА ВЛАДЕЛЬЦА
        // ==========================================

        private static bool IsPlayerClan(
            Clan clan)
        {
            if (Campaign.Current == null)
                return false;

            Clan playerClan =
                Clan.PlayerClan;

            return playerClan != null &&
                   clan == playerClan;
        }

        private static bool IsPlayerTown(
            Town town)
        {
            return town != null &&
                   IsPlayerClan(town.OwnerClan);
        }

        private static bool IsPlayerSettlement(
            Settlement settlement)
        {
            return settlement != null &&
                   IsPlayerClan(settlement.OwnerClan);
        }

        // ==========================================
        // ДОБАВЛЕНИЕ БОНУСА
        // ==========================================

        private static void AddBonus(
            string settingKey,
            TextObject description,
            ref ExplainedNumber result,
            float multiplier = 1f)
        {
            int value =
                CheatSettings.GetInt(settingKey);

            // Диапазон уже проверен
            // при записи настройки.
            //
            // Добавляем исключительно
            // положительный бонус.

            if (value <= 0)
                return;

            result.Add(
                value * multiplier,
                description);
        }

        // ==========================================
        // БЕЗОПАСНАЯ РЕГИСТРАЦИЯ
        // ==========================================

        private static void InstallPostfix(
            Harmony harmony,
            Type targetType,
            string targetName,
            string postfixName,
            params Type[] parameters)
        {
            MethodInfo target =
                AccessTools.DeclaredMethod(
                    targetType,
                    targetName,
                    parameters);

            if (target == null ||
                target.ReturnType !=
                    typeof(ExplainedNumber))
            {
                throw new MissingMethodException(
                    targetType.FullName,
                    targetName);
            }

            MethodInfo postfix =
                AccessTools.DeclaredMethod(
                    typeof(SettlementGrowthPatch),
                    postfixName);

            if (postfix == null)
            {
                throw new MissingMethodException(
                    typeof(SettlementGrowthPatch).FullName,
                    postfixName);
            }

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(postfix));
        }
    }
}