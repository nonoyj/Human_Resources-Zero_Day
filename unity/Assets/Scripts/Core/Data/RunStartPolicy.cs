// HR//0D -- policies applied only when a run starts; resume keeps the saved run intact.
// Assembly: HRZeroDay.Core (pure C#, no UnityEngine)
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Data
{
    public static class RunStartPolicy
    {
        public const int DemoSeed = 182001;

#if HR0D_DEMO_MODE
        public const bool DemoModeEnabledByDefault = true;
#else
        public const bool DemoModeEnabledByDefault = false;
#endif

        /// <summary>Demo determinism is opt-in; the production/configured seed path remains unchanged.</summary>
        public static int SeedForNewRun(int configuredSeed, bool deterministicDemoMode)
        {
            return deterministicDemoMode ? DemoSeed : configuredSeed;
        }

        /// <summary>A new run replays its intro, while this profile's consent/audio/tutorial choices remain intact.</summary>
        public static void ResetIntroForNewRun(PlayerProfile profile)
        {
            if (profile != null) profile.introSeen = false;
        }
    }
}
