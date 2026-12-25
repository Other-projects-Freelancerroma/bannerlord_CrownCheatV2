using System;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Actions
{
    internal static class PersonalTreasuryAction
    {
        private static bool _transferInProgress;

        // ==========================================
        // ПРОВЕРКА ДОСТУПНОСТИ
        // ==========================================

        internal static bool CanAccess()
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null &&
                   Hero.MainHero.IsAlive &&
                   !Hero.MainHero.IsPrisoner &&
                   MobileParty.MainParty != null &&
                   PartyBase.MainParty != null &&
                   GameStateManager.Current?.ActiveState is MapState &&
                   PersonalTreasuryBehavior.GetCurrent() != null &&
                   CampaignCheats.IsPartySuitableToUseCheat(
                       PartyBase.MainParty,
                       false);
        }

        // ==========================================
        // ПОЛУЧЕНИЕ БАЛАНСОВ
        // ==========================================

        internal static int GetWallet()
        {
            return Campaign.Current == null
                ? 0
                : (Hero.MainHero?.Gold ?? 0);
        }

        internal static long GetBalance()
        {
            return PersonalTreasuryBehavior
                .GetCurrent()?.Balance ?? 0L;
        }

        // ==========================================
        // ДОПУСТИМАЯ СУММА ПЕРЕВОДА
        // ==========================================

        internal static long GetTransferLimit(
            bool deposit)
        {
            if (_transferInProgress || !CanAccess())
                return 0L;

            return CalculateLimit(
                GetWallet(),
                GetBalance(),
                deposit);
        }

        private static long CalculateLimit(
            int wallet,
            long balance,
            bool deposit)
        {
            if (wallet < 0 || balance < 0L)
                return 0L;

            // Кошелёк ГГ в игре — int.
            // Баланс личной казны — long.

            return deposit
                ? Math.Min(
                    (long)wallet,
                    long.MaxValue - balance)
                : Math.Min(
                    balance,
                    (long)int.MaxValue - wallet);
        }

        // ==========================================
        // ВНЕСТИ УКАЗАННУЮ СУММУ
        // ==========================================

        internal static string Deposit(long amount)
        {
            return Transfer(
                true,
                false,
                amount);
        }

        // ==========================================
        // ЗАБРАТЬ УКАЗАННУЮ СУММУ
        // ==========================================

        internal static string Withdraw(long amount)
        {
            return Transfer(
                false,
                false,
                amount);
        }

        // ==========================================
        // ВНЕСТИ ВСЁ
        // ==========================================

        internal static string DepositAll()
        {
            return Transfer(
                true,
                true,
                0L);
        }

        // ==========================================
        // ЗАБРАТЬ ВСЁ
        // ==========================================

        internal static string WithdrawAll()
        {
            return Transfer(
                false,
                true,
                0L);
        }

        // ==========================================
        // ПЕРЕВОД СРЕДСТВ
        // ==========================================

        private static string Transfer(
            bool deposit,
            bool all,
            long requested)
        {
            if (_transferInProgress || !CanAccess())
            {
                return "Сейчас личная казна недоступна.";
            }

            Hero hero = Hero.MainHero;

            PersonalTreasuryBehavior treasury =
                PersonalTreasuryBehavior.GetCurrent();

            if (hero == null || treasury == null)
            {
                return "Сейчас личная казна недоступна.";
            }

            _transferInProgress = true;

            try
            {
                int walletBefore = hero.Gold;

                long balanceBefore = treasury.Balance;

                if (walletBefore < 0 || balanceBefore < 0L)
                {
                    return "Перевод отменён: некорректный баланс.";
                }

                long limit = CalculateLimit(
                    walletBefore,
                    balanceBefore,
                    deposit);

                long amount = all
                    ? limit
                    : requested;

                if (!all && amount <= 0L)
                {
                    return "Введите положительную сумму.";
                }

                if (limit == 0L)
                {
                    if (deposit)
                    {
                        return walletBefore == 0
                            ? "У главного героя нет денег для внесения."
                            : "Личная казна достигла предельного баланса.";
                    }

                    return balanceBefore == 0L
                        ? "Личная казна пуста."
                        : "Кошелёк главного героя достиг предельного баланса.";
                }

                // Для ручной суммы не выполняем
                // неожиданный частичный перевод.

                if (amount > limit)
                {
                    return "Недостаточно денег или превышен допустимый баланс.";
                }

                // ==================================
                // РАСЧЁТ НОВЫХ БАЛАНСОВ
                // ==================================

                // Все вычисления выполняются
                // до изменения игровых данных.

                int delta = checked((int)amount);

                int walletAfter = checked(
                    walletBefore +
                    (deposit ? -delta : delta));

                long balanceAfter = checked(
                    balanceBefore +
                    (deposit ? amount : -amount));

                if (walletAfter < 0 || balanceAfter < 0L)
                {
                    return "Перевод отменён: некорректный итоговый баланс.";
                }

                // ==================================
                // ВЫПОЛНЕНИЕ ОПЕРАЦИИ
                // ==================================

                try
                {
                    // Штатный игровой метод изменения золота.
                    // Это не торговля, доход или жалование.

                    hero.ChangeHeroGold(
                        deposit ? -delta : delta);

                    // Не записываем средства в казну,
                    // пока не проверен кошелёк.

                    if (hero.Gold != walletAfter)
                    {
                        throw new InvalidOperationException(
                            "Unexpected hero gold after treasury transfer.");
                    }

                    treasury.CommitBalance(balanceAfter);
                }
                catch (Exception exception)
                {
                    // ==================================
                    // ОТКАТ НЕУДАЧНОГО ПЕРЕВОДА
                    // ==================================

                    treasury.CommitBalance(balanceBefore);

                    try
                    {
                        if (hero.Gold != walletBefore)
                        {
                            hero.Gold = walletBefore;
                        }

                        if (hero.Gold != walletBefore)
                        {
                            throw new InvalidOperationException(
                                "Hero gold rollback verification failed.");
                        }
                    }
                    catch (Exception rollbackException)
                    {
                        CheatLogger.Error(
                            "Не удалось восстановить кошелёк после ошибки казны.",
                            rollbackException);

                        return "Ошибка перевода и восстановления кошелька. Проверьте баланс.";
                    }

                    CheatLogger.Error(
                        "Перевод личной казны отменён.",
                        exception);

                    return "Перевод отменён. Баланс не изменён.";
                }

                // ==================================
                // СООБЩЕНИЕ ОБ УСПЕШНОМ ПЕРЕВОДЕ
                // ==================================

                string amountText =
                    amount.ToString("N0");

                if (deposit)
                {
                    string message =
                        "В казну внесено: " +
                        amountText +
                        " денариев.";

                    if (all && walletAfter > 0)
                    {
                        message +=
                            " Достигнут предел баланса казны.";
                    }

                    return message;
                }

                string withdrawal =
                    "Из казны забрано: " +
                    amountText +
                    " денариев.";

                if (all && balanceAfter > 0L)
                {
                    withdrawal +=
                        " Остаток сохранён в казне: достигнут предел кошелька.";
                }

                return withdrawal;
            }
            finally
            {
                _transferInProgress = false;
            }
        }
    }
}