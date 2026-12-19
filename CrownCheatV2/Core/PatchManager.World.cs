using CrownCheatV2.Logic.Patches.World;

namespace CrownCheatV2.Core
{
    internal static partial class PatchManager
    {
        private const string NoRelationLossHarmonyId =
            "CrownCheatV2.World.NoRelationLoss";

        private const string AlwaysPersuadeHarmonyId =
            "CrownCheatV2.World.AlwaysPersuade";

        private const string NoCrimeHarmonyId =
            "CrownCheatV2.World.NoCrime";

        private const string TradeExperienceHarmonyId =
            "CrownCheatV2.World.TradeExperience";

        private const string NoTradePenaltyHarmonyId =
            "CrownCheatV2.World.NoTradePenalty";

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

        public static bool IsNoCrimeAvailable
        {
            get;
            private set;
        }

        public static bool IsTradeExperienceAvailable
        {
            get;
            private set;
        }

        public static bool IsNoTradePenaltyAvailable
        {
            get;
            private set;
        }

        private static void InstallWorldPatches()
        {
            IsNoRelationLossAvailable =
                InstallGroup(
                    NoRelationLossHarmonyId,
                    NoRelationLossPatch.Install);

            IsAlwaysPersuadeAvailable =
                InstallGroup(
                    AlwaysPersuadeHarmonyId,
                    AlwaysPersuadePatch.Install);

            IsNoCrimeAvailable =
                InstallGroup(
                    NoCrimeHarmonyId,
                    NoCrimePatch.Install);

            IsTradeExperienceAvailable =
                InstallGroup(
                    TradeExperienceHarmonyId,
                    TradePatch.InstallExperience);

            IsNoTradePenaltyAvailable =
                InstallGroup(
                    NoTradePenaltyHarmonyId,
                    TradePatch.InstallNoPenalty);
        }
    }
}