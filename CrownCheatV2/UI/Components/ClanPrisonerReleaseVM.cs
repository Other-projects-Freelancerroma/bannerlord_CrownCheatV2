using System.Linq;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ClanPrisonerReleaseVM : ItemVM
    {
        private int _prisonerCount;
        private bool _canRelease;

        public ClanPrisonerReleaseVM()
        {
            _name = "Членов клана в плену";
            RefreshPrisoners();
        }

        [DataSourceProperty]
        public override bool IsClanPrisonerRelease => true;

        [DataSourceProperty]
        public string ClanPrisonerCountText => _prisonerCount.ToString("N0");

        [DataSourceProperty]
        public bool CanReleaseClanPrisoners => _canRelease;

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

        private void RefreshPrisoners()
        {
            var prisoners = ClanPrisonerReleaseAction.GetPrisoners();
            _prisonerCount = prisoners.Count;
            _canRelease = ClanPrisonerReleaseAction.CanExecute() &&
                          prisoners.Any(ClanPrisonerReleaseAction.CanRelease);

            OnPropertyChanged(nameof(ClanPrisonerCountText));
            OnPropertyChanged(nameof(CanReleaseClanPrisoners));
        }

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(typeof(string),
                "Освобождает захваченных членов семьи и спутников " +
                "через штатный побег из плена. Главный герой не затрагивается. " +
                "Пленники, связанные с активными боями, осадами или " +
                "некорректным состоянием, временно пропускаются.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}
