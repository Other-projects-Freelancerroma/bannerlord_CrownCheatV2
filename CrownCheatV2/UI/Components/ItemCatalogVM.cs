using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.Core;
using TaleWorlds.Library;

using ItemType = TaleWorlds.Core.ItemObject.ItemTypeEnum;

namespace CrownCheatV2.UI.Components
{
    public sealed class CatalogOptionVM : ViewModel
    {
        [DataSourceProperty]
        public string Name { get; }

        internal Func<ItemObject, bool> Matches { get; }

        internal List<CatalogOptionVM> Types { get; } =
            new List<CatalogOptionVM>();

        internal CatalogOptionVM(
            string name,
            Func<ItemObject, bool> matches)
        {
            Name = name;
            Matches = matches;
        }
    }

    public sealed class ItemCatalogVM : ItemVM
    {
        private readonly List<ItemObject> _items;

        private int _categoryIndex = -1;
        private int _typeIndex = -1;
        private int _tierIndex;
        private int _cultureIndex;

        private bool _refreshingTypes;

        private string _countText = "10";

        public ItemCatalogVM()
        {
            _items = ItemCatalogAction.GetAllItems();

            CategoryOptions =
                new MBBindingList<CatalogOptionVM>();

            TypeOptions =
                new MBBindingList<CatalogOptionVM>();

            TierOptions =
                new MBBindingList<CatalogOptionVM>();

            CultureOptions =
                new MBBindingList<CatalogOptionVM>();

            BuildCategories();
            BuildTiers();
            BuildCultures();

            SelectedCategoryIndex = 0;
        }

        // ==========================================
        // ЭЛЕМЕНТЫ ИНТЕРФЕЙСА
        // ==========================================

        [DataSourceProperty]
        public override bool IsItemCatalog => true;

        [DataSourceProperty]
        public MBBindingList<CatalogOptionVM>
            CategoryOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<CatalogOptionVM>
            TypeOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<CatalogOptionVM>
            TierOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<CatalogOptionVM>
            CultureOptions
        { get; }

        // ==========================================
        // КАТЕГОРИЯ
        // ==========================================

        [DataSourceProperty]
        public int SelectedCategoryIndex
        {
            get => _categoryIndex;

            set
            {
                if (value < 0 ||
                    value >= CategoryOptions.Count ||
                    value == _categoryIndex)
                {
                    return;
                }

                _categoryIndex = value;

                RefreshTypes();

                OnPropertyChanged(
                    nameof(SelectedCategoryIndex));

                OnPropertyChanged(
                    nameof(SelectedCategoryName));
            }
        }

        [DataSourceProperty]
        public string SelectedCategoryName =>
            GetName(CategoryOptions, _categoryIndex);

        [DataSourceProperty]
        public float CategoryDropdownHeight =>
            DropdownLayout.GetHeight(
                CategoryOptions.Count);

        // ==========================================
        // ТИП ПРЕДМЕТА
        // ==========================================

        [DataSourceProperty]
        public int SelectedTypeIndex
        {
            get => _typeIndex;

            set
            {
                if (_refreshingTypes ||
                    value < 0 ||
                    value >= TypeOptions.Count ||
                    value == _typeIndex)
                {
                    return;
                }

                _typeIndex = value;

                OnPropertyChanged(
                    nameof(SelectedTypeIndex));

                OnPropertyChanged(
                    nameof(SelectedTypeName));
            }
        }

        [DataSourceProperty]
        public string SelectedTypeName =>
            GetName(TypeOptions, _typeIndex);

        [DataSourceProperty]
        public float TypeDropdownHeight =>
            DropdownLayout.GetHeight(
                TypeOptions.Count);

        // ==========================================
        // УРОВЕНЬ
        // ==========================================

        [DataSourceProperty]
        public int SelectedTierIndex
        {
            get => _tierIndex;

            set
            {
                if (value < 0 ||
                    value >= TierOptions.Count ||
                    value == _tierIndex)
                {
                    return;
                }

                _tierIndex = value;

                OnPropertyChanged(
                    nameof(SelectedTierIndex));

                OnPropertyChanged(
                    nameof(SelectedTierName));
            }
        }

        [DataSourceProperty]
        public string SelectedTierName =>
            GetName(TierOptions, _tierIndex);

        [DataSourceProperty]
        public float TierDropdownHeight =>
            DropdownLayout.GetHeight(
                TierOptions.Count);

        // ==========================================
        // КУЛЬТУРА
        // ==========================================

        [DataSourceProperty]
        public int SelectedCultureIndex
        {
            get => _cultureIndex;

            set
            {
                if (value < 0 ||
                    value >= CultureOptions.Count ||
                    value == _cultureIndex)
                {
                    return;
                }

                _cultureIndex = value;

                OnPropertyChanged(
                    nameof(SelectedCultureIndex));

                OnPropertyChanged(
                    nameof(SelectedCultureName));
            }
        }

        [DataSourceProperty]
        public string SelectedCultureName =>
            GetName(CultureOptions, _cultureIndex);

        [DataSourceProperty]
        public float CultureDropdownHeight =>
            DropdownLayout.GetHeight(
                CultureOptions.Count);

        // ==========================================
        // КОЛИЧЕСТВО
        // ==========================================

        [DataSourceProperty]
        public string CountText
        {
            get => _countText;

            set
            {
                if (_countText == value)
                    return;

                _countText = value;

                OnPropertyChanged(nameof(CountText));
            }
        }

        // ==========================================
        // ВСЕ КАТЕГОРИИ ПРЕДМЕТОВ
        // ==========================================

        private void BuildCategories()
        {
            // Полный каталог без ограничений.

            AddGroup(
                "Все предметы",
                item => true);

            // --------------------------------------
            // ОРУЖИЕ БЛИЖНЕГО БОЯ
            // --------------------------------------

            AddGroup(
                "Оружие ближнего боя",

                ByType(
                    ItemType.OneHandedWeapon,
                    ItemType.TwoHandedWeapon,
                    ItemType.Polearm),

                Weapon(
                    "Кинжалы",
                    WeaponClass.Dagger),

                Weapon(
                    "Одноручные мечи",
                    WeaponClass.OneHandedSword),

                Weapon(
                    "Двуручные мечи",
                    WeaponClass.TwoHandedSword),

                Weapon(
                    "Одноручные топоры",
                    WeaponClass.OneHandedAxe),

                Weapon(
                    "Двуручные топоры",
                    WeaponClass.TwoHandedAxe),

                Weapon(
                    "Одноручные булавы",
                    WeaponClass.Mace),

                Weapon(
                    "Двуручные булавы",
                    WeaponClass.TwoHandedMace),

                Weapon(
                    "Клевцы",
                    WeaponClass.Pick),

                Weapon(
                    "Одноручное древковое",
                    WeaponClass.OneHandedPolearm),

                Weapon(
                    "Двуручное древковое",
                    WeaponClass.TwoHandedPolearm,
                    WeaponClass.LowGripPolearm));

            // --------------------------------------
            // СТРЕЛКОВОЕ И МЕТАТЕЛЬНОЕ
            // --------------------------------------

            AddGroup(
                "Дальнобойное оружие",

                ByType(
                    ItemType.Bow,
                    ItemType.Crossbow,
                    ItemType.Sling,
                    ItemType.Thrown,
                    ItemType.Pistol,
                    ItemType.Musket),

                Weapon("Луки", WeaponClass.Bow),

                Weapon(
                    "Арбалеты",
                    WeaponClass.Crossbow),

                Weapon(
                    "Пращи",
                    WeaponClass.Sling),

                Weapon(
                    "Метательные ножи",
                    WeaponClass.ThrowingKnife),

                Weapon(
                    "Метательные топоры",
                    WeaponClass.ThrowingAxe),

                Weapon(
                    "Дротики",
                    WeaponClass.Javelin),

                Weapon(
                    "Пистолеты",
                    WeaponClass.Pistol),

                Weapon(
                    "Мушкеты",
                    WeaponClass.Musket));

            // --------------------------------------
            // БОЕПРИПАСЫ
            // --------------------------------------

            AddGroup(
                "Боеприпасы",

                ByType(
                    ItemType.Arrows,
                    ItemType.Bolts,
                    ItemType.SlingStones,
                    ItemType.Bullets),

                Type("Стрелы", ItemType.Arrows),

                Type("Болты", ItemType.Bolts),

                Type(
                    "Камни для пращи",
                    ItemType.SlingStones),

                Type("Пули", ItemType.Bullets));

            // --------------------------------------
            // ЩИТЫ
            // --------------------------------------

            AddGroup(
                "Щиты",

                ByType(ItemType.Shield),

                Weapon(
                    "Малые щиты",
                    WeaponClass.SmallShield),

                Weapon(
                    "Большие щиты",
                    WeaponClass.LargeShield));

            // --------------------------------------
            // ДОСПЕХИ
            // --------------------------------------

            AddGroup(
                "Доспехи и одежда",

                ByType(
                    ItemType.HeadArmor,
                    ItemType.BodyArmor,
                    ItemType.ChestArmor,
                    ItemType.Cape,
                    ItemType.HandArmor,
                    ItemType.LegArmor),

                Type(
                    "Головные уборы",
                    ItemType.HeadArmor),

                Type(
                    "Нательная броня и одежда",
                    ItemType.BodyArmor,
                    ItemType.ChestArmor),

                Type(
                    "Наплечники и плащи",
                    ItemType.Cape),

                Type(
                    "Перчатки и наручи",
                    ItemType.HandArmor),

                Type(
                    "Обувь и поножи",
                    ItemType.LegArmor));

            // --------------------------------------
            // ВЕРХОВЫЕ ЖИВОТНЫЕ
            // --------------------------------------

            AddGroup(
                "Верховые и вьючные животные",

                item =>
                    item.ItemType == ItemType.Horse ||
                    item.ItemType == ItemType.HorseHarness ||
                    (item.HorseComponent != null &&
                     (item.HorseComponent.IsMount ||
                      item.HorseComponent.IsPackAnimal)),

                new CatalogOptionVM(
                    "Обычные верховые",
                    item => item.ItemCategory ==
                        DefaultItemCategories.Horse),

                new CatalogOptionVM(
                    "Боевые",
                    item => item.ItemCategory ==
                        DefaultItemCategories.WarHorse),

                new CatalogOptionVM(
                    "Благородные",
                    item => item.ItemCategory ==
                        DefaultItemCategories.NobleHorse),

                new CatalogOptionVM(
                    "Вьючные",
                    item => item.HorseComponent != null &&
                            item.HorseComponent.IsPackAnimal),

                Type(
                    "Конская броня и сбруя",
                    ItemType.HorseHarness));

            // --------------------------------------
            // ЗНАМЁНА
            // --------------------------------------

            AddGroup(
                "Знамёна",
                ByType(ItemType.Banner));

            // --------------------------------------
            // ТОВАРЫ И МАТЕРИАЛЫ
            // --------------------------------------

            HashSet<ItemObject> craftingMaterials =
                ItemCatalogAction.GetCraftingMaterials();

            AddGroup(
                "Товары и ресурсы",

                item =>
                    item.ItemType == ItemType.Goods ||
                    item.IsFood ||
                    craftingMaterials.Contains(item) ||
                    (item.HorseComponent != null &&
                     item.HorseComponent.IsLiveStock),

                new CatalogOptionVM(
                    "Продовольствие",
                    item => item.IsFood),

                new CatalogOptionVM(
                    "Кузнечные материалы",
                    item => craftingMaterials.Contains(item)),

                new CatalogOptionVM(
                    "Скот",
                    item => item.HorseComponent != null &&
                            item.HorseComponent.IsLiveStock),

                new CatalogOptionVM(
                    "Остальные товары",
                    item =>
                        item.ItemType == ItemType.Goods &&
                        !item.IsFood &&
                        !craftingMaterials.Contains(item)));

            // --------------------------------------
            // ПРОЧЕЕ
            // --------------------------------------

            // Исключаем категорию "Все предметы".
            // Остальные категории используем для поиска
            // предметов, которые никуда не попали.

            CatalogOptionVM[] existingGroups =
                CategoryOptions.Skip(1).ToArray();

            AddGroup(
                "Прочее",

                item => !existingGroups.Any(
                    group => group.Matches(item)),

                Type("Книги", ItemType.Book));
        }

        // ==========================================
        // СОЗДАНИЕ КАТЕГОРИИ
        // ==========================================

        private void AddGroup(
            string name,
            Func<ItemObject, bool> baseFilter,
            params CatalogOptionVM[] types)
        {
            // Учитываем основной тип предмета
            // и все его возможные режимы применения.

            Func<ItemObject, bool> filter =
                item =>
                    baseFilter(item) ||
                    types.Any(type => type.Matches(item));

            if (CategoryOptions.Count > 0 &&
                !_items.Any(filter))
            {
                return;
            }

            var group =
                new CatalogOptionVM(name, filter);

            group.Types.Add(
                new CatalogOptionVM(
                    "Все типы",
                    filter));

            foreach (CatalogOptionVM type in types)
            {
                if (_items.Any(type.Matches))
                {
                    group.Types.Add(type);
                }
            }

            CategoryOptions.Add(group);
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ТИПОВ
        // ==========================================

        private void RefreshTypes()
        {
            _refreshingTypes = true;

            try
            {
                _typeIndex = -1;

                OnPropertyChanged(
                    nameof(SelectedTypeIndex));

                TypeOptions.Clear();

                if (_categoryIndex >= 0 &&
                    _categoryIndex < CategoryOptions.Count)
                {
                    foreach (CatalogOptionVM type
                             in CategoryOptions[_categoryIndex].Types)
                    {
                        TypeOptions.Add(type);
                    }
                }

                _typeIndex =
                    TypeOptions.Count > 0 ? 0 : -1;
            }
            finally
            {
                _refreshingTypes = false;
            }

            OnPropertyChanged(
                nameof(SelectedTypeIndex));

            OnPropertyChanged(
                nameof(SelectedTypeName));

            OnPropertyChanged(
                nameof(TypeDropdownHeight));
        }

        // ==========================================
        // УРОВНИ ПРЕДМЕТОВ
        // ==========================================

        private void BuildTiers()
        {
            TierOptions.Add(
                new CatalogOptionVM(
                    "Все уровни",
                    item => true));

            for (int i = 0;
                 i < (int)ItemObject.ItemTiers.NumTiers;
                 i++)
            {
                int tier = i;

                TierOptions.Add(
                    new CatalogOptionVM(
                        "Уровень " + (tier + 1),
                        item => (int)item.Tier == tier));
            }
        }

        // ==========================================
        // КУЛЬТУРЫ
        // ==========================================

        private void BuildCultures()
        {
            CultureOptions.Add(
                new CatalogOptionVM(
                    "Все культуры",
                    item => true));

            var cultures = _items
                .Select(item => item.Culture)
                .Where(culture => culture != null)
                .Distinct()
                .OrderBy(culture => culture.Name.ToString());

            foreach (BasicCultureObject culture in cultures)
            {
                BasicCultureObject selectedCulture =
                    culture;

                CultureOptions.Add(
                    new CatalogOptionVM(
                        culture.Name.ToString(),
                        item =>
                            item.Culture == selectedCulture));
            }

            if (_items.Any(item => item.Culture == null))
            {
                CultureOptions.Add(
                    new CatalogOptionVM(
                        "Без культуры",
                        item => item.Culture == null));
            }
        }

        // ==========================================
        // ФИЛЬТРЫ ПО ИГРОВЫМ ТИПАМ
        // ==========================================

        private static Func<ItemObject, bool> ByType(
            params ItemType[] types)
        {
            return item =>
                types.Contains(item.ItemType);
        }

        private static CatalogOptionVM Type(
            string name,
            params ItemType[] types)
        {
            return new CatalogOptionVM(
                name,
                ByType(types));
        }

        private static CatalogOptionVM Weapon(
            string name,
            params WeaponClass[] classes)
        {
            return new CatalogOptionVM(
                name,

                item =>
                {
                    if (item.WeaponComponent == null)
                        return false;

                    // Проверяем все режимы оружия,
                    // а не только основной.

                    foreach (WeaponComponentData usage
                             in item.WeaponComponent.Weapons)
                    {
                        if (usage != null &&
                            classes.Contains(usage.WeaponClass))
                        {
                            return true;
                        }
                    }

                    return false;
                });
        }

        // ==========================================
        // ОТОБРАЖЕНИЕ ВЫБРАННОГО ПУНКТА
        // ==========================================

        private static string GetName(
            MBBindingList<CatalogOptionVM> options,
            int index)
        {
            if (index < 0 ||
                index >= options.Count)
            {
                return "Нет вариантов";
            }

            return options[index].Name;
        }

        // ==========================================
        // ОТКРЫТИЕ МАГАЗИНА
        // ==========================================

        public void ExecuteOpenCatalog()
        {
            if (!int.TryParse(CountText, out int count) ||
                count < 1 ||
                count > ItemCatalogAction.MaxCount)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите количество от 1 до " +
                        ItemCatalogAction.MaxCount + "."));

                return;
            }

            if (_categoryIndex < 0 ||
                _typeIndex < 0 ||
                _categoryIndex >= CategoryOptions.Count ||
                _typeIndex >= TypeOptions.Count ||
                _tierIndex >= TierOptions.Count ||
                _cultureIndex >= CultureOptions.Count)
            {
                return;
            }

            CatalogOptionVM category =
                CategoryOptions[_categoryIndex];

            CatalogOptionVM type =
                TypeOptions[_typeIndex];

            CatalogOptionVM tier =
                TierOptions[_tierIndex];

            CatalogOptionVM culture =
                CultureOptions[_cultureIndex];

            var filteredItems = _items
                .Where(item =>
                    category.Matches(item) &&
                    type.Matches(item) &&
                    tier.Matches(item) &&
                    culture.Matches(item))
                .ToList();

            ItemCatalogAction.Open(
                filteredItems,
                count);
        }
    }
}