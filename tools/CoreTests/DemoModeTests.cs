using System;
using System.Collections.Generic;
using System.Text;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Tests
{
    public static class DemoModeTests
    {
        private static readonly string[] ExpectedDays =
        {
            "HHAAAAHBBHBBBAB",
            "HAHAAHBHHHHAAAB",
            "HBABBHHAAAHHBBA",
            "BABHAAABHBABAAB",
            "AAHAHBBAAHABAHH"
        };

        public static IEnumerable<string> RunAll()
        {
            yield return SeedPolicyKeepsProductionSeed();
            yield return SeedPolicyUsesDemoSeedOnlyWhenEnabled();
            yield return NewRunIntroResetPreservesPlayerProfile();
            yield return DemoSeedMatchesDocumentedApplicantOrder();
        }

        private static string SeedPolicyKeepsProductionSeed()
        {
            Equal(73421, RunStartPolicy.SeedForNewRun(73421, false), "production seed changed");
#if HR0D_DEMO_MODE
            True(RunStartPolicy.DemoModeEnabledByDefault,
                 "HR0D_DEMO_MODE must enable the deterministic demo default");
#else
            True(!RunStartPolicy.DemoModeEnabledByDefault,
                 "the build without HR0D_DEMO_MODE must not enable deterministic demo mode");
#endif
            return "PASS  DEMO_production_seed_path_unchanged";
        }

        private static string SeedPolicyUsesDemoSeedOnlyWhenEnabled()
        {
            Equal(RunStartPolicy.DemoSeed, RunStartPolicy.SeedForNewRun(73421, true), "demo seed");
            return "PASS  DEMO_opt_in_seed_is_182001";
        }

        private static string NewRunIntroResetPreservesPlayerProfile()
        {
            var profile = new PlayerProfile
            {
                introSeen = true,
                consentDecided = true,
                consentGranted = false,
                consentVersion = 7,
                bedVolume = 0.37f,
                sfxVolume = 0.62f,
                muted = true,
                tutorialDone = true
            };

            RunStartPolicy.ResetIntroForNewRun(profile);

            True(!profile.introSeen, "new run kept the old intro-seen flag");
            True(profile.consentDecided && !profile.consentGranted && profile.consentVersion == 7,
                 "new run changed the player's consent decision");
            True(Math.Abs(profile.bedVolume - 0.37f) < 0.0001f &&
                 Math.Abs(profile.sfxVolume - 0.62f) < 0.0001f && profile.muted,
                 "new run changed audio settings");
            True(profile.tutorialDone, "new run reset tutorial completion");
            return "PASS  DEMO_new_run_replays_intro_without_resetting_profile_choices";
        }

        private static string DemoSeedMatchesDocumentedApplicantOrder()
        {
            var generator = new RunGenerator(RunStartPolicy.DemoSeed);
            for (int day = 1; day <= ExpectedDays.Length; day++)
            {
                var roster = generator.GenerateDay(day);
                Equal(15, roster.Count, "day " + day + " applicant count");
                var actual = new StringBuilder(roster.Count);
                int ai = 0, bait = 0, humans = 0;
                foreach (var applicant in roster)
                {
                    if (applicant.IsSynthetic) { actual.Append('A'); ai++; }
                    else if (applicant.Truth == GroundTruth.HumanBait) { actual.Append('B'); bait++; }
                    else { actual.Append('H'); humans++; }
                }

                string expected = ExpectedDays[day - 1];
                Equal(expected, actual.ToString(), "day " + day + " deterministic order");
                Equal(15, ai + bait + humans, "day " + day + " composition sum");
            }
            return "PASS  DEMO_seed_182001_matches_documented_order";
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception(message + ": expected '" + expected + "', got '" + actual + "'");
        }
    }
}
