using System;
using System.Collections.Generic;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.UI;

using Helpers;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Actions
{
    internal static class PersonalGarrisonAction
    {
        internal static TroopRoster GetReserve()
        {
            return PersonalGarrisonBehavior.GetCurrent()?.Reserve;
        }

        internal static bool CanAccess()
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null &&
                   !Hero.MainHero.IsPrisoner &&
                   MobileParty.MainParty != null &&
                   PartyBase.MainParty?.MemberRoster != null &&
                   GameStateManager.Current?.ActiveState is MapState &&
                   GetReserve() != null &&
                   CampaignCheats.IsPartySuitableToUseCheat(
                       PartyBase.MainParty, false);
        }

        internal static int GetTotal()
        {
            return GetReserve()?.TotalRegulars ?? 0;
        }

        internal static int GetWounded()
        {
            return GetReserve()?.TotalWoundedRegulars ?? 0;
        }

        // ==========================================
        // ОТКРЫТИЕ ВАНИЛЬНОГО ОКНА
        // ==========================================

        internal static void Open()
        {
            if (!CanAccess())
            {
                ShowMessage("Сейчас гарнизон недоступен.");
                return;
            }

            try
            {
                Campaign campaign = Campaign.Current;

                PersonalGarrisonBehavior behavior =
                    PersonalGarrisonBehavior.GetCurrent();

                TroopRoster party = PartyBase.MainParty.MemberRoster;

                ValidateRoster(behavior.Reserve, true);

                TroopRoster oldReserve = CopyRoster(behavior.Reserve);
                TroopRoster oldParty = CopyRoster(party);

                // Ванильное окно работает с копиями.
                TroopRoster left = CopyRoster(oldReserve);
                TroopRoster right = CopyRoster(oldParty);

                bool closed = false;

                InformationManager.HideTooltip();

                CrownCheatUI.OpenCatalog(() =>
                    PartyScreenHelper.OpenScreenWithDummyRoster(
                        left,
                        TroopRoster.CreateDummyTroopRoster(),
                        right,
                        TroopRoster.CreateDummyTroopRoster(),
                        new TextObject("Личный гарнизон"),
                        PartyBase.MainParty.Name,
                        int.MaxValue,
                        PartyBase.MainParty.PartySizeLimit,
                        null,
                        (leftOwner, leftMembers, leftPrisoners,
                         rightOwner, rightMembers, rightPrisoners,
                         fromCancel) =>
                        {
                            if (closed)
                                return;

                            closed = true;

                            if (fromCancel ||
                                !ReferenceEquals(Campaign.Current, campaign) ||
                                !ReferenceEquals(
                                    PersonalGarrisonBehavior.GetCurrent(),
                                    behavior) ||
                                !ReferenceEquals(
                                    PartyBase.MainParty?.MemberRoster, party))
                            {
                                return;
                            }

                            if (leftPrisoners.TotalManCount != 0 ||
                                rightPrisoners.TotalManCount != 0)
                            {
                                ShowMessage("Перенос пленных запрещён.");
                                return;
                            }

                            Commit(
                                behavior, party, oldReserve, oldParty,
                                leftMembers, rightMembers);
                        },
                        (character, type, side, owner) =>
                            character != null &&
                            !character.IsHero &&
                            type == PartyScreenLogic.TroopType.Member,
                        CannotTalk,
                        null));
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to open personal garrison.", exception);

                ShowMessage("Не удалось открыть личный гарнизон.");
            }
        }

        private static bool CannotTalk(
            Hero hero,
            PartyScreenLogic.TroopType type,
            PartyScreenLogic.PartyRosterSide side,
            PartyBase owner,
            out TextObject reason)
        {
            reason = new TextObject("Герои не переводятся в резерв.");
            return false;
        }

        // ==========================================
        // ЗАБРАТЬ ВСЕХ
        // ==========================================

        internal static void TakeAll()
        {
            if (!CanAccess())
            {
                ShowMessage("Сейчас гарнизон недоступен.");
                return;
            }

            try
            {
                PersonalGarrisonBehavior behavior =
                    PersonalGarrisonBehavior.GetCurrent();

                TroopRoster party = PartyBase.MainParty.MemberRoster;
                ValidateRoster(behavior.Reserve, true);

                TroopRoster oldReserve = CopyRoster(behavior.Reserve);
                TroopRoster oldParty = CopyRoster(party);

                int count = oldReserve.TotalRegulars;

                if (count == 0)
                    return;

                if ((long)oldParty.TotalManCount + count > int.MaxValue)
                    throw new OverflowException("Party count overflow.");

                TroopRoster newParty = CopyRoster(oldParty);

                for (int i = 0; i < oldReserve.Count; i++)
                {
                    TroopRosterElement element =
                        oldReserve.GetElementCopyAtIndex(i);

                    TroopRosterElement existing =
                        GetElement(newParty, element.Character);

                    if ((long)existing.Number + element.Number > int.MaxValue ||
                        (long)existing.Xp + element.Xp > int.MaxValue)
                    {
                        throw new OverflowException("Troop stack overflow.");
                    }

                    newParty.Add(element);
                }

                if (Commit(
                        behavior, party, oldReserve, oldParty,
                        TroopRoster.CreateDummyTroopRoster(), newParty))
                {
                    ShowMessage(
                        "Из гарнизона забрано бойцов: " + count + ".");

                    if (party.TotalManCount > PartyBase.MainParty.PartySizeLimit)
                        ShowMessage("Превышен лимит численности отряда.");
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to take all garrison troops.", exception);

                ShowMessage("Не удалось забрать бойцов.");
            }
        }

        // ==========================================
        // ПРОВЕРКА И ПОДТВЕРЖДЕНИЕ ПЕРЕНОСА
        // ==========================================

        private static bool Commit(
            PersonalGarrisonBehavior behavior,
            TroopRoster party,
            TroopRoster oldReserve,
            TroopRoster oldParty,
            TroopRoster newReserve,
            TroopRoster newParty)
        {
            bool started = false;

            try
            {
                ValidateRoster(newReserve, true);
                ValidateRoster(newParty, false);

                if (!SameRoster(behavior.Reserve, oldReserve) ||
                    !SameRoster(party, oldParty))
                {
                    throw new InvalidOperationException(
                        "Original rosters changed.");
                }

                // Проверяем сумму бойцов, раненых и опыта
                // для каждого отдельного типа войск.
                foreach (CharacterObject character in GetCharacters(
                    oldReserve, oldParty, newReserve, newParty))
                {
                    TroopRosterElement a = GetElement(oldReserve, character);
                    TroopRosterElement b = GetElement(oldParty, character);
                    TroopRosterElement c = GetElement(newReserve, character);
                    TroopRosterElement d = GetElement(newParty, character);

                    if ((long)a.Number + b.Number != (long)c.Number + d.Number ||
                        (long)GetWoundedNumber(a) + GetWoundedNumber(b) !=
                            (long)GetWoundedNumber(c) + GetWoundedNumber(d) ||
                        (long)a.Xp + b.Xp != (long)c.Xp + d.Xp ||
                        (character.IsHero && !SameElement(b, d)))
                    {
                        throw new InvalidOperationException(
                            "Troop conservation check failed: " +
                            character.StringId);
                    }
                }

                TroopRoster replacement = CopyRoster(newReserve);

                started = true;

                // Изменяем только обычных бойцов.
                ApplyRegularTroops(party, newParty);

                if (!SameRoster(party, newParty))
                {
                    throw new InvalidOperationException(
                        "Party verification failed.");
                }

                // Резерв заменяем только после успешной проверки.
                behavior.ReplaceReserve(replacement);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Personal garrison transfer failed.", exception);

                if (started)
                {
                    try
                    {
                        ApplyRegularTroops(party, oldParty);

                        if (!SameRoster(party, oldParty))
                        {
                            throw new InvalidOperationException(
                                "Party rollback verification failed.");
                        }
                    }
                    catch (Exception rollbackException)
                    {
                        CheatLogger.Error(
                            "Personal garrison rollback failed.",
                            rollbackException);

                        ShowMessage(
                            "Ошибка восстановления отряда. " +
                            "Не сохраняйте игру и загрузите последнее сохранение.");
                        return false;
                    }
                }

                ShowMessage(
                    "Перенос отменён: проверка состава или опыта не пройдена.");

                return false;
            }

            CheatLogger.Info(
                "Personal garrison updated. Troops: " +
                behavior.Reserve.TotalRegulars);

            return true;
        }

        // ==========================================
        // РАБОТА С TROOPROSTER
        // ==========================================

        private static TroopRoster CopyRoster(TroopRoster source)
        {
            ValidateRoster(source, false);

            TroopRoster copy = TroopRoster.CreateDummyTroopRoster();

            for (int i = 0; i < source.Count; i++)
            {
                TroopRosterElement element =
                    source.GetElementCopyAtIndex(i);

                if (element.Number > 0)
                    copy.Add(element);
            }

            return copy;
        }

        private static void ValidateRoster(
            TroopRoster roster,
            bool reserveOnly)
        {
            if (roster == null)
            {
                throw new InvalidOperationException(
                    "Invalid troop roster.");
            }

            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement element =
                    roster.GetElementCopyAtIndex(i);

                if (element.Character == null ||
                    element.Number < 0 ||
                    element.WoundedNumber < 0 ||
                    element.WoundedNumber > element.Number ||
                    element.Xp < 0 ||
                    (element.Number == 0 && element.Xp != 0) ||
                    (reserveOnly && element.Character.IsHero))
                {
                    throw new InvalidOperationException(
                        "Invalid troop roster element.");
                }
            }
        }

        private static HashSet<CharacterObject> GetCharacters(
            params TroopRoster[] rosters)
        {
            var characters = new HashSet<CharacterObject>();

            foreach (TroopRoster roster in rosters)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    CharacterObject character =
                        roster.GetCharacterAtIndex(i);

                    if (character != null)
                        characters.Add(character);
                }
            }

            return characters;
        }

        private static TroopRosterElement GetElement(
            TroopRoster roster,
            CharacterObject character)
        {
            int index = roster.FindIndexOfTroop(character);

            return index < 0
                ? default(TroopRosterElement)
                : roster.GetElementCopyAtIndex(index);
        }

        // Пустой элемент не имеет Character. Ванильный getter
        // WoundedNumber обращается к Character.IsHero.
        private static int GetWoundedNumber(TroopRosterElement element)
        {
            return element.Character == null || element.Number == 0
                ? 0
                : element.WoundedNumber;
        }

        private static bool SameElement(
            TroopRosterElement a,
            TroopRosterElement b)
        {
            return a.Number == b.Number &&
                   GetWoundedNumber(a) == GetWoundedNumber(b) &&
                   a.Xp == b.Xp;
        }

        private static bool SameRoster(
            TroopRoster a,
            TroopRoster b)
        {
            foreach (CharacterObject character in GetCharacters(a, b))
            {
                if (!SameElement(
                    GetElement(a, character),
                    GetElement(b, character)))
                {
                    return false;
                }
            }

            return true;
        }

        private static void ApplyRegularTroops(
            TroopRoster target,
            TroopRoster desired)
        {
            foreach (CharacterObject character in GetCharacters(target, desired))
            {
                if (character.IsHero)
                    continue;

                TroopRosterElement current = GetElement(target, character);
                TroopRosterElement next = GetElement(desired, character);

                if (SameElement(current, next))
                    continue;

                target.AddToCounts(
                    character,
                    next.Number - current.Number,
                    false,
                    GetWoundedNumber(next) - GetWoundedNumber(current),
                    next.Xp - current.Xp,
                    true,
                    -1);
            }
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}
