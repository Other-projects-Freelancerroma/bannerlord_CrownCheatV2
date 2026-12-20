using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyEscapeLossesPatch
    {
        internal const string SettingKey =
            CheatKeys.PartyNoEscapeLosses;

        private static MethodInfo _shipLossMethod;
        private static MethodInfo _shipLossReplacement;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            Type sacrificeModel =
                typeof(DefaultTroopSacrificeModel);

            Type encounterBehavior =
                typeof(MobileParty).Assembly.GetType(
                    "TaleWorlds.CampaignSystem." +
                    "CampaignBehaviors.EncounterGameMenuBehavior");

            Type siegeBehavior =
                typeof(MobileParty).Assembly.GetType(
                    "TaleWorlds.CampaignSystem." +
                    "CampaignBehaviors.SiegeEventCampaignBehavior");

            if (encounterBehavior == null)
            {
                throw new TypeLoadException(
                    "EncounterGameMenuBehavior");
            }

            if (siegeBehavior == null)
            {
                throw new TypeLoadException(
                    "SiegeEventCampaignBehavior");
            }

            // ======================================
            // ПОТЕРИ ПРИ ПРОРЫВЕ
            // ======================================

            harmony.Patch(
                RequireMethod(
                    sacrificeModel,
                    "GetLostTroopCountForBreakingInBesiegedSettlement",
                    typeof(MobileParty),
                    typeof(SiegeEvent)),
                postfix: CreatePatch(
                    nameof(BreakoutPostfix)));

            harmony.Patch(
                RequireMethod(
                    sacrificeModel,
                    "GetLostTroopCountForBreakingOutOfBesiegedSettlement",
                    typeof(MobileParty),
                    typeof(SiegeEvent),
                    typeof(bool)),
                postfix: CreatePatch(
                    nameof(BreakoutPostfix)));

            // ======================================
            // ПОТЕРИ ПРИ ПОБЕГЕ
            // ======================================

            harmony.Patch(
                RequireMethod(
                    sacrificeModel,
                    "GetNumberOfTroopsSacrificedForTryingToGetAway",
                    typeof(BattleSideEnum),
                    typeof(MapEvent)),
                postfix: CreatePatch(
                    nameof(EscapePostfix)));

            harmony.Patch(
                RequireMethod(
                    encounterBehavior,
                    "RemoveTroopsForTryToGetAway",
                    typeof(int)),
                prefix: CreatePatch(
                    nameof(RemoveTroopsPrefix)));

            // ======================================
            // ПОТЕРИ КОРАБЛЕЙ
            // ======================================

            _shipLossMethod = RequireMethod(
                typeof(TroopSacrificeModel),
                "GetShipsToSacrificeForTryingToGetAway",
                typeof(BattleSideEnum),
                typeof(MapEvent),
                typeof(MBList<Ship>).MakeByRefType(),
                typeof(Ship).MakeByRefType(),
                typeof(float).MakeByRefType());

            _shipLossReplacement =
                AccessTools.DeclaredMethod(
                    typeof(PartyEscapeLossesPatch),
                    nameof(GetShipLosses));

            if (_shipLossReplacement == null)
            {
                throw new MissingMethodException(
                    nameof(GetShipLosses));
            }

            MethodInfo escapeMenuInit =
                AccessTools.DeclaredMethod(
                    encounterBehavior,
                    "game_menu_leave_soldiers_behind_on_init");

            MethodInfo escapeMenuAccept =
                AccessTools.DeclaredMethod(
                    encounterBehavior,
                    "game_menu_encounter_leave_your_soldiers_behind_accept_on_consequence");

            if (escapeMenuInit == null ||
                escapeMenuAccept == null)
            {
                throw new MissingMethodException(
                    "Escape game menu methods not found.");
            }

            harmony.Patch(
                escapeMenuInit,
                postfix: CreatePatch(
                    nameof(EscapeMenuPostfix)),
                transpiler: CreatePatch(
                    nameof(ReplaceShipLossCalculation)));

            harmony.Patch(
                escapeMenuAccept,
                transpiler: CreatePatch(
                    nameof(ReplaceShipLossCalculation)));

            // ======================================
            // ПОТЕРИ ПРИ ОСАДНОЙ БОМБАРДИРОВКЕ
            // ======================================

            harmony.Patch(
                RequireMethod(
                    siegeBehavior,
                    "KillRandomTroopsOfEnemy",
                    typeof(ISiegeEventSide),
                    typeof(int)),
                transpiler: CreatePatch(
                    nameof(ReplaceBombardmentCasualties)));

            // ======================================
            // ДОСТУПНОСТЬ ПОБЕГА НА СУШЕ И МОРЕ
            // ======================================

            PartyEscapeAvailabilityPatch.Install(harmony);
        }

        // ==========================================
        // ПРОВЕРКИ
        // ==========================================

        private static bool IsEnabled()
        {
            return Campaign.Current != null &&
                   MobileParty.MainParty != null &&
                   CheatSettings.Get(SettingKey);
        }

        private static bool IsPlayerEscape(
            BattleSideEnum side,
            MapEvent mapEvent)
        {
            return IsEnabled() &&
                   mapEvent != null &&
                   mapEvent.PlayerSide == side;
        }

        private static bool IsProtectedParty(
            PartyBase party)
        {
            return IsEnabled() &&
                   party != null &&
                   party == PartyBase.MainParty;
        }

        private static bool IsProtectedRoster(
            TroopRoster roster)
        {
            return IsEnabled() &&
                   PartyBase.MainParty != null &&
                   roster != null &&
                   roster == PartyBase.MainParty.MemberRoster;
        }

        // ==========================================
        // ПРОРЫВ ИЗ ОСАДЫ И ВНУТРЬ ОСАДЫ
        // ==========================================

        private static void BreakoutPostfix(
            MobileParty __0,
            ref ExplainedNumber __result)
        {
            if (IsEnabled() &&
                __0 == MobileParty.MainParty)
            {
                __result = new ExplainedNumber(
                    0f,
                    false,
                    null);
            }
        }

        // ==========================================
        // ПОБЕГ ОТ ПРОТИВНИКА
        // ==========================================

        private static void EscapePostfix(
            BattleSideEnum __0,
            MapEvent __1,
            ref int __result)
        {
            if (IsPlayerEscape(__0, __1))
            {
                __result = 0;
            }
        }

        private static bool RemoveTroopsPrefix(int __0)
        {
            // При нулевых потерях не запускаем
            // бессмысленное удаление бойцов.

            return !IsEnabled() || __0 != 0;
        }

        // ==========================================
        // ПОБЕГ НА МОРЕ
        // ==========================================

        private static void GetShipLosses(
            TroopSacrificeModel model,
            BattleSideEnum side,
            MapEvent mapEvent,
            out MBList<Ship> shipsToCapture,
            out Ship shipToTakeDamage,
            out float damageToApplyForLastShip)
        {
            if (IsPlayerEscape(side, mapEvent))
            {
                shipsToCapture = new MBList<Ship>();
                shipToTakeDamage = null;
                damageToApplyForLastShip = 0f;

                return;
            }

            // При выключенном чите используем активную
            // модель игры, включая модель War Sails.

            model.GetShipsToSacrificeForTryingToGetAway(
                side,
                mapEvent,
                out shipsToCapture,
                out shipToTakeDamage,
                out damageToApplyForLastShip);
        }

        private static IEnumerable<CodeInstruction>
            ReplaceShipLossCalculation(
                IEnumerable<CodeInstruction> instructions,
                MethodBase original)
        {
            List<CodeInstruction> result =
                new List<CodeInstruction>(instructions);

            int replacements = 0;

            foreach (CodeInstruction instruction in result)
            {
                if (!IsCallTo(
                    instruction,
                    _shipLossMethod))
                {
                    continue;
                }

                instruction.opcode = OpCodes.Call;
                instruction.operand = _shipLossReplacement;

                replacements++;
            }

            if (replacements != 1)
            {
                throw new InvalidOperationException(
                    "Escape ship loss IL mismatch: " +
                    original.Name +
                    ". Expected: 1, found: " +
                    replacements);
            }

            return result;
        }

        // ==========================================
        // ИСПРАВЛЕНИЕ ПРЕДУПРЕЖДЕНИЯ НА МОРЕ
        // ==========================================

        private static void EscapeMenuPostfix()
        {
            if (!IsEnabled())
                return;

            if (!MobileParty.MainParty.IsCurrentlyAtSea)
                return;

            TextObject message = new TextObject(
                "Ваш отряд может оторваться от противника. " +
                "Потери бойцов: 0. " +
                "Потери кораблей: 0. " +
                "Корабли не получат повреждений. " +
                "Часть груза может быть захвачена врагом.");

            MBTextManager.SetTextVariable(
                "TRY_TO_GET_AWAY_TEXT",
                message,
                false);
        }

        // ==========================================
        // ЗАЩИТА ОТ ОСАДНОЙ БОМБАРДИРОВКИ
        // ==========================================

        private static void RegisterKilledTroops(
            ISiegeEventSide side,
            int count,
            PartyBase party,
            ref int preventedCasualties)
        {
            if (IsProtectedParty(party))
            {
                preventedCasualties += count;
                return;
            }

            side.OnTroopsKilledOnSide(count);
        }

        private static TroopRoster RemoveKilledTroops(
            TroopRoster roster,
            int count)
        {
            if (IsProtectedRoster(roster))
            {
                return TroopRoster.CreateDummyTroopRoster();
            }

            return roster.RemoveNumberOfNonHeroTroopsRandomly(
                count);
        }

        private static void WoundTroops(
            TroopRoster roster,
            int count,
            ref int preventedCasualties)
        {
            if (IsProtectedRoster(roster))
            {
                preventedCasualties += count;
                return;
            }

            roster.WoundNumberOfNonHeroTroopsRandomly(
                count);
        }

        private static IEnumerable<CodeInstruction>
            ReplaceBombardmentCasualties(
                IEnumerable<CodeInstruction> instructions,
                ILGenerator generator,
                MethodBase original)
        {
            List<CodeInstruction> source =
                new List<CodeInstruction>(instructions);

            MethodInfo registerKilled = RequireMethod(
                typeof(ISiegeEventSide),
                "OnTroopsKilledOnSide",
                typeof(int));

            MethodInfo removeKilled = RequireMethod(
                typeof(TroopRoster),
                "RemoveNumberOfNonHeroTroopsRandomly",
                typeof(int));

            MethodInfo wound = RequireMethod(
                typeof(TroopRoster),
                "WoundNumberOfNonHeroTroopsRandomly",
                typeof(int));

            MethodInfo getMemberRoster = RequireMethod(
                typeof(PartyBase),
                "get_MemberRoster");

            MethodInfo registerReplacement =
                AccessTools.DeclaredMethod(
                    typeof(PartyEscapeLossesPatch),
                    nameof(RegisterKilledTroops));

            MethodInfo removeReplacement =
                AccessTools.DeclaredMethod(
                    typeof(PartyEscapeLossesPatch),
                    nameof(RemoveKilledTroops));

            MethodInfo woundReplacement =
                AccessTools.DeclaredMethod(
                    typeof(PartyEscapeLossesPatch),
                    nameof(WoundTroops));

            int registerIndex = FindSingleCall(
                source,
                registerKilled);

            FindSingleCall(source, removeKilled);
            FindSingleCall(source, wound);

            // Определяем локальную переменную выбранного
            // игрой отряда без жёсткого номера локальной.

            if (registerIndex + 2 >= source.Count ||
                !IsLocalLoad(source[registerIndex + 1]) ||
                !IsCallTo(
                    source[registerIndex + 2],
                    getMemberRoster))
            {
                throw new InvalidOperationException(
                    "Siege casualty party IL mismatch.");
            }

            CodeInstruction partyLoad =
                source[registerIndex + 1];

            LocalBuilder prevented =
                generator.DeclareLocal(typeof(int));

            List<CodeInstruction> result =
                new List<CodeInstruction>();

            result.Add(
                new CodeInstruction(OpCodes.Ldc_I4_0));

            result.Add(
                new CodeInstruction(OpCodes.Stloc, prevented));

            int returnCount = 0;

            foreach (CodeInstruction instruction in source)
            {
                if (IsCallTo(instruction, registerKilled))
                {
                    CodeInstruction loadParty =
                        new CodeInstruction(
                            partyLoad.opcode,
                            partyLoad.operand);

                    MoveMetadata(instruction, loadParty);

                    result.Add(loadParty);

                    result.Add(
                        new CodeInstruction(
                            OpCodes.Ldloca,
                            prevented));

                    instruction.opcode = OpCodes.Call;
                    instruction.operand = registerReplacement;
                }
                else if (IsCallTo(instruction, removeKilled))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = removeReplacement;
                }
                else if (IsCallTo(instruction, wound))
                {
                    CodeInstruction loadPrevented =
                        new CodeInstruction(
                            OpCodes.Ldloca,
                            prevented);

                    MoveMetadata(
                        instruction,
                        loadPrevented);

                    result.Add(loadPrevented);

                    instruction.opcode = OpCodes.Call;
                    instruction.operand = woundReplacement;
                }
                else if (instruction.opcode == OpCodes.Ret)
                {
                    // Возвращаем реальное число потерь,
                    // исключая предотвращённые потери игрока.

                    CodeInstruction loadPrevented =
                        new CodeInstruction(
                            OpCodes.Ldloc,
                            prevented);

                    MoveMetadata(
                        instruction,
                        loadPrevented);

                    result.Add(loadPrevented);

                    result.Add(
                        new CodeInstruction(OpCodes.Sub));

                    returnCount++;
                }

                result.Add(instruction);
            }

            if (returnCount != 2)
            {
                throw new InvalidOperationException(
                    "Siege casualty return IL mismatch: " +
                    original.Name);
            }

            return result;
        }

        // ==========================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ IL
        // ==========================================

        private static bool IsCallTo(
            CodeInstruction instruction,
            MethodInfo method)
        {
            return
                (instruction.opcode == OpCodes.Call ||
                 instruction.opcode == OpCodes.Callvirt) &&
                method.Equals(instruction.operand);
        }

        private static bool IsLocalLoad(
            CodeInstruction instruction)
        {
            OpCode opcode = instruction.opcode;

            return opcode == OpCodes.Ldloc ||
                   opcode == OpCodes.Ldloc_S ||
                   opcode == OpCodes.Ldloc_0 ||
                   opcode == OpCodes.Ldloc_1 ||
                   opcode == OpCodes.Ldloc_2 ||
                   opcode == OpCodes.Ldloc_3;
        }

        private static int FindSingleCall(
            List<CodeInstruction> instructions,
            MethodInfo method)
        {
            int index = -1;
            int count = 0;

            for (int i = 0; i < instructions.Count; i++)
            {
                if (!IsCallTo(instructions[i], method))
                    continue;

                index = i;
                count++;
            }

            if (count != 1)
            {
                throw new InvalidOperationException(
                    "Siege casualty IL mismatch: " +
                    method.Name +
                    ". Expected: 1, found: " +
                    count);
            }

            return index;
        }

        private static void MoveMetadata(
            CodeInstruction original,
            CodeInstruction replacement)
        {
            replacement.labels.AddRange(
                original.labels);

            original.labels.Clear();

            replacement.blocks.AddRange(
                original.blocks);

            original.blocks.Clear();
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

        private static HarmonyMethod CreatePatch(string name)
        {
            MethodInfo method = AccessTools.DeclaredMethod(
                typeof(PartyEscapeLossesPatch),
                name);

            if (method == null)
            {
                throw new MissingMethodException(
                    typeof(PartyEscapeLossesPatch).FullName,
                    name);
            }

            return new HarmonyMethod(method);
        }
    }
}