using System;

namespace HRZeroDay.Core.Rules
{
    /// <summary>Pure timing policy for the front-door window's day/dusk/night appearance.</summary>
    public static class MenuAppearanceRules
    {
        public const long RerollAfterTicks = TimeSpan.TicksPerMinute * 10L;

        /// <summary>True once either the game was inactive or the menu was closed for ten full minutes.</summary>
        public static bool ShouldReroll(long nowUtcTicks, long lastMenuClosedUtcTicks,
                                        long lastAppInactiveUtcTicks)
        {
            return HasElapsed(nowUtcTicks, lastMenuClosedUtcTicks) ||
                   HasElapsed(nowUtcTicks, lastAppInactiveUtcTicks);
        }

        /// <summary>App pause/quit return checks only the app-inactive interval, not time spent in the menu.</summary>
        public static bool AppWasInactiveLongEnough(long nowUtcTicks, long lastAppInactiveUtcTicks)
        {
            return HasElapsed(nowUtcTicks, lastAppInactiveUtcTicks);
        }

        private static bool HasElapsed(long now, long then)
        {
            return then > 0 && now >= then && now - then >= RerollAfterTicks;
        }
    }
}
