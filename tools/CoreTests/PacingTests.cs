// HR//0D -- seeded anti-speed-run baseline (pacing-plan step 4).
// Test-only simulation: keep player-facing rules unchanged until this comparison exposes their current incentives.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    internal static class PacingTests
    {
        private const int SeedCount = 1000;
        private const uint RandomStreamSalt = 0xA511E9B3u;

        private sealed class RunScore
        {
            public RunOutcome Outcome;
            public int Decisions;
            public int Correct;
            public int FinalTrust;
        }

        public static IEnumerable<string> RunAll()
        {
            yield return RandomStampingLosesToReadingOnEverySeed();
        }

        /// <summary>
        /// Compare two policies on each exact same generated run. The reader sees every tell and uses only that
        /// evidence: any tell means reject (including a human-bait tell); no tell means approve. It never reads
        /// Truth or Archetype. The baseline chooses APPROVE/REJECT from a separate deterministic random stream,
        /// opens nothing and makes no reason claim. Both policies submit through the production state machine.
        /// </summary>
        private static string RandomStampingLosesToReadingOnEverySeed()
        {
            int readerCorrect = 0;
            int randomCorrect = 0;
            int randomDefeats = 0;
            int randomSurvivals = 0;

            for (int seed = 1; seed <= SeedCount; seed++)
            {
                var reader = Play(seed, readEvidence: true);
                var random = Play(seed, readEvidence: false);

                True(reader.Decisions == 75,
                     "seed " + seed + ": evidence reader made " + reader.Decisions + " decisions, expected all 75");
                True(reader.Correct == reader.Decisions,
                     "seed " + seed + ": evidence reader missed " + (reader.Decisions - reader.Correct) +
                     " decisions despite using all generated tells");
                True(reader.Outcome == RunOutcome.Survived,
                     "seed " + seed + ": evidence reader ended " + reader.Outcome + " with trust " + reader.FinalTrust);

                True(random.Correct < reader.Correct,
                     "seed " + seed + ": random stamping tied or beat the evidence reader (" +
                     random.Correct + "/" + random.Decisions + " vs " + reader.Correct + "/" + reader.Decisions + ")");

                readerCorrect += reader.Correct;
                randomCorrect += random.Correct;
                if (random.Outcome == RunOutcome.Survived) randomSurvivals++;
                else randomDefeats++;
            }

            True(readerCorrect == SeedCount * 75,
                 "the reader aggregate was " + readerCorrect + ", expected " + (SeedCount * 75));
            return "PASS  seeded investigation baseline: evidence reader " + readerCorrect + "/" +
                   (SeedCount * 75) + " correct; random stamper " + randomCorrect + " correct before run end; " +
                   randomDefeats + " random runs defeated and " + randomSurvivals +
                   " survived; random was worse on every matched seed";
        }

        private static RunScore Play(int seed, bool readEvidence)
        {
            var shift = new ShiftController(seed);
            var score = new RunScore();
            uint randomState = unchecked((uint)seed) ^ RandomStreamSalt;
            if (randomState == 0u) randomState = 0x9E3779B9u;
            int guard = 0;

            while (!shift.RunFinished && guard++ < 40)
            {
                while (!shift.DayFinished && !shift.RunFinished)
                {
                    var applicant = shift.Current;
                    True(applicant != null, "seed " + seed + ": no current applicant before day end");
                    var input = new DecisionInput { Applicant = applicant };

                    if (readEvidence)
                    {
                        input.TellsInspected.AddRange(applicant.tellsPresent);
                        if (applicant.tellsPresent.Count == 0)
                        {
                            input.Decision = Decision.Approve;
                        }
                        else
                        {
                            input.Decision = Decision.Reject;
                            input.Reason = TellCatalog.Get(applicant.tellsPresent[0]).Category;
                        }
                    }
                    else
                    {
                        // xorshift32 keeps the baseline stream stable across .NET/Mono implementations.
                        randomState ^= randomState << 13;
                        randomState ^= randomState >> 17;
                        randomState ^= randomState << 5;
                        input.Decision = (randomState & 1u) == 0u ? Decision.Approve : Decision.Reject;
                        // No inspected evidence and no asserted reason: this bot makes a blind verdict only.
                    }

                    var result = shift.Submit(input);
                    score.Decisions++;
                    if (result.IsCorrect) score.Correct++;
                }

                if (!shift.RunFinished) shift.EndDay();
            }

            True(guard < 40, "seed " + seed + ": simulation exceeded the run guard");
            score.Outcome = shift.Outcome;
            score.FinalTrust = shift.Trust;
            return score;
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}
