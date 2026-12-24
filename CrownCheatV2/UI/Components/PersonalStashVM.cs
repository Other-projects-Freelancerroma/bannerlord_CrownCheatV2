using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PersonalStashVM : ItemVM
    {
        public override bool IsPersonalStash => true;

        [DataSourceProperty]
        public string StashCountText =>
            PersonalStashAction.GetItemCount().ToString("N0");

        [DataSourceProperty]
        public string StashWeightText =>
            PersonalStashAction.GetTotalWeight().ToString("N1");

        [DataSourceProperty]
        public bool CanOpenStash =>
            PersonalStashAction.CanAccess();

        [DataSourceProperty]
        public bool CanTakeAllFromStash =>
            CanOpenStash &&
            PersonalStashAction.GetItemCount() > 0;

        public void ExecuteOpenStash()
        {
            PersonalStashAction.Open();
        }

        public void ExecuteTakeAllFromStash()
        {
            PersonalStashAction.TakeAll();

            OnPropertyChanged(nameof(StashCountText));
            OnPropertyChanged(nameof(StashWeightText));
            OnPropertyChanged(nameof(CanOpenStash));
            OnPropertyChanged(nameof(CanTakeAllFromStash));
        }
    }
}