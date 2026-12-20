using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyAutoBattlePatch
    {
        internal const string SettingKey =
            CheatKeys.PartyAlwaysWinAutoBattle;

        private static MethodInfo _originalTroopHit;
        private static MethodInfo _originalShipHit;

        private static MethodInfo _replacementTroopHit;
        private static MethodInfo _replacementShipHit;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            Type simulationModel =
                typeof(CombatSimulationModel);

            Type mapEventType =
                typeof(MapEvent);

            // ======================================
            // РАСЧЁТ УРОНА БОЙЦАМ
            // ======================================

            _originalTroopHit = RequireMethod(
                simulationModel,
                "SimulateHit",
                typeof(CharacterObject),
                typeof(CharacterObject),
                typeof(PartyBase),
                typeof(PartyBase),
                typeof(float),
                typeof(MapEvent),
                typeof(BattleEnvironment),
                typeof(float),
                typeof(float));

            _replacementTroopHit = RequireMethod(
                typeof(PartyAutoBattlePatch),
                nameof(SimulateTroopHit),
                typeof(CombatSimulationModel),
                typeof(CharacterObject),
                typeof(CharacterObject),
                typeof(PartyBase),
                typeof(PartyBase),
                typeof(float),
                typeof(MapEvent),
                typeof(BattleEnvironment),
                typeof(float),
                typeof(float));

            harmony.Patch(
                RequireMethod(
                    mapEventType,
                    "SimulateSingleTroopHit",
                    typeof(BattleSideEnum),
                    typeof(float),
                    typeof(float),
                    typeof(float)),
                transpiler: CreatePatch(
                    nameof(ReplaceSimulationHit)));

            // ======================================
            // РАСЧЁТ УРОНА КОРАБЛЯМ
            // ======================================

            _originalShipHit = RequireMethod(
                simulationModel,
                "SimulateHit",
                typeof(Ship),
                typeof(Ship),
                typeof(PartyBase),
                typeof(PartyBase),
                typeof(SiegeEngineType),
                typeof(float),
                typeof(MapEvent),
                typeof(int).MakeByRefType());

            _replacementShipHit = RequireMethod(
                typeof(PartyAutoBattlePatch),
                nameof(SimulateShipHit),
                typeof(CombatSimulationModel),
                typeof(Ship),
                typeof(Ship),
                typeof(PartyBase),
                typeof(PartyBase),
                typeof(SiegeEngineType),
                typeof(float),
                typeof(MapEvent),
                typeof(int).MakeByRefType());

            harmony.Patch(
                RequireMethod(
                    mapEventType,
                    "SimulateShipHit",
                    typeof(MapEventSide),
                    typeof(MapEventSide),
                    typeof(Ship),
                    typeof(SiegeEngineType),
                    typeof(float),
                    typeof(float),
                    typeof(float)),
                transpiler: CreatePatch(
                    nameof(ReplaceSimulationHit)));

            // ======================================
            // ПРИМЕНЕНИЕ УРОНА КОРАБЛЯМ
            // ======================================

            harmony.Patch(
                RequireMethod(
                    typeof(MapEventSide),
                    "ApplySimulationDamageToShip",
                    typeof(int),
                    typeof(Ship),
                    typeof(SiegeEngineType),
                    typeof(PartyBase)),
                prefix: CreatePatch(
                    nameof(ApplyShipDamagePrefix)));

            // ======================================
            // ДОСТУПНОСТЬ АТАК В АВТОБИТВЕ
            // ======================================

            harmony.Patch(
                RequireMethod(
                    mapEventType,
                    "SimulateBattleRound",
                    typeof(int),
                    typeof(int)),
                prefix: CreatePatch(
                    nameof(SimulateBattleRoundPrefix)));

            // ======================================
            // ПРЕДОТВРАЩЕНИЕ БЕГСТВА ИЗ БОЯ
            // ======================================

            harmony.Patch(
                RequireMethod(
                    mapEventType,
                    "CheckSideRunAway",
                    typeof(MapEventSide)),
                prefix: CreatePatch(
                    nameof(CheckSideRunAwayPrefix)));

            // ======================================
            // ПРОВЕРКА ПОБЕДИТЕЛЯ
            // ======================================

            harmony.Patch(
                RequireMethod(
                    mapEventType,
                    "CalculateWinner",
                    typeof(bool).MakeByRefType(),
                    typeof(float),
                    typeof(float)),
                prefix: CreatePatch(
                    nameof(CalculateWinnerPrefix)));
        }

        // ==========================================
        // ПРОВЕРКА АКТИВНОЙ АВТОБИТВЫ ИГРОКА
        // ==========================================

        private static bool IsEnabled(MapEvent battle)
        {
            if (Campaign.Current == null ||
                battle == null ||
                !CheatSettings.Get(SettingKey))
            {
                return false;
            }

            if (PartyBase.MainParty == null)
                return false;

            if (!battle.IsPlayerSimulation)
                return false;

            if (battle != MapEvent.PlayerMapEvent)
                return false;

            if (battle.HasWinner ||
                battle.IsInvulnerable)
            {
                return false;
            }

            BattleSimulation simulation =
                PlayerEncounter.CurrentBattleSimulation;

            if (simulation == null ||
                simulation.MapEvent != battle ||
                simulation.IsPlayerRetreated ||
                simulation.IsSimulationFinished)
            {
                return false;
            }

            return true;
        }

        // ==========================================
        // ПРОВЕРКА ПРИНАДЛЕЖНОСТИ ОТРЯДУ ИГРОКА
        // ==========================================

        private static bool IsMainParty(PartyBase party)
        {
            return party != null &&
                   party == PartyBase.MainParty;
        }

        // ==========================================
        // РАСЧЁТ УРОНА БОЙЦАМ
        // ==========================================

        private static ExplainedNumber SimulateTroopHit(
            CombatSimulationModel model,
            CharacterObject strikerTroop,
            CharacterObject struckTroop,
            PartyBase strikerParty,
            PartyBase struckParty,
            float strikerAdvantage,
            MapEvent battle,
            BattleEnvironment battleEnvironment,
            float strikerSideMorale,
            float struckSideMorale)
        {
            bool enabled = IsEnabled(battle);

            // Бойцы непосредственно отряда игрока
            // не получают никакого урона.

            if (enabled && IsMainParty(struckParty))
            {
                return new ExplainedNumber(
                    0f,
                    false,
                    null);
            }

            // Сохраняем расчёт активной модели игры,
            // включая модель War Sails.

            ExplainedNumber result = model.SimulateHit(
                strikerTroop,
                struckTroop,
                strikerParty,
                struckParty,
                strikerAdvantage,
                battle,
                battleEnvironment,
                strikerSideMorale,
                struckSideMorale);

            if (!enabled)
                return result;

            // Усиливаем только бойцов личного отряда.
            // Урон союзников остаётся ванильным.

            if (!IsMainParty(strikerParty) ||
                struckTroop == null)
            {
                return result;
            }

            // Урона достаточно для выведения
            // выбранного противника из строя.

            float minimumDamage = Math.Max(
                1,
                struckTroop.MaxHitPoints());

            float originalDamage =
                result.ResultNumber;

            if (!float.IsNaN(originalDamage) &&
                !float.IsInfinity(originalDamage))
            {
                minimumDamage = Math.Max(
                    minimumDamage,
                    originalDamage);
            }

            return new ExplainedNumber(
                minimumDamage,
                false,
                null);
        }

        // ==========================================
        // РАСЧЁТ УРОНА КОРАБЛЯМ
        // ==========================================

        private static ExplainedNumber SimulateShipHit(
            CombatSimulationModel model,
            Ship strikerShip,
            Ship struckShip,
            PartyBase strikerParty,
            PartyBase struckParty,
            SiegeEngineType siegeEngine,
            float strikerAdvantage,
            MapEvent battle,
            out int troopCasualties)
        {
            ExplainedNumber result = model.SimulateHit(
                strikerShip,
                struckShip,
                strikerParty,
                struckParty,
                siegeEngine,
                strikerAdvantage,
                battle,
                out troopCasualties);

            if (IsEnabled(battle) &&
                IsMainParty(struckParty))
            {
                // Не повреждаем корабли игрока.
                // Сохраняем штатный расчёт попаданий
                // по бойцам: их принадлежность будет
                // проверяться отдельно.

                return new ExplainedNumber(
                    0f,
                    false,
                    null);
            }

            // Урон по остальным кораблям
            // полностью ванильный.

            return result;
        }

        // ==========================================
        // ЗАЩИТА КОРАБЛЕЙ ОТ ПОВРЕЖДЕНИЙ
        // ==========================================

        private static bool ApplyShipDamagePrefix(
            MapEventSide __instance,
            Ship __1,
            ref bool __result)
        {
            if (__instance == null ||
                __1 == null)
            {
                return true;
            }

            if (!IsEnabled(__instance.MapEvent))
                return true;

            if (!IsMainParty(__1.Owner))
                return true;

            // Не запускаем обработку попадания,
            // повреждения или затопления корабля.

            __result = false;

            return false;
        }

        // ==========================================
        // ДОСТУПНОСТЬ АТАК В АВТОБИТВЕ
        // ==========================================

        private static void SimulateBattleRoundPrefix(
            MapEvent __instance,
            ref int __0,
            ref int __1)
        {
            if (!IsEnabled(__instance))
                return;

            if (PartyBase.MainParty.NumberOfHealthyMembers <= 0)
                return;

            BattleSideEnum playerSide =
                __instance.PlayerSide;

            if (__instance.RetreatingSide == playerSide)
                return;

            // Не изменяем обычное количество атак.
            // Только предотвращаем ситуацию,
            // когда игрок вообще не может атаковать.

            if (playerSide == BattleSideEnum.Defender)
            {
                if (__instance.DefenderSide
                    .NumRemainingSimulationTroops > 0)
                {
                    __0 = Math.Max(1, __0);
                }
            }
            else if (playerSide == BattleSideEnum.Attacker)
            {
                if (__instance.AttackerSide
                    .NumRemainingSimulationTroops > 0)
                {
                    __1 = Math.Max(1, __1);
                }
            }
        }

        // ==========================================
        // ПРЕДОТВРАЩЕНИЕ АВТОМАТИЧЕСКОГО БЕГСТВА
        // ==========================================

        private static bool CheckSideRunAwayPrefix(
            MapEvent __instance,
            MapEventSide __0)
        {
            if (!IsEnabled(__instance) ||
                __0 == null)
            {
                return true;
            }

            // Противник сохраняет возможность бежать.
            // Сторона игрока не сдаётся автоматически.

            return __0.MissionSide !=
                   __instance.PlayerSide;
        }

        // ==========================================
        // ПРЕДОТВРАЩЕНИЕ ПОРАЖЕНИЯ ИЗ-ЗА МОРАЛИ
        // ==========================================

        private static void CalculateWinnerPrefix(
            MapEvent __instance,
            ref float __1,
            ref float __2)
        {
            if (!IsEnabled(__instance))
                return;

            // Изменяем только временное значение
            // морали при проверке победителя.
            // Реальную мораль отрядов не изменяем.

            if (__instance.PlayerSide ==
                BattleSideEnum.Attacker)
            {
                __1 = Math.Max(1f, __1);
            }
            else if (__instance.PlayerSide ==
                     BattleSideEnum.Defender)
            {
                __2 = Math.Max(1f, __2);
            }
        }

        // ==========================================
        // ПЕРЕХВАТ ВЫЗОВОВ АКТИВНОЙ МОДЕЛИ
        // ==========================================

        private static IEnumerable<CodeInstruction>
            ReplaceSimulationHit(
                IEnumerable<CodeInstruction> instructions,
                MethodBase original)
        {
            MethodInfo target;
            MethodInfo replacement;

            if (original.Name == "SimulateSingleTroopHit")
            {
                target = _originalTroopHit;
                replacement = _replacementTroopHit;
            }
            else if (original.Name == "SimulateShipHit")
            {
                target = _originalShipHit;
                replacement = _replacementShipHit;
            }
            else
            {
                throw new InvalidOperationException(
                    "Unexpected auto battle method: " +
                    original.Name);
            }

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

                if (calledMethod == null ||
                    !calledMethod.Equals(target))
                {
                    continue;
                }

                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;

                replacements++;
            }

            if (replacements != 1)
            {
                throw new InvalidOperationException(
                    "Auto battle simulation IL mismatch: " +
                    original.Name +
                    ". Expected: 1, found: " +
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

        private static HarmonyMethod CreatePatch(string name)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(
                    typeof(PartyAutoBattlePatch),
                    name);

            if (method == null)
            {
                throw new MissingMethodException(
                    typeof(PartyAutoBattlePatch).FullName,
                    name);
            }

            return new HarmonyMethod(method);
        }
    }
}