using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using CrownCheatV2.UI;
using CrownCheatV2.Logic.Behaviors;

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
        // ==========================================
        // ЗАГРУЗКА МОДУЛЯ
        // ==========================================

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

        // ==========================================
        // ЗАПУСК КАМПАНИИ
        // ==========================================

        protected override void OnGameStart(
            Game game,
            IGameStarter gameStarterObject)
        {
            base.OnGameStart(
                game,
                gameStarterObject);

            if (!(game.GameType is Campaign))
                return;

            // ======================================
            // РЕГИСТРАЦИЯ ОБРАБОТЧИКОВ КАМПАНИИ
            // ======================================

            CampaignGameStarter campaignStarter =
                gameStarterObject as CampaignGameStarter;

            if (campaignStarter != null)
            {
                // Возраст главного героя.

                campaignStarter.AddBehavior(
                    new PlayerAgeBehavior());

                CheatLogger.Info(
                    "PlayerAgeBehavior зарегистрирован.");

                // Личные трофеи.

                campaignStarter.AddBehavior(
                    new BattleLootBehavior());

                CheatLogger.Info(
                    "BattleLootBehavior зарегистрирован.");
            }

            CheatLogger.Info(
                "Кампания загружена.");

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

        // ==========================================
        // ИНИЦИАЛИЗАЦИЯ МИССИИ
        // ==========================================

        public override void OnMissionBehaviorInitialize(
            Mission mission)
        {
            base.OnMissionBehaviorInitialize(
                mission);

            if (mission == null ||
                Campaign.Current == null ||
                GameNetwork.IsSessionActive)
            {
                return;
            }

            // ======================================
            // ЗАЩИТА ОТРЯДА
            // ======================================

            if (PatchManager
                    .IsBattleInvulnerabilityAvailable &&
                mission.GetMissionBehavior
                    <BattlePartyProtectionBehavior>() == null)
            {
                mission.AddMissionBehavior(
                    new BattlePartyProtectionBehavior());
            }

            // ======================================
            // ЛИЧНЫЕ ТРОФЕИ
            // ======================================

            if (BattleLootBehavior.IsAvailable &&
                mission.GetMissionBehavior
                    <BattleLootMissionBehavior>() == null)
            {
                mission.AddMissionBehavior(
                    new BattleLootMissionBehavior());
            }
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ПРИЛОЖЕНИЯ
        // ==========================================

        protected override void OnApplicationTick(
            float dt)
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

            // ======================================
            // ОТЛОЖЕННАЯ ИНИЦИАЛИЗАЦИЯ БИТВЫ
            // ======================================

            if (PatchManager.IsInitialized &&
                !PatchManager.BattleInitializationAttempted &&
                ScreenManager.TopScreen is MapScreen)
            {
                CheatLogger.Info(
                    "Campaign map reached. Loading battle patches.");

                PatchManager.InitializeBattlePatches();
            }

            // ======================================
            // ОТКРЫТИЕ И ЗАКРЫТИЕ МЕНЮ
            // ======================================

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