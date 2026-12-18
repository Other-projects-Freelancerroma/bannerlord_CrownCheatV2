using TaleWorlds.CampaignSystem;

namespace CrownCheatV2.Logic.Actions
{
    internal static class CharacterPointsAction
    {
        private const int MaximumUnspentPoints = 1000;

        internal static string AddAttributePoints(int amount)
        {
            return AddPoints(amount, true);
        }

        internal static string AddFocusPoints(int amount)
        {
            return AddPoints(amount, false);
        }

        private static string AddPoints(
            int amount,
            bool isAttribute)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                Hero.MainHero.HeroDeveloper == null)
            {
                return "Развитие персонажа недоступно.";
            }

            if (amount <= 0)
            {
                return "Введите положительное количество очков.";
            }

            var developer = Hero.MainHero.HeroDeveloper;

            int currentPoints = isAttribute
                ? developer.UnspentAttributePoints
                : developer.UnspentFocusPoints;

            long newPoints = (long)currentPoints + amount;

            if (newPoints > MaximumUnspentPoints)
            {
                return
                    $"Максимальный запас свободных очков: " +
                    $"{MaximumUnspentPoints}.";
            }

            if (isAttribute)
            {
                developer.UnspentAttributePoints =
                    (int)newPoints;

                return
                    $"Добавлено очков характеристик: {amount}. " +
                    $"Доступно: {newPoints}.";
            }

            developer.UnspentFocusPoints =
                (int)newPoints;

            return
                $"Добавлено очков фокуса: {amount}. " +
                $"Доступно: {newPoints}.";
        }
    }
}