using System;
using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class KingdomDiplomacyVM : ItemVM
    {
        private int _firstIndex = -1;
        private int _secondIndex = -1;
        private KingdomDiplomacyAction.State _state =
            new KingdomDiplomacyAction.State();

        private DiplomacyOperation? _pending;
        private Campaign _pendingCampaign;
        private Kingdom _pendingFirst;
        private Kingdom _pendingSecond;

        public KingdomDiplomacyVM()
        {
            FirstKingdomOptions = new MBBindingList<DiplomacyKingdomOptionVM>();
            SecondKingdomOptions = new MBBindingList<DiplomacyKingdomOptionVM>();

            int preferred = -1;

            foreach (Kingdom kingdom in KingdomDiplomacyAction.GetKingdoms())
            {
                if (kingdom == Clan.PlayerClan?.Kingdom)
                    preferred = FirstKingdomOptions.Count;

                FirstKingdomOptions.Add(new DiplomacyKingdomOptionVM(kingdom));
                SecondKingdomOptions.Add(new DiplomacyKingdomOptionVM(kingdom));
            }

            if (FirstKingdomOptions.Count > 0)
                _firstIndex = preferred >= 0 ? preferred : 0;

            if (SecondKingdomOptions.Count > 1)
                _secondIndex = _firstIndex == 0 ? 1 : 0;

            RefreshState();
        }

        [DataSourceProperty]
        public override bool IsKingdomDiplomacy => true;

        [DataSourceProperty]
        public MBBindingList<DiplomacyKingdomOptionVM> FirstKingdomOptions { get; }

        [DataSourceProperty]
        public MBBindingList<DiplomacyKingdomOptionVM> SecondKingdomOptions { get; }

        private Kingdom First => _firstIndex >= 0 &&
            _firstIndex < FirstKingdomOptions.Count
            ? FirstKingdomOptions[_firstIndex].Kingdom : null;

        private Kingdom Second => _secondIndex >= 0 &&
            _secondIndex < SecondKingdomOptions.Count
            ? SecondKingdomOptions[_secondIndex].Kingdom : null;

        [DataSourceProperty]
        public int FirstKingdomIndex
        {
            get => _firstIndex;
            set
            {
                if (value < 0 || value >= FirstKingdomOptions.Count ||
                    _firstIndex == value)
                    return;

                _firstIndex = value;
                SelectionChanged();
            }
        }

        [DataSourceProperty]
        public int SecondKingdomIndex
        {
            get => _secondIndex;
            set
            {
                if (value < 0 || value >= SecondKingdomOptions.Count ||
                    _secondIndex == value)
                    return;

                _secondIndex = value;
                SelectionChanged();
            }
        }

        [DataSourceProperty]
        public string FirstKingdomName => First?.Name.ToString() ?? "Нет королевств";

        [DataSourceProperty]
        public string SecondKingdomName => Second?.Name.ToString() ?? "Выберите королевство";

        [DataSourceProperty]
        public bool HasDiplomacyKingdoms => FirstKingdomOptions.Count > 1;

        [DataSourceProperty]
        public float DiplomacyDropdownHeight =>
            DropdownLayout.GetHeight(FirstKingdomOptions.Count);

        [DataSourceProperty]
        public string WarStatus => !_state.Valid
            ? "Выберите разные королевства"
            : _state.AtWar ? "Война" : "Мир";

        [DataSourceProperty]
        public string AllianceStatus => _state.AllianceStatus;

        [DataSourceProperty]
        public string TradeStatus => _state.TradeStatus;

        [DataSourceProperty]
        public bool CanDeclareWar => !_pending.HasValue &&
            _state.Allows(DiplomacyOperation.DeclareWar);

        [DataSourceProperty]
        public bool CanMakePeace => !_pending.HasValue &&
            _state.Allows(DiplomacyOperation.MakePeace);

        [DataSourceProperty]
        public bool CanStartAlliance => !_pending.HasValue &&
            _state.Allows(DiplomacyOperation.StartAlliance);

        [DataSourceProperty]
        public bool CanEndAlliance => !_pending.HasValue &&
            _state.Allows(DiplomacyOperation.EndAlliance);

        [DataSourceProperty]
        public bool CanStartTrade => !_pending.HasValue &&
            _state.Allows(DiplomacyOperation.StartTrade);

        [DataSourceProperty]
        public bool CanEndTrade => !_pending.HasValue &&
            _state.Allows(DiplomacyOperation.EndTrade);

        [DataSourceProperty]
        public bool IsDiplomacyPending => _pending.HasValue;

        [DataSourceProperty]
        public string PendingDiplomacyText => _pending.HasValue
            ? KingdomDiplomacyAction.GetLabel(_pending.Value) + "?"
            : "";

        private void SelectionChanged()
        {
            ClearPending();
            OnPropertyChanged(nameof(FirstKingdomIndex));
            OnPropertyChanged(nameof(SecondKingdomIndex));
            OnPropertyChanged(nameof(FirstKingdomName));
            OnPropertyChanged(nameof(SecondKingdomName));
            RefreshState();
        }

        private void RefreshState()
        {
            try
            {
                _state = KingdomDiplomacyAction.Read(First, Second);
            }
            catch (Exception ex)
            {
                _state = new KingdomDiplomacyAction.State();
                CheatLogger.Error("Ошибка чтения дипломатических отношений.", ex);
            }

            NotifyState();
        }

        private void NotifyState()
        {
            OnPropertyChanged(nameof(WarStatus));
            OnPropertyChanged(nameof(AllianceStatus));
            OnPropertyChanged(nameof(TradeStatus));
            OnPropertyChanged(nameof(CanDeclareWar));
            OnPropertyChanged(nameof(CanMakePeace));
            OnPropertyChanged(nameof(CanStartAlliance));
            OnPropertyChanged(nameof(CanEndAlliance));
            OnPropertyChanged(nameof(CanStartTrade));
            OnPropertyChanged(nameof(CanEndTrade));
            OnPropertyChanged(nameof(IsDiplomacyPending));
            OnPropertyChanged(nameof(PendingDiplomacyText));
        }

        private void ClearPending()
        {
            _pending = null;
            _pendingCampaign = null;
            _pendingFirst = null;
            _pendingSecond = null;
        }

        private void Request(DiplomacyOperation operation)
        {
            if (_pending.HasValue)
                return;

            RefreshState();
            if (!_state.Allows(operation))
                return;

            _pending = operation;
            _pendingCampaign = Campaign.Current;
            _pendingFirst = First;
            _pendingSecond = Second;
            NotifyState();
        }

        public void ExecuteDeclareWar() => Request(DiplomacyOperation.DeclareWar);
        public void ExecuteMakePeace() => Request(DiplomacyOperation.MakePeace);
        public void ExecuteStartAlliance() => Request(DiplomacyOperation.StartAlliance);
        public void ExecuteEndAlliance() => Request(DiplomacyOperation.EndAlliance);
        public void ExecuteStartTrade() => Request(DiplomacyOperation.StartTrade);
        public void ExecuteEndTrade() => Request(DiplomacyOperation.EndTrade);

        public void ExecuteCancelDiplomacy()
        {
            ClearPending();
            RefreshState();
        }

        public void ExecuteConfirmDiplomacy()
        {
            if (!_pending.HasValue)
                return;

            DiplomacyOperation operation = _pending.Value;
            bool sameSelection = _pendingCampaign == Campaign.Current &&
                _pendingFirst == First && _pendingSecond == Second;
            ClearPending();

            if (!sameSelection)
            {
                RefreshState();
                return;
            }

            string result = KingdomDiplomacyAction.Apply(First, Second, operation);
            InformationManager.DisplayMessage(new InformationMessage(result));
            RefreshState();
        }
    }

    public sealed class DiplomacyKingdomOptionVM : ViewModel
    {
        public Kingdom Kingdom { get; }

        public DiplomacyKingdomOptionVM(Kingdom kingdom)
        {
            Kingdom = kingdom;
        }

        [DataSourceProperty]
        public string Name => Kingdom.Name.ToString();
    }
}
