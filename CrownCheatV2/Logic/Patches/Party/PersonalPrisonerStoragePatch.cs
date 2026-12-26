using System.Runtime.CompilerServices;

using HarmonyLib;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection.Party;
using TaleWorlds.Core.ViewModelCollection.Information;

using static CrownCheatV2.Core.HarmonyPatchHelper;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PersonalPrisonerStoragePatch
    {
        private sealed class ScreenSession
        {
            internal bool Confirmed;
        }

        // Не удерживаем закрытые экраны и не используем
        // глобальное состояние режима управления пленниками.
        private static readonly ConditionalWeakTable<PartyScreenLogic, ScreenSession>
            Screens = new ConditionalWeakTable<PartyScreenLogic, ScreenSession>();

        internal static void Install(Harmony harmony)
        {
            var done = CreatePatch(
                typeof(PersonalPrisonerStoragePatch),
                nameof(DonePrefix));
            done.priority = Priority.First;

            harmony.Patch(
                RequireMethod(
                    typeof(PartyScreenLogic), "DoneLogic",
                    typeof(bool)),
                prefix: done);

            var deny = CreatePatch(
                typeof(PersonalPrisonerStoragePatch),
                nameof(DenyActionPrefix));
            deny.priority = Priority.First;

            // Запрещаем вербовку и казнь в окне хранилища,
            // в том числе при вызове игрового ValidateCommand.
            harmony.Patch(
                RequireMethod(
                    typeof(PartyScreenLogic), "IsPrisonerRecruitable",
                    typeof(PartyScreenLogic.TroopType),
                    typeof(CharacterObject),
                    typeof(PartyScreenLogic.PartyRosterSide)),
                prefix: deny);

            harmony.Patch(
                RequireMethod(
                    typeof(PartyScreenLogic), "IsExecutable",
                    typeof(PartyScreenLogic.TroopType),
                    typeof(CharacterObject),
                    typeof(PartyScreenLogic.PartyRosterSide)),
                prefix: deny);

            harmony.Patch(
                RequireMethod(
                    typeof(PartyScreenLogic), "GetTroopRecruitableAmount",
                    typeof(CharacterObject)),
                prefix: CreatePatch(
                    typeof(PersonalPrisonerStoragePatch),
                    nameof(RecruitableAmountPrefix)));

            // Слева нет реальной PartyBase. Ванильная подсказка
            // вместимости темницы разыменовывает этот объект.
            // Заменяем только подсказку нашего виртуального склада.
            harmony.Patch(
                RequireMethod(typeof(PartyVM), "UpdateLabelHints"),
                postfix: CreatePatch(
                    typeof(PersonalPrisonerStoragePatch),
                    nameof(LabelHintsPostfix)));

            // Внутренний int.MaxValue нужен штатному переносу,
            // а в подписи виртуального склада показываем бесконечность.
            harmony.Patch(
                RequireMethod(typeof(PartyVM), "RefreshPartyInformation"),
                postfix: CreatePatch(
                    typeof(PersonalPrisonerStoragePatch),
                    nameof(RefreshPartyInformationPostfix)));
        }

        internal static void Register(PartyScreenLogic logic)
        {
            Screens.Add(logic, new ScreenSession());
        }

        internal static void Unregister(PartyScreenLogic logic)
        {
            Screens.Remove(logic);
        }

        internal static bool IsConfirmed(PartyScreenLogic logic)
        {
            return Screens.TryGetValue(logic, out ScreenSession session) &&
                   session.Confirmed;
        }

        private static bool DonePrefix(
            PartyScreenLogic __instance, bool __0, ref bool __result)
        {
            if (!Screens.TryGetValue(__instance, out ScreenSession session))
                return true;

            // Ванильный DoneLogic для настоящего обмена может отправлять
            // OnPrisonersChangeInSettlement, начислять влияние и деньги.
            // Здесь ростеры временные и игра не должна применять обмен.
            // ClosePartyPresentation после true штатно вызовет
            // OnPartyScreenClosed; наш обработчик проверит копии и
            // выполнит единственный реальный перенос через Commit.
            session.Confirmed = !__0; // Принудительное закрытие не сохраняем.
            __result = true;
            return false;
        }

        private static bool DenyActionPrefix(
            PartyScreenLogic __instance, ref bool __result)
        {
            if (!Screens.TryGetValue(__instance, out _))
                return true;

            __result = false;
            return false;
        }

        private static void LabelHintsPostfix(PartyVM __instance)
        {
            PartyScreenLogic logic = __instance.PartyScreenLogic;

            if (logic == null || !Screens.TryGetValue(logic, out _))
                return;

            __instance.OtherPartyPrisonerSizeLimitHint =
                new BasicTooltipViewModel(
                    () => "Хранилище не имеет игрового лимита пленников.");
        }

        private static void RefreshPartyInformationPostfix(PartyVM __instance)
        {
            PartyScreenLogic logic = __instance.PartyScreenLogic;

            if (logic == null || !Screens.TryGetValue(logic, out _))
                return;

            var roster = logic.CurrentData.LeftPrisonerRoster;

            // Только левая подпись; правую с реальным игровым
            // лимитом и предупреждениями не изменяем.
            string label = __instance.OtherPartyPrisonersLbl;
            string limit = int.MaxValue.ToString();

            if (!string.IsNullOrEmpty(label) && label.Contains(limit))
            {
                __instance.OtherPartyPrisonersLbl = label.Replace(limit, "∞");
            }
            else
            {
                int wounded = roster.TotalWoundedRegulars;
                int total = roster.TotalManCount;

                __instance.OtherPartyPrisonersLbl = wounded > 0
                    ? $"{total - wounded} + {wounded} / ∞"
                    : $"{total} / ∞";
            }
        }

        private static bool RecruitableAmountPrefix(
            PartyScreenLogic __instance, ref int __result)
        {
            if (!Screens.TryGetValue(__instance, out _))
                return true;

            __result = 0;
            return false;
        }
    }
}
