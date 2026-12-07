// HR//0D -- seeded anti-speed-run baseline (pacing-plan step 4).
// Test-only simulation: keep player-facing rules unchanged until this comparison exposes their current incentives.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class PacingTests
    {
        private const int SeedCount = 1000;
        private const uint RandomStreamSalt = 0xA511E9B3u;
        private const uint VisibleRandomStreamSalt = 0x6D2B79F5u;
        private static readonly string[] ApplicantHotspots =
        {
            "seam", "mirror", "ear", "glasses_merge", "skin_band", "hands",
            "straight_badge", "shadow", EvidenceMap.NoBlinkArtifact
        };

        private sealed class RunScore
        {
            public RunOutcome Outcome;
            public int Decisions;
            public int Correct;
            public int FinalTrust;
            public int ApplicantsWithEvidence;
            public readonly List<bool> CorrectByDecision = new List<bool>();
        }

        public static IEnumerable<string> RunAll()
        {
            yield return RandomStampingLosesToReadingOnEverySeed();
            yield return VisibleHotspotPolicyVsRandomStamping();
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

        /// <summary>
        /// A second, deliberately narrower measurement. The policy only sees ObservationResult objects returned
        /// by DeskSession.Inspect for the applicant-stage hotspots routed by DeskBootstrap.OnHotspot. It does not
        /// enumerate generated tells or open inactive document/tool surfaces. It exhaustively inspects every live
        /// hotspot (an optimistic upper bound on player attention) and submits through DeskSession.Stamp.
        /// This comparison is diagnostic: do not require the observation-limited policy to beat random on every
        /// seed; that would conceal how often the visible hotspot route actually supplies useful evidence.
        /// </summary>
        private static string VisibleHotspotPolicyVsRandomStamping()
        {
            int readerCorrect = 0, readerDecisions = 0;
            int randomCorrect = 0, randomDecisions = 0;
            int readerSurvivals = 0, randomSurvivals = 0;
            int applicantsWithEvidence = 0, readerWins = 0, randomWins = 0, ties = 0;

            for (int seed = 1; seed <= SeedCount; seed++)
            {
                var reader = PlayVisibleHotspots(seed);
                var random = PlayBlindDeskSession(seed);
                True(reader.Decisions > 0 && random.Decisions > 0,
                     "seed " + seed + ": a policy made no desk decisions");

                int matchedPrefix = Math.Min(reader.CorrectByDecision.Count, random.CorrectByDecision.Count);
                True(matchedPrefix > 0, "seed " + seed + ": no shared applicant prefix to compare");
                int readerPrefixCorrect = 0, randomPrefixCorrect = 0;
                for (int i = 0; i < matchedPrefix; i++)
                {
                    if (reader.CorrectByDecision[i]) readerPrefixCorrect++;
                    if (random.CorrectByDecision[i]) randomPrefixCorrect++;
                }
                if (readerPrefixCorrect > randomPrefixCorrect) readerWins++;
                else if (randomPrefixCorrect > readerPrefixCorrect) randomWins++;
                else ties++;

                readerCorrect += reader.Correct;
                readerDecisions += reader.Decisions;
                randomCorrect += random.Correct;
                randomDecisions += random.Decisions;
                applicantsWithEvidence += reader.ApplicantsWithEvidence;
                if (reader.Outcome == RunOutcome.Survived) readerSurvivals++;
                if (random.Outcome == RunOutcome.Survived) randomSurvivals++;
            }

            True(readerWins + randomWins + ties == SeedCount,
                 "matched-prefix comparison did not account for every seed");
            return "PASS  visible-hotspot investigation comparison (measurement only): evidence policy " +
                   readerCorrect + "/" + readerDecisions + " correct before run end; random stamper " +
                   randomCorrect + "/" + randomDecisions + " correct; visible evidence found for " +
                   applicantsWithEvidence + " applicants; matched-prefix seeds: evidence policy better " +
                   readerWins + ", random better " + randomWins + ", tied " + ties +
                   "; survivals: evidence policy " + readerSurvivals + "/" + SeedCount +
                   ", random " + randomSurvivals + "/" + SeedCount;
        }

        private static RunScore PlayVisibleHotspots(int seed)
        {
            var session = new HRZeroDay.Game.Interaction.DeskSession(seed);
            var score = new RunScore();
            int guard = 0;

            while (!session.Finished && guard++ < 100)
            {
                var observedTellIds = new List<string>();
                foreach (string artifact in ApplicantHotspots)
                {
                    // no_blink is not catalog evidence, but the real hotspot requires six seconds of looking.
                    if (artifact == EvidenceMap.NoBlinkArtifact)
                        session.Tick(EvidenceMap.NoBlinkObserveSeconds, ClockState.Running);

                    var observation = session.Inspect(artifact);
                    True(observation != null, "seed " + seed + ": hotspot returned no observation: " + artifact);
                    if (observation.IsEvidence && !string.IsNullOrEmpty(observation.TellId))
                        observedTellIds.Add(observation.TellId);
                }

                Decision decision = Decision.Approve;
                EvidenceCategory? reason = null;
                if (observedTellIds.Count > 0)
                {
                    decision = Decision.Reject;
                    reason = TellCatalog.Get(observedTellIds[0]).Category;
                    score.ApplicantsWithEvidence++;
                }

                var result = session.Stamp(decision, reason, 0);
                True(result != null, "seed " + seed + ": visible policy could not submit its verdict");
                Record(score, result.IsCorrect);
                AdvanceDeskSession(session);
            }

            True(session.Finished, "seed " + seed + ": visible-policy run did not finish within guard");
            score.Outcome = session.Shift.Outcome;
            score.FinalTrust = session.Trust;
            return score;
        }

        private static RunScore PlayBlindDeskSession(int seed)
        {
            var session = new HRZeroDay.Game.Interaction.DeskSession(seed);
            var score = new RunScore();
            uint randomState = unchecked((uint)seed) ^ VisibleRandomStreamSalt;
            if (randomState == 0u) randomState = 0x9E3779B9u;
            int guard = 0;

            while (!session.Finished && guard++ < 100)
            {
                // xorshift32 gives the blind baseline a stable action stream across .NET/Mono.
                randomState ^= randomState << 13;
                randomState ^= randomState >> 17;
                randomState ^= randomState << 5;
                Decision decision = (randomState & 1u) == 0u ? Decision.Approve : Decision.Reject;
                var result = session.Stamp(decision, null, 0);
                True(result != null, "seed " + seed + ": random desk policy could not submit its verdict");
                Record(score, result.IsCorrect);
                AdvanceDeskSession(session);
            }

            True(session.Finished, "seed " + seed + ": random-policy run did not finish within guard");
            score.Outcome = session.Shift.Outcome;
            score.FinalTrust = session.Trust;
            return score;
        }

        private static void Record(RunScore score, bool correct)
        {
            score.Decisions++;
            if (correct) score.Correct++;
            score.CorrectByDecision.Add(correct);
        }

        private static void AdvanceDeskSession(HRZeroDay.Game.Interaction.DeskSession session)
        {
            if (session.Finished) return;
            if (session.DayFinished) session.CloseDay();
            if (!session.Finished) session.BeginCurrent();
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
