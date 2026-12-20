using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class TradePatch
    {
        internal const string ExperienceKey =
            CheatKeys.GlobalTradeExperienceMultiplier;

        internal const string NoPenaltyKey =
            CheatKeys.GlobalNoTradePenalty;

        // ==========================================
        // РЕГИСТРАЦИЯ УСКОРЕННОГО ОБУЧЕНИЯ
        // ==========================================

        internal static void InstallExperience(
            Harmony harmony)
        {
            MethodInfo target =
                RequireMethod(
                    typeof(DefaultSkillLevelingManager),
                    "OnTradeProfitMade",
                    typeof(PartyBase),
                    typeof(int));

            MethodInfo prefix =
                RequireMethod(
                    typeof(TradePatch),
                    nameof(TradeExperiencePrefix),
                    typeof(PartyBase),
                    typeof(int).MakeByRefType());

            harmony.Patch(
                target,
                prefix: new HarmonyMethod(prefix));
        }

        // ==========================================
        // РЕГИСТРАЦИЯ ЗАЩИТЫ ОТ ТОРГОВОГО ШТРАФА
        // ==========================================

        internal static void InstallNoPenalty(
            Harmony harmony)
        {
            MethodInfo target =
                RequireMethod(
                    typeof(DefaultTradeItemPriceFactorModel),
                    "GetTradePenalty",
                    typeof(ItemObject),
                    typeof(MobileParty),
                    typeof(PartyBase),
                    typeof(bool),
                    typeof(float),
                    typeof(float),
                    typeof(float));

            MethodInfo postfix =
                RequireMethod(
                    typeof(TradePatch),
                    nameof(TradePenaltyPostfix),
                    typeof(MobileParty),
                    typeof(float).MakeByRefType());

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(postfix));
        }

        // ==========================================
        // УСКОРЕННОЕ ОБУЧЕНИЕ ТОРГОВЛЕ
        // ==========================================

        private static void TradeExperiencePrefix(
            PartyBase __0,
            ref int __1)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                MobileParty.MainParty == null)
            {
                return;
            }

            // Только торговля главного героя.
            //
            // Чужие отряды и караваны
            // не затрагиваем.

            if (__0 == null ||
                __0 != PartyBase.MainParty)
            {
                return;
            }

            // Убыточные сделки не дают опыта.

            if (__1 <= 0)
                return;

            // Настройка уже нормализована
            // через CheatRegistry.
            //
            // Резервное значение 1 соответствует
            // ванильному обучению.

            int multiplier =
                CheatSettings.GetInt(
                    ExperienceKey,
                    1);

            if (multiplier <= 1)
                return;

            // Изменяем прибыль исключительно
            // для расчёта торгового опыта.
            //
            // Реальные деньги игрока и торговца,
            // стоимость товаров и события кампании
            // не изменяются.

            long multipliedProfit =
                (long)__1 * multiplier;

            // Защита от переполнения int
            // сохраняется независимо от диапазона
            // настройки в реестре.

            __1 = (int)Math.Min(
                int.MaxValue,
                multipliedProfit);
        }

        // ==========================================
        // БЕЗ ТОРГОВОГО ШТРАФА
        // ==========================================

        private static void TradePenaltyPostfix(
            MobileParty __1,
            ref float __result)
        {
            if (!CheatSettings.Get(NoPenaltyKey))
                return;

            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                MobileParty.MainParty == null)
            {
                return;
            }

            // Только личный отряд игрока.

            if (__1 == null ||
                __1 != MobileParty.MainParty)
            {
                return;
            }

            // Убираем положительный штраф.
            //
            // Возможные отрицательные значения,
            // предоставляющие бонус, сохраняем.

            if (__result > 0f)
            {
                __result = 0f;
            }
        }

        // ==========================================
        // ПРОВЕРКА ИГРОВЫХ МЕТОДОВ
        // ==========================================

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