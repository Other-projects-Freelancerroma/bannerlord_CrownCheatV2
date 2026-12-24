using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyMoraleProtectionPatch
    {
        public const string SettingKey =
            CheatKeys.PartyNoMoraleLoss;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo setter = AccessTools.PropertySetter(
                typeof(MobileParty),
                nameof(MobileParty.RecentEventsMorale));

            if (setter == null ||
                setter.ReturnType != typeof(void) ||
                setter.GetParameters().Length != 1 ||
                setter.GetParameters()[0].ParameterType != typeof(float))
            {
                throw new MissingMethodException(
                    typeof(MobileParty).FullName,
                    "set_RecentEventsMorale");
            }

            MethodInfo eventPrefix = GetPatchMethod(
                nameof(RecentEventsMoralePrefix));

            MethodInfo moralePostfix = GetPatchMethod(
                nameof(EffectiveMoralePostfix));

            MethodInfo recruitmentPostfix = GetPatchMethod(
                nameof(PrisonerRecruitmentMoralePostfix));

            Type navalMoraleModel = AccessTools.TypeByName(
                "NavalDLC.GameComponents.NavalDLCPartyMoraleModel");

            Type navalRecruitmentModel = AccessTools.TypeByName(
                "NavalDLC.GameComponents.NavalDLCPrisonerRecruitmentCalculationModel");

            // Основная игра.
            MethodInfo defaultMorale =
                GetMoraleMethod(typeof(DefaultPartyMoraleModel));

            MethodInfo defaultRecruitment =
                GetRecruitmentMethod(
                    typeof(DefaultPrisonerRecruitmentCalculationModel));

            // War Sails.
            MethodInfo navalMorale = navalMoraleModel == null
                ? null
                : GetMoraleMethod(navalMoraleModel);

            MethodInfo navalRecruitment = navalRecruitmentModel == null
                ? null
                : GetRecruitmentMethod(navalRecruitmentModel);

            if ((navalMorale == null) != (navalRecruitment == null))
            {
                throw new InvalidOperationException(
                    "War Sails morale models are incomplete.");
            }

            // Защита игровой морали.
            harmony.Patch(
                setter,
                prefix: new HarmonyMethod(eventPrefix));

            harmony.Patch(
                defaultMorale,
                postfix: new HarmonyMethod(moralePostfix));

            harmony.Patch(
                defaultRecruitment,
                postfix: new HarmonyMethod(recruitmentPostfix));

            if (navalMorale != null)
            {
                harmony.Patch(
                    navalMorale,
                    postfix: new HarmonyMethod(moralePostfix));

                harmony.Patch(
                    navalRecruitment,
                    postfix: new HarmonyMethod(recruitmentPostfix));
            }

        }

        // ==========================================
        // ПРОВЕРКА ПРИМЕНИМОСТИ К ИГРОВОЙ МОРАЛИ
        // ==========================================

        private static PartyMoraleProtectionBehavior GetProtection(
            MobileParty party)
        {
            if (!PatchManager.IsPartyMoraleProtectionAvailable ||
                Campaign.Current == null ||
                party == null ||
                party != MobileParty.MainParty ||
                !party.IsActive ||
                !CheatSettings.Get(SettingKey))
            {
                return null;
            }

            PartyMoraleProtectionBehavior behavior =
                PartyMoraleProtectionBehavior.GetCurrent();

            return behavior != null && behavior.IsReady
                ? behavior
                : null;
        }

        // ==========================================
        // ПРОВЕРКА ВЛАДЕЛЬЦА ПРИ НАЙМЕ
        // ==========================================

        private static bool IsPlayerRecruitmentProtected(PartyBase party)
        {
            if (!PatchManager.IsPartyMoraleProtectionAvailable ||
                Campaign.Current == null ||
                party == null ||
                !CheatSettings.Get(SettingKey))
            {
                return false;
            }

            MobileParty mainParty = MobileParty.MainParty;

            // Проверяем владельца напрямую, без привязки
            // к экземпляру игровой модели.
            return mainParty != null &&
                ReferenceEquals(party, mainParty.Party);
        }

        // ==========================================
        // ШТРАФЫ И УГАСАНИЕ БОНУСОВ ОТ СОБЫТИЙ
        // ==========================================

        private static void RecentEventsMoralePrefix(
            MobileParty __instance,
            ref float __0)
        {
            if (GetProtection(__instance) == null)
                return;

            float previous = __instance.RecentEventsMorale;

            if (__0 < previous)
                __0 = previous;
        }

        // ==========================================
        // ЗАЩИТА ИТОГОВОЙ МОРАЛИ
        // ==========================================

        private static void EffectiveMoralePostfix(
            PartyMoraleModel __instance,
            MobileParty __0,
            ref ExplainedNumber __result)
        {
            PartyMoraleProtectionBehavior behavior =
                GetProtection(__0);

            if (behavior == null)
                return;

            // Сохраняем прежнюю защиту итоговой модели:
            // не записываем промежуточную мораль базовой игры.
            if (!ReferenceEquals(
                Campaign.Current.Models.PartyMoraleModel,
                __instance))
            {
                return;
            }

            float vanillaMorale = __result.ResultNumber;

            float floor = behavior.Observe(vanillaMorale);

            if (floor >= 0f && vanillaMorale < floor)
            {
                __result.LimitMin(floor);
            }
        }

        // ==========================================
        // НАЙМ ПЛЕННИКОВ: ИГРОВОЙ РАСЧЁТ
        // ==========================================

        private static void PrisonerRecruitmentMoralePostfix(
            PartyBase __0,
            ref float __result)
        {
            // Обнуление отрицательного значения идемпотентно.
            // Поэтому допустимо обработать результат и базовой
            // модели, и модели War Sails.
            if (__result < 0f &&
                IsPlayerRecruitmentProtected(__0))
            {
                __result = 0f;
            }
        }

        // ==========================================
        // ПРОВЕРКА СИГНАТУР ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static MethodInfo GetMoraleMethod(Type type)
        {
            MethodInfo method = AccessTools.DeclaredMethod(
                type,
                "GetEffectivePartyMorale",
                new[] { typeof(MobileParty), typeof(bool) });

            if (method == null ||
                method.ReturnType != typeof(ExplainedNumber))
            {
                throw new MissingMethodException(
                    type.FullName,
                    "GetEffectivePartyMorale");
            }

            return method;
        }

        private static MethodInfo GetRecruitmentMethod(Type type)
        {
            MethodInfo method = AccessTools.DeclaredMethod(
                type,
                "GetPrisonerRecruitmentMoraleEffect",
                new[] { typeof(PartyBase), typeof(CharacterObject), typeof(int) });

            if (method == null ||
                method.ReturnType != typeof(float))
            {
                throw new MissingMethodException(
                    type.FullName,
                    "GetPrisonerRecruitmentMoraleEffect");
            }

            return method;
        }

        private static MethodInfo GetPatchMethod(string name)
        {
            MethodInfo method = AccessTools.DeclaredMethod(
                typeof(PartyMoraleProtectionPatch), name);

            if (method == null)
            {
                throw new MissingMethodException(
                    typeof(PartyMoraleProtectionPatch).FullName, name);
            }

            return method;
        }
    }
}
