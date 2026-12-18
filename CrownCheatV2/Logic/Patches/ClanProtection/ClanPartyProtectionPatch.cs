using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;

namespace CrownCheatV2.Logic.Patches.ClanProtection
{
    internal static class ClanPartyProtectionPatch
    {
        internal const string MainPartyKey =
            "Party_EnemiesIgnore";

        internal const string PartiesKey =
            "Clan_PartiesSafe";

        internal const string CaravansKey =
            "Clan_CaravansSafe";

        private static MethodInfo _originalIgnoreCheck;
        private static MethodInfo _replacementIgnoreCheck;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            _originalIgnoreCheck = RequireMethod(
                typeof(MobileParty),
                "get_ShouldBeIgnored");

            _replacementIgnoreCheck = RequireMethod(
                typeof(ClanPartyProtectionPatch),
                nameof(ShouldIgnoreTarget),
                typeof(MobileParty));

            MethodInfo transpiler = RequireMethod(
                typeof(ClanPartyProtectionPatch),
                nameof(ReplaceIgnoreCheck),
                typeof(IEnumerable<CodeInstruction>),
                typeof(MethodBase));

            Type engageBehaviorType =
                typeof(MobileParty).Assembly.GetType(
                    "TaleWorlds.CampaignSystem." +
                    "CampaignBehaviors.AiBehaviors." +
                    "AiEngagePartyBehavior");

            if (engageBehaviorType == null)
            {
                throw new TypeLoadException(
                    "AiEngagePartyBehavior");
            }

            harmony.Patch(
                RequireMethod(
                    engageBehaviorType,
                    "AiHourlyTick",
                    typeof(MobileParty),
                    typeof(PartyThinkParams)),
                transpiler: new HarmonyMethod(transpiler));

            MethodInfo initiativeMethod =
                AccessTools.DeclaredMethod(
                    typeof(DefaultMobilePartyAIModel),
                    "GetBestInitiativeBehavior");

            if (initiativeMethod == null)
            {
                throw new MissingMethodException(
                    typeof(DefaultMobilePartyAIModel).FullName,
                    "GetBestInitiativeBehavior");
            }

            harmony.Patch(
                initiativeMethod,
                transpiler: new HarmonyMethod(transpiler));

            harmony.Patch(
                RequireMethod(
                    typeof(DefaultMobilePartyAIModel),
                    "ShouldConsiderAttacking",
                    typeof(MobileParty),
                    typeof(MobileParty)),
                postfix: new HarmonyMethod(
                    RequireMethod(
                        typeof(ClanPartyProtectionPatch),
                        nameof(AttackPostfix),
                        typeof(MobileParty),
                        typeof(MobileParty),
                        typeof(bool).MakeByRefType())));

            harmony.Patch(
                RequireMethod(
                    typeof(PartyBase),
                    "TaleWorlds.CampaignSystem.Map." +
                    "IInteractablePoint.CanPartyInteract",
                    typeof(MobileParty),
                    typeof(float)),
                postfix: new HarmonyMethod(
                    RequireMethod(
                        typeof(ClanPartyProtectionPatch),
                        nameof(InteractionPostfix),
                        typeof(PartyBase),
                        typeof(MobileParty),
                        typeof(bool).MakeByRefType())));
        }

        // ==========================================
        // ПРОВЕРКА РАЗГРАБЛЕНИЯ ДЕРЕВНИ
        // ==========================================

        private static bool IsAttackingRaid(
            MobileParty party)
        {
            if (party == null ||
                party.MapEvent == null)
            {
                return false;
            }

            // Разграбление деревни также является
            // MapEvent, но не обычным полевым сражением.
            //
            // Проверяем, что отряд находится именно
            // на атакующей стороне налёта.
            //
            // Проверка универсальна для главного
            // отряда и остальных отрядов клана.

            return party.MapEvent.IsRaid &&
                   party.MapEventSide ==
                   party.MapEvent.AttackerSide;
        }

        // ==========================================
        // ПРОВЕРКА ЗАЩИТЫ ОТРЯДА
        // ==========================================

        private static bool IsProtectedParty(
            MobileParty party)
        {
            if (Campaign.Current == null ||
                party == null ||
                !party.IsActive)
            {
                return false;
            }

            // Главный отряд.
            // Отдельная настройка во вкладке "Отряд".
            //
            // Защита действует при разграблении
            // деревень, но не вмешивается в обычные
            // уже начатые сражения.

            if (party == MobileParty.MainParty)
            {
                return CheatSettings.Get(MainPartyKey) &&
                       (party.MapEvent == null ||
                        IsAttackingRaid(party));
            }

            Clan playerClan = Clan.PlayerClan;

            if (playerClan == null)
                return false;

            // Караваны проверяются отдельно.
            if (party.IsCaravan)
            {
                return CheatSettings.Get(CaravansKey) &&
                       Hero.MainHero != null &&
                       party.Owner == Hero.MainHero;
            }

            // Только обычные отряды членов клана.
            if (party.IsVillager ||
                party.IsGarrison ||
                !party.IsLordParty)
            {
                return false;
            }

            return CheatSettings.Get(PartiesKey) &&
                   party.ActualClan == playerClan;
        }

        // ==========================================
        // ПРОВЕРКА ВРАЖДЕБНОСТИ
        // ==========================================

        private static bool IsHostileParty(
            MobileParty attacker,
            MobileParty target)
        {
            if (attacker == null ||
                target == null ||
                !attacker.IsActive ||
                attacker == target)
            {
                return false;
            }

            // Не ограничиваем действия главного героя.
            if (attacker == MobileParty.MainParty)
                return false;

            if (attacker.ActualClan == Clan.PlayerClan)
                return false;

            if (attacker.MapFaction == null ||
                target.MapFaction == null)
            {
                return false;
            }

            if (attacker.MapFaction == target.MapFaction)
                return false;

            if (attacker.MapFaction.IsBanditFaction)
                return true;

            return FactionManager.IsAtWarAgainstFaction(
                attacker.MapFaction,
                target.MapFaction);
        }

        // ==========================================
        // ИСКЛЮЧЕНИЕ ИЗ ЦЕЛЕЙ ИИ
        // ==========================================

        private static bool ShouldIgnoreTarget(
            MobileParty party)
        {
            if (party == null)
                return false;

            // Сохраняем ванильное состояние защиты.
            if (party.ShouldBeIgnored)
                return true;

            return IsProtectedParty(party);
        }

        private static IEnumerable<CodeInstruction> ReplaceIgnoreCheck(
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
                    _originalIgnoreCheck))
                {
                    continue;
                }

                instruction.opcode = OpCodes.Call;
                instruction.operand = _replacementIgnoreCheck;

                replacements++;
            }

            if (replacements != 1)
            {
                throw new InvalidOperationException(
                    "Clan party protection IL mismatch: " +
                    original.Name +
                    ". Expected: 1, found: " +
                    replacements);
            }

            return result;
        }

        // ==========================================
        // ПРОВЕРКА ВОЗМОЖНОСТИ АТАКИ
        // ==========================================

        private static void AttackPostfix(
            MobileParty __0,
            MobileParty __1,
            ref bool __result)
        {
            if (!__result)
                return;

            if (IsProtectedParty(__1) &&
                IsHostileParty(__0, __1))
            {
                __result = false;
            }
        }

        // ==========================================
        // БЛОКИРОВКА НОВЫХ НАПАДЕНИЙ
        // ==========================================

        private static void InteractionPostfix(
            PartyBase __instance,
            MobileParty __0,
            ref bool __result)
        {
            if (!__result ||
                __instance == null ||
                !__instance.IsMobile ||
                __0 == null)
            {
                return;
            }

            MobileParty target =
                __instance.MobileParty;

            if (!IsProtectedParty(target))
                return;

            // Не вмешиваемся в уже начатые сражения.
            //
            // Исключение: разграбление деревни
            // защищённым отрядом.
            //
            // Действует как для главного отряда,
            // так и для защищённых отрядов клана.

            if (target.MapEvent != null &&
                !IsAttackingRaid(target))
            {
                return;
            }

            // Не вмешиваемся в активные события
            // отряда, пытающегося напасть.

            if (__0.MapEvent != null)
                return;

            if (IsHostileParty(__0, target))
            {
                __result = false;
            }
        }

        // ==========================================
        // ПОИСК И ПРОВЕРКА МЕТОДОВ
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