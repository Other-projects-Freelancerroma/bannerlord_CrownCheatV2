using CrownCheatV2.Logic.Patches.World;

namespace CrownCheatV2.Core
{
    internal static partial class PatchManager
    {
        private const string MapTeleportHarmonyId =
            "CrownCheatV2.World.MapTeleport";

        private const string NoRelationLossHarmonyId =
            "CrownCheatV2.World.NoRelationLoss";

        private const string AlwaysPersuadeHarmonyId =
            "CrownCheatV2.World.AlwaysPersuade";

        private const string AlwaysAcceptBarterHarmonyId =
            "CrownCheatV2.World.AlwaysAcceptBarter";

        private const string NoCrimeHarmonyId =
            "CrownCheatV2.World.NoCrime";

        private const string NoTradePenaltyHarmonyId =
            "CrownCheatV2.World.NoTradePenalty";

        private const string WandererInformationHarmonyId =
            "CrownCheatV2.World.WandererInformation";

        public static bool IsMapTeleportAvailable
        {
            get;
            private set;
        }

        public static bool IsNoRelationLossAvailable
        {
            get;
            private set;
        }

        public static bool IsAlwaysPersuadeAvailable
        {
            get;
            private set;
        }

        public static bool IsAlwaysAcceptBarterAvailable
        {
            get;
            private set;
        }

        public static bool IsNoCrimeAvailable
        {
            get;
            private set;
        }

        public static bool IsNoTradePenaltyAvailable
        {
            get;
            private set;
        }

        public static bool IsWandererInformationAvailable
        {
            get;
            private set;
        }

        private static void InstallWorldPatches()
        {
            IsMapTeleportAvailable =
                InstallGroup(
                    MapTeleportHarmonyId,
                    MapTeleportPatch.Install);

            IsNoRelationLossAvailable =
                InstallGroup(
                    NoRelationLossHarmonyId,
                    NoRelationLossPatch.Install);

            IsAlwaysPersuadeAvailable =
                InstallGroup(
                    AlwaysPersuadeHarmonyId,
                    AlwaysPersuadePatch.Install);

            IsAlwaysAcceptBarterAvailable =
                InstallGroup(
                    AlwaysAcceptBarterHarmonyId,
                    AlwaysAcceptBarterPatch.Install);

            IsNoCrimeAvailable =
                InstallGroup(
                    NoCrimeHarmonyId,
                    NoCrimePatch.Install);

            IsNoTradePenaltyAvailable =
                InstallGroup(
                    NoTradePenaltyHarmonyId,
                    TradePatch.InstallNoPenalty);
        }

        // ==========================================
        // ОТЛОЖЕННАЯ ИНИЦИАЛИЗАЦИЯ ЭНЦИКЛОПЕДИИ
        // ==========================================

        private static void InstallWandererInformationPatch()
        {
            IsWandererInformationAvailable =
                InstallGroup(
                    WandererInformationHarmonyId,
                    WandererInformationPatch.Install);
        }
    }
}