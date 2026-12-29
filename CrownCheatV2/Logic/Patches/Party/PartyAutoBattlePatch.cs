using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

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

        private static MethodInfo _setRetreatingSide;
        private static MethodInfo _setPursuitRoundNumber;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            Type simulationModel =
                typeof(CombatSimulationModel);

            Type mapEventType =
                typeof(MapEvent);

            // Эти сеттеры нужны только для отмены уже начатого
            // автоматического бегства стороны отрядов клана.
            _setRetreatingSide = RequireMethod(
                mapEventType,
                "set_RetreatingSide",
                typeof(BattleSideEnum));

            _setPursuitRoundNumber = RequireMethod(
                mapEventType,
                "set_PursuitRoundNumber",
                typeof(int));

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
                    typeof(PartyAutoBattlePatch),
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
                    typeof(PartyAutoBattlePatch),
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
                    typeof(PartyAutoBattlePatch),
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
                    typeof(PartyAutoBattlePatch),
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
                    typeof(PartyAutoBattlePatch),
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
                    typeof(PartyAutoBattlePatch),
                    nameof(CalculateWinnerPrefix)));
        }

        // ==========================================
        // ПРОВЕРКА АКТИВНОЙ АВТОБИТВЫ ИГРОКА
        // ==========================================

        private static bool IsActivePlayerSimulation(MapEvent battle)
        {
            if (Campaign.Current == null ||
                battle == null ||
                PartyBase.MainParty == null ||
                !battle.IsPlayerSimulation ||
                battle != MapEvent.PlayerMapEvent ||
                battle.HasWinner ||
                battle.IsInvulnerable)
            {
                return false;
            }

            BattleSimulation simulation =
                PlayerEncounter.CurrentBattleSimulation;

            return simulation != null &&
                   simulation.MapEvent == battle &&
                   !simulation.IsPlayerRetreated &&
                   !simulation.IsSimulationFinished;
        }

        // ==========================================
        // ПРИОРИТЕТЫ ТРЁХ НЕЗАВИСИМЫХ НАСТРОЕК
        // ==========================================

        private struct Protection
        {
            internal readonly BattleSideEnum PlayerSide;
            internal readonly BattleSideEnum ClanSide;
            internal readonly bool ClanPartiesEnabled;
            internal readonly bool ClanCaravansEnabled;

            internal Protection(
                BattleSideEnum playerSide,
                BattleSideEnum clanSide,
                bool clanPartiesEnabled,
                bool clanCaravansEnabled)
            {
                PlayerSide = playerSide;
                ClanSide = clanSide;
                ClanPartiesEnabled = clanPartiesEnabled;
                ClanCaravansEnabled = clanCaravansEnabled;
            }

            internal BattleSideEnum Side
            {
                get
                {
                    return PlayerSide != BattleSideEnum.None
                        ? PlayerSide
                        : ClanSide;
                }
            }
        }

        private static readonly Protection NoProtection =
            new Protection(
                BattleSideEnum.None,
                BattleSideEnum.None,
                false,
                false);

        private static bool IsPlayerBattle(MapEvent battle)
        {
            return battle.IsPlayerSimulation ||
                   battle == MapEvent.PlayerMapEvent ||
                   (PartyBase.MainParty != null &&
                    PartyBase.MainParty.MapEvent == battle);
        }

        private static bool IsClanParty(
            PartyBase party,
            bool clanPartiesEnabled,
            bool clanCaravansEnabled)
        {
            MobileParty mobile = party?.MobileParty;
            Clan clan = Clan.PlayerClan;

            if (clan == null ||
                mobile == null ||
                !mobile.IsActive ||
                mobile == MobileParty.MainParty ||
                mobile.IsMilitia ||
                mobile.IsGarrison ||
                mobile.IsVillager)
            {
                return false;
            }

            // Принадлежность каравана определяется владельцем,
            // а не культурой или фракцией поселения.
            if (mobile.IsCaravan)
                return clanCaravansEnabled &&
                       mobile.Owner?.Clan == clan;

            // Армия и AttachedTo намеренно не проверяются:
            // обычные отряды клана защищены и в армии.
            return clanPartiesEnabled &&
                   mobile.ActualClan == clan;
        }

        private static bool HasClanParty(
            MapEventSide side,
            bool clanPartiesEnabled,
            bool clanCaravansEnabled)
        {
            if (side == null)
                return false;

            foreach (var member in side.Parties)
            {
                PartyBase party = member.Party;

                if (IsClanParty(
                        party,
                        clanPartiesEnabled,
                        clanCaravansEnabled) &&
                    party.NumberOfHealthyMembers > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static Protection GetProtection(MapEvent battle)
        {
            bool playerEnabled = CheatSettings.Get(SettingKey);
            bool clanPartiesEnabled = CheatSettings.Get(
                CheatKeys.ClanAlwaysWinAutoBattle);

            bool clanCaravansEnabled = CheatSettings.Get(
                CheatKeys.ClanCaravansAlwaysWinAutoBattle);

            bool clanEnabled =
                clanPartiesEnabled || clanCaravansEnabled;

            if ((!playerEnabled && !clanEnabled) ||
                Campaign.Current == null ||
                battle == null ||
                battle.HasWinner ||
                battle.IsInvulnerable)
            {
                return NoProtection;
            }

            bool playerBattle = IsPlayerBattle(battle);

            // Не затрагиваем настоящую боевую миссию ГГ.
            if (playerBattle && !IsActivePlayerSimulation(battle))
                return NoProtection;

            BattleSideEnum playerSide =
                playerBattle && playerEnabled
                    ? battle.PlayerSide
                    : BattleSideEnum.None;

            BattleSideEnum clanSide = BattleSideEnum.None;

            // Набеги и отдельную механику деревень пока
            // вообще не изменяем новым читом.
            if (clanEnabled && !battle.IsRaid && !battle.IsFinalized)
            {
                if (playerBattle)
                {
                    // В автобитве с ГГ учитываем только его сторону.
                    if (battle.PlayerSide == BattleSideEnum.Attacker &&
                        HasClanParty(
                            battle.AttackerSide,
                            clanPartiesEnabled,
                            clanCaravansEnabled))
                    {
                        clanSide = BattleSideEnum.Attacker;
                    }
                    else if (battle.PlayerSide == BattleSideEnum.Defender &&
                             HasClanParty(
                            battle.DefenderSide,
                            clanPartiesEnabled,
                            clanCaravansEnabled))
                    {
                        clanSide = BattleSideEnum.Defender;
                    }
                }
                else
                {
                    bool attacker = HasClanParty(
                            battle.AttackerSide,
                            clanPartiesEnabled,
                            clanCaravansEnabled);
                    bool defender = HasClanParty(
                            battle.DefenderSide,
                            clanPartiesEnabled,
                            clanCaravansEnabled);

                    // Защита обеих враждующих сторон одновременно
                    // привела бы к бесконечной автобитве.
                    if (attacker != defender)
                    {
                        clanSide = attacker
                            ? BattleSideEnum.Attacker
                            : BattleSideEnum.Defender;
                    }
                }
            }

            return new Protection(
                playerSide,
                clanSide,
                clanPartiesEnabled,
                clanCaravansEnabled);
        }

        private static bool IsProtectedParty(
            MapEvent battle,
            PartyBase party,
            Protection protection)
        {
            if (party == null)
                return false;

            // Чит отрядов клана не распространяется на отряд ГГ.
            if (party == PartyBase.MainParty)
                return protection.PlayerSide != BattleSideEnum.None;

            return protection.ClanSide != BattleSideEnum.None &&
                   party.MapEvent == battle &&
                   party.Side == protection.ClanSide &&
                   IsClanParty(
                       party,
                       protection.ClanPartiesEnabled,
                       protection.ClanCaravansEnabled);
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
            Protection protection = GetProtection(battle);

            // Только бойцы защищённых отрядов бессмертны.

            if (IsProtectedParty(battle, struckParty, protection))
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

            // Не усиливаем урон остальных союзников.

            if (!IsProtectedParty(battle, strikerParty, protection) ||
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

            Protection protection = GetProtection(battle);

            if (IsProtectedParty(battle, struckParty, protection))
            {
                // Не повреждаем корабли защищённых отрядов.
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

            MapEvent battle = __instance.MapEvent;

            if (!IsProtectedParty(
                    battle,
                    __1.Owner,
                    GetProtection(battle)))
            {
                return true;
            }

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
            Protection protection = GetProtection(__instance);
            BattleSideEnum protectedSide = protection.Side;

            if (protectedSide == BattleSideEnum.None)
                return;

            // Сохраняем исходную проверку боеспособности ГГ,
            // если нет самостоятельной защиты отрядов клана.
            if (protection.ClanSide == BattleSideEnum.None &&
                PartyBase.MainParty.NumberOfHealthyMembers <= 0)
            {
                return;
            }

            if (__instance.RetreatingSide == protectedSide)
                return;

            // Не изменяем обычное количество атак.
            // Только предотвращаем ситуацию,
            // когда игрок вообще не может атаковать.

            if (protectedSide == BattleSideEnum.Defender)
            {
                if (__instance.DefenderSide
                    .NumRemainingSimulationTroops > 0)
                {
                    __0 = Math.Max(1, __0);
                }
            }
            else if (protectedSide == BattleSideEnum.Attacker)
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
            if (__0 == null)
                return true;

            Protection protection = GetProtection(__instance);
            BattleSideEnum protectedSide = protection.Side;

            if (protectedSide == BattleSideEnum.None)
                return true;

            // Если отряд клана вступил в уже отступающую
            // сторону NPC, возвращаем её к обычному бою.
            // Не отменяем отступление, выбранное игроком.
            if (protection.ClanSide == protectedSide &&
                !IsPlayerBattle(__instance) &&
                __instance.RetreatingSide == protectedSide)
            {
                _setRetreatingSide.Invoke(
                    __instance,
                    new object[] { BattleSideEnum.None });

                _setPursuitRoundNumber.Invoke(
                    __instance,
                    new object[] { 0 });
            }

            return __0.MissionSide != protectedSide;
        }

        // ==========================================
        // ПРЕДОТВРАЩЕНИЕ ПОРАЖЕНИЯ ИЗ-ЗА МОРАЛИ
        // ==========================================

        private static void CalculateWinnerPrefix(
            MapEvent __instance,
            ref float __1,
            ref float __2)
        {
            BattleSideEnum protectedSide =
                GetProtection(__instance).Side;

            if (protectedSide == BattleSideEnum.None)
                return;

            // Изменяем только временное значение
            // морали при проверке победителя.
            // Реальную мораль отрядов не изменяем.

            if (protectedSide == BattleSideEnum.Attacker)
            {
                __1 = Math.Max(1f, __1);
            }
            else if (protectedSide == BattleSideEnum.Defender)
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
    }
}