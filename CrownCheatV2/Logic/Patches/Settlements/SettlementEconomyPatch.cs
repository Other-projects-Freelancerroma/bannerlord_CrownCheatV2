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
    internal static class SettlementEconomyPatch
    {
        public const string ConstructionKey =
            CheatKeys.ClanConstructionSlider;

        public const string TaxKey =
            CheatKeys.ClanSettlementTaxMultiplier;

        private static readonly TextObject ConstructionDescription =
            new TextObject("{=!}CrownCheat: строительство");

        private static readonly TextObject TaxDescription =
            new TextObject("{=!}CrownCheat: налоги");

        // ==========================================
        // РЕГИСТРАЦИЯ СТРОИТЕЛЬСТВА
        // ==========================================

        internal static void InstallConstruction(
            Harmony harmony)
        {
            InstallPostfix(
                harmony,
                typeof(DefaultBuildingConstructionModel),
                "CalculateDailyConstructionPower",
                nameof(ConstructionPostfix),
                typeof(ExplainedNumber),
                typeof(Town),
                typeof(bool));

            InstallPostfix(
                harmony,
                typeof(DefaultBuildingConstructionModel),
                "CalculateDailyConstructionPowerWithoutBoost",
                nameof(ConstructionWithoutBoostPostfix),
                typeof(int),
                typeof(Town));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ НАЛОГОВ
        // ==========================================

        internal static void InstallTax(
            Harmony harmony)
        {
            InstallPostfix(
                harmony,
                typeof(DefaultSettlementTaxModel),
                "CalculateTownTax",
                nameof(TownTaxPostfix),
                typeof(ExplainedNumber),
                typeof(Town),
                typeof(bool));

            InstallPostfix(
                harmony,
                typeof(DefaultClanFinanceModel),
                "CalculateVillageIncome",
                nameof(VillageIncomePostfix),
                typeof(int),
                typeof(Clan),
                typeof(Village),
                typeof(bool));
        }

        // ==========================================
        // СТРОИТЕЛЬСТВО
        // ==========================================

        private static void ConstructionPostfix(
            Town __0,
            ref ExplainedNumber __result)
        {
            if (!IsPlayerTown(__0))
                return;

            int multiplier =
                GetMultiplier(ConstructionKey);

            ApplyMultiplier(
                ref __result,
                multiplier,
                ConstructionDescription);
        }

        private static void ConstructionWithoutBoostPostfix(
            Town __0,
            ref int __result)
        {
            if (!IsPlayerTown(__0))
                return;

            int multiplier =
                GetMultiplier(ConstructionKey);

            __result = MultiplyInteger(
                __result,
                multiplier);
        }

        // ==========================================
        // НАЛОГИ ГОРОДОВ И ЗАМКОВ
        // ==========================================

        private static void TownTaxPostfix(
            Town __0,
            ref ExplainedNumber __result)
        {
            if (!IsPlayerTown(__0))
                return;

            int multiplier =
                GetMultiplier(TaxKey);

            ApplyMultiplier(
                ref __result,
                multiplier,
                TaxDescription);
        }

        // ==========================================
        // ДОХОДЫ ДЕРЕВЕНЬ
        // ==========================================

        private static void VillageIncomePostfix(
            Clan __0,
            Village __1,
            ref int __result)
        {
            if (!IsPlayerClan(__0))
                return;

            if (__1 == null ||
                __1.Settlement == null)
            {
                return;
            }

            if (!IsPlayerClan(
                    __1.Settlement.OwnerClan))
            {
                return;
            }

            int multiplier =
                GetMultiplier(TaxKey);

            __result = MultiplyInteger(
                __result,
                multiplier);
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

        // ==========================================
        // ПОЛУЧЕНИЕ МНОЖИТЕЛЯ
        // ==========================================

        private static int GetMultiplier(
            string settingKey)
        {
            int value =
                CheatSettings.GetInt(settingKey);

            // Диапазон настройки уже проверен
            // в CheatSettings.
            //
            // Значения 0 и 1 означают
            // ванильный множитель 1.

            return Math.Max(1, value);
        }

        // ==========================================
        // ПРИМЕНЕНИЕ МНОЖИТЕЛЯ
        // ==========================================

        private static void ApplyMultiplier(
            ref ExplainedNumber result,
            int multiplier,
            TextObject description)
        {
            if (multiplier <= 1)
                return;

            if (result.ResultNumber <= 0f)
                return;

            float bonus =
                result.BaseNumber *
                (multiplier - 1);

            if (float.IsNaN(bonus) ||
                float.IsInfinity(bonus))
            {
                return;
            }

            result.Add(
                bonus,
                description);
        }

        // ==========================================
        // УМНОЖЕНИЕ ЦЕЛОГО ЧИСЛА
        // ==========================================

        private static int MultiplyInteger(
            int value,
            int multiplier)
        {
            if (value <= 0 ||
                multiplier <= 1)
            {
                return value;
            }

            // Используем long для предотвращения
            // переполнения при умножении.

            long result =
                (long)value * multiplier;

            return (int)Math.Min(
                int.MaxValue,
                result);
        }

        // ==========================================
        // БЕЗОПАСНАЯ РЕГИСТРАЦИЯ
        // ==========================================

        private static void InstallPostfix(
            Harmony harmony,
            Type targetType,
            string targetName,
            string postfixName,
            Type returnType,
            params Type[] parameters)
        {
            MethodInfo target =
                AccessTools.DeclaredMethod(
                    targetType,
                    targetName,
                    parameters);

            if (target == null ||
                target.ReturnType != returnType)
            {
                throw new MissingMethodException(
                    targetType.FullName,
                    targetName);
            }

            MethodInfo postfix =
                AccessTools.DeclaredMethod(
                    typeof(SettlementEconomyPatch),
                    postfixName);

            if (postfix == null)
            {
                throw new MissingMethodException(
                    typeof(SettlementEconomyPatch).FullName,
                    postfixName);
            }

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(postfix));
        }
    }
}