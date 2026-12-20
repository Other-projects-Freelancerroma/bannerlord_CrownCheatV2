using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyEscapeAvailabilityPatch
    {
        private const string SettingKey =
            CheatKeys.PartyNoEscapeLosses;

        private const string NavalModelTypeName =
            "NavalDLC.GameComponents.NavalDLCTroopSacrificeModel";

        private const string NotEnoughTroopsId =
            "MTbOGRCF";

        private const string NotEnoughShipsId =
            "uafBbokT";

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo postfix = AccessTools.DeclaredMethod(
                typeof(PartyEscapeAvailabilityPatch),
                nameof(CanPlayerGetAwayPostfix));

            if (postfix == null)
            {
                throw new MissingMethodException(
                    typeof(PartyEscapeAvailabilityPatch).FullName,
                    nameof(CanPlayerGetAwayPostfix));
            }

            // Основная проверка численности бойцов.
            // Используется на суше и на море.

            InstallModelPatch(
                harmony,
                typeof(DefaultTroopSacrificeModel),
                postfix);

            CheatLogger.Info(
                "Troop escape availability patch installed.");

            // Дополнительная морская проверка War Sails.

            Type navalModelType = AccessTools.TypeByName(
                NavalModelTypeName);

            if (navalModelType == null)
            {
                CheatLogger.Info(
                    "Naval escape availability patch skipped: " +
                    "War Sails model not found.");

                return;
            }

            InstallModelPatch(
                harmony,
                navalModelType,
                postfix);

            CheatLogger.Info(
                "Naval escape availability patch installed.");
        }

        // ==========================================
        // ПОДКЛЮЧЕНИЕ ПАТЧА К ИГРОВОЙ МОДЕЛИ
        // ==========================================

        private static void InstallModelPatch(
            Harmony harmony,
            Type modelType,
            MethodInfo postfix)
        {
            MethodInfo original = AccessTools.DeclaredMethod(
                modelType,
                "CanPlayerGetAwayFromEncounter",
                new[]
                {
                    typeof(TextObject).MakeByRefType()
                });

            if (original == null ||
                original.ReturnType != typeof(bool))
            {
                throw new MissingMethodException(
                    modelType.FullName,
                    "CanPlayerGetAwayFromEncounter");
            }

            harmony.Patch(
                original,
                postfix: new HarmonyMethod(postfix));
        }

        // ==========================================
        // ПРОВЕРКА СОСТОЯНИЯ ЧИТА
        // ==========================================

        private static bool IsEnabled()
        {
            return Campaign.Current != null &&
                   MobileParty.MainParty != null &&
                   PlayerEncounter.Current != null &&
                   PlayerEncounter.Battle != null &&
                   CheatSettings.Get(SettingKey);
        }

        // ==========================================
        // ПРОВЕРКА НАЛИЧИЯ КОРАБЛЕЙ
        // ==========================================

        private static bool HasAvailableShips(
            MobileParty mainParty)
        {
            if (mainParty.Ships.Count > 0)
                return true;

            Army army = mainParty.Army;

            if (army == null ||
                army.LeaderParty == null)
            {
                return false;
            }

            if (army.LeaderParty != mainParty &&
                mainParty.AttachedTo == null)
            {
                return false;
            }

            foreach (MobileParty party in
                     army.LeaderParty.AttachedParties)
            {
                if (party != null &&
                    party.Ships.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // ==========================================
        // ДОСТУПНОСТЬ ПОБЕГА
        // ==========================================

        private static void CanPlayerGetAwayPostfix(
            ref bool __result,
            ref TextObject __0)
        {
            // Если ванильная игра уже разрешила побег,
            // оставляем её результат без изменений.

            if (__result)
                return;

            if (!IsEnabled())
                return;

            if (__0 == null)
                return;

            string restrictionId = __0.GetID();

            // ======================================
            // НЕДОСТАТОЧНО БОЙЦОВ
            // ======================================

            if (string.Equals(
                    restrictionId,
                    NotEnoughTroopsId,
                    StringComparison.Ordinal))
            {
                __result = true;

                __0 = TextObject.GetEmpty();

                return;
            }

            // ======================================
            // НЕДОСТАТОЧНО КОРАБЛЕЙ
            // ======================================

            if (string.Equals(
                    restrictionId,
                    NotEnoughShipsId,
                    StringComparison.Ordinal))
            {
                MobileParty mainParty =
                    MobileParty.MainParty;

                if (!mainParty.IsCurrentlyAtSea)
                    return;

                // Не разрешаем морской побег,
                // если кораблей вообще нет.

                if (!HasAvailableShips(mainParty))
                    return;

                __result = true;

                __0 = TextObject.GetEmpty();
            }

            // Все остальные ограничения
            // сохраняют ванильное поведение.
        }
    }
}