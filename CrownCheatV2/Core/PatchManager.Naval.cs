using CrownCheatV2.Logic.Patches.Naval;

namespace CrownCheatV2.Core
{
    internal static partial class PatchManager
    {
        private const string NavalCampaignShipInvulnerabilityHarmonyId =
            "CrownCheatV2.Naval.CampaignShipInvulnerability";

        private const string NavalShipInvulnerabilityHarmonyId =
            "CrownCheatV2.Naval.ShipInvulnerability";

        private const string NavalShipRamOneHitHarmonyId =
            "CrownCheatV2.Naval.ShipRamOneHit";

        private const string NavalShipWeaponOneHitHarmonyId =
            "CrownCheatV2.Naval.ShipWeaponOneHit";

        private const string NavalShipWeaponReloadHarmonyId =
            "CrownCheatV2.Naval.ShipWeaponReload";

        private const string NavalShipPropulsionHarmonyId =
            "CrownCheatV2.Naval.ShipPropulsion";

        private const string NavalShipManeuverabilityHarmonyId =
            "CrownCheatV2.Naval.ShipManeuverability";

        private const string NavalShipSailHandlingHarmonyId =
            "CrownCheatV2.Naval.ShipSailHandling";

        private const string NavalAllUpgradePiecesHarmonyId =
            "CrownCheatV2.Naval.AllUpgradePieces";

        // ==========================================
        // ДОСТУПНОСТЬ МОРСКИХ ЧИТОВ
        // ==========================================

        public static bool IsNavalCampaignShipInvulnerabilityAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalShipInvulnerabilityAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalShipRamOneHitAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalShipWeaponOneHitAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalShipWeaponReloadAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalShipPropulsionAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalShipManeuverabilityAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalShipSailHandlingAvailable
        {
            get;
            private set;
        }

        public static bool IsNavalAllUpgradePiecesAvailable
        {
            get;
            private set;
        }

        // ==========================================
        // РЕГИСТРАЦИЯ МОРСКИХ ЧИТОВ
        // ==========================================

        private static void InstallNavalPatches()
        {
            IsNavalCampaignShipInvulnerabilityAvailable =
                InstallGroup(
                    NavalCampaignShipInvulnerabilityHarmonyId,
                    NavalCampaignShipInvulnerabilityPatch.Install);

            IsNavalShipInvulnerabilityAvailable =
                InstallGroup(
                    NavalShipInvulnerabilityHarmonyId,
                    NavalShipInvulnerabilityPatch.Install);

            IsNavalShipRamOneHitAvailable =
                InstallGroup(
                    NavalShipRamOneHitHarmonyId,
                    NavalShipRamOneHitPatch.Install);

            IsNavalShipWeaponOneHitAvailable =
                InstallGroup(
                    NavalShipWeaponOneHitHarmonyId,
                    NavalShipWeaponOneHitPatch.Install);

            IsNavalShipWeaponReloadAvailable =
                InstallGroup(
                    NavalShipWeaponReloadHarmonyId,
                    NavalShipWeaponReloadPatch.Install);

            IsNavalShipPropulsionAvailable =
                InstallGroup(
                    NavalShipPropulsionHarmonyId,
                    NavalShipHandlingPatch.InstallPropulsion);

            IsNavalShipManeuverabilityAvailable =
                InstallGroup(
                    NavalShipManeuverabilityHarmonyId,
                    NavalShipHandlingPatch.InstallManeuverability);

            IsNavalShipSailHandlingAvailable =
                InstallGroup(
                    NavalShipSailHandlingHarmonyId,
                    NavalShipHandlingPatch.InstallSailHandling);

            IsNavalAllUpgradePiecesAvailable =
                InstallGroup(
                    NavalAllUpgradePiecesHarmonyId,
                    NavalAllUpgradePiecesPatch.Install);
        }
    }
}