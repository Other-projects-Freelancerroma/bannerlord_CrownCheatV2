using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Clans;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Diplomacy;

namespace CrownCheatV2.Logic.Patches.Kingdom
{
    internal static class KingdomActionCostsPatch
    {
        private const string SettingKey =
            CheatKeys.KingdomInfiniteInfluence;

        private static readonly HashSet<MethodInfo> UICostMethods =
            new HashSet<MethodInfo>();

        private static readonly Dictionary<MethodBase, int> UITargets =
            new Dictionary<MethodBase, int>();

        private static MethodInfo _supportClanCost;
        private static MethodInfo _uiCostReplacement;
        private static MethodInfo _supportCostReplacement;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            UICostMethods.Clear();
            UITargets.Clear();

            _supportClanCost = RequireMethod(
                typeof(DiplomacyModel),
                "GetInfluenceCostOfSupportingClan");

            UICostMethods.Add(_supportClanCost);

            UICostMethods.Add(RequireMethod(
                typeof(DiplomacyModel),
                "GetInfluenceCostOfExpellingClan",
                typeof(Clan)));

            UICostMethods.Add(RequireMethod(
                typeof(DiplomacyModel),
                "GetInfluenceCostOfAnnexation",
                typeof(Clan)));

            UICostMethods.Add(RequireMethod(
                typeof(DiplomacyModel),
                "GetInfluenceCostOfProposingWar",
                typeof(Clan)));

            UICostMethods.Add(RequireMethod(
                typeof(DiplomacyModel),
                "GetInfluenceCostOfProposingPeace",
                typeof(Clan)));

            UICostMethods.Add(RequireMethod(
                typeof(AllianceModel),
                "GetInfluenceCostOfProposingStartingAlliance",
                typeof(Clan)));

            UICostMethods.Add(RequireMethod(
                typeof(TradeAgreementModel),
                "GetInfluenceCostOfProposingTradeAgreement",
                typeof(Clan)));

            _uiCostReplacement = RequireMethod(
                typeof(KingdomActionCostsPatch),
                nameof(GetEffectiveUICost),
                typeof(int));

            _supportCostReplacement = RequireMethod(
                typeof(KingdomActionCostsPatch),
                nameof(GetEffectiveSupportCost),
                typeof(int),
                typeof(Clan),
                typeof(Clan));

            // ======================================
            // КЛАНЫ
            // ======================================

            UITargets.Add(
                RequireConstructor(typeof(KingdomClanVM)),
                2);

            UITargets.Add(
                RequireNamedMethod(
                    typeof(KingdomClanVM),
                    "SetCurrentSelectedClan"),
                2);

            // ======================================
            // ВЛАДЕНИЯ
            // ======================================

            UITargets.Add(
                RequireConstructor(typeof(KingdomSettlementVM)),
                1);

            UITargets.Add(
                RequireNamedMethod(
                    typeof(KingdomSettlementVM),
                    "SetCurrentSelectedSettlement"),
                1);

            // ======================================
            // ДИПЛОМАТИЯ
            // ======================================

            UITargets.Add(
                RequireNamedMethod(
                    typeof(KingdomDiplomacyVM),
                    "OnSetWarItem"),
                1);

            UITargets.Add(
                RequireNamedMethod(
                    typeof(KingdomDiplomacyVM),
                    "OnSetPeaceItem"),
                3);

            // ======================================
            // РЕГИСТРАЦИЯ ПАТЧЕЙ ИНТЕРФЕЙСА
            // ======================================

            MethodInfo uiTranspiler = RequireMethod(
                typeof(KingdomActionCostsPatch),
                nameof(ReplaceUICosts),
                typeof(IEnumerable<CodeInstruction>),
                typeof(MethodBase));

            foreach (MethodBase target in UITargets.Keys)
            {
                harmony.Patch(
                    target,
                    transpiler: new HarmonyMethod(uiTranspiler));
            }

            // ======================================
            // ФАКТИЧЕСКАЯ СТОИМОСТЬ ПОДДЕРЖКИ КЛАНА
            // ======================================

            MethodInfo supportClan = RequireMethod(
                typeof(Clan),
                "OnSupportedByClan",
                typeof(Clan));

            MethodInfo supportTranspiler = RequireMethod(
                typeof(KingdomActionCostsPatch),
                nameof(ReplaceSupportCost),
                typeof(IEnumerable<CodeInstruction>));

            harmony.Patch(
                supportClan,
                transpiler: new HarmonyMethod(supportTranspiler));
        }

        // ==========================================
        // ПРОВЕРКА АКТИВНОСТИ ЧИТА
        // ==========================================

        private static bool IsEnabled()
        {
            if (!PatchManager.IsInfiniteInfluenceAvailable ||
                !CheatSettings.Get(SettingKey))
            {
                return false;
            }

            if (Campaign.Current == null)
                return false;

            Clan playerClan = Clan.PlayerClan;

            return playerClan != null
                && playerClan.Kingdom != null;
        }

        // ==========================================
        // СТОИМОСТЬ ДЕЙСТВИЙ В ИНТЕРФЕЙСЕ
        // ==========================================

        private static int GetEffectiveUICost(int vanillaCost)
        {
            if (IsEnabled())
                return 0;

            return vanillaCost;
        }

        // ==========================================
        // СТОИМОСТЬ ПОДДЕРЖКИ КЛАНА
        // ==========================================

        private static int GetEffectiveSupportCost(
            int vanillaCost,
            Clan receivingClan,
            Clan supportingClan)
        {
            if (!IsEnabled())
                return vanillaCost;

            Clan playerClan = Clan.PlayerClan;

            if (supportingClan != playerClan)
                return vanillaCost;

            if (receivingClan == null ||
                receivingClan == playerClan)
            {
                return vanillaCost;
            }

            if (receivingClan.Kingdom != playerClan.Kingdom)
                return vanillaCost;

            return 0;
        }

        // ==========================================
        // ЗАМЕНА СТОИМОСТИ В ИНТЕРФЕЙСЕ
        // ==========================================

        private static IEnumerable<CodeInstruction> ReplaceUICosts(
            IEnumerable<CodeInstruction> instructions,
            MethodBase original)
        {
            List<CodeInstruction> result =
                new List<CodeInstruction>();

            int replacements = 0;

            foreach (CodeInstruction instruction in instructions)
            {
                result.Add(instruction);

                if (instruction.opcode != OpCodes.Call &&
                    instruction.opcode != OpCodes.Callvirt)
                {
                    continue;
                }

                MethodInfo calledMethod =
                    instruction.operand as MethodInfo;

                if (calledMethod == null)
                    continue;

                if (!UICostMethods.Contains(calledMethod))
                    continue;

                result.Add(
                    new CodeInstruction(
                        OpCodes.Call,
                        _uiCostReplacement));

                replacements++;
            }

            int expected;

            if (!UITargets.TryGetValue(original, out expected))
            {
                throw new InvalidOperationException(
                    "Unknown kingdom UI method: " +
                    original.Name);
            }

            if (replacements != expected)
            {
                throw new InvalidOperationException(
                    "Kingdom UI IL mismatch in " +
                    original.DeclaringType.FullName +
                    "." + original.Name +
                    ". Expected: " + expected +
                    ", found: " + replacements);
            }

            return result;
        }

        // ==========================================
        // ЗАМЕНА СТОИМОСТИ ПОДДЕРЖКИ КЛАНА
        // ==========================================

        private static IEnumerable<CodeInstruction> ReplaceSupportCost(
            IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> result =
                new List<CodeInstruction>();

            int replacements = 0;

            foreach (CodeInstruction instruction in instructions)
            {
                result.Add(instruction);

                if (instruction.opcode != OpCodes.Call &&
                    instruction.opcode != OpCodes.Callvirt)
                {
                    continue;
                }

                MethodInfo calledMethod =
                    instruction.operand as MethodInfo;

                if (calledMethod == null)
                    continue;

                if (!calledMethod.Equals(_supportClanCost))
                    continue;

                // Получатель поддержки.

                result.Add(
                    new CodeInstruction(OpCodes.Ldarg_0));

                // Клан, оказывающий поддержку.

                result.Add(
                    new CodeInstruction(OpCodes.Ldarg_1));

                result.Add(
                    new CodeInstruction(
                        OpCodes.Call,
                        _supportCostReplacement));

                replacements++;
            }

            if (replacements != 1)
            {
                throw new InvalidOperationException(
                    "Clan.OnSupportedByClan IL mismatch. " +
                    "Expected: 1, found: " + replacements);
            }

            return result;
        }

        // ==========================================
        // ПРОВЕРКА ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static ConstructorInfo RequireConstructor(Type type)
        {
            ConstructorInfo[] constructors =
                type.GetConstructors(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (constructors.Length != 1)
            {
                throw new InvalidOperationException(
                    "Unexpected constructor count: " +
                    type.FullName);
            }

            return constructors[0];
        }

        private static MethodInfo RequireNamedMethod(
            Type type,
            string name)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(type, name);

            if (method == null)
            {
                throw new MissingMethodException(
                    type.FullName,
                    name);
            }

            return method;
        }

        private static MethodInfo RequireMethod(
            Type type,
            string name,
            params Type[] parameters)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(
                    type,
                    name,
                    parameters);

            if (method == null)
            {
                throw new MissingMethodException(
                    type.FullName,
                    name);
            }

            return method;
        }
    }
}