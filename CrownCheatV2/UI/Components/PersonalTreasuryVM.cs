using System.Globalization;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PersonalTreasuryVM : ItemVM
    {
        private string _amountText = "1000";

        public override bool IsPersonalTreasury => true;

        // ==========================================
        // БАЛАНСЫ
        // ==========================================

        [DataSourceProperty]
        public string TreasuryWalletText =>
            PersonalTreasuryAction
                .GetWallet()
                .ToString("N0");

        [DataSourceProperty]
        public string TreasuryBalanceText =>
            PersonalTreasuryAction
                .GetBalance()
                .ToString("N0");

        // ==========================================
        // ВВОД СУММЫ
        // ==========================================

        [DataSourceProperty]
        public string TreasuryAmountText
        {
            get => _amountText;

            set
            {
                if (_amountText == value)
                    return;

                _amountText = value ?? string.Empty;

                OnPropertyChanged(
                    nameof(TreasuryAmountText));

                OnPropertyChanged(
                    nameof(CanDepositTreasury));

                OnPropertyChanged(
                    nameof(CanWithdrawTreasury));
            }
        }

        private bool TryGetAmount(out long amount)
        {
            return long.TryParse(
                       _amountText,
                       NumberStyles.None,
                       CultureInfo.InvariantCulture,
                       out amount) &&
                   amount > 0L &&
                   amount <= int.MaxValue;
        }

        // ==========================================
        // ДОСТУПНОСТЬ КНОПОК
        // ==========================================

        [DataSourceProperty]
        public bool CanDepositTreasury =>
            TryGetAmount(out long amount) &&
            amount <= PersonalTreasuryAction
                .GetTransferLimit(true);

        [DataSourceProperty]
        public bool CanWithdrawTreasury =>
            TryGetAmount(out long amount) &&
            amount <= PersonalTreasuryAction
                .GetTransferLimit(false);

        [DataSourceProperty]
        public bool CanDepositAllTreasury =>
            PersonalTreasuryAction
                .GetTransferLimit(true) > 0L;

        [DataSourceProperty]
        public bool CanWithdrawAllTreasury =>
            PersonalTreasuryAction
                .GetTransferLimit(false) > 0L;

        // ==========================================
        // ВНЕСТИ
        // ==========================================

        public void ExecuteDepositTreasury()
        {
            Complete(
                TryGetAmount(out long amount)
                    ? PersonalTreasuryAction.Deposit(amount)
                    : "Введите положительную сумму.");
        }

        // ==========================================
        // ЗАБРАТЬ
        // ==========================================

        public void ExecuteWithdrawTreasury()
        {
            Complete(
                TryGetAmount(out long amount)
                    ? PersonalTreasuryAction.Withdraw(amount)
                    : "Введите положительную сумму.");
        }

        // ==========================================
        // ВНЕСТИ ВСЁ
        // ==========================================

        public void ExecuteDepositAllTreasury()
        {
            Complete(
                PersonalTreasuryAction.DepositAll());
        }

        // ==========================================
        // ЗАБРАТЬ ВСЁ
        // ==========================================

        public void ExecuteWithdrawAllTreasury()
        {
            Complete(
                PersonalTreasuryAction.WithdrawAll());
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ИНТЕРФЕЙСА
        // ==========================================

        private void Complete(string message)
        {
            OnPropertyChanged(
                nameof(TreasuryWalletText));

            OnPropertyChanged(
                nameof(TreasuryBalanceText));

            OnPropertyChanged(
                nameof(CanDepositTreasury));

            OnPropertyChanged(
                nameof(CanWithdrawTreasury));

            OnPropertyChanged(
                nameof(CanDepositAllTreasury));

            OnPropertyChanged(
                nameof(CanWithdrawAllTreasury));

            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}