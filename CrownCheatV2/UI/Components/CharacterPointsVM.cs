using System;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class CharacterPointsVM : ItemVM
    {
        private readonly Func<int, string> _addAction;

        private string _inputText = "1";

        public CharacterPointsVM(
            string name,
            Func<int, string> addAction)
        {
            _name = name;

            _addAction = addAction ??
                throw new ArgumentNullException(
                    nameof(addAction));
        }

        [DataSourceProperty]
        public override bool IsInput => true;

        [DataSourceProperty]
        public string InputText
        {
            get
            {
                return _inputText;
            }

            set
            {
                if (_inputText == value)
                    return;

                _inputText = value;

                OnPropertyChanged(nameof(InputText));
            }
        }

        public void ExecuteAdd()
        {
            if (!int.TryParse(
                    InputText,
                    out int amount) ||
                amount <= 0)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите положительное количество очков."));

                return;
            }

            string result = _addAction(amount);

            InformationManager.DisplayMessage(
                new InformationMessage(result));
        }
    }
}