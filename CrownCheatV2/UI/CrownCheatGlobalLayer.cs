using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace CrownCheatV2.UI
{
    public class CrownCheatGlobalLayer : GlobalLayer
    {
        public GauntletLayer GauntletLayer { get; }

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

        protected override void OnTick(float dt)
        {
            base.OnTick(dt);

            var focusedLayer = ScreenManager.FocusedLayer;

            if (focusedLayer != GauntletLayer &&
                (focusedLayer == null ||
                 focusedLayer.InputRestrictions.Order < 15100))
            {
                ScreenManager.TrySetFocus(
                    GauntletLayer);
            }

            if (ScreenManager.FocusedLayer == GauntletLayer &&
                GauntletLayer.Input.IsHotKeyReleased("Exit"))
            {
                CrownCheatUI.Close();
            }
        }
    }
}