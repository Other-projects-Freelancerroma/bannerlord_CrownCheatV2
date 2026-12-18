using CrownCheatV2.Logic.Patches.Naval;

namespace CrownCheatV2.Core
{
    internal static partial class PatchManager
    {
        private const string NavalShipInvulnerabilityHarmonyId =
            "CrownCheatV2.Naval.ShipInvulnerability";

        private const string NavalAllUpgradePiecesHarmonyId =
            "CrownCheatV2.Naval.AllUpgradePieces";

        public static bool IsNavalShipInvulnerabilityAvailable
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
            IsNavalShipInvulnerabilityAvailable =
                InstallGroup(
                    NavalShipInvulnerabilityHarmonyId,
                    NavalShipInvulnerabilityPatch.Install);

            IsNavalAllUpgradePiecesAvailable =
                InstallGroup(
                    NavalAllUpgradePiecesHarmonyId,
                    NavalAllUpgradePiecesPatch.Install);
        }
    }
}