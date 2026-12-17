using CrownCheatV2.Logic.Actions;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    internal sealed class PartyWoundActionVM : ItemVM
    {
        public PartyWoundActionVM()
        {
            _name = "Оглушить свой отряд";
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsActionButton => true;

        // ==========================================
        // НАЖАТИЕ КНОПКИ
        // ==========================================

        public void ExecuteAction()
        {
            PartyWoundAction.Execute();
        }

        // ==========================================
        // ПОДСКАЗКА
        // ==========================================

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                "Переводит всех здоровых обычных бойцов " +
                "личного отряда в раненые. " +
                "Главный герой, спутники и члены семьи " +
                "не затрагиваются. " +
                "Доступно только на глобальной карте.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}