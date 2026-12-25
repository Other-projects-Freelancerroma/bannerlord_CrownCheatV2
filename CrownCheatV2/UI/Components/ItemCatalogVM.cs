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

    // ==========================================
    // ВАРИАНТ КАЧЕСТВА
    // ==========================================

    public sealed class CatalogQualityOptionVM : ViewModel
    {
        [DataSourceProperty]
        public string Name { get; }

        internal ItemQuality? Quality { get; }

        internal CatalogQualityOptionVM(
            string name,
            ItemQuality? quality)
        {
            Name = name;
            Quality = quality;
        }
    }

    public sealed class ItemCatalogVM : ItemVM
    {
        private readonly List<ItemObject> _items;

        private readonly List<ItemObject> _craftedItems;

        private CatalogOptionVM _craftedCategory;

        private int _categoryIndex = -1;
        private int _typeIndex = -1;
        private int _tierIndex;
        private int _cultureIndex;
        private int _qualityIndex = -1;

        private bool _refreshingTypes;
        private bool _refreshingQualities;

        private string _countText = "10";

        public ItemCatalogVM()
        {
            // Разделяем предметы один раз при создании каталога.
            // Обычные категории больше не перебирают изделия кузницы.
            _items = new List<ItemObject>();
            _craftedItems = new List<ItemObject>();

            foreach (ItemObject item in ItemCatalogAction.GetAllItems())
            {
                if (item.IsCraftedByPlayer)
                    _craftedItems.Add(item);
                else
                    _items.Add(item);
            }

            CategoryOptions =
                new MBBindingList<CatalogOptionVM>();

            TypeOptions =
                new MBBindingList<CatalogOptionVM>();

            TierOptions =
                new MBBindingList<CatalogOptionVM>();

            CultureOptions =
                new MBBindingList<CatalogOptionVM>();

            QualityOptions =
                new MBBindingList<CatalogQualityOptionVM>();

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

        [DataSourceProperty]
        public MBBindingList<CatalogQualityOptionVM>
            QualityOptions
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
                RefreshQualities();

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

                RefreshQualities();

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

                RefreshQualities();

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

                RefreshQualities();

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
        // КАЧЕСТВО
        // ==========================================

        [DataSourceProperty]
        public int SelectedQualityIndex
        {
            get => _qualityIndex;

            set
            {
                if (_refreshingQualities ||
                    !CanSelectQuality ||
                    value < 0 ||
                    value >= QualityOptions.Count ||
                    value == _qualityIndex)
                {
                    return;
                }

                _qualityIndex = value;

                OnPropertyChanged(
                    nameof(SelectedQualityIndex));

                OnPropertyChanged(
                    nameof(SelectedQualityName));
            }
        }

        [DataSourceProperty]
        public string SelectedQualityName
        {
            get
            {
                if (_qualityIndex < 0 ||
                    _qualityIndex >= QualityOptions.Count)
                {
                    return "Недоступно";
                }

                return QualityOptions[_qualityIndex].Name;
            }
        }

        [DataSourceProperty]
        public bool CanSelectQuality =>
            QualityOptions.Count > 1;

        [DataSourceProperty]
        public float QualityDropdownHeight =>
            DropdownLayout.GetHeight(
                QualityOptions.Count);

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
            // Полный каталог стандартных предметов.
            // Изделия игрока находятся в отдельной категории.

            AddGroup(
                "Все предметы",
                item => true);

            // --------------------------------------
            // ОРУЖИЕ БЛИЖНЕГО БОЯ
            // --------------------------------------

            CatalogOptionVM[] meleeTypes =
            {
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
                    WeaponClass.LowGripPolearm)
            };

            AddGroup(
                "Оружие ближнего боя",

                ByType(
                    ItemType.OneHandedWeapon,
                    ItemType.TwoHandedWeapon,
                    ItemType.Polearm),

                meleeTypes);

            // --------------------------------------
            // СТРЕЛКОВОЕ И МЕТАТЕЛЬНОЕ
            // --------------------------------------

            CatalogOptionVM[] rangedTypes =
            {
                Weapon(
                    "Луки",
                    WeaponClass.Bow),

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
                    WeaponClass.Musket)
            };

            AddGroup(
                "Дальнобойное оружие",

                ByType(
                    ItemType.Bow,
                    ItemType.Crossbow,
                    ItemType.Sling,
                    ItemType.Thrown,
                    ItemType.Pistol,
                    ItemType.Musket),

                rangedTypes);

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

                Type(
                    "Стрелы",
                    ItemType.Arrows),

                Type(
                    "Болты",
                    ItemType.Bolts),

                Type(
                    "Камни для пращи",
                    ItemType.SlingStones),

                Type(
                    "Пули",
                    ItemType.Bullets));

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

            CatalogOptionVM[] existingGroups =
                CategoryOptions.Skip(1).ToArray();

            AddGroup(
                "Прочее",

                item => !existingGroups.Any(
                    group => group.Matches(item)),

                Type(
                    "Книги",
                    ItemType.Book));

            // Добавляем в конец: индексы остальных категорий
            // не меняются из-за новой категории.
            _craftedCategory = new CatalogOptionVM(
                "Выкованное оружие",
                item => item.IsCraftedByPlayer);

            _craftedCategory.Types.Add(new CatalogOptionVM(
                "Все типы",
                _craftedCategory.Matches));

            // Используем те же проверки классов оружия.
            // Наличие типов проверяется при выборе категории.
            foreach (CatalogOptionVM type in meleeTypes.Concat(rangedTypes))
            {
                _craftedCategory.Types.Add(new CatalogOptionVM(
                    type.Name,
                    type.Matches));
            }

            CategoryOptions.Add(_craftedCategory);
        }

        // ==========================================
        // СОЗДАНИЕ КАТЕГОРИИ
        // ==========================================

        private void AddGroup(
            string name,
            Func<ItemObject, bool> baseFilter,
            params CatalogOptionVM[] types)
        {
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
                    CatalogOptionVM category =
                        CategoryOptions[_categoryIndex];

                    bool isCrafted = ReferenceEquals(
                        category, _craftedCategory);

                    for (int i = 0; i < category.Types.Count; i++)
                    {
                        CatalogOptionVM type = category.Types[i];

                        // Первый пункт всегда доступен — «Все типы».
                        // Для изделий показываем только имеющиеся типы.
                        if (isCrafted && i > 0 &&
                            !_craftedItems.Any(type.Matches))
                        {
                            continue;
                        }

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

            // Общий перечень культур обеспечивает одинаковые
            // фильтры для обеих частей каталога.
            IEnumerable<ItemObject> allItems =
                _items.Concat(_craftedItems);

            var cultures = allItems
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

            if (allItems.Any(item => item.Culture == null))
            {
                CultureOptions.Add(
                    new CatalogOptionVM(
                        "Без культуры",
                        item => item.Culture == null));
            }
        }

        // ==========================================
        // ПРЕДМЕТЫ ПО ВЫБРАННЫМ ФИЛЬТРАМ
        // ==========================================

        private List<ItemObject> GetFilteredItems()
        {
            if (_categoryIndex < 0 ||
                _typeIndex < 0 ||
                _tierIndex < 0 ||
                _cultureIndex < 0 ||
                _categoryIndex >= CategoryOptions.Count ||
                _typeIndex >= TypeOptions.Count ||
                _tierIndex >= TierOptions.Count ||
                _cultureIndex >= CultureOptions.Count)
            {
                return new List<ItemObject>();
            }

            CatalogOptionVM category =
                CategoryOptions[_categoryIndex];

            CatalogOptionVM type =
                TypeOptions[_typeIndex];

            CatalogOptionVM tier =
                TierOptions[_tierIndex];

            CatalogOptionVM culture =
                CultureOptions[_cultureIndex];

            List<ItemObject> source = ReferenceEquals(
                category, _craftedCategory)
                ? _craftedItems
                : _items;

            return source
                .Where(item =>
                    category.Matches(item) &&
                    type.Matches(item) &&
                    tier.Matches(item) &&
                    culture.Matches(item))
                .ToList();
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ДОСТУПНЫХ КАЧЕСТВ
        // ==========================================

        private void RefreshQualities()
        {
            if (_refreshingQualities)
                return;

            ItemQuality? previousQuality =
                ItemQuality.Common;

            if (_qualityIndex >= 0 &&
                _qualityIndex < QualityOptions.Count)
            {
                previousQuality =
                    QualityOptions[_qualityIndex].Quality;
            }

            HashSet<ItemQuality> available =
                ItemCatalogAction.GetAvailableQualities(
                    GetFilteredItems());

            var newOptions =
                new List<CatalogQualityOptionVM>();

            bool hasModifiers =
                available.Any(
                    quality => quality != ItemQuality.Common);

            if (!hasModifiers)
            {
                newOptions.Add(
                    new CatalogQualityOptionVM(
                        "Недоступно",
                        ItemQuality.Common));
            }
            else
            {
                newOptions.Add(
                    new CatalogQualityOptionVM(
                        "Все варианты",
                        null));

                newOptions.Add(
                    new CatalogQualityOptionVM(
                        "Обычное",
                        ItemQuality.Common));

                AddQualityOption(
                    newOptions,
                    available,
                    ItemQuality.Poor,
                    "Низкое");

                AddQualityOption(
                    newOptions,
                    available,
                    ItemQuality.Inferior,
                    "Посредственное");

                AddQualityOption(
                    newOptions,
                    available,
                    ItemQuality.Fine,
                    "Хорошее");

                AddQualityOption(
                    newOptions,
                    available,
                    ItemQuality.Masterwork,
                    "Превосходное");

                AddQualityOption(
                    newOptions,
                    available,
                    ItemQuality.Legendary,
                    "Легендарное");
            }

            // Не перестраиваем список, если набор
            // доступных вариантов не изменился.

            bool sameOptions =
                QualityOptions.Count == newOptions.Count;

            if (sameOptions)
            {
                for (int i = 0;
                     i < QualityOptions.Count;
                     i++)
                {
                    if (QualityOptions[i].Name !=
                            newOptions[i].Name ||
                        QualityOptions[i].Quality !=
                            newOptions[i].Quality)
                    {
                        sameOptions = false;
                        break;
                    }
                }
            }

            if (sameOptions)
                return;

            _refreshingQualities = true;

            try
            {
                _qualityIndex = -1;

                OnPropertyChanged(
                    nameof(SelectedQualityIndex));

                QualityOptions.Clear();

                foreach (CatalogQualityOptionVM option
                         in newOptions)
                {
                    QualityOptions.Add(option);
                }

                // Сохраняем предыдущий выбор,
                // если он всё ещё доступен.

                _qualityIndex = -1;

                for (int i = 0;
                     i < QualityOptions.Count;
                     i++)
                {
                    if (QualityOptions[i].Quality ==
                        previousQuality)
                    {
                        _qualityIndex = i;
                        break;
                    }
                }

                // Иначе выбираем обычное качество.

                if (_qualityIndex < 0)
                {
                    for (int i = 0;
                         i < QualityOptions.Count;
                         i++)
                    {
                        if (QualityOptions[i].Quality ==
                            ItemQuality.Common)
                        {
                            _qualityIndex = i;
                            break;
                        }
                    }
                }

                if (_qualityIndex < 0 &&
                    QualityOptions.Count > 0)
                {
                    _qualityIndex = 0;
                }
            }
            finally
            {
                _refreshingQualities = false;
            }

            OnPropertyChanged(
                nameof(SelectedQualityIndex));

            OnPropertyChanged(
                nameof(SelectedQualityName));

            OnPropertyChanged(
                nameof(QualityDropdownHeight));

            OnPropertyChanged(
                nameof(CanSelectQuality));
        }

        // ==========================================
        // ДОБАВЛЕНИЕ КАЧЕСТВА В СПИСОК
        // ==========================================

        private static void AddQualityOption(
            List<CatalogQualityOptionVM> options,
            HashSet<ItemQuality> available,
            ItemQuality quality,
            string name)
        {
            if (!available.Contains(quality))
                return;

            options.Add(
                new CatalogQualityOptionVM(
                    name,
                    quality));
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

            List<ItemObject> filteredItems =
                GetFilteredItems();

            ItemQuality? quality =
                ItemQuality.Common;

            if (CanSelectQuality &&
                _qualityIndex >= 0 &&
                _qualityIndex < QualityOptions.Count)
            {
                quality =
                    QualityOptions[_qualityIndex].Quality;
            }

            ItemCatalogAction.Open(
                filteredItems,
                count,
                quality);
        }
    }
}