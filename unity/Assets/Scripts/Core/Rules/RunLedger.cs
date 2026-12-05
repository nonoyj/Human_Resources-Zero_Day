// HR//0D -- RunLedger: the five days as ONE run, not five days in a row.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine) -> testable headlessly, and identical on every platform
//
// WHY THIS EXISTS (round v101)
//   ShiftController already knew how to close a day and start the next one. What the game did NOT have was
//   any memory of the arc: the day summary showed one day's numbers, the ending screen showed a total, and
//   nothing in between told the player that day 3 was worse than day 1 because of something they did on
//   day 2. A five-day run with no through-line is just the same day five times.
//
//   The ledger is that through-line, and it is deliberately small: one row per closed day, in order, plus
//   the three questions a player actually asks at the end --
//       1. what did I do?            (the days)
//       2. what did it cost?          (trust, at the start and now)
//       3. was I getting better?      (correct calls, day by day, so a slump is visible)
//
//   It never holds truth. Every field is something the player was already shown on the day summary.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    /// <summary>One closed day, exactly as the player saw it on that day's summary.</summary>
    public sealed class RunDay
    {
        public int Day;
        public int Approved;
        public int Rejected;
        public int WrongfulRejections;
        public int SyntheticsHired;
        public int SyntheticsCaught;
        public bool QuotaMet;
        public int TrustAtEnd;
        /// <summary>The correct calls this day: right hires plus right rejections. The only "score" the
        /// run keeps, because it is the only one the player can improve by playing better.</summary>
        public int CorrectCalls;
        /// <summary>v130.16: synthetics contained this day (they leave the run).</summary>
        public int SyntheticsContained;
        /// <summary>v130.16: real people contained this day. Counted forever, and read first by the ending.</summary>
        public int HumansContained;
        public int Decisions { get { return Approved + Rejected; } }
    }

    /// <summary>The arc's memory: every closed day, in order, plus the numbers the ending reads.</summary>
    public sealed class RunLedger
    {
        private readonly List<RunDay> _days = new List<RunDay>();

        public const int ArcLength = 5;

        public IList<RunDay> Days { get { return _days; } }
        public int Count { get { return _days.Count; } }

        /// <summary>Trust at the start of day 1. The arc's baseline, so "lost 18" means something.</summary>
        public int TrustAtStart { get; private set; }

        public RunLedger() { TrustAtStart = 100; }

        public RunLedger(int trustAtStart) { TrustAtStart = trustAtStart; }

        /// <summary>Records a closed day. Idempotent per day number: closing the same day twice does not
        /// double-count (the bootstrap can call this from two paths after a save/resume).</summary>
        public void Record(RunDay day)
        {
            if (day == null || day.Day <= 0) return;
            for (int i = 0; i < _days.Count; i++)
                if (_days[i].Day == day.Day) { _days[i] = day; return; }
            _days.Add(day);
        }

        public RunDay For(int dayNumber)
        {
            for (int i = 0; i < _days.Count; i++) if (_days[i].Day == dayNumber) return _days[i];
            return null;
        }

        public int TrustAtEnd { get { return _days.Count == 0 ? TrustAtStart : _days[_days.Count - 1].TrustAtEnd; } }
        public int TrustLost { get { return Math.Max(0, TrustAtStart - TrustAtEnd); } }
        public int Approved { get { int n = 0; foreach (var d in _days) n += d.Approved; return n; } }
        public int Rejected { get { int n = 0; foreach (var d in _days) n += d.Rejected; return n; } }
        public int Wrongful { get { int n = 0; foreach (var d in _days) n += d.WrongfulRejections; return n; } }
        public int Hired { get { int n = 0; foreach (var d in _days) n += d.SyntheticsHired; return n; } }
        public int Caught { get { int n = 0; foreach (var d in _days) n += d.SyntheticsCaught; return n; } }

        // ---- v130.16, the contain run (docs/20) ------------------------------------------------------
        /// <summary>Synthetics taken out of the run by a successful contain.</summary>
        public int Contained { get { int n = 0; foreach (var d in _days) n += d.SyntheticsContained; return n; } }
        /// <summary>Real people contained. The number the ending reads first.</summary>
        public int PeopleContained { get { int n = 0; foreach (var d in _days) n += d.HumansContained; return n; } }

        /// <summary>
        /// How much the adversary has learned. It is a RATCHET on the run, not a per-day setting: it only
        /// goes up, and it only goes up when the player wins, which is what makes winning raise the
        /// difficulty (docs/20 section 5).
        /// </summary>
        public int EvasionLevel { get { int n = Contained; return n > 3 ? 3 : n; } }

        /// <summary>The one sentence the ledger owes on a run where a person was contained.</summary>
        public string PeopleContainedLine()
        {
            if (PeopleContained == 0) return null;
            return PeopleContained == 1
                ? "ONE PERSON WAS CONTAINED. THE BADGE IN THE CORRIDOR HAS A NAME ON IT."
                : PeopleContained + " PEOPLE WERE CONTAINED. YOU PUT THEM THERE.";
        }
        public int Correct { get { int n = 0; foreach (var d in _days) n += d.CorrectCalls; return n; } }
        public int Decisions { get { int n = 0; foreach (var d in _days) n += d.Decisions; return n; } }

        /// <summary>Days where the quota was met. The arc's most legible number: 5/5 reads as a good week.</summary>
        public int QuotasMet { get { int n = 0; foreach (var d in _days) if (d.QuotaMet) n++; return n; } }

        /// <summary>
        /// The run's one-line verdict for the ending screen. Built from the ledger only, so it cannot
        /// disagree with the days the player just played.
        /// </summary>
        public string Verdict()
        {
            if (_days.Count == 0) return "NO DAYS CLOSED.";
            // v130.16: a clean run with a contained person is NOT a clean run. Checked before the best
            // verdict, because otherwise the best line would print over the worst thing the player did.
            if (PeopleContained > 0) return PeopleContainedLine();
            if (Hired == 0 && Wrongful == 0)
                return "FIVE CLEAN DAYS. NOT ONE OF THEM GOT PAST YOU.";
            if (Hired > 0 && Hired >= Caught)
                return "THEY ARE INSIDE THE BUILDING. YOU SIGNED THEM IN.";
            if (Wrongful >= 3)
                return "YOU HELD THE LINE AND PAID FOR IT IN PEOPLE.";
            if (Hired > 0)
                return "MOST OF THEM WERE PEOPLE. THE ONES THAT WERE NOT ARE WORKING LATE.";
            return "THE FILE CLOSES. THE FLOOR DOES NOT GET ANY QUIETER.";
        }

        /// <summary>
        /// Per-day correct-call counts as a compact string for the ending screen: "4 3 5 3 5".
        /// A drop is visible at a glance, which is the whole point of keeping it.
        /// </summary>
        public string CorrectByDay()
        {
            var parts = new List<string>();
            foreach (var d in _days) parts.Add(d.CorrectCalls.ToString());
            return string.Join("  ", parts.ToArray());
        }

        /// <summary>Writes the ledger into a save file so a resumed run still knows its own history.</summary>
        public void WriteTo(List<DayRecord> into)
        {
            if (into == null) return;
            into.Clear();
            foreach (var d in _days)
                into.Add(new DayRecord
                {
                    day = d.Day,
                    completed = true,
                    approved = d.Approved,
                    rejected = d.Rejected,
                    wrongfulRejections = d.WrongfulRejections,
                    syntheticsHired = d.SyntheticsHired,
                    trustAtEnd = d.TrustAtEnd
                });
        }

        /// <summary>
        /// v130.17 (the player's ask): what containing a REAL PERSON was worth, AFTER the day summary.
        /// RunDay.HumansContained is recorded at the stamp and is the run's memory; this is the run's
        /// PUNISHMENT, and it compounds, because one wrongful containment is one more reason for the staff
        /// to stop telling you anything.
        ///
        /// Three effects, all derived, so a save/resume cannot disagree with them:
        ///   TrustRuin          -6 per person, on top of the -10 already charged at the stamp
        ///   RelationshipRuin   -4 per person: the reference line answers less often (feeds ReferenceCall)
        ///   FloorPenalty       -1 per person (so one person is -3): the room is worse than corruption says
        /// </summary>
        public const int TrustRuinEach = 6;
        public const int RelationshipRuinEach = 4;
        public const int FloorPenaltyEach = 1;

        public int TrustRuin { get { return PeopleContained * TrustRuinEach; } }
        public int RelationshipRuin { get { return PeopleContained * RelationshipRuinEach; } }
        public int FloorPenalty { get { return PeopleContained * FloorPenaltyEach; } }

        /// <summary>The one sentence that explains the whole cost, for the day summary and the ending.</summary>
        public string RuinLine()
        {
            if (PeopleContained == 0) return null;
            return PeopleContained == 1
                ? "ONE PERSON WAS CONTAINED. TRUST -" + TrustRuin + ", REFERENCES -" + RelationshipRuin +
                  ", THE FLOOR -" + FloorPenalty + "."
                : PeopleContained + " PEOPLE WERE CONTAINED. TRUST -" + TrustRuin + ", REFERENCES -" +
                  RelationshipRuin + ", THE FLOOR -" + FloorPenalty + ".";
        }

        /// <summary>Rebuilds the ledger from a save. Correct-call counts are recomputed from what was
        /// recorded -- they are a function of the day's outcome, never stored separately, so they cannot
        /// drift from the numbers the player saw.</summary>
        public static RunLedger FromSave(List<DayRecord> records, int decisionsPerDayKnown)
        {
            var ledger = new RunLedger();
            if (records == null) return ledger;
            foreach (var r in records)
            {
                if (r == null || !r.completed || r.day <= 0) continue;
                ledger.Record(new RunDay
                {
                    Day = r.day,
                    Approved = r.approved,
                    Rejected = r.rejected,
                    WrongfulRejections = r.wrongfulRejections,
                    SyntheticsHired = r.syntheticsHired,
                    QuotaMet = r.approved >= 3,
                    TrustAtEnd = r.trustAtEnd,
                    CorrectCalls = Math.Max(0, (r.approved + r.rejected) - r.wrongfulRejections - r.syntheticsHired)
                });
            }
            return ledger;
        }

        // ---- THE DAY SUMMARY'S TRANSITION (v119.7, P5's last animation-feel item) ----------------------
        //
        // The day summary is an END-OF-DAY MOMENT, not a block that is simply there. The card list is built
        // from the closed day and its receipts; this pure timeline gives every card a full 2.0 seconds, including
        // eased fade-in, reading hold, and fade-out before the next one. Its length is data-driven, so an added
        // receipt does not disappear behind a hard-coded beat count and the player never has to press Continue.
        //
        // The arithmetic lives HERE, in Core, for one reason: the HUD must not own a timeline. A view that
        // decides when the next card appears is a view that can disagree with the copy. The rule is headless
        // and tested for all phases, boundaries, opacity range, and final automatic completion.
        public const float SummaryFadeSeconds = 0.35f;
        public const float SummaryHoldSeconds = 1.30f;
        public const float SummaryLineSeconds = SummaryFadeSeconds * 2f + SummaryHoldSeconds;

        /// <summary>Which summary card is active. Each card fades out before the next one starts.</summary>
        public static int SummaryLineIndex(float elapsed, int lineCount)
        {
            if (lineCount <= 0 || elapsed < 0f) return 0;
            int index = (int)(elapsed / SummaryLineSeconds);
            return index >= lineCount ? lineCount : index;
        }

        /// <summary>0..1 opacity for the active card, with eased fade-in and fade-out.</summary>
        public static float SummaryLineAlpha(float elapsed, int lineCount)
        {
            int index = SummaryLineIndex(elapsed, lineCount);
            if (lineCount <= 0 || index >= lineCount) return 0f;
            float within = elapsed - index * SummaryLineSeconds;
            if (within < 0f) return 0f;
            if (within < SummaryFadeSeconds) return Smooth01(within / SummaryFadeSeconds);
            within -= SummaryFadeSeconds;
            if (within < SummaryHoldSeconds) return 1f;
            within -= SummaryHoldSeconds;
            return 1f - Smooth01(within / SummaryFadeSeconds);
        }

        /// <summary>The complete run of cards, including their final fade-out.</summary>
        public static float SummaryDuration(int lineCount)
        {
            return Math.Max(0, lineCount) * SummaryLineSeconds;
        }

        /// <summary>True once every summary card has faded away and the day may advance automatically.</summary>
        public static bool SummaryReady(float elapsed, int lineCount)
        {
            return lineCount <= 0 || elapsed >= SummaryDuration(lineCount);
        }

        private static float Smooth01(float value)
        {
            float t = value < 0f ? 0f : (value > 1f ? 1f : value);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The day summary's arc line: where this day sits in the run, and whether the run is heading
        /// somewhere. One line, because the summary already has numbers on it.
        /// </summary>
        public string ArcLine(int justClosedDay)
        {
            int i = justClosedDay <= 0 ? _days.Count : justClosedDay;
            string of = "DAY " + Math.Max(1, Math.Min(ArcLength, i)) + " OF " + ArcLength;
            if (i >= ArcLength) return of + "  THE LAST ONE.";
            if (TrustLost >= 30) return of + "  TRUST IS GOING.";
            if (Hired > 0) return of + "  SOMETHING YOU PASSED THROUGH IS STILL HERE.";
            if (i == 1) return of + "  FOUR SHIFTS TO GO.";
            return of + "  " + (ArcLength - i) + " SHIFTS TO GO.";
        }
    }
}
