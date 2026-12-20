using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyFoodConsumptionPatch
    {
        internal const string SettingKey =
            CheatKeys.PartyNoFoodConsumption;

        private static MethodInfo _originalStarvationCheck;
        private static MethodInfo _replacementStarvationCheck;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            Type foodBehaviorType =
                typeof(MobileParty).Assembly.GetType(
                    "TaleWorlds.CampaignSystem." +
                    "CampaignBehaviors.FoodConsumptionBehavior");

            if (foodBehaviorType == null)
            {
                throw new TypeLoadException(
                    "FoodConsumptionBehavior");
            }

            MethodInfo doesPartyConsumeFood = RequireMethod(
                typeof(DefaultMobilePartyFoodConsumptionModel),
                "DoesPartyConsumeFood",
                typeof(MobileParty));

            MethodInfo partyConsumeFood = RequireMethod(
                foodBehaviorType,
                "PartyConsumeFood",
                typeof(MobileParty),
                typeof(bool));

            _originalStarvationCheck = RequireMethod(
                typeof(PartyBase),
                "get_IsStarving");

            _replacementStarvationCheck = RequireMethod(
                typeof(PartyFoodConsumptionPatch),
                nameof(IsUnavailableFoodDonor),
                typeof(PartyBase));

            MethodInfo consumptionPostfix = RequireMethod(
                typeof(PartyFoodConsumptionPatch),
                nameof(ConsumptionPostfix),
                typeof(MobileParty),
                typeof(bool).MakeByRefType());

            MethodInfo consumptionPrefix = RequireMethod(
                typeof(PartyFoodConsumptionPatch),
                nameof(ConsumptionPrefix),
                typeof(MobileParty));

            MethodInfo starvationPostfix = RequireMethod(
                typeof(PartyFoodConsumptionPatch),
                nameof(StarvationPostfix),
                typeof(PartyBase),
                typeof(bool).MakeByRefType());

            MethodInfo sharingTranspiler = RequireMethod(
                typeof(PartyFoodConsumptionPatch),
                nameof(ReplaceStarvationChecks),
                typeof(IEnumerable<CodeInstruction>),
                typeof(MethodBase));

            harmony.Patch(
                doesPartyConsumeFood,
                postfix: new HarmonyMethod(consumptionPostfix));

            harmony.Patch(
                partyConsumeFood,
                prefix: new HarmonyMethod(consumptionPrefix),
                transpiler: new HarmonyMethod(sharingTranspiler));

            harmony.Patch(
                _originalStarvationCheck,
                postfix: new HarmonyMethod(starvationPostfix));
        }

        // ==========================================
        // ПРОВЕРКА ГЛАВНОГО ОТРЯДА
        // ==========================================

        private static bool IsProtectedParty(
            MobileParty party)
        {
            return Campaign.Current != null &&
                   party != null &&
                   party == MobileParty.MainParty &&
                   CheatSettings.Get(SettingKey);
        }

        private static bool IsProtectedPartyBase(
            PartyBase party)
        {
            return Campaign.Current != null &&
                   party != null &&
                   party == PartyBase.MainParty &&
                   CheatSettings.Get(SettingKey);
        }

        // ==========================================
        // ОТКЛЮЧЕНИЕ ЕЖЕДНЕВНОГО РАСХОДА
        // ==========================================

        private static void ConsumptionPostfix(
            MobileParty __0,
            ref bool __result)
        {
            if (IsProtectedParty(__0))
            {
                __result = false;
            }
        }

        // ==========================================
        // БЛОКИРОВКА ПРЯМОГО РАСХОДА
        // ==========================================

        private static bool ConsumptionPrefix(
            MobileParty __0)
        {
            return !IsProtectedParty(__0);
        }

        // ==========================================
        // ЗАЩИТА ОТ ГОЛОДА
        // ==========================================

        private static void StarvationPostfix(
            PartyBase __instance,
            ref bool __result)
        {
            if (IsProtectedPartyBase(__instance))
            {
                __result = false;
            }
        }

        // ==========================================
        // ЗАЩИТА ПРИПАСОВ ПРИ СНАБЖЕНИИ АРМИИ
        // ==========================================

        private static bool IsUnavailableFoodDonor(
            PartyBase party)
        {
            if (party == null)
                return true;

            // Главный отряд исключается из списка
            // возможных источников снабжения.
            if (IsProtectedPartyBase(party))
                return true;

            return party.IsStarving;
        }

        private static IEnumerable<CodeInstruction>
            ReplaceStarvationChecks(
                IEnumerable<CodeInstruction> instructions,
                MethodBase original)
        {
            List<CodeInstruction> result =
                new List<CodeInstruction>(instructions);

            int replacements = 0;

            foreach (CodeInstruction instruction in result)
            {
                if (instruction.opcode != OpCodes.Call &&
                    instruction.opcode != OpCodes.Callvirt)
                {
                    continue;
                }

                MethodInfo calledMethod =
                    instruction.operand as MethodInfo;

                if (calledMethod == null)
                    continue;

                if (!calledMethod.Equals(
                    _originalStarvationCheck))
                {
                    continue;
                }

                instruction.opcode = OpCodes.Call;
                instruction.operand =
                    _replacementStarvationCheck;

                replacements++;
            }

            if (replacements != 4)
            {
                throw new InvalidOperationException(
                    "Party food consumption IL mismatch: " +
                    original.Name +
                    ". Expected: 4, found: " +
                    replacements);
            }

            return result;
        }

        // ==========================================
        // ПРОВЕРКА ИГРОВЫХ МЕТОДОВ
        // ==========================================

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
            {
                throw new MissingMethodException(
                    type.FullName,
                    name);
            }

            return method;
        }
    }
}