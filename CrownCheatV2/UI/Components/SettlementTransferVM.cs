using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SettlementTransferVM : ItemVM
    {
        private string _searchText = "";

        private int _selectedSettlementIndex = -1;
        private int _selectedKingdomIndex = -1;
        private int _selectedClanIndex = -1;

        private bool _refreshingSettlements;
        private bool _refreshingClans;

        private Settlement _pendingSettlement;
        private Clan _pendingOwner;
        private Clan _pendingClan;
        private Kingdom _pendingKingdom;

        public SettlementTransferVM()
        {
            SettlementOptions =
                new MBBindingList<TransferSettlementOptionVM>();

            KingdomOptions =
                new MBBindingList<TransferKingdomOptionVM>();

            ClanOptions =
                new MBBindingList<TransferClanOptionVM>();

            RefreshSettlements();

            if (SettlementTransferAction.IsEligibleClan(
                Campaign.Current == null
                    ? null
                    : Clan.PlayerClan,
                null))
            {
                KingdomOptions.Add(
                    new TransferKingdomOptionVM(null));
            }

            foreach (Kingdom kingdom
                     in SettlementTransferAction.GetKingdoms())
            {
                KingdomOptions.Add(
                    new TransferKingdomOptionVM(kingdom));
            }

            Kingdom preferred = Campaign.Current == null
                ? null
                : Clan.PlayerClan?.Kingdom;

            int index = KingdomOptions.Count > 0
                ? 0
                : -1;

            for (int i = 0; i < KingdomOptions.Count; i++)
            {
                if (KingdomOptions[i].Kingdom == preferred)
                {
                    index = i;
                    break;
                }
            }

            SelectedKingdomIndex = index;
        }

        [DataSourceProperty]
        public override bool IsSettlementTransfer => true;

        // ==========================================
        // СПИСКИ
        // ==========================================

        [DataSourceProperty]
        public MBBindingList<TransferSettlementOptionVM>
            SettlementOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<TransferKingdomOptionVM>
            KingdomOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<TransferClanOptionVM>
            ClanOptions
        { get; }

        // ==========================================
        // ВЫБРАННЫЕ ОБЪЕКТЫ
        // ==========================================

        private Settlement SelectedSettlement =>
            _selectedSettlementIndex >= 0
            && _selectedSettlementIndex < SettlementOptions.Count
                ? SettlementOptions[_selectedSettlementIndex].Settlement
                : null;

        private TransferKingdomOptionVM SelectedKingdomOption =>
            _selectedKingdomIndex >= 0
            && _selectedKingdomIndex < KingdomOptions.Count
                ? KingdomOptions[_selectedKingdomIndex]
                : null;

        private Clan SelectedClan =>
            _selectedClanIndex >= 0
            && _selectedClanIndex < ClanOptions.Count
                ? ClanOptions[_selectedClanIndex].Clan
                : null;

        // ==========================================
        // ПОИСК ПОСЕЛЕНИЙ
        // ==========================================

        [DataSourceProperty]
        public string SearchText
        {
            get => _searchText;

            set
            {
                string text = value ?? "";

                if (_searchText == text)
                    return;

                _searchText = text;

                CancelPending();

                OnPropertyChanged(nameof(SearchText));

                RefreshSettlements();
            }
        }

        // ==========================================
        // ИНДЕКСЫ ВЫПАДАЮЩИХ СПИСКОВ
        // ==========================================

        [DataSourceProperty]
        public int SelectedSettlementIndex
        {
            get => _selectedSettlementIndex;

            set
            {
                if (_refreshingSettlements
                    || value < 0
                    || value >= SettlementOptions.Count
                    || value == _selectedSettlementIndex)
                {
                    return;
                }

                _selectedSettlementIndex = value;

                CancelPending();

                RefreshSettlementValues();
            }
        }

        [DataSourceProperty]
        public int SelectedKingdomIndex
        {
            get => _selectedKingdomIndex;

            set
            {
                if (value < 0
                    || value >= KingdomOptions.Count
                    || value == _selectedKingdomIndex)
                {
                    return;
                }

                _selectedKingdomIndex = value;

                CancelPending();

                OnPropertyChanged(nameof(SelectedKingdomIndex));
                OnPropertyChanged(nameof(SelectedKingdomName));
                OnPropertyChanged(nameof(KingdomCountText));

                RefreshClans();
            }
        }

        [DataSourceProperty]
        public int SelectedClanIndex
        {
            get => _selectedClanIndex;

            set
            {
                if (_refreshingClans
                    || value < 0
                    || value >= ClanOptions.Count
                    || value == _selectedClanIndex)
                {
                    return;
                }

                _selectedClanIndex = value;

                CancelPending();

                RefreshClanValues();
            }
        }

        // ==========================================
        // НАЗВАНИЯ И ТЕКУЩИЙ ВЛАДЕЛЕЦ
        // ==========================================

        [DataSourceProperty]
        public string SelectedSettlementName =>
            SelectedSettlement?.Name.ToString()
            ?? "Нет поселений";

        [DataSourceProperty]
        public string SelectedKingdomName =>
            SelectedKingdomOption?.Name
            ?? "Нет королевств";

        [DataSourceProperty]
        public string SelectedClanName =>
            SelectedClan?.Name.ToString()
            ?? "Нет доступных кланов";

        [DataSourceProperty]
        public string CurrentOwnerText
        {
            get
            {
                Clan owner = SelectedSettlement?.OwnerClan;

                if (owner == null)
                    return "—";

                return owner.Kingdom == null
                    ? owner.Name.ToString()
                    : owner.Name +
                      " (" +
                      owner.Kingdom.Name +
                      ")";
            }
        }

        // ==========================================
        // СЧЁТЧИКИ
        // ==========================================

        [DataSourceProperty]
        public string SettlementCountText =>
            GetCountText(
                _selectedSettlementIndex,
                SettlementOptions.Count);

        [DataSourceProperty]
        public string KingdomCountText =>
            GetCountText(
                _selectedKingdomIndex,
                KingdomOptions.Count);

        [DataSourceProperty]
        public string ClanCountText =>
            GetCountText(
                _selectedClanIndex,
                ClanOptions.Count);

        // ==========================================
        // ДИНАМИЧЕСКАЯ ВЫСОТА СПИСКОВ
        // ==========================================

        [DataSourceProperty]
        public float SettlementDropdownHeight =>
            DropdownLayout.GetHeight(
                SettlementOptions.Count);

        [DataSourceProperty]
        public float KingdomDropdownHeight =>
            DropdownLayout.GetHeight(
                KingdomOptions.Count);

        [DataSourceProperty]
        public float ClanDropdownHeight =>
            DropdownLayout.GetHeight(
                ClanOptions.Count);

        // ==========================================
        // ДОСТУПНОСТЬ ЭЛЕМЕНТОВ
        // ==========================================

        [DataSourceProperty]
        public bool HasSettlements =>
            SettlementOptions.Count > 0;

        [DataSourceProperty]
        public bool HasKingdoms =>
            KingdomOptions.Count > 0;

        [DataSourceProperty]
        public bool HasClans =>
            ClanOptions.Count > 0;

        [DataSourceProperty]
        public bool IsTransferPending =>
            _pendingSettlement != null;

        [DataSourceProperty]
        public bool IsTransferReady =>
            !IsTransferPending;

        [DataSourceProperty]
        public bool CanSelectTransfer =>
            SelectedSettlement != null
            && SelectedClan != null
            && SelectedSettlement.OwnerClan != SelectedClan
            && SelectedKingdomOption != null;

        private static string GetCountText(
            int index,
            int count)
        {
            return (index >= 0 ? index + 1 : 0)
                + " / " + count;
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ПОСЕЛЕНИЙ
        // ==========================================

        private void RefreshSettlements()
        {
            if (_refreshingSettlements)
                return;

            Settlement previous = SelectedSettlement;

            _refreshingSettlements = true;

            try
            {
                _selectedSettlementIndex = -1;

                OnPropertyChanged(
                    nameof(SelectedSettlementIndex));

                SettlementOptions.Clear();

                foreach (Settlement settlement
                         in SettlementTransferAction.GetSettlements(
                             _searchText))
                {
                    SettlementOptions.Add(
                        new TransferSettlementOptionVM(
                            settlement));

                    if (settlement == previous)
                    {
                        _selectedSettlementIndex =
                            SettlementOptions.Count - 1;
                    }
                }

                if (_selectedSettlementIndex < 0
                    && SettlementOptions.Count > 0)
                {
                    _selectedSettlementIndex = 0;
                }
            }
            finally
            {
                _refreshingSettlements = false;
            }

            OnPropertyChanged(
                nameof(SettlementDropdownHeight));

            OnPropertyChanged(
                nameof(HasSettlements));

            RefreshSettlementValues();
        }

        // ==========================================
        // ОБНОВЛЕНИЕ КЛАНОВ
        // ==========================================

        private void RefreshClans()
        {
            if (_refreshingClans)
                return;

            Clan previous = SelectedClan;

            _refreshingClans = true;

            try
            {
                _selectedClanIndex = -1;

                OnPropertyChanged(
                    nameof(SelectedClanIndex));

                ClanOptions.Clear();

                if (SelectedKingdomOption != null)
                {
                    int preferredIndex = -1;

                    foreach (Clan clan
                             in SettlementTransferAction.GetClans(
                                 SelectedKingdomOption.Kingdom))
                    {
                        ClanOptions.Add(
                            new TransferClanOptionVM(clan));

                        if (clan == previous)
                        {
                            _selectedClanIndex =
                                ClanOptions.Count - 1;
                        }

                        if (clan == Clan.PlayerClan)
                        {
                            preferredIndex =
                                ClanOptions.Count - 1;
                        }
                    }

                    if (_selectedClanIndex < 0
                        && ClanOptions.Count > 0)
                    {
                        _selectedClanIndex =
                            preferredIndex >= 0
                                ? preferredIndex
                                : 0;
                    }
                }
            }
            finally
            {
                _refreshingClans = false;
            }

            OnPropertyChanged(
                nameof(ClanDropdownHeight));

            OnPropertyChanged(
                nameof(HasClans));

            RefreshClanValues();
        }

        private void RefreshSettlementValues()
        {
            OnPropertyChanged(nameof(SelectedSettlementIndex));
            OnPropertyChanged(nameof(SelectedSettlementName));
            OnPropertyChanged(nameof(SettlementCountText));
            OnPropertyChanged(nameof(CurrentOwnerText));
            OnPropertyChanged(nameof(CanSelectTransfer));
        }

        private void RefreshClanValues()
        {
            OnPropertyChanged(nameof(SelectedClanIndex));
            OnPropertyChanged(nameof(SelectedClanName));
            OnPropertyChanged(nameof(ClanCountText));
            OnPropertyChanged(nameof(CanSelectTransfer));
        }

        // ==========================================
        // ПОДТВЕРЖДЕНИЕ ПЕРЕДАЧИ
        // ==========================================

        private void CancelPending()
        {
            bool wasPending = IsTransferPending;

            _pendingSettlement = null;
            _pendingOwner = null;
            _pendingClan = null;
            _pendingKingdom = null;

            if (wasPending)
            {
                OnPropertyChanged(nameof(IsTransferPending));
                OnPropertyChanged(nameof(IsTransferReady));
            }
        }

        public void ExecuteTransferSettlement()
        {
            Settlement settlement = SelectedSettlement;
            Clan recipient = SelectedClan;
            Kingdom kingdom = SelectedKingdomOption?.Kingdom;
            Clan owner = settlement?.OwnerClan;

            if (!SettlementTransferAction.CanTransfer(
                settlement,
                recipient,
                kingdom,
                owner,
                out string error))
            {
                SettlementTransferAction.ShowMessage(error);

                RefreshSettlementValues();

                return;
            }

            _pendingSettlement = settlement;
            _pendingOwner = owner;
            _pendingClan = recipient;
            _pendingKingdom = kingdom;

            OnPropertyChanged(nameof(IsTransferPending));
            OnPropertyChanged(nameof(IsTransferReady));
        }

        public void ExecuteCancelTransfer()
        {
            CancelPending();
        }

        public void ExecuteConfirmTransfer()
        {
            if (!IsTransferPending)
                return;

            Settlement settlement = _pendingSettlement;
            Clan owner = _pendingOwner;
            Clan recipient = _pendingClan;
            Kingdom kingdom = _pendingKingdom;

            CancelPending();

            // Повторно проверяем выбранные объекты
            // перед непосредственной передачей.

            if (settlement != SelectedSettlement
                || recipient != SelectedClan
                || SelectedKingdomOption == null
                || kingdom != SelectedKingdomOption.Kingdom)
            {
                SettlementTransferAction.ShowMessage(
                    "Выбор изменился. Повторите передачу.");

                return;
            }

            SettlementTransferAction.Transfer(
                settlement,
                recipient,
                kingdom,
                owner);

            RefreshSettlementValues();

            RefreshClans();
        }
    }

    // =============================================
    // ЭЛЕМЕНТ СПИСКА ПОСЕЛЕНИЙ
    // =============================================

    public sealed class TransferSettlementOptionVM : ViewModel
    {
        public Settlement Settlement { get; }

        public TransferSettlementOptionVM(
            Settlement settlement)
        {
            Settlement = settlement;
        }

        [DataSourceProperty]
        public string Name =>
            Settlement.Name.ToString();
    }

    // =============================================
    // ЭЛЕМЕНТ СПИСКА КОРОЛЕВСТВ
    // =============================================

    public sealed class TransferKingdomOptionVM : ViewModel
    {
        public Kingdom Kingdom { get; }

        public TransferKingdomOptionVM(
            Kingdom kingdom)
        {
            Kingdom = kingdom;
        }

        [DataSourceProperty]
        public string Name =>
            Kingdom?.Name.ToString()
            ?? "Независимый клан";
    }

    // =============================================
    // ЭЛЕМЕНТ СПИСКА КЛАНОВ
    // =============================================

    public sealed class TransferClanOptionVM : ViewModel
    {
        public Clan Clan { get; }

        public TransferClanOptionVM(Clan clan)
        {
            Clan = clan;
        }

        [DataSourceProperty]
        public string Name =>
            Clan.Name.ToString();
    }
}