using CrownCheatV2.Logic.Actions;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PersonalGarrisonVM : ItemVM
    {
        public override bool IsPersonalGarrison => true;

        [DataSourceProperty]
        public string GarrisonTotalText =>
            PersonalGarrisonAction.GetTotal().ToString("N0");

        [DataSourceProperty]
        public string GarrisonHealthyText =>
            (PersonalGarrisonAction.GetTotal() -
             PersonalGarrisonAction.GetWounded()).ToString("N0");

        [DataSourceProperty]
        public string GarrisonWoundedText =>
            PersonalGarrisonAction.GetWounded().ToString("N0");

        [DataSourceProperty]
        public bool CanOpenGarrison =>
            PersonalGarrisonAction.CanAccess();

        [DataSourceProperty]
        public bool CanTakeAllFromGarrison =>
            CanOpenGarrison &&
            PersonalGarrisonAction.GetTotal() > 0;

        public void ExecuteOpenGarrison()
        {
            PersonalGarrisonAction.Open();
        }

        public void ExecuteTakeAllFromGarrison()
        {
            PersonalGarrisonAction.TakeAll();

            OnPropertyChanged(nameof(GarrisonTotalText));
            OnPropertyChanged(nameof(GarrisonHealthyText));
            OnPropertyChanged(nameof(GarrisonWoundedText));
            OnPropertyChanged(nameof(CanOpenGarrison));
            OnPropertyChanged(nameof(CanTakeAllFromGarrison));
        }
    }
}