using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Settings;

using NavalDLC;
using NavalDLC.ViewModelCollection.Port;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace CrownCheatV2.Logic.Patches.Naval
{
    internal static class NavalAllUpgradePiecesPatch
    {
        public const string SettingKey =
            CheatKeys.NavalAllUpgradePieces;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            ConstructorInfo[] constructors =
                typeof(ShipUpgradeSlotVM).GetConstructors(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (constructors.Length != 1)
            {
                throw new InvalidOperationException(
                    "Unexpected ShipUpgradeSlotVM constructors.");
            }

            ConstructorInfo original =
                constructors[0];

            MethodInfo transpiler =
                AccessTools.DeclaredMethod(
                    typeof(NavalAllUpgradePiecesPatch),
                    nameof(UpgradeSlotConstructorTranspiler));

            if (transpiler == null)
            {
                throw new MissingMethodException(
                    nameof(UpgradeSlotConstructorTranspiler));
            }

            harmony.Patch(
                original,
                transpiler: new HarmonyMethod(transpiler));
        }

        // ==========================================
        // ДОСТУПНЫЕ УЛУЧШЕНИЯ В ПОРТУ
        // ==========================================

        private static List<ShipUpgradePiece>
            GetAvailableUpgradePieces(Town town)
        {
            // Сначала получаем обычный игровой список.

            List<ShipUpgradePiece> result =
                NavalDLCExtensions
                    .GetAvailableShipUpgradePieces(town);

            if (!CheatSettings.Get(SettingKey))
                return result;

            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                town == null)
            {
                return result;
            }

            Settlement settlement =
                Settlement.CurrentSettlement;

            if (settlement == null ||
                settlement.Town != town)
            {
                return result;
            }

            // Получаем все зарегистрированные
            // корабельные улучшения.

            var allPieces =
                MBObjectManager.Instance
                    .GetObjectTypeList<ShipUpgradePiece>();

            foreach (ShipUpgradePiece piece in allPieces)
            {
                if (piece == null)
                    continue;

                // Специальные детали, которые игра
                // не предназначает для продажи,
                // оставляем недоступными.

                if (piece.NotMerchandise)
                    continue;

                if (result.Contains(piece))
                    continue;

                // Игнорируем культуру поселения
                // и необходимый уровень верфи.

                result.Add(piece);
            }

            return result;
        }

        // ==========================================
        // ПОДМЕНА ВЫЗОВА В ИНТЕРФЕЙСЕ ПОРТА
        // ==========================================

        private static IEnumerable<CodeInstruction>
            UpgradeSlotConstructorTranspiler(
                IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo originalMethod =
                AccessTools.DeclaredMethod(
                    typeof(NavalDLCExtensions),
                    "GetAvailableShipUpgradePieces",
                    new Type[]
                    {
                        typeof(Town)
                    });

            MethodInfo replacementMethod =
                AccessTools.DeclaredMethod(
                    typeof(NavalAllUpgradePiecesPatch),
                    nameof(GetAvailableUpgradePieces));

            if (originalMethod == null ||
                replacementMethod == null)
            {
                throw new MissingMethodException(
                    "Ship upgrade availability method.");
            }

            if (originalMethod.ReturnType !=
                typeof(List<ShipUpgradePiece>))
            {
                throw new InvalidOperationException(
                    "Unexpected ship upgrade list type.");
            }

            List<CodeInstruction> result =
                new List<CodeInstruction>(instructions);

            int matches = 0;

            foreach (CodeInstruction instruction in result)
            {
                if (instruction.opcode != OpCodes.Call)
                    continue;

                if (!Equals(
                        instruction.operand,
                        originalMethod))
                {
                    continue;
                }

                instruction.operand =
                    replacementMethod;

                matches++;
            }

            // Защита от изменения игрового метода
            // в последующих обновлениях.

            if (matches != 1)
            {
                throw new InvalidOperationException(
                    "Ship upgrade availability IL mismatch. " +
                    "Expected: 1, found: " + matches);
            }

            return result;
        }
    }
}