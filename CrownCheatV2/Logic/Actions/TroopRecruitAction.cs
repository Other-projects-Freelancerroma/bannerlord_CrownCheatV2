using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Actions
{
    internal static class TroopRecruitAction
    {
        public const int MaxCount = 1000;

        public static List<CultureObject> GetCultures()
        {
            if (Campaign.Current == null ||
                Game.Current?.ObjectManager == null)
            {
                return new List<CultureObject>();
            }

            return Game.Current.ObjectManager
                .GetObjectTypeList<CultureObject>()
                .Where(c => c != null
                    && c.IsMainCulture
                    && !c.IsBandit
                    && (c.BasicTroop != null
                        || c.EliteBasicTroop != null))
                .OrderBy(c => c.Name.ToString())
                .ToList();
        }

        public static List<CharacterObject> GetTroops(
            CultureObject culture)
        {
            if (Campaign.Current == null || culture == null)
                return new List<CharacterObject>();

            var visited = new HashSet<CharacterObject>();
            var pending = new Stack<CharacterObject>();

            pending.Push(culture.BasicTroop);
            pending.Push(culture.EliteBasicTroop);

            // Морские бойцы, которые могут находиться
            // вне стандартных деревьев развития.
            foreach (CharacterObject troop in CharacterObject.All)
            {
                if (IsRecruitable(troop)
                    && troop.Culture == culture
                    && troop.IsMariner
                    && troop.Occupation == Occupation.Soldier)
                {
                    pending.Push(troop);
                }
            }

            while (pending.Count > 0)
            {
                CharacterObject troop = pending.Pop();

                if (troop == null || !visited.Add(troop))
                    continue;

                if (troop.UpgradeTargets == null)
                    continue;

                foreach (CharacterObject upgrade in troop.UpgradeTargets)
                {
                    if (upgrade != null)
                        pending.Push(upgrade);
                }
            }

            return visited
                .Where(IsRecruitable)
                .OrderBy(t => t.Tier)
                .ThenBy(t => t.Name.ToString())
                .ThenBy(t => t.StringId)
                .ToList();
        }

        private static bool IsRecruitable(CharacterObject troop)
        {
            return troop != null
                && !troop.IsHero
                && !troop.IsTemplate
                && !troop.IsChildTemplate
                && !troop.IsNotTransferableInPartyScreen
                && troop.Name != null;
        }

        public static void Recruit(CharacterObject troop, int count)
        {
            if (Campaign.Current == null
                || Hero.MainHero == null
                || !(GameStateManager.Current?.ActiveState is MapState))
            {
                ShowMessage("Нанимать войска можно на глобальной карте.");
                return;
            }

            MobileParty party = MobileParty.MainParty;

            if (Hero.MainHero.IsPrisoner
                || party == null
                || !party.IsActive
                || party.MapEvent != null)
            {
                ShowMessage(
                    "Найм недоступен во время сражения или в плену.");
                return;
            }

            if (!IsRecruitable(troop))
            {
                ShowMessage("Выберите доступного бойца.");
                return;
            }

            if (count < 1 || count > MaxCount)
            {
                ShowMessage(
                    "Введите количество от 1 до " + MaxCount + ".");
                return;
            }

            try
            {
                party.MemberRoster.AddToCounts(
                    troop,
                    count,
                    false,
                    0,
                    0,
                    true,
                    -1);

                ShowMessage(
                    "Добавлено в отряд: "
                    + troop.Name + " × " + count);

                CheatLogger.Info(
                    "Troops recruited: "
                    + troop.StringId + " x " + count);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Не удалось добавить бойцов в отряд.",
                    exception);

                ShowMessage(
                    "Ошибка найма. Проверьте журнал CrownCheatV2.");
            }
        }

        private static void ShowMessage(string text)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(text));
        }
    }
}