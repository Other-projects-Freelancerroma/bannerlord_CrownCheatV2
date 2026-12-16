using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using CrownCheatV2.UI;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

using SandBox.View.Map;

namespace CrownCheatV2
{
    public class MySubModule : MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            CheatLogger.Info(
                "========== Запуск CrownCheat V2 ==========");

            CheatSettings.Initialize();

            PatchManager.Initialize();

            if (PatchManager.IsInitialized)
            {
                CheatLogger.Info(
                    PatchManager.StatusMessage);
            }
            else
            {
                CheatLogger.Error(
                    PatchManager.StatusMessage);
            }
        }

        protected override void OnGameStart(
            Game game,
            IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);

            if (!(game.GameType is Campaign))
                return;

            CheatLogger.Info("Кампания загружена.");

            if (PatchManager.IsInitialized)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "CrownCheat V2: Нажмите F11 для открытия меню.",
                        Colors.Green));
            }
            else
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "CrownCheat V2: " +
                        PatchManager.StatusMessage,
                        Colors.Red));
            }
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);

            if (Campaign.Current == null)
            {
                if (CrownCheatUI.IsOpen)
                {
                    CrownCheatUI.Close();
                }

                return;
            }

            if (!Input.IsKeyPressed(InputKey.F11))
                return;

            if (CrownCheatUI.IsOpen)
            {
                CrownCheatUI.Close();
                return;
            }

            if (ScreenManager.TopScreen is MapScreen ||
                Mission.Current != null)
            {
                CrownCheatUI.Open();
            }
        }
    }
}