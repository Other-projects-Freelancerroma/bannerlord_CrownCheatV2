using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PersonalPrisonerStorageVM : ItemVM
    {
        public override bool IsPersonalPrisonerStorage => true;

        [DataSourceProperty]
        public string PrisonerStorageTotalText =>
            PersonalPrisonerStorageAction.GetTotal().ToString("N0");

        [DataSourceProperty]
        public string PrisonerStorageHealthyText =>
            (PersonalPrisonerStorageAction.GetTotal() -
             PersonalPrisonerStorageAction.GetWounded()).ToString("N0");

        [DataSourceProperty]
        public string PrisonerStorageWoundedText =>
            PersonalPrisonerStorageAction.GetWounded().ToString("N0");

        [DataSourceProperty]
        public bool CanOpenPrisonerStorage =>
            PersonalPrisonerStorageAction.CanOpen();

        [DataSourceProperty]
        public bool CanTakeAllFromPrisonerStorage =>
            PersonalPrisonerStorageAction.CanAccess() &&
            PersonalPrisonerStorageAction.GetTotal() > 0;

        public void ExecuteOpenPrisonerStorage()
        {
            PersonalPrisonerStorageAction.Open();
        }

        public void ExecuteTakeAllFromPrisonerStorage()
        {
            PersonalPrisonerStorageAction.TakeAll();

            OnPropertyChanged(nameof(PrisonerStorageTotalText));
            OnPropertyChanged(nameof(PrisonerStorageHealthyText));
            OnPropertyChanged(nameof(PrisonerStorageWoundedText));
            OnPropertyChanged(nameof(CanOpenPrisonerStorage));
            OnPropertyChanged(nameof(CanTakeAllFromPrisonerStorage));
        }
    }
}
