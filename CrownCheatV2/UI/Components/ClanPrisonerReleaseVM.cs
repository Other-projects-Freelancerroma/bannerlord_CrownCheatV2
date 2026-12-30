using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ClanPrisonerReleaseVM : ItemVM
    {
        private int _prisonerCount;

        public ClanPrisonerReleaseVM()
        {
            _name = "Членов клана в плену";

            RefreshPrisoners();
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsClanPrisonerRelease =>
            true;

        // ==========================================
        // КОЛИЧЕСТВО ПЛЕННИКОВ
        // ==========================================

        [DataSourceProperty]
        public string ClanPrisonerCountText =>
            _prisonerCount.ToString("N0");

        // ==========================================
        // ДОСТУПНОСТЬ КНОПКИ
        // ==========================================

        [DataSourceProperty]
        public bool CanReleaseClanPrisoners =>
            _prisonerCount > 0;

        // ==========================================
        // НАЖАТИЕ КНОПКИ
        // ==========================================

        public void ExecuteReleaseClanPrisoners()
        {
            try
            {
                ClanPrisonerReleaseAction.Execute();
            }
            finally
            {
                RefreshPrisoners();
            }
        }

        // ==========================================
        // ОБНОВЛЕНИЕ СОСТОЯНИЯ
        // ==========================================

        private void RefreshPrisoners()
        {
            _prisonerCount =
                ClanPrisonerReleaseAction
                    .GetPrisoners()
                    .Count;

            OnPropertyChanged(
                nameof(ClanPrisonerCountText));

            OnPropertyChanged(
                nameof(CanReleaseClanPrisoners));
        }

        // ==========================================
        // ПОДСКАЗКА
        // ==========================================

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                "Освобождает захваченных членов семьи " +
                "и спутников через штатный побег из плена. " +
                "Главный герой не затрагивается. " +
                "Пленники, связанные с активными боями " +
                "или осадами, временно пропускаются.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}