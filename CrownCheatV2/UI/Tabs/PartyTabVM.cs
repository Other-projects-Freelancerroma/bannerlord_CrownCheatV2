using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class PartyTabVM
    {
        public static void Build(
            FavoriteItemBuilder items)
        {
            // ======================================
            // БЕЗОПАСНОСТЬ ОТРЯДА
            // ======================================

            items.Add(
                new HeaderVM("Безопасность отряда"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyEnemiesIgnore,
                "Вражеские отряды, армии, флоты и бандиты " +
                "не выбирают ваш отряд целью новых нападений.");

            // ======================================
            // СНАБЖЕНИЕ ОТРЯДА
            // ======================================

            items.Add(
                new HeaderVM("Снабжение отряда"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyNoFoodConsumption,
                "Бойцы вашего отряда не расходуют " +
                "продовольствие и не страдают от голода.");

            // ======================================
            // МОРАЛЬ ОТРЯДА
            // ======================================

            items.Add(
                new HeaderVM("Мораль отряда"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyNoMoraleLoss,
                "Мораль личного отряда на глобальной карте " +
                "не опускается ниже уже достигнутого значения. " +
                "Отменяет штраф за найм пленников и потери " +
                "морали от событий. Мораль может расти до 100. " +
                "Не влияет на боевой дух отдельных бойцов в миссиях.");

            // ======================================
            // ОСАДЫ
            // ======================================

            items.Add(
                new HeaderVM("Осады"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyInstantSiegeEngines,
                "Ускоряет строительство осадных орудий " +
                "с участием отряда главного героя.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyNoEscapeLosses,
                "Предотвращает потери бойцов при побеге " +
                "и прорыве через осаду, потерю и повреждение " +
                "кораблей при побеге, а также гибель и ранение " +
                "бойцов при осадной бомбардировке на карте. " +
                "Снимает ограничения побега по численности " +
                "бойцов и кораблей. " +
                "Не влияет на обычные битвы и автобитвы.");

            // ======================================
            // ЛИЧНЫЙ ГАРНИЗОН
            // ======================================

            items.Add(
                new HeaderVM("Личный гарнизон"));

            items.AddControl("Block.PersonalGarrison",
                () => new PersonalGarrisonVM());

            // ======================================
            // НАБОР ВОЙСК
            // ======================================

            items.Add(
                new HeaderVM("Набор войск"));

            items.AddControl("Block.TroopRecruiter",
                () => new TroopRecruiterVM());

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyAllRecruitSlots,
                "Позволяет нанимать бойцов во всех доступных " +
                "ячейках городов и деревень независимо " +
                "от отношений с влиятельными персонажами. " +
                "Стоимость и пополнение рекрутов " +
                "остаются ванильными.");

            // ======================================
            // ПЛЕННИКИ
            // ======================================

            items.Add(
                new HeaderVM("Пленники"));

            items.AddControl("Block.PersonalPrisonerStorage",
                () => new PersonalPrisonerStorageVM());

            items.AddControl("Block.PrisonerPersuasion",
                () => new PrisonerPersuasionVM());

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyNoPrisonerEscape,
                "Предотвращает случайные побеги лордов и побеги " +
                "при превышении лимита пленников в личном отряде. " +
                "Лорды не сбегают из темниц городов и замков вашего клана. " +
                "Выкуп, освобождение при мире и другие способы " +
                "освобождения остаются ванильными.",
                "Защита от побегов пленников недоступна");

            // ======================================
            // НАЙМ СПУТНИКОВ
            // ======================================

            items.Add(
                new HeaderVM("Найм спутников"));

            items.AddControl("Block.WandererRecruiter",
                () => new WandererRecruiterVM());

            // ======================================
            // АВТОБИТВЫ
            // ======================================

            items.Add(
                new HeaderVM("Автобитвы"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyAlwaysWinAutoBattle,
                "Ваш личный отряд побеждает в автобитвах " +
                "без погибших и раненых. " +
                "Ваши корабли не повреждаются и не тонут. " +
                "Союзные отряды не получают неуязвимость " +
                "или усиление урона. " +
                "Не влияет на обычные сражения.");

            // ======================================
            // УКРЫТИЯ БАНДИТОВ
            // ======================================

            items.Add(
                new HeaderVM("Укрытия бандитов"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.PartyGuaranteedHideoutClear,
                "При отправке воинов на зачистку укрытия " +
                "бандитов вероятность успеха составляет 100%. " +
                "Время ожидания и требования к численности " +
                "отряда остаются ванильными. " +
                "Не влияет на автобитвы и обычные сражения.");
        }
    }
}