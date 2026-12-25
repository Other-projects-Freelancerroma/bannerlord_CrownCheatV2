using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using CrownCheatV2.UI;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Logic.Patches.Battle;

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
        private bool _campaignActive;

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
        // ВЫГРУЗКА МОДУЛЯ
        // ==========================================

        protected override void OnSubModuleUnloaded()
        {
            _campaignActive = false;

            try
            {
                CrownCheatUI.Shutdown();

                CheatLogger.Info(
                    "========== Завершение CrownCheat V2 ==========");
            }
            finally
            {
                base.OnSubModuleUnloaded();
            }
        }

        // ==========================================
        // ЗАПУСК КАМПАНИИ
        // ==========================================

        protected override void OnGameStart(
            Game game,
            IGameStarter gameStarterObject)
        {
            _campaignActive = false;

            // Удаляем возможные остатки состояния
            // предыдущей кампании.

            CrownCheatUI.Shutdown();

            base.OnGameStart(
                game,
                gameStarterObject);

            if (!(game.GameType is Campaign))
                return;

            _campaignActive = true;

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

                // Личная казна кампании.

                campaignStarter.AddBehavior(
                    new PersonalTreasuryBehavior());

                CheatLogger.Info(
                    "PersonalTreasuryBehavior зарегистрирован.");

                // Личный склад кампании.

                campaignStarter.AddBehavior(
                    new PersonalStashBehavior());

                CheatLogger.Info(
                    "PersonalStashBehavior зарегистрирован.");

                // Личный гарнизон кампании.

                campaignStarter.AddBehavior(
                    new PersonalGarrisonBehavior());

                CheatLogger.Info(
                    "PersonalGarrisonBehavior зарегистрирован.");

                // Личное хранилище обычных пленников.

                campaignStarter.AddBehavior(
                    new PersonalPrisonerStorageBehavior());

                CheatLogger.Info(
                    "PersonalPrisonerStorageBehavior зарегистрирован.");

                // Личный резерв кораблей.

                campaignStarter.AddBehavior(
                    new PersonalShipReserveBehavior());

                CheatLogger.Info(
                    "PersonalShipReserveBehavior зарегистрирован.");

                // Защита морали.

                campaignStarter.AddBehavior(
                    new PartyMoraleProtectionBehavior());

                CheatLogger.Info(
                    "PartyMoraleProtectionBehavior зарегистрирован.");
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
        // ЗАВЕРШЕНИЕ КАМПАНИИ
        // ==========================================

        public override void OnGameEnd(
            Game game)
        {
            try
            {
                if (_campaignActive ||
                    (game != null &&
                     game.GameType is Campaign))
                {
                    _campaignActive = false;

                    // Закрываем меню, освобождаем
                    // ресурсы интерфейса и сохраняем
                    // оставшиеся изменения настроек.

                    CrownCheatUI.Shutdown();

                    CheatLogger.Info(
                        "Кампания завершена. " +
                        "Интерфейс очищен.");
                }
            }
            finally
            {
                base.OnGameEnd(game);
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

            CheatSettings.UpdatePendingSave();

            // Дополнительная защита на случай,
            // если игровая кампания уже завершилась.

            if (!_campaignActive ||
                Campaign.Current == null)
            {
                CrownCheatUI.CancelCatalogReturn();

                if (CrownCheatUI.IsOpen)
                {
                    CrownCheatUI.Close();
                }

                return;
            }

            // Проверяем, относится ли открытое
            // меню к текущему игровому состоянию.

            if (CrownCheatUI.CloseIfContextChanged())
            {
                return;
            }

            bool isMapScreen =
                ScreenManager.TopScreen is MapScreen;

            // ======================================
            // ОТЛОЖЕННАЯ ИНИЦИАЛИЗАЦИЯ БИТВЫ
            // ======================================

            if (PatchManager.IsInitialized &&
                !PatchManager.BattleInitializationAttempted &&
                isMapScreen)
            {
                CheatLogger.Info(
                    "Campaign map reached. " +
                    "Loading battle patches.");

                PatchManager.InitializeBattlePatches();
            }

            // ======================================
            // ВОЗВРАТ ИЗ КАТАЛОГОВ
            // ======================================

            if (CrownCheatUI.UpdateCatalogReturn(
                    dt,
                    isMapScreen))
            {
                return;
            }

            // ======================================
            // УПРАВЛЕНИЕ ЧИТ-МЕНЮ
            // ======================================

            BattleMassDefeatPatch.HandleHotkey();

            if (!Input.IsKeyPressed(InputKey.F11))
                return;

            if (CrownCheatUI.IsOpen)
            {
                CrownCheatUI.Close();

                return;
            }

            if (isMapScreen ||
                Mission.Current != null)
            {
                CrownCheatUI.Open();
            }
        }
    }
}