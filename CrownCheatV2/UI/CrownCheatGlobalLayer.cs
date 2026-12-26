using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace CrownCheatV2.UI
{
    public class CrownCheatGlobalLayer : GlobalLayer
    {
        public GauntletLayer GauntletLayer { get; }

        // ==========================================
        // СОЗДАНИЕ ГЛОБАЛЬНОГО СЛОЯ
        // ==========================================

        public CrownCheatGlobalLayer(
            string name,
            int localOrder = 0)
        {
            GauntletLayer = new GauntletLayer(
                name,
                localOrder);

            Layer = GauntletLayer;

            GauntletLayer.Input.RegisterHotKeyCategory(
                HotKeyManager.GetCategory(
                    "GenericPanelGameKeyCategory"));
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ГЛОБАЛЬНОГО СЛОЯ
        // ==========================================

        protected override void OnTick(
            float dt)
        {
            base.OnTick(dt);

            // Устаревший или закрывающийся слой
            // не должен перехватывать управление.

            if (!CrownCheatUI.IsActiveLayer(this))
                return;

            CrownCheatUI.UpdateMenuPresentation(dt);

            // ======================================
            // ВОССТАНОВЛЕНИЕ ФОКУСА
            // ======================================

            var focusedLayer =
                ScreenManager.FocusedLayer;

            if (focusedLayer != GauntletLayer &&
                (focusedLayer == null ||
                 focusedLayer.InputRestrictions.Order < 15100))
            {
                ScreenManager.TrySetFocus(
                    GauntletLayer);
            }

            // ======================================
            // ЗАКРЫТИЕ ПО ESCAPE
            // ======================================

            if (ScreenManager.FocusedLayer == GauntletLayer &&
                GauntletLayer.Input.IsHotKeyReleased("Exit"))
            {
                CrownCheatUI.Close();
            }
        }
    }
}