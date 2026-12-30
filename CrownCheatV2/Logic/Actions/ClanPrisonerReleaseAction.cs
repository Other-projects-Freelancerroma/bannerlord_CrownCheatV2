using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;

using SandBox.View.Map;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace CrownCheatV2.Logic.Actions
{
    internal static class ClanPrisonerReleaseAction
    {
        // ==========================================
        // ПРОВЕРКА ИГРОВОГО СОСТОЯНИЯ
        // ==========================================

        private static string GetExecutionBlockReason()
        {
            if (Campaign.Current == null ||
                Clan.PlayerClan == null)
            {
                return "Кампания недоступна.";
            }

            Hero mainHero = Hero.MainHero;

            if (mainHero == null ||
                !mainHero.IsAlive)
            {
                return "Главный герой недоступен.";
            }

            if (mainHero.IsPrisoner)
            {
                return "Главный герой находится в плену.";
            }

            if (GameNetwork.IsSessionActive)
            {
                return "Сетевой режим не поддерживается.";
            }

            if (Mission.Current != null ||
                !(ScreenManager.TopScreen is MapScreen))
            {
                return "Освобождение доступно только на глобальной карте.";
            }

            MobileParty mainParty = MobileParty.MainParty;

            if (mainParty == null ||
                !mainParty.IsActive)
            {
                return "Личный отряд недоступен.";
            }

            if (mainParty.MapEvent != null)
            {
                return "Сначала завершите текущее сражение.";
            }

            if (mainParty.SiegeEvent != null)
            {
                return "Сначала завершите текущую осаду.";
            }

            return null;
        }

        internal static bool CanExecute()
        {
            return GetExecutionBlockReason() == null;
        }

        // ==========================================
        // ПРОВЕРКА ЧЛЕНА КЛАНА
        // ==========================================

        private static bool IsClanPrisoner(Hero hero)
        {
            if (Campaign.Current == null)
                return false;

            Clan clan = Clan.PlayerClan;

            return clan != null &&
                   Hero.MainHero != null &&
                   hero != null &&
                   hero != Hero.MainHero &&
                   hero.IsAlive &&
                   !hero.IsDisabled &&
                   hero.IsPrisoner &&
                   hero.Clan == clan;
        }

        // ==========================================
        // СПИСОК ПЛЕННИКОВ
        // ==========================================

        internal static List<Hero> GetPrisoners()
        {
            if (Campaign.Current == null ||
                Clan.PlayerClan == null ||
                Hero.MainHero == null)
            {
                return new List<Hero>();
            }

            Clan clan = Clan.PlayerClan;

            return clan.Heroes
                .Concat(clan.Companions)
                .Where(IsClanPrisoner)
                .Distinct()
                .ToList();
        }

        // ==========================================
        // ПРОВЕРКА ВОЗМОЖНОСТИ ОСВОБОЖДЕНИЯ
        // ==========================================

        private static string GetReleaseBlockReason(
            Hero hero)
        {
            if (!IsClanPrisoner(hero))
            {
                return "Персонаж больше не является пленником клана.";
            }

            if (hero.DeathMark !=
                KillCharacterAction.KillCharacterActionDetail.None)
            {
                return "Персонаж отмечен игрой для смерти.";
            }

            PartyBase captor =
                hero.PartyBelongedToAsPrisoner;

            if (captor == null)
            {
                return "Игра не определила захвативший персонажа отряд.";
            }

            if (!captor.IsActive)
            {
                return "Захвативший персонажа отряд неактивен.";
            }

            if (captor.MapEvent != null)
            {
                return "Захвативший персонажа отряд участвует в сражении.";
            }

            if (captor.SiegeEvent != null)
            {
                return "Захвативший персонажа отряд участвует в осаде.";
            }

            if (captor.IsMobile &&
                captor.MobileParty != null &&
                captor.MobileParty.CurrentSettlement?.SiegeEvent != null)
            {
                return "Пленник находится в осаждённом поселении.";
            }

            if (captor.PrisonRoster == null)
            {
                return "Список пленников недоступен.";
            }

            if (hero.CharacterObject == null)
            {
                return "Игровой персонаж недоступен.";
            }

            if (!captor.PrisonRoster.Contains(
                    hero.CharacterObject))
            {
                return "Персонаж отсутствует в списке пленников захватившего отряда.";
            }

            return null;
        }

        internal static bool CanRelease(Hero hero)
        {
            return GetReleaseBlockReason(hero) == null;
        }

        // ==========================================
        // ОСВОБОЖДЕНИЕ
        // ==========================================

        internal static void Execute()
        {
            string executionBlockReason =
                GetExecutionBlockReason();

            if (executionBlockReason != null)
            {
                ShowMessage(executionBlockReason);
                return;
            }

            List<Hero> prisoners = GetPrisoners();

            if (prisoners.Count == 0)
            {
                ShowMessage(
                    "Нет пленённых членов клана и спутников.");

                return;
            }

            int released = 0;
            int skipped = 0;

            foreach (Hero hero in prisoners)
            {
                executionBlockReason =
                    GetExecutionBlockReason();

                if (executionBlockReason != null)
                {
                    ShowMessage(executionBlockReason);
                    break;
                }

                try
                {
                    string releaseBlockReason =
                        GetReleaseBlockReason(hero);

                    if (releaseBlockReason != null)
                    {
                        skipped++;

                        ShowMessage(
                            hero.Name + ": " +
                            releaseBlockReason);

                        continue;
                    }

                    // Штатный игровой механизм
                    // естественного побега из плена.

                    EndCaptivityAction.ApplyByEscape(
                        hero,
                        null,
                        true);

                    // Проверяем фактический результат.

                    if (!hero.IsPrisoner)
                    {
                        released++;
                    }
                    else
                    {
                        skipped++;

                        ShowMessage(
                            hero.Name +
                            ": игра не завершила пленение.");
                    }
                }
                catch (Exception exception)
                {
                    CheatLogger.Error(
                        "Ошибка освобождения члена клана: " +
                        hero.StringId,
                        exception);

                    ShowMessage(
                        "Освобождение остановлено из-за ошибки. " +
                        "Проверьте журнал мода.");

                    break;
                }
            }

            int remaining = GetPrisoners().Count;

            string result =
                "Освобождено членов клана: " + released +
                ". Осталось в плену: " + remaining +
                (skipped > 0
                    ? ". Пропущено: " + skipped
                    : "") +
                ".";

            ShowMessage(result);
        }

        // ==========================================
        // СООБЩЕНИЯ
        // ==========================================

        private static void ShowMessage(
            string text)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(text));
        }
    }
}