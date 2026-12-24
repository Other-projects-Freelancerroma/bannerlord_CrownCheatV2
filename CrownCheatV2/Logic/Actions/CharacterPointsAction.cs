using TaleWorlds.CampaignSystem;

namespace CrownCheatV2.Logic.Actions
{
    internal static class CharacterPointsAction
    {
        private const int MaximumUnspentPoints = 1000;

        internal static string AddAttributePoints(int amount)
        {
            return AddAttributePoints(Hero.MainHero, amount);
        }

        internal static string AddFocusPoints(int amount)
        {
            return AddFocusPoints(Hero.MainHero, amount);
        }

        internal static string AddAttributePoints(Hero hero, int amount)
        {
            return AddPoints(hero, amount, true);
        }

        internal static string AddFocusPoints(Hero hero, int amount)
        {
            return AddPoints(hero, amount, false);
        }

        private static string AddPoints(
            Hero hero,
            int amount,
            bool isAttribute)
        {
            if (!HeroDevelopmentAction.CanDevelop(hero))
            {
                return "Развитие персонажа недоступно.";
            }

            if (amount <= 0)
            {
                return "Введите положительное количество очков.";
            }

            var developer = hero.HeroDeveloper;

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
                    $"Добавлено очков атрибутов: {amount}. " +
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