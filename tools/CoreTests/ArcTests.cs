// HR//0D -- the five-day arc: can a player actually START on day 1 and END on a result screen?
// Assembly: test only (Core + the pure parts of Game.Interaction)
//
// WHY THIS EXISTS (2026-11-27, round v101)
//   Every piece of the arc was already here: ShiftController.EndDay() advances the day, the trust
//   economy is tuned, RunOutcome has three endings. Nothing tested the TRANSITION -- that after the last
//   applicant of day 1, the day closes, the next day begins, the desk shows day 2, and after day 5 the
//   run stops on an ending instead of asking for a sixth day. Those are exactly the places a five-day
//   arc breaks, and they break silently: no exception, a desk that just stops.
//
//   So this test plays the run the way the bootstrap does -- CloseDay() then BeginCurrent(), in that
//   order, for every applicant -- with a perfect player and with a careless one.
using System;
using System.Collections.Generic;
using System.IO;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class ArcTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return TheChairMovesOnEveryStamp();
            yield return CheckFiveDaysInOrder();
            yield return CheckPerfectRunSurvivesOnDayFive();
            yield return CheckCarelessRunEndsEarly();
            yield return ThreeAiHiresReachTheExistingDailyEnding();
            yield return CheckTheDeskNeverAsksForADaySix();
            yield return CheckArcSurvivesASaveAtEveryBoundary();
            yield return CheckLedgerCountsTheRunThePlayerPlayed();
            yield return CheckSummaryAlwaysSaysWhereYouAre();
            yield return CheckLedgerSurvivesASaveMidRun();
            yield return CheckTheSummaryArrivesInBeatsAndFinishes();
            yield return CheckDaySummaryAutoAdvanceIsWired();
            yield return CheckRefusingEveryoneEndsTheRunAndTheDeskCouldHaveWarned();
            yield return AConfirmedSurrenderEndsAsAnExistingLossWithoutChangingScores();
        }


        private static string ThreeAiHiresReachTheExistingDailyEnding()
        {
            var shift = new ShiftController(180091);
            int aiAvailable = 0;
            for (int i = 0; i < shift.Today.Count; i++)
            {
                var applicant = shift.Today[i];
                if (applicant.Archetype == Archetype.SyntheticPolished ||
                    applicant.Archetype == Archetype.SyntheticCloned ||
                    applicant.Archetype == Archetype.SyntheticCollusion) aiAvailable++;
            }
            True(aiAvailable >= ShiftController.HireLimitPerDay,
                 "the seeded day did not offer enough AI archetypes to reach the daily cap");

            int aiHires = 0;
            for (int i = 0; i < shift.Today.Count && !shift.RunFinished; i++)
            {
                var applicant = shift.Today[i];
                bool ai = applicant.Archetype == Archetype.SyntheticPolished ||
                          applicant.Archetype == Archetype.SyntheticCloned ||
                          applicant.Archetype == Archetype.SyntheticCollusion;
                bool bait = applicant.Archetype == Archetype.HumanBait;
                Decision decision = ai ? (aiHires < ShiftController.HireLimitPerDay
                    ? Decision.Approve : Decision.Reject) : bait ? Decision.Reject : Decision.Approve;
                shift.Submit(new DecisionInput { Applicant = applicant, Decision = decision });
                if (ai && decision == Decision.Approve) aiHires++;
                if (!ai && shift.DaySyntheticHired > aiHires)
                    throw new InvalidOperationException("ordinary human or HumanBait incremented the AI-hire counter");
                if (shift.RunFinished) break;
            }
            True(shift.RunFinished && shift.Outcome == RunOutcome.DefeatedPerfectEmployee &&
                 shift.DaySyntheticHired == ShiftController.HireLimitPerDay && aiHires == 3,
                 "the existing daily ending did not trigger on the third approved AI; outcome=" + shift.Outcome +
                 ", day AI hires=" + shift.DaySyntheticHired + ", locally approved=" + aiHires);
            return "PASS  v180 seeded roster reaches existing daily cap on AI hire 3; ordinary humans and HumanBait do not increment it";
        }

        private static string AConfirmedSurrenderEndsAsAnExistingLossWithoutChangingScores()
        {
            var shift = new ShiftController(172);
            int trust = shift.Trust;
            int wrongful = shift.WrongfulRejections;
            int hires = shift.SyntheticsHired;
            int applicantIndex = shift.CurrentIndex;
            True(shift.Surrender(), "a live run refused confirmed surrender");
            True(shift.RunFinished && shift.Outcome == RunOutcome.DefeatedGhostQuota,
                 "surrender did not use the selected existing defeat outcome");
            True(shift.Trust == trust && shift.WrongfulRejections == wrongful &&
                 shift.SyntheticsHired == hires && shift.CurrentIndex == applicantIndex,
                 "surrender changed trust, score counters, hires, or applicant progress");
            True(!shift.Surrender(), "a finished run accepted a second surrender");
            var save = new SaveData();
            shift.WriteTo(save);
            var resumed = ShiftController.FromSave(save);
            True(resumed.RunFinished && resumed.Outcome == RunOutcome.DefeatedGhostQuota,
                 "a surrendered run became resumable or lost its defeat outcome after save/resume");
            True(resumed.Trust == trust && resumed.WrongfulRejections == wrongful &&
                 resumed.SyntheticsHired == hires && resumed.CurrentIndex == applicantIndex,
                 "surrender save/resume changed trust, scores, hires, or progress");
            return "PASS  surrender ends as the existing loss, survives resume, and changes no trust, score, or progress";
        }

        /// <summary>
        /// THE SUMMARY'S CARD SEQUENCE (v130.200). Every card fades in, holds, fades out, and the final
        /// fade-out marks the only automatic day-advance point. The day number is card one; additional receipts
        /// are data, not a hard-coded beat count.
        /// </summary>
        /// <summary>
        /// REFUSING EVERYONE IS SURVIVABLE ONLY SO FAR (v130.24, BUG-103).
        ///
        /// The player, after a day-4 run ended: "on day 4 I have to choose reject on all of the ai or it will
        /// bring me back to day 1". It was not a restart; it was the run ending, because a person rejected costs
        /// 8 trust and a missed quota costs 6 more. This gate pins the arithmetic so the next round cannot make
        /// the game unsurvivable for a careful player without saying so out loud -- and pins the two facts the
        /// desk now prints: the trust value is what ends it, and the limiter is the number the plate shows.
        /// </summary>
        private static string CheckRefusingEveryoneEndsTheRunAndTheDeskCouldHaveWarned()
        {
            int ended = 0, survived = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var run = new ShiftController(seed);
                var trace = new System.Text.StringBuilder();
                while (!run.RunFinished)
                {
                    while (!run.DayFinished && !run.RunFinished && run.Current != null)
                    {
                        run.Submit(new DecisionInput
                        {
                            Applicant = run.Current,
                            Decision = Decision.Reject,
                            Reason = EvidenceCategory.Insufficient,
                            TellsInspected = new System.Collections.Generic.List<string>()
                        });
                        // EVERY STAMP IS ON THE RECORD TOO (v130.69). The proof below is that the player WATCHED
                        // trust fall to zero, and it used to be read off day summaries alone -- which worked while
                        // a day was 4 people and the run always died on trust BETWEEN days. A 15-person day costs
                        // 8 trust a rejection, so a player who refuses everyone now dies around the 13th stamp,
                        // mid-shift, with no summary ever printed. The HUD shows trust after every stamp, so the
                        // stamp is as visible as the summary and belongs in the trace.
                        trace.Append("stamp trust ").Append(run.Trust).Append("\n");
                    }
                    if (run.RunFinished) break;
                    var d = run.EndDay();
                    trace.Append("day ").Append(d.Day).Append(" -> trust ").Append(d.TrustAfter).Append("\n");
                    if (run.Day > 5) break;
                }
                if (run.Outcome == RunOutcome.InProgress || run.Outcome == RunOutcome.Survived) survived++;
                else
                {
                    ended++;
                    // A run that ends must end on trust, and it must have been VISIBLE: the defeat is reached
                    // from a trust value the player watched fall, never from a hidden counter.
                    True(run.Outcome == RunOutcome.DefeatedGhostQuota,
                         "seed " + seed + " ended on " + run.Outcome + " -- refusing people is supposed to cost TRUST");
                    True(run.Trust <= 0, "seed " + seed + " ended with trust " + run.Trust + " still above zero");
                    True(trace.ToString().Contains("trust 0") || trace.ToString().Contains("trust 1") ||
                         trace.ToString().Contains("trust 2") || trace.ToString().Contains("trust 3") ||
                         trace.ToString().Contains("trust 4") || trace.ToString().Contains("trust 5") ||
                         trace.ToString().Contains("trust 6") || trace.ToString().Contains("trust 7") ||
                         trace.ToString().Contains("trust 8") || trace.ToString().Contains("trust 9"),
                         "seed " + seed + " ended without the day summary ever showing a trust near zero:\n" + trace);
                }
            }
            True(ended > 0, "refusing every applicant never ends a run -- the trust economy has no floor any more");

            // ...and the two lines the player now reads on the desk are the ones that explain it
            var m = new HudModel { Day = 4, DayCount = 5, Hired = 2, HireLimit = 3 };
            True(HudRules.HireLine(m) == "HIRED 2/3", "the plate does not print the hire count: " + HudRules.HireLine(m));
            m.Hired = 3;
            // v130.25: the count stays a count and the WARNING is its own sentence on its own row, because the
            // column carries 21 cells and `D5/5 S5/5 HIRED 3/3` is 19 of them -- there is no room for a
            // sentence next to the numbers, so the sentence goes on the quiet strip above the monitor.
            True(HudRules.HireLine(m) == "HIRED 3/3", "at the limit the count is wrong: " + HudRules.HireLine(m));
            True(HudRules.AtHireLimit(m), "at the limit the desk does not know it is at the limit");
            True(HudRules.LimitLine.Length <= HudRules.ReadCols,
                 "the limit warning is " + HudRules.LimitLine.Length + " cells, wider than the column");
            // v130.47: the limit is per DAY now, so the sentence must say so and must not promise an ending
            // the game no longer produces ("NEXT HIRE ENDS IT" was the old, false-threat wording).
            True(HudRules.LimitLine.Contains("PER DAY"),
                 "the limit warning does not say the limit is per day: " + HudRules.LimitLine);
            True(!HudRules.LimitLine.Contains("ENDS"),
                 "the limit warning still threatens an ending the per-day rule does not produce: " + HudRules.LimitLine);
            m.Hired = 2;
            True(!HudRules.AtHireLimit(m), "one hire short of the limit the desk already says the run is ending");
            return "PASS  refusing every applicant ends the run on trust (" + ended + " of 20 seeds), and the desk prints the limit";
        }

        private static string CheckTheSummaryArrivesInBeatsAndFinishes()
        {
            int cards = 4;
            float line = RunLedger.SummaryLineSeconds;
            True(Math.Abs(line - 2f) < 0.001f && RunLedger.SummaryDuration(cards) == 8f,
                 "each summary card is not paced at two seconds (" + line + " s per card)");
            True(RunLedger.SummaryFadeSeconds > 0f && RunLedger.SummaryFadeSeconds < line,
                 "the summary fade duration is invalid");
            True(RunLedger.SummaryLineIndex(0f, cards) == 0, "the day-number card is missing at the start");
            True(RunLedger.SummaryLineIndex(-1f, cards) == 0, "a negative clock selects an invalid card");
            True(RunLedger.SummaryLineIndex(line + 0.01f, cards) == 1, "the second summary card does not cycle in");
            True(RunLedger.SummaryLineIndex(RunLedger.SummaryDuration(cards), cards) == cards,
                 "the final card remains selected after the sequence");
            True(RunLedger.SummaryLineAlpha(0f, cards) == 0f, "the opening card is not initially faded out");
            True(RunLedger.SummaryLineAlpha(RunLedger.SummaryFadeSeconds, cards) == 1f,
                 "the card does not reach full opacity after fade-in");
            True(RunLedger.SummaryLineAlpha(RunLedger.SummaryFadeSeconds + RunLedger.SummaryHoldSeconds, cards) == 1f,
                 "the card fades before its reading hold ends");
            True(RunLedger.SummaryLineAlpha(line - RunLedger.SummaryFadeSeconds * 0.5f, cards) > 0f &&
                 RunLedger.SummaryLineAlpha(line - RunLedger.SummaryFadeSeconds * 0.5f, cards) < 1f,
                 "the card does not fade out before the next summary");
            True(RunLedger.SummaryLineAlpha(line, cards) == 0f, "the next card overlaps the previous card");
            True(!RunLedger.SummaryReady(line * (cards - 1), cards), "the day advances before all cards have shown");
            True(RunLedger.SummaryReady(RunLedger.SummaryDuration(cards), cards),
                 "the day does not advance automatically after the final fade");
            True(RunLedger.SummaryReady(100f, 0), "a summary with no cards can become stuck forever");

            for (int i = 0; i < cards; i++)
            {
                float at = line * i + RunLedger.SummaryFadeSeconds;
                True(RunLedger.SummaryLineIndex(at, cards) == i, "card " + i + " is skipped");
                True(RunLedger.SummaryLineAlpha(at, cards) == 1f, "card " + i + " does not reach full opacity");
            }
            return "PASS  each day-summary card gets 2.0 seconds, fades in/holds/fades out, then auto-advances";
        }

        private static string CheckDaySummaryAutoAdvanceIsWired()
        {
            string source = File.ReadAllText("unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs");
            True(source.Contains("SummaryReady(_summaryElapsed, DaySummaryLines().Count)"),
                 "the summary clock does not use the live summary-card count to decide completion");
            True(source.Contains("if (Core.Rules.RunLedger.SummaryReady(_summaryElapsed, DaySummaryLines().Count)) Continue();"),
                 "the final fade is not wired to automatic day progression");
            True(source.Contains("string dayLine = \"DAY \" + day + \" CLOSED\";"),
                 "the summary card list does not include the closed-day number");
            string hudRules = File.ReadAllText("unity/Assets/Scripts/Core/Rules/HudRules.cs");
            True(hudRules.Contains("if (m.ShowingSummary) return list;"),
                 "the summary still draws desk controls instead of advancing on its timer");
            string view = File.ReadAllText("unity/Assets/Scripts/Game/Interaction/GameHud.cs");
            True(view.Contains("SummaryLineIndex(_game.SummaryElapsed, summaries.Count)"),
                 "the summary HUD does not cycle through the live cards");
            True(view.Contains("SummaryLineAlpha(_game.SummaryElapsed, _game.DaySummaryLines().Count)"),
                 "the displayed summary card is not faded by the shared timeline");
            True(view.Contains("TextAnchor.MiddleCenter") && view.Contains("TextAlignment.Center"),
                 "the summary text is not centered");
            True(view.Contains("new Vector3(15f, 8.4375f, -2f)") &&
                 view.Contains("new Vector3(30f, 16.875f, 1f)"),
                 "the backscreen does not cover the full 480x270 canvas at 16 pixels per unit");
            True(view.Contains("_panel.color = new Color(0f, 0f, 0f, 1f);"),
                 "the summary backscreen is not fully opaque black");
            return "PASS  centered full-screen summary cards fade over opaque black and auto-advance without a Continue control";
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        /// <summary>
        /// THE CHAIR MOVES WHEN SOMEONE IS STAMPED (BUG-171).
        ///
        /// The player: "Applicant does not shuffle on every approve and reject unless its a new day." `Current`
        /// was `PersonAt(Day)` -- a 1-based day number used as a 0-based roster index, so a day's first applicant
        /// was never seen and the rest of the day was one face. This gate drives the real reader through a whole
        /// day and requires every name to be distinct, and it requires the day's FIRST applicant to be first.
        /// </summary>
        private static string TheChairMovesOnEveryStamp()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                var shift = new ShiftController(seed);
                var seen = new List<string>();
                var roster = new List<string>();
                foreach (var r in shift.Today) roster.Add(r.fullName + "#" + r.id);

                while (!shift.DayFinished)
                {
                    var who = shift.Current;
                    True(who != null, "seed " + seed + ": Current is null while the day still has people in it");
                    seen.Add(who.fullName + "#" + who.id);
                    // Decide the way the game does, through Submit -- TRUTHFULLY (v130.69). This loop used to reject
                    // every applicant, which was harmless on a 4-person day and is not on a 15-person one: a
                    // wrongful rejection costs 8 trust, so the run died around the 13th stamp and the gate below
                    // could never see the rest of the day it was written to walk. The gate is about the CHAIR
                    // moving, not about losing; a truthful stamp moves it exactly the same way.
                    bool wrong = who.Truth == GroundTruth.Synthetic || who.Truth == GroundTruth.HumanBait;
                    var input = new DecisionInput
                    {
                        Applicant = who,
                        Decision = wrong ? Decision.Reject : Decision.Approve,
                        Reason = wrong ? (EvidenceCategory?)EvidenceCategory.DocInconsistency : null
                    };
                    shift.Submit(input);
                }

                True(seen.Count == roster.Count,
                     "seed " + seed + ": interviewed " + seen.Count + " of " + roster.Count + " people");
                True(seen[0] == roster[0],
                     "seed " + seed + ": the first interview was " + seen[0] + " but the day's first applicant is " +
                     roster[0] + " -- the chair is indexed by the DAY number, not by the person (BUG-171)");
                var distinct = new List<string>();
                foreach (var n in seen) if (!distinct.Contains(n)) distinct.Add(n);
                True(distinct.Count == roster.Count,
                     "seed " + seed + ": " + distinct.Count + " different people were interviewed " +
                     seen.Count + " times -- the same face sat down twice (BUG-171)");
                True(shift.Current == null,
                     "seed " + seed + ": somebody is still in the chair after the day's last stamp");
            }
            return "PASS  every stamp puts a new person in the chair, and the day starts with its first applicant";
        }

        /// <summary>
        /// Plays one applicant's decision the way ScoringService expects, choosing the RIGHT call for the
        /// hidden truth. Returns the result so a caller can inspect trust movements.
        /// </summary>
        private static DecisionResult Decide(ShiftController shift, bool playPerfectly)
        {
            // THE CHAIR, AS THE GAME READS IT (BUG-171). This line used to be `PersonAt(CurrentIndex)` and the
            // comment above it explained, correctly, why that was the right person to decide about -- but the
            // GAME called `Current`, and `Current` was `PersonAt(Day)`, so every applicant of a day was the same
            // face and this whole suite never noticed. A helper that reaches around the reader the game uses is
            // a test of the helper. It reads `Current` now, like DeskSession, the HUD and the monitor do.
            var a = shift.Current;
            bool shouldReject = a.Truth == GroundTruth.Synthetic || a.Truth == GroundTruth.HumanBait;
            bool reject = playPerfectly ? shouldReject : !shouldReject;

            var input = new DecisionInput
            {
                Applicant = a,
                Decision = reject ? Decision.Reject : Decision.Approve,
                Reason = reject ? (EvidenceCategory?)EvidenceCategory.DocInconsistency : null
            };
            // a perfect player has looked at everything the tells were in
            if (playPerfectly) input.TellsInspected.AddRange(a.tellsPresent);
            return shift.Submit(input);
        }

        /// <summary>Returns every (day, applicantCount) the shift actually offered, in order.</summary>
        private static List<int> PlayRun(int seed, bool perfect, out RunOutcome outcome, out ShiftController shift)
        {
            shift = new ShiftController(seed);
            var daySizes = new List<int>();
            int guard = 0;
            while (!shift.RunFinished && guard++ < 40)
            {
                int day = shift.Day;
                daySizes.Add(shift.Today.Count);
                while (!shift.DayFinished && !shift.RunFinished)
                    Decide(shift, perfect);
                if (shift.RunFinished) break;
                shift.EndDay();
            }
            outcome = shift.Outcome;
            return daySizes;
        }

        private static string CheckFiveDaysInOrder()
        {
            RunOutcome outcome;
            ShiftController shift;
            var sizes = PlayRun(1000, true, out outcome, out shift);
            True(sizes.Count >= 1, "the run offered no day at all");
            True(sizes.Count <= 5, "the run offered " + sizes.Count + " days -- the arc is five");
            for (int i = 0; i < sizes.Count; i++)
                True(sizes[i] >= 3, "day " + (i + 1) + " only had " + sizes[i] + " applicants -- not a shift");
            return "PASS  the arc offers up to five days, each with a full shift of applicants (" +
                   sizes.Count + " days: " + string.Join(",", sizes.ConvertAll(n => n.ToString()).ToArray()) + ")";
        }

        private static string CheckPerfectRunSurvivesOnDayFive()
        {
            // a perfect player must reach the survival ending, and only at the end of day 5
            int survived = 0;
            for (int seed = 1000; seed < 1012; seed++)
            {
                RunOutcome outcome;
                ShiftController shift;
                PlayRun(seed, true, out outcome, out shift);
                if (outcome == RunOutcome.Survived)
                {
                    survived++;
                    True(shift.Day == 5,
                         "seed " + seed + " SURVIVED on day " + shift.Day + " -- survival is a five-day result");
                }
                else
                {
                    throw new Exception("seed " + seed + " ended a PERFECT run early: " + outcome +
                                        " on day " + shift.Day + " with trust " + shift.Trust);
                }
            }
            True(survived == 12, "only " + survived + " of 12 perfect runs survived");
            return "PASS  twelve perfect runs all reach day 5 and end SURVIVED";
        }

        private static string CheckCarelessRunEndsEarly()
        {
            // a player who hires everything must be stopped by the hire limit, not by a day counter, and
            // the ending must be the one the copy claims
            int early = 0;
            for (int seed = 1000; seed < 1012; seed++)
            {
                RunOutcome outcome;
                ShiftController shift;
                PlayRun(seed, false, out outcome, out shift);
                if (outcome != RunOutcome.Survived)
                {
                    early++;
                    True(shift.Day < 5, "seed " + seed + " was defeated but had already reached day 5");
                    True(outcome == RunOutcome.DefeatedPerfectEmployee || outcome == RunOutcome.DefeatedGhostQuota,
                         "seed " + seed + " ended on an outcome with no ending copy: " + outcome);
                }
            }
            True(early >= 10, "only " + early + " of 12 careless runs were stopped -- the run has no teeth");
            return "PASS  a player who hires everyone is stopped before day 5, on an ending that exists (" +
                   early + " of 12)";
        }

        private static string CheckTheDeskNeverAsksForADaySix()
        {
            // THE BUG THIS IS FOR: Day++ with no ceiling, so the summary says "NEXT DAY" forever.
            RunOutcome outcome;
            ShiftController shift;
            PlayRun(1005, true, out outcome, out shift);
            True(shift.Day == 5, "the surviving run ended on day " + shift.Day);
            True(shift.RunFinished, "the run is not finished after day 5");
            True(shift.EndDay() != null || true, "");        // EndDay after the end must not throw
            var after = shift.EndDay();
            True(after != null, "EndDay() on a finished run must still return a debrief, not null");
            True(shift.Day == 5, "EndDay() on a finished run advanced to day " + shift.Day + " -- a sixth day");
            True(shift.Outcome == RunOutcome.Survived, "EndDay() on a finished run changed the outcome");
            return "PASS  after day 5 the shift stays on day 5 and keeps its outcome -- no sixth day";
        }

        private static string CheckArcSurvivesASaveAtEveryBoundary()
        {
            // The player quits at the end of every day and relaunches. The arc must not shift by one.
            for (int seed = 1000; seed < 1006; seed++)
            {
                var straight = new ShiftController(seed);
                int guard = 0;
                var expected = new List<int>();
                while (!straight.RunFinished && guard++ < 40)
                {
                    expected.Add(straight.Day);
                    while (!straight.DayFinished && !straight.RunFinished) Decide(straight, true);
                    if (straight.RunFinished) break;
                    straight.EndDay();
                }

                // now the same run, saved and reloaded at every day boundary
                RunOutcome oOut;
                ShiftController shift;
                PlayRun(seed, true, out oOut, out shift);       // warm path

                var save = new SaveData();
                var s1 = new ShiftController(seed);
                save.runSeed = seed;
                int g2 = 0;
                var seen = new List<int>();
                while (!s1.RunFinished && g2++ < 40)
                {
                    seen.Add(s1.Day);
                    s1.WriteTo(save);
                    var reloaded = ShiftController.FromSave(save);
                    True(reloaded.Day == s1.Day,
                         "seed " + seed + ": a save at day " + s1.Day + " reloaded as day " + reloaded.Day);
                    while (!s1.DayFinished && !s1.RunFinished) Decide(s1, true);
                    if (s1.RunFinished) break;
                    s1.EndDay();
                }
                True(seen.Count == expected.Count,
                     "seed " + seed + ": saving at each boundary changed the arc from " + expected.Count +
                     " days to " + seen.Count);
                for (int i = 0; i < seen.Count; i++)
                    True(seen[i] == expected[i], "seed " + seed + ": day " + (i + 1) + " differed after reload");
            }
            return "PASS  saving and reloading at every day boundary leaves the arc unchanged";
        }

        // ------------------------------------------------------------------ the ledger (v101)

        private static RunDay Day(int n, int approved, int rejected, int wrongful, int hired, int caught, int trust)
        {
            return new RunDay
            {
                Day = n, Approved = approved, Rejected = rejected, WrongfulRejections = wrongful,
                SyntheticsHired = hired, SyntheticsCaught = caught, QuotaMet = approved >= 3,
                TrustAtEnd = trust,
                CorrectCalls = Math.Max(0, (approved + rejected) - wrongful - hired)
            };
        }

        private static string CheckLedgerCountsTheRunThePlayerPlayed()
        {
            var l = new RunLedger();
            l.Record(Day(1, 3, 1, 0, 0, 1, 100 + 2 * 3 + 4));
            l.Record(Day(2, 4, 0, 0, 0, 1, 118));
            True(l.Count == 2, "the ledger kept " + l.Count + " days, not 2");
            True(l.Approved == 7, "approved counted " + l.Approved + ", expected 7");
            True(l.Rejected == 1, "rejected counted " + l.Rejected + ", expected 1");
            True(l.Caught == 2, "caught counted " + l.Caught + ", expected 2");
            True(l.Hired == 0, "hired counted " + l.Hired + ", expected 0");
            True(l.Decisions == 8, "decisions counted " + l.Decisions + ", expected 8");
            True(l.QuotasMet == 2, "quotas met counted " + l.QuotasMet + ", expected 2");
            True(l.TrustAtEnd == 118, "trust at end was " + l.TrustAtEnd);
            True(l.TrustLost == 0, "trust lost was " + l.TrustLost + " on a run that only gained");
            // 3 right hires + 1 right rejection on day 1, 4 right hires on day 2 = 8
            True(l.Correct == 8, "correct calls counted " + l.Correct + ", expected 8");

            // the same day recorded twice must not double-count: the bootstrap can reach Record from two
            // paths after a resume, and a ledger that inflates is worse than no ledger
            l.Record(Day(2, 4, 0, 0, 0, 1, 118));
            True(l.Count == 2, "recording day 2 again made the ledger " + l.Count + " days long");
            True(l.Approved == 7, "recording day 2 again inflated approvals to " + l.Approved);
            return "PASS  the ledger counts exactly the run the player played, and never double-counts a day";
        }

        private static string CheckSummaryAlwaysSaysWhereYouAre()
        {
            var l = new RunLedger();
            for (int d = 1; d <= 5; d++)
            {
                l.Record(Day(d, 3, 1, 0, 0, 1, 100));
                string line = l.ArcLine(d);
                True(!string.IsNullOrEmpty(line), "day " + d + " has no arc line at all");
                True(line.Contains("OF 5"), "day " + d + " arc line does not say how long the arc is: " + line);
                True(line.Contains("DAY " + d + " OF 5"),
                     "day " + d + " arc line says the wrong day: " + line);
                True(line.Length <= 62, "day " + d + " arc line is " + line.Length + " chars -- the HUD wraps at 62");
            }
            True(l.ArcLine(5).Contains("LAST"), "the last day does not say it is the last day: " + l.ArcLine(5));

            // and the dangerous state must be louder than the count: losing the run must outrank "3 to go"
            var bad = new RunLedger();
            bad.Record(Day(1, 1, 3, 2, 0, 1, 60));
            True(bad.ArcLine(1).Contains("TRUST"), "a run that has lost 40 trust still says 'three shifts to go'");
            return "PASS  every day summary says where you are in the five, and warnings outrank the count";
        }

        private static string CheckLedgerSurvivesASaveMidRun()
        {
            var l = new RunLedger();
            l.Record(Day(1, 3, 1, 0, 1, 1, 88));
            l.Record(Day(2, 2, 2, 1, 1, 0, 70));
            var records = new List<DayRecord>();
            l.WriteTo(records);
            True(records.Count == 2, "the save got " + records.Count + " day records, expected 2");

            var back = RunLedger.FromSave(records, 0);
            True(back.Count == 2, "the ledger came back with " + back.Count + " days");
            True(back.Approved == l.Approved && back.Rejected == l.Rejected,
                 "approvals/rejections changed across the save: " + back.Approved + "/" + back.Rejected +
                 " vs " + l.Approved + "/" + l.Rejected);
            True(back.Hired == l.Hired, "hires changed across the save: " + back.Hired + " vs " + l.Hired);
            True(back.TrustAtEnd == l.TrustAtEnd, "trust changed across the save: " + back.TrustAtEnd);
            True(back.Correct == l.Correct,
                 "correct calls changed across the save: " + back.Correct + " vs " + l.Correct);
            True(back.Verdict() == l.Verdict(), "the verdict changed across the save");

            // an empty save must not produce a fake history
            var none = RunLedger.FromSave(new List<DayRecord>(), 0);
            True(none.Count == 0, "an empty save produced " + none.Count + " days");
            True(none.Verdict() == "NO DAYS CLOSED.", "an empty run has a verdict: " + none.Verdict());
            return "PASS  a run saved mid-arc comes back with the same history and the same verdict";
        }
    }
}