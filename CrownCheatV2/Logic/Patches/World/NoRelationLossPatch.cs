using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.ComponentInterfaces;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class NoRelationLossPatch
    {
        public const string SettingKey =
            CheatKeys.GlobalNoRelationLoss;

        private static MethodInfo _originalMethod;
        private static MethodInfo _replacementMethod;

        [ThreadStatic]
        private static int _manualChangeDepth;

        internal static void Install(Harmony harmony)
        {
            Type[] actionParameters =
            {
                typeof(Hero),
                typeof(Hero),
                typeof(int),
                typeof(bool),
                typeof(ChangeRelationAction.ChangeRelationDetail)
            };

            MethodInfo changeMethod =
                AccessTools.DeclaredMethod(
                    typeof(ChangeRelationAction),
                    "ApplyInternal",
                    actionParameters);

            MethodInfo setMethod =
                AccessTools.DeclaredMethod(
                    typeof(ChangeRelationAction),
                    "ApplyInternalBySet",
                    actionParameters);

            _originalMethod =
                AccessTools.DeclaredMethod(
                    typeof(DiplomacyModel),
                    "GetEffectiveRelationChange",
                    new[]
                    {
                        typeof(Hero),
                        typeof(Hero),
                        typeof(int)
                    });

            _replacementMethod =
                AccessTools.DeclaredMethod(
                    typeof(NoRelationLossPatch),
                    nameof(GetProtectedRelationChange));

            MethodInfo transpiler =
                AccessTools.DeclaredMethod(
                    typeof(NoRelationLossPatch),
                    nameof(RelationTranspiler));

            MethodInfo setPrefix =
                AccessTools.DeclaredMethod(
                    typeof(NoRelationLossPatch),
                    nameof(SetRelationPrefix));

            if (changeMethod == null ||
                setMethod == null ||
                _originalMethod == null ||
                _replacementMethod == null ||
                transpiler == null ||
                setPrefix == null)
            {
                throw new InvalidOperationException(
                    "Relation protection compatibility check failed.");
            }

            harmony.Patch(
                changeMethod,
                transpiler: new HarmonyMethod(transpiler));

            harmony.Patch(
                setMethod,
                prefix: new HarmonyMethod(setPrefix));
        }

        // ==========================================
        // ПРОВЕРКА АКТИВНОСТИ ЗАЩИТЫ
        // ==========================================

        private static bool IsProtectionEnabled()
        {
            return _manualChangeDepth == 0
                && Campaign.Current != null
                && Hero.MainHero != null
                && CheatSettings.Get(SettingKey);
        }

        // ==========================================
        // ПРОВЕРКА ОТНОШЕНИЙ С ГГ
        // ==========================================

        private static bool AffectsPlayer(
            Hero first,
            Hero second)
        {
            Hero player = Hero.MainHero;

            return player != null
                && (first == player || second == player);
        }

        // ==========================================
        // ЗАЩИТА ОТ ОТРИЦАТЕЛЬНЫХ ИЗМЕНЕНИЙ
        // ==========================================

        private static int GetProtectedRelationChange(
            DiplomacyModel model,
            Hero originalHero,
            Hero originalOther,
            int relationChange)
        {
            int effectiveChange =
                model.GetEffectiveRelationChange(
                    originalHero,
                    originalOther,
                    relationChange);

            if (effectiveChange >= 0 ||
                !IsProtectionEnabled() ||
                originalHero == null ||
                originalOther == null)
            {
                return effectiveChange;
            }

            if (AffectsPlayer(
                originalHero,
                originalOther))
            {
                return 0;
            }

            // Учитываем ванильное перенаправление
            // отношений на глав кланов.

            model.GetHeroesForEffectiveRelation(
                originalHero,
                originalOther,
                out Hero effectiveHero,
                out Hero effectiveOther);

            if (AffectsPlayer(
                effectiveHero,
                effectiveOther))
            {
                return 0;
            }

            return effectiveChange;
        }

        private static IEnumerable<CodeInstruction>
            RelationTranspiler(
                IEnumerable<CodeInstruction> instructions)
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

                if (calledMethod == null ||
                    !calledMethod.Equals(_originalMethod))
                {
                    continue;
                }

                instruction.opcode = OpCodes.Call;

                instruction.operand =
                    _replacementMethod;

                replacements++;
            }

            if (replacements != 1)
            {
                throw new InvalidOperationException(
                    "Unexpected relation IL. Replacements: " +
                    replacements);
            }

            return result;
        }

        // ==========================================
        // ЗАЩИТА ОТ ПРЯМОЙ УСТАНОВКИ ОТНОШЕНИЙ
        // ==========================================

        private static bool SetRelationPrefix(
            Hero __0,
            Hero __1,
            int __2)
        {
            if (!IsProtectionEnabled() ||
                __0 == null ||
                __1 == null)
            {
                return true;
            }

            DiplomacyModel model =
                Campaign.Current.Models.DiplomacyModel;

            if (model == null)
                return true;

            model.GetHeroesForEffectiveRelation(
                __0,
                __1,
                out Hero effectiveHero,
                out Hero effectiveOther);

            if (effectiveHero == null ||
                effectiveOther == null)
            {
                return true;
            }

            bool affectsPlayer =
                AffectsPlayer(__0, __1)
                || AffectsPlayer(
                    effectiveHero,
                    effectiveOther);

            if (!affectsPlayer)
                return true;

            int currentRelation =
                CharacterRelationManager.GetHeroRelation(
                    effectiveHero,
                    effectiveOther);

            // Запрещаем только уменьшение.

            return __2 >= currentRelation;
        }

        // ==========================================
        // РУЧНОЕ ИЗМЕНЕНИЕ ЧЕРЕЗ ЧИТ-МЕНЮ
        // ==========================================

        internal static void ApplyManualRelation(
            Hero hero,
            int amount)
        {
            _manualChangeDepth++;

            try
            {
                ChangeRelationAction.ApplyPlayerRelation(
                    hero,
                    amount,
                    false,
                    false);
            }
            finally
            {
                _manualChangeDepth--;
            }
        }
    }
}