using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;

namespace CrownCheatV2.Logic.Patches.Player
{
    internal static class PlayerIllnessPatch
    {
        public const string SettingKey =
            CheatKeys.PlayerNoFatalIllness;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo isItTimeOfDeath = RequireMethod(
                typeof(AgingCampaignBehavior),
                "IsItTimeOfDeath",
                typeof(Hero));

            MethodInfo dailyTickHero = RequireMethod(
                typeof(AgingCampaignBehavior),
                "DailyTickHero",
                typeof(Hero));

            if (isItTimeOfDeath.ReturnType != typeof(void) ||
                dailyTickHero.ReturnType != typeof(void))
            {
                throw new InvalidOperationException(
                    "Unexpected aging method return type.");
            }

            harmony.Patch(
                isItTimeOfDeath,
                prefix: new HarmonyMethod(
                    RequireMethod(
                        typeof(PlayerIllnessPatch),
                        nameof(IsItTimeOfDeathPrefix),
                        typeof(Hero))));

            harmony.Patch(
                dailyTickHero,
                prefix: new HarmonyMethod(
                    RequireMethod(
                        typeof(PlayerIllnessPatch),
                        nameof(DailyTickHeroPrefix),
                        typeof(Hero))));
        }

        // ==========================================
        // ПРОВЕРКА ГЛАВНОГО ГЕРОЯ
        // ==========================================

        private static bool IsPlayerHero(Hero hero)
        {
            return Campaign.Current != null &&
                   hero != null &&
                   hero == Hero.MainHero &&
                   hero.IsAlive;
        }

        // ==========================================
        // ПРЕДОТВРАЩЕНИЕ СМЕРТЕЛЬНОЙ БОЛЕЗНИ
        // ==========================================

        private static bool IsItTimeOfDeathPrefix(
            Hero hero)
        {
            if (!IsPlayerHero(hero))
                return true;

            if (!CheatSettings.Get(SettingKey))
                return true;

            // Блокируем исключительно возрастную
            // проверку смерти главного героя.

            return false;
        }

        // ==========================================
        // ЕЖЕДНЕВНАЯ ПРОВЕРКА ГЕРОЯ
        // ==========================================

        private static void DailyTickHeroPrefix(
            Hero hero)
        {
            if (!IsPlayerHero(hero))
                return;

            // Сначала актуализируем замороженный
            // возраст перед ванильной проверкой старости.

            PlayerAgeBehavior ageBehavior =
                PlayerAgeBehavior.GetCurrent();

            if (ageBehavior != null)
            {
                ageBehavior.RefreshAge();
            }

            // Затем прекращаем смертельную болезнь,
            // если включена соответствующая галочка.

            ClearExistingIllness();
        }

        // ==========================================
        // ПРЕКРАЩЕНИЕ НАЧАВШЕЙСЯ БОЛЕЗНИ
        // ==========================================

        internal static void ClearExistingIllness()
        {
            if (!CheatSettings.Get(SettingKey))
                return;

            Campaign campaign = Campaign.Current;

            if (campaign == null)
                return;

            Hero hero = Hero.MainHero;

            if (hero == null ||
                !hero.IsAlive)
            {
                return;
            }

            // Ванильное значение -1 означает,
            // что главный герой не болен.

            if (campaign.MainHeroIllDays != -1)
            {
                campaign.MainHeroIllDays = -1;
            }

            // Здоровье не восстанавливаем.
            // Другие причины смерти не изменяем.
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