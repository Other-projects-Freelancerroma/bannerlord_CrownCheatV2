using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.Party;
using CrownCheatV2.UI.Components;
using CrownCheatV2.Settings;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class PartyTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // БЕЗОПАСНОСТЬ ОТРЯДА
            // ======================================

            items.Add(
                new HeaderVM("Безопасность отряда"));

            AddOption(
                items,
                PatchManager.IsClanPartyProtectionAvailable,
                "Враги игнорируют отряд",
                "Вражеские отряды, армии, флоты и бандиты " +
                "не выбирают ваш отряд целью новых нападений.",
                CheatKeys.PartyEnemiesIgnore);

            // ======================================
            // СНАБЖЕНИЕ ОТРЯДА
            // ======================================

            items.Add(
                new HeaderVM("Снабжение отряда"));

            AddOption(
                items,
                PatchManager.IsPartyFoodConsumptionAvailable,
                "Без расхода продовольствия",
                "Бойцы вашего отряда не расходуют " +
                "продовольствие и не страдают от голода.",
                CheatKeys.PartyNoFoodConsumption);

            // ======================================
            // ОСАДЫ
            // ======================================

            items.Add(
                new HeaderVM("Осады"));

            AddOption(
                items,
                PatchManager.IsPartySiegeConstructionAvailable,
                "Мгновенное строительство осадных орудий",
                "Ускоряет строительство осадных орудий " +
                "с участием отряда главного героя.",
                CheatKeys.PartyInstantSiegeEngines);

            AddOption(
                items,
                PatchManager.IsPartyEscapeLossesAvailable,
                "Без потерь при отступлении и осадах",
                "Предотвращает потери бойцов при побеге " +
                "и прорыве через осаду, потерю и повреждение " +
                "кораблей при побеге, а также гибель и ранение " +
                "бойцов при осадной бомбардировке на карте. " +
                "Снимает ограничения побега по численности " +
                "бойцов и кораблей. " +
                "Не влияет на обычные битвы и автобитвы.",
                PartyEscapeLossesPatch.SettingKey);

            // ======================================
            // НАБОР ВОЙСК
            // ======================================

            items.Add(
                new HeaderVM("Набор войск"));

            items.Add(
                new TroopRecruiterVM());

            AddOption(
                items,
                PatchManager.IsPartyRecruitmentAvailable,
                "Все ячейки найма доступны",
                "Позволяет нанимать бойцов во всех доступных " +
                "ячейках городов и деревень независимо " +
                "от отношений с влиятельными персонажами. " +
                "Стоимость и пополнение рекрутов " +
                "остаются ванильными.",
                PartyRecruitmentPatch.SettingKey);

            // ======================================
            // НАЙМ СПУТНИКОВ
            // ======================================

            items.Add(
                new HeaderVM("Найм спутников"));

            items.Add(
                new WandererRecruiterVM());

            // ======================================
            // АВТОБИТВЫ
            // ======================================

            items.Add(
                new HeaderVM("Автобитвы"));

            AddOption(
                items,
                PatchManager.IsPartyAutoBattleAvailable,
                "Всегда побеждать в автобитве",
                "Ваш личный отряд побеждает в автобитвах " +
                "без погибших и раненых. " +
                "Ваши корабли не повреждаются и не тонут. " +
                "Союзные отряды не получают неуязвимость " +
                "или усиление урона. " +
                "Не влияет на обычные сражения.",
                PartyAutoBattlePatch.SettingKey);

            // ======================================
            // УКРЫТИЯ БАНДИТОВ
            // ======================================

            items.Add(
                new HeaderVM("Укрытия бандитов"));

            AddOption(
                items,
                PatchManager.IsPartyHideoutAvailable,
                "Гарантированная зачистка укрытий",
                "При отправке воинов на зачистку укрытия " +
                "бандитов вероятность успеха составляет 100%. " +
                "Время ожидания и требования к численности " +
                "отряда остаются ванильными. " +
                "Не влияет на автобитвы и обычные сражения.",
                PartyHideoutPatch.SettingKey);
        }

        // ==========================================
        // ДОБАВЛЕНИЕ ГАЛОЧКИ
        // ==========================================

        private static void AddOption(
            MBBindingList<ItemVM> items,
            bool available,
            string name,
            string description,
            string settingKey)
        {
            if (!available)
            {
                items.Add(
                    new HeaderVM(
                        name + " — недоступно"));

                return;
            }

            items.Add(
                new OptionVM(
                    name,
                    description,
                    settingKey));
        }
    }
}