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
    internal static class PersonalPrisonerStorageAction
    {
        private struct Stack
        {
            internal int Number;
            internal int Wounded;
            internal int Conformity;

            internal Stack(int number, int wounded, int conformity)
            {
                Number = number;
                Wounded = wounded;
                Conformity = conformity;
            }
        }

        internal static bool CanAccess()
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null &&
                   !Hero.MainHero.IsPrisoner &&
                   MobileParty.MainParty != null &&
                   PartyBase.MainParty?.PrisonRoster != null &&
                   GameStateManager.Current?.ActiveState is MapState &&
                   PersonalPrisonerStorageBehavior.GetCurrent()?.Prisoners != null &&
                   CampaignCheats.IsPartySuitableToUseCheat(
                       PartyBase.MainParty, false);
        }

        internal static int GetTotal()
        {
            return PersonalPrisonerStorageBehavior.GetCurrent()
                ?.Prisoners?.TotalRegulars ?? 0;
        }

        internal static int GetWounded()
        {
            return PersonalPrisonerStorageBehavior.GetCurrent()
                ?.Prisoners?.TotalWoundedRegulars ?? 0;
        }

        // ==========================================
        // ОТКРЫТИЕ ВАНИЛЬНОГО ОКНА
        // ==========================================

        internal static void Open()
        {
            if (!CanAccess())
            {
                ShowMessage("Сейчас хранилище пленников недоступно.");
                return;
            }

            try
            {
                Campaign campaign = Campaign.Current;
                PartyBase owner = PartyBase.MainParty;
                TroopRoster party = owner.PrisonRoster;
                var behavior = PersonalPrisonerStorageBehavior.GetCurrent();

                var oldStorage = Snapshot(behavior.Prisoners, false);
                var oldParty = Snapshot(party, true);
                EnsureCombinedSize(oldStorage, oldParty);

                // Ванильный экран гарнизона поддерживает перенос членов
                // отрядов между копиями. Показываем обычных пленников как
                // временные записи этого экрана, без опыта улучшения.
                // Реальные ростеры бойцов/пленников сюда не передаются.
                TroopRoster left = BuildRoster(oldStorage, true);
                TroopRoster right = BuildRoster(oldParty, true);

                CharacterObject mainHero = Hero.MainHero.CharacterObject;

                // Неперемещаемый лидер для ванильного экрана.
                right.AddToCounts(mainHero, 1, true, 0, 0, true, -1);

                bool closed = false;

                InformationManager.HideTooltip();

                CrownCheatUI.OpenCatalog(() =>
                    PartyScreenHelper.OpenScreenWithDummyRoster(
                        left,
                        TroopRoster.CreateDummyTroopRoster(),
                        right,
                        TroopRoster.CreateDummyTroopRoster(),
                        new TextObject("Хранилище пленников"),
                        new TextObject("Пленники отряда"),
                        int.MaxValue,
                        int.MaxValue,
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
                                !ReferenceEquals(PartyBase.MainParty, owner) ||
                                !ReferenceEquals(owner.PrisonRoster, party) ||
                                !ReferenceEquals(
                                    PersonalPrisonerStorageBehavior.GetCurrent(),
                                    behavior))
                            {
                                return;
                            }

                            try
                            {
                                if (leftPrisoners == null ||
                                    rightPrisoners == null ||
                                    leftPrisoners.TotalManCount != 0 ||
                                    rightPrisoners.TotalManCount != 0)
                                {
                                    throw new InvalidOperationException(
                                        "Unexpected prisoner screen operation.");
                                }

                                var selectedStorage =
                                    SnapshotDisplay(leftMembers, null);

                                var selectedParty =
                                    SnapshotDisplay(rightMembers, mainHero);

                                Commit(behavior, party, oldStorage, oldParty,
                                    selectedStorage, selectedParty);
                            }
                            catch (Exception exception)
                            {
                                CheatLogger.Error(
                                    "Invalid prisoner storage selection.",
                                    exception);

                                ShowMessage(
                                    "Перенос отменён: некорректный состав.");
                            }
                        },
                        (character, type, side, partyOwner) =>
                            character != null &&
                            !character.IsHero &&
                            type == PartyScreenLogic.TroopType.Member,
                        CannotTalk,
                        null));
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to open personal prisoner storage.", exception);

                ShowMessage("Не удалось открыть хранилище пленников.");
            }
        }

        private static bool CannotTalk(
            Hero hero,
            PartyScreenLogic.TroopType type,
            PartyScreenLogic.PartyRosterSide side,
            PartyBase owner,
            out TextObject reason)
        {
            reason = new TextObject("Герои не переводятся в хранилище.");
            return false;
        }

        // ==========================================
        // ЗАБРАТЬ ВСЕХ
        // ==========================================

        internal static void TakeAll()
        {
            if (!CanAccess())
            {
                ShowMessage("Сейчас хранилище пленников недоступно.");
                return;
            }

            try
            {
                var behavior = PersonalPrisonerStorageBehavior.GetCurrent();
                TroopRoster party = PartyBase.MainParty.PrisonRoster;

                var oldStorage = Snapshot(behavior.Prisoners, false);
                var oldParty = Snapshot(party, true);

                int count = behavior.Prisoners.TotalRegulars;

                if (count == 0)
                    return;

                EnsureCombinedSize(oldStorage, oldParty);

                var selectedParty = new Dictionary<CharacterObject, Stack>();

                foreach (CharacterObject character in Characters(oldStorage, oldParty))
                {
                    Stack a = Get(oldStorage, character);
                    Stack b = Get(oldParty, character);

                    selectedParty.Add(character, new Stack(
                        checked(a.Number + b.Number),
                        checked(a.Wounded + b.Wounded), 0));
                }

                if (Commit(behavior, party, oldStorage, oldParty,
                    new Dictionary<CharacterObject, Stack>(), selectedParty))
                {
                    ShowMessage("Из хранилища забрано пленников: " + count + ".");
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to take all stored prisoners.", exception);

                ShowMessage("Не удалось забрать пленников.");
            }
        }

        // ==========================================
        // ПОДТВЕРЖДЕНИЕ И ПРОВЕРКА ПЕРЕНОСА
        // ==========================================

        private static bool Commit(
            PersonalPrisonerStorageBehavior behavior,
            TroopRoster party,
            Dictionary<CharacterObject, Stack> oldStorage,
            Dictionary<CharacterObject, Stack> oldParty,
            Dictionary<CharacterObject, Stack> selectedStorage,
            Dictionary<CharacterObject, Stack> selectedParty)
        {
            bool started = false;

            try
            {
                if (!ReferenceEquals(
                        PersonalPrisonerStorageBehavior.GetCurrent(), behavior) ||
                    !ReferenceEquals(PartyBase.MainParty?.PrisonRoster, party) ||
                    !Same(Snapshot(behavior.Prisoners, false), oldStorage) ||
                    !Same(Snapshot(party, true), oldParty))
                {
                    throw new InvalidOperationException(
                        "Original prisoner rosters changed.");
                }

                EnsureCombinedSize(selectedStorage, selectedParty);

                var newStorage = new Dictionary<CharacterObject, Stack>();
                var newParty = new Dictionary<CharacterObject, Stack>();

                foreach (CharacterObject character in Characters(
                    oldStorage, oldParty, selectedStorage, selectedParty))
                {
                    Stack a = Get(oldStorage, character);
                    Stack b = Get(oldParty, character);
                    Stack c = Get(selectedStorage, character);
                    Stack d = Get(selectedParty, character);

                    if (character.IsHero ||
                        (long)a.Number + b.Number != (long)c.Number + d.Number ||
                        (long)a.Wounded + b.Wounded != (long)c.Wounded + d.Wounded)
                    {
                        throw new InvalidOperationException(
                            "Prisoner count or wounded conservation failed: " +
                            character.StringId);
                    }

                    // Временный экран не переносит согласие как опыт бойца.
                    // Рассчитываем его отдельно по чистому перемещению.
                    int delta = c.Number - a.Number;
                    long moved = 0;

                    if (delta > 0)
                    {
                        // Из отряда в хранилище: сохраняем согласие
                        // остающихся в отряде, переносим избыточное.
                        moved = delta == b.Number
                            ? b.Conformity
                            : Math.Max(0L, (long)b.Conformity -
                                (long)d.Number * GetConformityCost(character));
                    }
                    else if (delta < 0)
                    {
                        // Из хранилища в отряд: сначала переносим согласие
                        // готовых пленников, как при ванильном получении.
                        int count = -delta;

                        moved = count == a.Number
                            ? a.Conformity
                            : Math.Min((long)a.Conformity,
                                (long)count * GetConformityCost(character));

                        moved = -moved;
                    }

                    long storageXp = (long)a.Conformity + moved;
                    long partyXp = (long)b.Conformity - moved;

                    if (storageXp < 0 || storageXp > int.MaxValue ||
                        partyXp < 0 || partyXp > int.MaxValue ||
                        (c.Number == 0 && storageXp != 0) ||
                        (d.Number == 0 && partyXp != 0) ||
                        storageXp + partyXp != (long)a.Conformity + b.Conformity)
                    {
                        throw new InvalidOperationException(
                            "Prisoner conformity conservation failed: " +
                            character.StringId);
                    }

                    if (c.Number > 0)
                        newStorage.Add(character, new Stack(
                            c.Number, c.Wounded, (int)storageXp));

                    if (d.Number > 0)
                        newParty.Add(character, new Stack(
                            d.Number, d.Wounded, (int)partyXp));
                }

                long finalPartyCount =
                    (long)party.TotalManCount - party.TotalRegulars;

                foreach (Stack stack in newParty.Values)
                    finalPartyCount += stack.Number;

                if (finalPartyCount > int.MaxValue)
                    throw new OverflowException("Main prisoner count overflow.");

                // Создаём и проверяем замену до любых изменений в игре.
                TroopRoster replacement = BuildRoster(newStorage, false);

                if (!Same(Snapshot(replacement, false), newStorage))
                    throw new InvalidOperationException(
                        "Prisoner storage verification failed.");

                started = true;

                // Меняем только обычных пленников. Лорды не копируются,
                // не удаляются, не освобождаются и не перемещаются.
                ApplyRegularPrisoners(party, newParty);

                if (!Same(Snapshot(party, true), newParty))
                    throw new InvalidOperationException(
                        "Main prisoner roster verification failed.");

                behavior.ReplacePrisoners(replacement);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Personal prisoner storage transfer failed.", exception);

                if (started)
                {
                    try
                    {
                        ApplyRegularPrisoners(party, oldParty);

                        if (!Same(Snapshot(party, true), oldParty))
                            throw new InvalidOperationException(
                                "Prisoner rollback verification failed.");
                    }
                    catch (Exception rollbackException)
                    {
                        CheatLogger.Error(
                            "Personal prisoner storage rollback failed.",
                            rollbackException);

                        ShowMessage(
                            "Ошибка восстановления пленников. " +
                            "Не сохраняйте игру и загрузите последнее сохранение.");
                        return false;
                    }
                }

                ShowMessage(
                    "Перенос отменён: проверка пленников или согласия не пройдена.");

                return false;
            }

            CheatLogger.Info(
                "Personal prisoner storage updated. Prisoners: " +
                behavior.Prisoners.TotalRegulars);

            if (party.TotalManCount > PartyBase.MainParty.PrisonerSizeLimit)
            {
                ShowMessage(
                    "Превышен лимит пленников личного отряда.");
            }

            return true;
        }

        private static int GetConformityCost(CharacterObject character)
        {
            int cost = Campaign.Current.Models
                .PrisonerRecruitmentCalculationModel
                .GetConformityNeededToRecruitPrisoner(character);

            if (cost <= 0)
                throw new InvalidOperationException(
                    "Invalid prisoner conformity cost: " + character.StringId);

            return cost;
        }

        // ==========================================
        // СНИМКИ И ИЗМЕНЕНИЕ РОСТЕРОВ
        // ==========================================

        private static Dictionary<CharacterObject, Stack> Snapshot(
            TroopRoster roster, bool ignoreHeroes)
        {
            if (roster == null)
                throw new InvalidOperationException("Missing prisoner roster.");

            var result = new Dictionary<CharacterObject, Stack>();

            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement element = roster.GetElementCopyAtIndex(i);
                CharacterObject character = element.Character;

                if (character == null)
                    throw new InvalidOperationException("Invalid prisoner character.");

                if (character.IsHero)
                {
                    if (ignoreHeroes)
                        continue;

                    throw new InvalidOperationException(
                        "Hero is not allowed in prisoner storage.");
                }

                int number = element.Number;
                int wounded = element.WoundedNumber;
                int xp = element.Xp;

                if (number < 0 || wounded < 0 || wounded > number ||
                    xp < 0 || (number == 0 && xp != 0))
                {
                    throw new InvalidOperationException(
                        "Invalid prisoner stack: " + character.StringId);
                }

                if (number > 0)
                    result.Add(character, new Stack(number, wounded, xp));
            }

            return result;
        }

        private static Dictionary<CharacterObject, Stack> SnapshotDisplay(
            TroopRoster roster, CharacterObject allowedLeader)
        {
            if (roster == null)
                throw new InvalidOperationException("Missing display roster.");

            bool foundLeader = false;

            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement element = roster.GetElementCopyAtIndex(i);

                if (element.Character != null && element.Character.IsHero)
                {
                    if (element.Character != allowedLeader ||
                        element.Number != 1 || foundLeader)
                    {
                        throw new InvalidOperationException(
                            "Unexpected hero in display roster.");
                    }

                    foundLeader = true;
                }
            }

            if (allowedLeader != null && !foundLeader)
                throw new InvalidOperationException("Missing screen leader.");

            var result = Snapshot(roster, true);

            foreach (Stack stack in result.Values)
            {
                if (stack.Conformity != 0)
                    throw new InvalidOperationException(
                        "Unexpected troop experience in display.");
            }

            return result;
        }

        private static TroopRoster BuildRoster(
            Dictionary<CharacterObject, Stack> source, bool display)
        {
            TroopRoster roster = TroopRoster.CreateDummyTroopRoster();

            foreach (var pair in source)
            {
                Stack stack = pair.Value;

                roster.AddToCounts(pair.Key, stack.Number, false,
                    stack.Wounded, display ? 0 : stack.Conformity, true, -1);
            }

            return roster;
        }

        private static void ApplyRegularPrisoners(
            TroopRoster target, Dictionary<CharacterObject, Stack> desired)
        {
            var current = Snapshot(target, true);

            // Сначала уменьшаем состав, чтобы не переполнять общий счётчик.
            foreach (CharacterObject character in Characters(current, desired))
            {
                if (Get(desired, character).Number < Get(current, character).Number)
                    ApplyStack(target, character,
                        Get(current, character), Get(desired, character));
            }

            foreach (CharacterObject character in Characters(current, desired))
            {
                Stack before = Get(current, character);
                Stack after = Get(desired, character);

                if (after.Number >= before.Number && !SameStack(before, after))
                    ApplyStack(target, character, before, after);
            }
        }

        private static void ApplyStack(
            TroopRoster target, CharacterObject character, Stack before, Stack after)
        {
            if (character == null || character.IsHero)
                throw new InvalidOperationException("Cannot change hero prisoners.");

            if (before.Number != after.Number || before.Wounded != after.Wounded)
            {
                target.AddToCounts(character,
                    after.Number - before.Number, false,
                    after.Wounded - before.Wounded,
                    after.Conformity - before.Conformity,
                    true, -1);
            }
            else if (before.Conformity != after.Conformity)
            {
                int index = target.FindIndexOfTroop(character);

                if (index < 0)
                    throw new InvalidOperationException("Prisoner stack disappeared.");

                target.SetElementXp(index, after.Conformity);
            }

            if (after.Number > 0)
            {
                int index = target.FindIndexOfTroop(character);

                if (index < 0)
                    throw new InvalidOperationException("Prisoner stack disappeared.");

                if (target.GetElementXp(index) != after.Conformity)
                    target.SetElementXp(index, after.Conformity);
            }
        }

        private static void EnsureCombinedSize(
            Dictionary<CharacterObject, Stack> a,
            Dictionary<CharacterObject, Stack> b)
        {
            long sum = 0;

            foreach (Stack stack in a.Values)
                sum += stack.Number;

            foreach (Stack stack in b.Values)
                sum += stack.Number;

            // Оставляем запас для неподвижного лидера в окне.
            if (sum >= int.MaxValue)
                throw new OverflowException("Prisoner count overflow.");
        }

        private static HashSet<CharacterObject> Characters(
            params Dictionary<CharacterObject, Stack>[] snapshots)
        {
            var result = new HashSet<CharacterObject>();

            foreach (var snapshot in snapshots)
                result.UnionWith(snapshot.Keys);

            return result;
        }

        private static Stack Get(
            Dictionary<CharacterObject, Stack> snapshot,
            CharacterObject character)
        {
            return snapshot.TryGetValue(character, out Stack stack)
                ? stack
                : default(Stack);
        }

        private static bool SameStack(Stack a, Stack b)
        {
            return a.Number == b.Number &&
                   a.Wounded == b.Wounded &&
                   a.Conformity == b.Conformity;
        }

        private static bool Same(
            Dictionary<CharacterObject, Stack> a,
            Dictionary<CharacterObject, Stack> b)
        {
            foreach (CharacterObject character in Characters(a, b))
            {
                if (!SameStack(Get(a, character), Get(b, character)))
                    return false;
            }

            return true;
        }

        private static void ShowMessage(string message)
        {
            InformationManager.DisplayMessage(new InformationMessage(message));
        }
    }
}
