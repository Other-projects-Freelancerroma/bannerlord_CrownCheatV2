using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class CrimeManagerVM : ItemVM
    {
        public CrimeManagerVM()
        {
            _name = "Авторитет преступника";
        }

        [DataSourceProperty]
        public override bool IsCrimeManager => true;

        // ==========================================
        // ТЕКУЩЕЕ ЗНАЧЕНИЕ
        // ==========================================

        [DataSourceProperty]
        public string CurrentCrimeText
        {
            get
            {
                float crime =
                    CrimeRatingResetAction
                        .GetTotalCrimeRating();

                return "(Текущее: " +
                       crime.ToString("0.##") +
                       ")";
            }
        }

        // ==========================================
        // СБРОС
        // ==========================================

        public void ExecuteClearCrime()
        {
            float currentCrime =
                CrimeRatingResetAction
                    .GetTotalCrimeRating();

            if (currentCrime <= 0f)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "У вас нет авторитета преступника.",
                        Colors.Yellow));

                OnPropertyChanged(
                    nameof(CurrentCrimeText));

                return;
            }

            int clearedCount =
                CrimeRatingResetAction.ClearAll();

            OnPropertyChanged(
                nameof(CurrentCrimeText));

            float remainingCrime =
                CrimeRatingResetAction
                    .GetTotalCrimeRating();

            if (remainingCrime <= 0f)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Авторитет преступника сброшен. " +
                        "Фракций: " + clearedCount,
                        Colors.Green));
            }
            else
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Преступный рейтинг сброшен не полностью. " +
                        "Осталось: " +
                        remainingCrime.ToString("0.##"),
                        Colors.Yellow));
            }
        }
    }
}