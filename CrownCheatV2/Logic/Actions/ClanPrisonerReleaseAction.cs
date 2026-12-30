using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Actions
{
    internal static class ClanPrisonerReleaseAction
    {
        internal static bool CanExecute()
        {
            if (Campaign.Current == null || Clan.PlayerClan == null)
                return false;

            Hero mainHero = Hero.MainHero;
            MobileParty mainParty = MobileParty.MainParty;

            return mainHero != null && mainHero.IsAlive &&
                   !mainHero.IsPrisoner &&
                   mainParty != null && mainParty.IsActive &&
                   mainParty.MapEvent == null &&
                   mainParty.SiegeEvent == null &&
                   !GameNetwork.IsSessionActive &&
                   Mission.Current == null &&
                   GameStateManager.Current?.ActiveState is MapState;
        }

        private static bool IsClanPrisoner(Hero hero)
        {
            if (Campaign.Current == null)
                return false;

            Clan clan = Clan.PlayerClan;

            return clan != null && Hero.MainHero != null &&
                   hero != null && hero != Hero.MainHero &&
                   hero.IsAlive && !hero.IsDisabled &&
                   hero.IsPrisoner && hero.Clan == clan;
        }

        internal static List<Hero> GetPrisoners()
        {
            if (Campaign.Current == null || Clan.PlayerClan == null ||
                Hero.MainHero == null)
            {
                return new List<Hero>();
            }

            // Снимок списка: игровые действия могут менять
            // списки героев и пленных прямо во время выполнения.
            Clan clan = Clan.PlayerClan;

            return clan.Heroes.Concat(clan.Companions)
                .Where(IsClanPrisoner)
                .Distinct()
                .ToList();
        }

        internal static bool CanRelease(Hero hero)
        {
            if (!IsClanPrisoner(hero) ||
                hero.DeathMark != KillCharacterAction.KillCharacterActionDetail.None)
            {
                return false;
            }

            PartyBase captor = hero.PartyBelongedToAsPrisoner;

            // Не меняем ростер участника активного боя или осады.
            // Некорректные записи о пленении не исправляем вручную.
            return captor != null && captor.IsActive &&
                   captor.MapEvent == null &&
                   captor.SiegeEvent == null &&
                   captor.PrisonRoster != null &&
                   hero.CharacterObject != null &&
                   captor.PrisonRoster.Contains(hero.CharacterObject) &&
                   hero.PartyBelongedTo?.MapEvent == null &&
                   hero.PartyBelongedTo?.SiegeEvent == null &&
                   hero.CurrentSettlement?.SiegeEvent == null;
        }

        internal static void Execute()
        {
            if (!CanExecute())
            {
                ShowMessage("Освобождение доступно на глобальной карте вне боя и осады.");
                return;
            }

            List<Hero> prisoners = GetPrisoners();
            if (prisoners.Count == 0)
            {
                ShowMessage("Нет пленённых членов клана и спутников.");
                return;
            }

            int released = 0;
            int skipped = 0;

            foreach (Hero hero in prisoners)
            {
                if (!CanExecute())
                {
                    ShowMessage("Игровое состояние изменилось. Освобождение остановлено.");
                    break;
                }

                try
                {
                    // Перепроверяем каждого героя после предыдущего
                    // действия, поскольку ванильные события могут
                    // изменить состав пленных, фракцию или состояние.
                    if (!CanRelease(hero))
                    {
                        skipped++;
                        continue;
                    }

                    // Тот же вызов, что и при естественном побеге.
                    // Не назначаем место появления, не платим выкуп
                    // и не редактируем ростеры самостоятельно.
                    EndCaptivityAction.ApplyByEscape(hero, null, true);

                    if (!hero.IsPrisoner)
                        released++;
                    else
                        skipped++;
                }
                catch (Exception exception)
                {
                    CheatLogger.Error(
                        "Не удалось завершить штатный побег пленника: " + hero.StringId,
                        exception);
                    // Если игровой обработчик завершился исключением,
                    // не продолжаем цепочку действий и не повторяем вызов.
                    ShowMessage("Освобождение остановлено из-за ошибки. Проверьте журнал мода.");
                    break;
                }
            }

            ShowMessage("Освобождено членов клана: " + released +
                        ". Осталось в плену: " + GetPrisoners().Count +
                        (skipped > 0 ? ". Пропущено: " + skipped : "") + ".");
        }

        private static void ShowMessage(string text)
        {
            InformationManager.DisplayMessage(new InformationMessage(text));
        }
    }
}
