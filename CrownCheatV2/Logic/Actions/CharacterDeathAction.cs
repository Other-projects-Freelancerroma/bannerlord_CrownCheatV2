using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class CharacterDeathAction
    {
        public static bool IsEligible(Hero hero)
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null &&
                   hero != null &&
                   hero != Hero.MainHero &&
                   !hero.IsHumanPlayerCharacter &&
                   hero.IsAlive &&
                   hero.Name != null &&
                   hero.HeroState != Hero.CharacterStates.Disabled &&
                   hero.HeroState != Hero.CharacterStates.NotSpawned;
        }

        public static List<Hero> GetHeroes()
        {
            if (Campaign.Current == null || Hero.MainHero == null)
                return new List<Hero>();

            return Hero.AllAliveHeroes
                .Where(IsEligible)
                .Distinct()
                .OrderBy(h => h.Name.ToString())
                .ThenBy(h => h.StringId)
                .ToList();
        }

        public static bool CanRequest(Hero hero)
        {
            return IsEligible(hero) &&
                   GameStateManager.Current?.ActiveState is MapState;
        }

        // Не обходим защиту квестов и событий кампании.
        public static bool CanApply(Hero hero)
        {
            if (!CanRequest(hero))
            {
                ShowMessage("Персонаж недоступен. Действие выполняется на глобальной карте.");
                return false;
            }

            var party = hero.PartyBelongedTo;
            var prisonParty = hero.PartyBelongedToAsPrisoner;

            if (party?.MapEvent != null ||
                party?.SiegeEvent != null ||
                prisonParty?.MapEvent != null ||
                prisonParty?.SiegeEvent != null)
            {
                ShowMessage("Персонаж участвует в сражении или осаде.");
                return false;
            }

            if (hero.DeathMark != KillCharacterAction.KillCharacterActionDetail.None)
            {
                ShowMessage("Для персонажа уже назначено событие смерти.");
                return false;
            }

            // В ApplyInternal игра отдельно проверяет активный квест
            // влиятельного лица. Не допускаем этого конфликтного случая.
            if (hero.IsNotable && hero.Issue?.IssueQuest != null)
            {
                ShowMessage("У влиятельного лица есть связанное задание.");
                return false;
            }

            // Игровое ограничение, в том числе для отключённого цикла жизни.
            if (!hero.CanDie(KillCharacterAction.KillCharacterActionDetail.DiedOfOldAge))
            {
                ShowMessage("Игра защищает персонажа от этой причины смерти. " +
                            "Возможно, действует сюжетное ограничение, задание " +
                            "или отключён цикл жизни и смерти.");
                return false;
            }

            return true;
        }

        public static void Apply(Hero hero)
        {
            try
            {
                // Проверяем повторно после подтверждения.
                if (!CanApply(hero))
                    return;

                string name = hero.Name.ToString();

                // Штатное действие без убийцы, казни и принудительного обхода CanDie.
                // Читы защиты от старости блокируют ежедневный AgingCampaignBehavior,
                // который здесь не вызывается.
                KillCharacterAction.ApplyByOldAge(hero, true);

                ShowMessage(hero.IsDead
                    ? name + ": персонаж умер."
                    : name + ": мгновенная смерть не подтверждена игрой.");
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Не удалось выполнить внезапную смерть персонажа.",
                    exception);

                ShowMessage("Ошибка действия. Проверьте журнал мода.");
            }
        }

        private static void ShowMessage(string text)
        {
            InformationManager.DisplayMessage(new InformationMessage(text));
        }
    }
}
