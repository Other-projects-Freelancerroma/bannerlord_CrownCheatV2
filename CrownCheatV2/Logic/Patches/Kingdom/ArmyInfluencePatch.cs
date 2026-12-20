using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Armies;

namespace CrownCheatV2.Logic.Patches.Kingdom
{
    internal static class ArmyInfluencePatch
    {
        private const string SettingKey =
            CheatKeys.KingdomInfiniteInfluence;

        private static MethodInfo _disbandCost;
        private static MethodInfo _abandonCost;
        private static MethodInfo _effectiveCost;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            // Основная модель Bannerlord.

            InstallArmyModel(
                harmony,
                typeof(DefaultArmyManagementCalculationModel));

            // Дополнительная модель War Sails.

            Type navalArmyModel = AccessTools.TypeByName(
                "NavalDLC.GameComponents." +
                "NavalDLCArmyManagementCalculationModel");

            if (navalArmyModel != null)
            {
                InstallArmyModel(
                    harmony,
                    navalArmyModel);

                CheatLogger.Info(
                    "War Sails army model patched.");
            }
            else
            {
                CheatLogger.Info(
                    "War Sails army model not loaded. " +
                    "Using the base army model.");
            }

            // Фактическое восстановление сплочённости.

            MethodInfo boostCohesion = RequireMethod(
                typeof(Army),
                "BoostCohesionWithInfluence",
                typeof(float),
                typeof(int));

            MethodInfo boostPrefix = RequireMethod(
                typeof(ArmyInfluencePatch),
                nameof(BoostCohesionPrefix),
                typeof(Army),
                typeof(int).MakeByRefType());

            harmony.Patch(
                boostCohesion,
                prefix: new HarmonyMethod(boostPrefix));

            // Методы расчёта стоимости роспуска
            // и покидания армии.

            _disbandCost = RequireMethod(
                typeof(DiplomacyModel),
                "GetInfluenceCostOfDisbandingArmy");

            _abandonCost = RequireMethod(
                typeof(DiplomacyModel),
                "GetInfluenceCostOfAbandoningArmy");

            _effectiveCost = RequireMethod(
                typeof(ArmyInfluencePatch),
                nameof(GetEffectiveArmyActionCost),
                typeof(int));

            MethodInfo transpiler = RequireMethod(
                typeof(ArmyInfluencePatch),
                nameof(ReplaceArmyActionCost),
                typeof(IEnumerable<CodeInstruction>),
                typeof(MethodBase));

            MethodBase[] actionTargets =
            {
                // Отображение стоимости роспуска.

                RequireConstructor(
                    typeof(KingdomArmyVM)),

                RequireNamedMethod(
                    typeof(KingdomArmyVM),
                    "RefreshCurrentArmyVisuals"),

                // Фактический роспуск.

                RequireNamedMethod(
                    typeof(DisbandArmyAction),
                    "ApplyInternal"),

                // Покидание армии на глобальной карте.

                RequireNamedMethod(
                    typeof(PlayerArmyWaitBehavior),
                    "wait_menu_army_abandon_on_condition"),

                RequireNamedMethod(
                    typeof(PlayerArmyWaitBehavior),
                    "wait_menu_army_abandon_on_consequence"),

                // Покидание армии во время грабежа.

                RequireNamedMethod(
                    typeof(VillageHostileActionCampaignBehavior),
                    "wait_menu_end_raiding_at_army_by_abandoning_on_condition"),

                RequireNamedMethod(
                    typeof(VillageHostileActionCampaignBehavior),
                    "wait_menu_end_raiding_at_army_by_abandoning_on_consequence")
            };

            // Каждый метод регистрируется только один раз.

            foreach (MethodBase target in actionTargets)
            {
                harmony.Patch(
                    target,
                    transpiler: new HarmonyMethod(transpiler));
            }
        }

        // ==========================================
        // РЕГИСТРАЦИЯ МОДЕЛЕЙ АРМИЙ
        // ==========================================

        private static void InstallArmyModel(
            Harmony harmony,
            Type modelType)
        {
            MethodInfo partyCost = RequireMethod(
                modelType,
                "CalculatePartyInfluenceCost",
                typeof(MobileParty),
                typeof(MobileParty));

            MethodInfo cohesionCost = RequireMethod(
                modelType,
                "GetCohesionBoostInfluenceCost",
                typeof(Army),
                typeof(int));

            MethodInfo partyPostfix = RequireMethod(
                typeof(ArmyInfluencePatch),
                nameof(PartyInfluenceCostPostfix),
                typeof(MobileParty),
                typeof(MobileParty),
                typeof(int).MakeByRefType());

            MethodInfo cohesionPostfix = RequireMethod(
                typeof(ArmyInfluencePatch),
                nameof(CohesionCostPostfix),
                typeof(Army),
                typeof(int).MakeByRefType());

            harmony.Patch(
                partyCost,
                postfix: new HarmonyMethod(partyPostfix));

            harmony.Patch(
                cohesionCost,
                postfix: new HarmonyMethod(cohesionPostfix));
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
        // ПРОВЕРКА ПРИНАДЛЕЖНОСТИ ИГРОКУ
        // ==========================================

        private static bool IsPlayerParty(MobileParty party)
        {
            MobileParty mainParty = MobileParty.MainParty;

            return party != null
                && mainParty != null
                && party == mainParty;
        }

        private static bool IsPlayerArmy(Army army)
        {
            return army != null
                && IsPlayerParty(army.LeaderParty);
        }

        // ==========================================
        // БЕСПЛАТНЫЙ СБОР АРМИИ
        // ==========================================

        private static void PartyInfluenceCostPostfix(
            MobileParty __0,
            MobileParty __1,
            ref int __result)
        {
            if (!IsEnabled())
                return;

            if (!IsPlayerParty(__0))
                return;

            if (__1 == null)
                return;

            if (__result > 0)
            {
                __result = 0;
            }
        }

        // ==========================================
        // БЕСПЛАТНОЕ ПОВЫШЕНИЕ СПЛОЧЁННОСТИ
        // ==========================================

        private static void CohesionCostPostfix(
            Army __0,
            ref int __result)
        {
            if (!IsEnabled())
                return;

            if (!IsPlayerArmy(__0))
                return;

            if (__result > 0)
            {
                __result = 0;
            }
        }

        private static void BoostCohesionPrefix(
            Army __instance,
            ref int __1)
        {
            if (!IsEnabled())
                return;

            if (!IsPlayerArmy(__instance))
                return;

            if (__1 > 0)
            {
                __1 = 0;
            }
        }

        // ==========================================
        // БЕСПЛАТНЫЙ РОСПУСК И ПОКИДАНИЕ АРМИИ
        // ==========================================

        private static int GetEffectiveArmyActionCost(
            int vanillaCost)
        {
            if (IsEnabled() && vanillaCost > 0)
            {
                return 0;
            }

            return vanillaCost;
        }

        private static IEnumerable<CodeInstruction> ReplaceArmyActionCost(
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

                bool isDisbandCost =
                    calledMethod.Equals(_disbandCost);

                bool isAbandonCost =
                    calledMethod.Equals(_abandonCost);

                if (!isDisbandCost && !isAbandonCost)
                    continue;

                result.Add(
                    new CodeInstruction(
                        OpCodes.Call,
                        _effectiveCost));

                replacements++;
            }

            if (replacements != 1)
            {
                throw new InvalidOperationException(
                    "Army action IL mismatch in " +
                    original.DeclaringType.FullName +
                    "." + original.Name +
                    ". Expected: 1, found: " +
                    replacements);
            }

            return result;
        }

        // ==========================================
        // ПРОВЕРКА ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static ConstructorInfo RequireConstructor(
            Type type)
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
                AccessTools.DeclaredMethod(
                    type,
                    name);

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