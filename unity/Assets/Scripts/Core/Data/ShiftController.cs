// HR//0D -- ShiftController: the day loop as a pure state machine (no UnityEngine).
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine)
// The Unity layer subscribes to events and renders; it holds NO game rules.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Core.Data
{
    public sealed class DayResult
    {
        public int Day;
        public int Approved;
        public int Rejected;
        public int WrongfulRejections;
        public int SyntheticsHired;
        public int SyntheticsCaught;
        public int EmployeesFired;
        public bool QuotaMet;
        public int TrustAfter;
        public string HintLine;                 // diegetic hint, never a confession
        public string TaughtConcept;            // Field Manual entry to highlight
    }

    public sealed class ShiftController
    {
        public const int QuotaPerDay = 3;

        /// <summary>
        /// ---- THE HIRE LIMIT IS PER DAY, NOT PER RUN (v130.47, the player's own rule change).
        ///
        /// He said it plainly: "Ill change the Hired into 3 per day not for the whole game."
        ///
        /// It used to be a RUN total: `SyntheticsHired` counted hires for the whole five days, and the third
        /// one ended the run wherever it landed. That made the middle of a run a countdown the player could not
        /// see the end of -- two hires on day 1 and the remaining four days had one life between them, which is
        /// not a shift, it is a sudden-death timer. Per day it is a stated budget, restated every morning on the
        /// tube: three doors onto the archive floor per shift, and a new shift tomorrow.
        ///
        /// The two numbers are kept apart on purpose. `SyntheticsHired` still counts the RUN, because the ending
        /// and the save read it. `DaySyntheticHired` is the one this limit is measured against, and it resets
        /// when the day closes -- which is the only place a day ever ends.
        /// </summary>
        public const int HireLimitPerDay = 3;
        /// <summary>Dismissal is a costly management choice, separate from the applicant verdict economy.</summary>
        public const int FireEmployeeTrustCost = 4;

        /// <summary>The run-wide tally, kept for the ending and the save. It no longer decides defeat.</summary>
        public const int HireLimitForDefeat = HireLimitPerDay;

        private readonly Dictionary<int, List<ApplicantRecord>> _days;
        private readonly RunGenerator _generator;

        public ShiftController(int seed)
        {
            Seed = seed;
            _generator = new RunGenerator(seed, new GenerationConfig());
            _days = new Dictionary<int, List<ApplicantRecord>>();
            for (int d = 1; d <= 5; d++) _days[d] = _generator.GenerateDay(d);
            Day = 1;
            Trust = 100;
            CurrentIndex = 0;
        }

        public int Seed { get; private set; }
        public int Day { get; private set; }
        public int Trust { get; private set; }
        public int CurrentIndex { get; private set; }
        public int SyntheticsHired { get; private set; }
        public int SyntheticsCaught { get; private set; }
        public int WrongfulRejections { get; private set; }

        // ---- v130.17, the human cost (the player's ask) --------------------------------------------------
        /// <summary>Real people contained this run. Counted here so the HUD's rating can feel it.</summary>
        public int PeopleContained { get; private set; }
        /// <summary>
        /// The FLOOR penalty a wrongful containment leaves on the building's rating: 1 per person, so one
        /// person is -3 and two is -6. Deliberately small per head and permanent -- it is the difference
        /// between "you made a mistake" and "the mistake is still yours next shift".
        /// </summary>
        public int PeopleContainedPenalty { get { return PeopleContained * 3; } }
        public int CorruptionLevel
        {
            get
            {
                // v130.17: the hires rule is unchanged -- what is added is the nights the player got wrong,
                // which are a separate source of the same decay. Additive, clamped, and derived, so nothing
                // has to store a level that could drift from the thing that caused it.
                int fromHires = SyntheticsHired >= 3 ? 3 : SyntheticsHired;   // 0,1,2 (ADR-003)
                int total = fromHires + IncidentCorruption;
                return total > 3 ? 3 : total;
            }
        }
        public RunOutcome Outcome { get; private set; }
        public int DayApproved { get; private set; }
        public int DayRejected { get; private set; }
        public int DayWrongful { get; private set; }
        public int DaySyntheticHired { get; private set; }
        public int DaySyntheticCaught { get; private set; }
        public int DayEmployeesFired { get; private set; }
        public int EmployeesFired { get; private set; }
        private readonly List<string> _hiredEmployeeIds = new List<string>();
        public IList<string> HiredEmployeeIds { get { return _hiredEmployeeIds.AsReadOnly(); } }


        // Separate skill-to-access chain. It never changes ScoringService verdicts or trust prices.
        public bool CriticalGapDataAccessHireSeen { get; private set; }
        public bool GrantDatabaseAccessBreachSeen { get; private set; }
        public bool DataExfilTriggerPending { get; private set; }
        public bool DataExfilTriggerUsed { get; private set; }

        public IList<ApplicantRecord> Today { get { return _days[Day]; } }

        /// <summary>
        /// The person in the chair, or null once the day is over.
        ///
        /// v130.4, BUG-038: this used to be `_days[Day][CurrentIndex]` with no guard. The moment the last
        /// applicant of a day is stamped, CurrentIndex == Count, and every UI that reads Current during the
        /// debrief / day summary / ending throws ArgumentOutOfRangeException -- once per frame, 486 of them
        /// on the player's screen. "There is nobody in the chair" is a state the game spends real time in,
        /// so it has to be representable. Every caller already checks for null (GameHudObjects, MonitorScreen,
        /// LetterView, DeskBootstrap); the reader was the only thing that disagreed with them.
        /// </summary>
        /// <summary>
        /// ---- BUG-171: THE CHAIR WAS INDEXED BY THE DAY NUMBER -------------------------------------------
        ///
        /// The player, v130.45: "Applicant does not shuffle on every approve and reject unless its a new day."
        ///
        /// One word. This line read `PersonAt(Day)` -- the DAY number used as a position in the day's roster.
        /// Day is 1-based and CurrentIndex is 0-based, so on day 1 the chair held `today[1]`: the SECOND person
        /// of the day. Approve, reject, approve again -- `CurrentIndex` went 1, 2, 3 and nothing read it, so all
        /// four interviews of a day were the same face, and the day's first applicant (today[0]) was never seen
        /// at all. On day 5 the shift offers five people; `today[4]` is the last, so the day still worked, which
        /// is why the shape of it looked like "it only changes with the day" rather than "it is off by one".
        ///
        /// WHY NO GATE CAUGHT IT, WHICH IS THE PART TO REMEMBER. ArcTests' comment says it in as many words:
        /// "PersonAt(CurrentIndex), not Current: Submit() advances the chair". The test was written against the
        /// CORRECT reader and the game called the broken one -- so the suite agreed with itself about a property
        /// the game did not have. This is the fourth time in two rounds that a green gate was asking a different
        /// question than the code answered, and it is why the new gate below calls `Current`, not `PersonAt`.
        /// </summary>
        public ApplicantRecord Current { get { return PersonAt(CurrentIndex); } }

        /// <summary>
        /// The person at <paramref name="index"/> of the day on screen, or null when there is nobody there.
        /// (BUG-038: the old reader was `_days[Day][CurrentIndex]` with no guard, so the frame after the last
        /// stamp -- the debrief, the day summary, the ending, a menu over a dead run -- threw
        /// ArgumentOutOfRangeException once per frame, 486 times on the player's screen.)
        /// </summary>
        public ApplicantRecord PersonAt(int index)
        {
            List<ApplicantRecord> today;
            if (_days == null || !_days.TryGetValue(Day, out today) || today == null) return null;
            if (index < 0 || index >= today.Count) return null;
            return today[index];
        }
        public bool DayFinished { get { return CurrentIndex >= _days[Day].Count; } }
        public bool RunFinished { get { return Outcome != RunOutcome.InProgress; } }

        /// <summary>
        /// WHY the run ended (v130.22, BUG-101). The ending screen used to print a file's worth of numbers and no
        /// sentence saying what had happened, so a player who had just been dismissed could reasonably read his
        /// own ending as "the game restarted". These three bools are the rule; the HUD turns them into one line.
        /// </summary>
        public bool EndedByHiringLimit { get { return Outcome == RunOutcome.DefeatedPerfectEmployee; } }
        public bool EndedByTrust { get { return Outcome == RunOutcome.DefeatedGhostQuota; } }
        public bool EndedBySurvival { get { return Outcome == RunOutcome.Survived; } }

        /// <summary>Ends a live run by the player's confirmed surrender choice; no trust/score counters change.</summary>
        public bool Surrender()
        {
            if (RunFinished) return false;
            Outcome = RunOutcome.DefeatedGhostQuota;
            return true;
        }
        public Dictionary<int, List<ApplicantRecord>> AllDays { get { return _days; } }

        /// <summary>The whole run's invariants -- call once at start-up in debug, and in tests.</summary>
        public List<Violation> Validate()
        {
            return RunValidator.ValidateRun(_days, Seed);
        }

        public DecisionResult Submit(DecisionInput input)
        {
            if (RunFinished) throw new InvalidOperationException("run already finished");
            if (DayFinished) throw new InvalidOperationException("day already finished");

            var result = ScoringService.Evaluate(input);
            Trust = Math.Max(0, Math.Min(100, Trust + result.TrustDelta));

            if (input.Decision == Decision.Contain)
            {
                // v130.16: a contain is neither an approval nor a rejection. It is counted on its own line so
                // the ledger, the rating and the day summary can all tell it apart from both. A contained
                // synthetic is one that will never apply again; a contained PERSON is the run's worst mark.
                if (result.SyntheticContained > 0) DaySyntheticCaught++;
                if (result.HumanContained > 0)
                {
                    DayWrongful++;
                    WrongfulRejections++;
                    PeopleContained++;
                }
                CurrentIndex++;
                CheckDefeat();
                return result;
            }

            if (input.Decision == Decision.Approve)
            {
                DayApproved++;
                if (input.Applicant != null && !string.IsNullOrEmpty(input.Applicant.id) &&
                    !_hiredEmployeeIds.Contains(input.Applicant.id))
                    _hiredEmployeeIds.Add(input.Applicant.id);
                if (input.Applicant.IsSynthetic) { DaySyntheticHired++; SyntheticsHired++; }
                if (input.Applicant.RoleSkillRating == RoleSkillRating.CriticalGap &&
                    RoleSkillRules.IsDataAccessRole(input.Applicant.role))
                {
                    CriticalGapDataAccessHireSeen = true;
                    UpdateDataExfilTrigger();
                }
            }
            else
            {
                DayRejected++;
                if (result.WrongfulRejection > 0) { DayWrongful++; WrongfulRejections++; }
                if (input.Applicant.IsSynthetic || input.Applicant.Truth == GroundTruth.HumanBait)
                    DaySyntheticCaught++;
                if (input.Applicant.IsSynthetic) SyntheticsCaught++;
            }

            CurrentIndex++;
            CheckDefeat();
            return result;
        }

        /// <summary>
        /// Dismiss one already-hired employee. This is not a retroactive applicant verdict: it removes only the
        /// roster entry, costs four trust, and is limited to one per workday. It never changes truth, hiring,
        /// synthetic-caught, or wrongful-rejection counters.
        /// </summary>
        public bool FireEmployee(string applicantId)
        {
            if (RunFinished || DayFinished || DayEmployeesFired >= 1 || string.IsNullOrEmpty(applicantId)) return false;
            int index = _hiredEmployeeIds.IndexOf(applicantId);
            if (index < 0) return false;
            _hiredEmployeeIds.RemoveAt(index);
            DayEmployeesFired++;
            EmployeesFired++;
            Trust = Math.Max(0, Trust - FireEmployeeTrustCost);
            CheckDefeat();
            return true;
        }

        public ApplicantRecord HiredEmployeeAt(int index)
        {
            if (index < 0 || index >= _hiredEmployeeIds.Count) return null;
            string id = _hiredEmployeeIds[index];
            foreach (var day in _days.Values)
                for (int i = 0; i < day.Count; i++)
                    if (string.Equals(day[i].id, id, StringComparison.Ordinal)) return day[i];
            return null;
        }

        /// <summary>
        /// v130.17: the night's incident. Trust and corruption both move through here, the same way a stamp's
        /// trust does, so a save, a summary or an ending can never disagree with what the player watched.
        /// Corruption is NOT stored: this class derives it from the synthetics hired, so an incident adds a
        /// separate, additive floor level rather than mutating that rule.
        /// </summary>
        public void ApplyIncidentTrust(int trustDelta, int corruptionGained)
        {
            Trust = Math.Max(0, Math.Min(100, Trust + trustDelta));
            if (corruptionGained > 0) IncidentCorruption = Math.Min(3, IncidentCorruption + corruptionGained);
            CheckDefeat();
        }

        /// <summary>
        /// v130.50, docs/95 row A07: THE MAIL'S PRICE. Trust moves through here exactly as a stamp's and a
        /// night's do, so a save, a summary or an ending can never disagree with what the player watched -- the
        /// rule that made `ApplyIncidentTrust` exist in v130.17, applied to the second thing that costs trust.
        ///
        /// A WAVED-THROUGH HOSTILE EMAIL IS A BREACH, and it is stored as a count of its own rather than folded
        /// into `SyntheticsHired`: hiring a synthetic put a body in the building, letting one through the mail
        /// let a permission through the door. Same direction of damage, different receipt, and the day summary
        /// needs to say which one happened.
        /// </summary>
        public void ApplyEmailTrust(int trustDelta, int breaches, bool grantedDatabaseAccess = false)
        {
            Trust = Math.Max(0, Math.Min(100, Trust + trustDelta));
            if (breaches > 0)
            {
                EmailBreaches = Math.Min(3, EmailBreaches + breaches);
                if (grantedDatabaseAccess) GrantDatabaseAccessBreachSeen = true;
                UpdateDataExfilTrigger();
            }
            CheckDefeat();
        }

        private void UpdateDataExfilTrigger()
        {
            if (!DataExfilTriggerUsed && CriticalGapDataAccessHireSeen && GrantDatabaseAccessBreachSeen)
                DataExfilTriggerPending = true;
        }

        /// <summary>Consumes the approved skill/access chain once, on the next eligible night only.</summary>
        public bool ConsumeDataExfilTriggerForNight(int day)
        {
            if (day < IncidentRules.FirstNight || !DataExfilTriggerPending || DataExfilTriggerUsed) return false;
            DataExfilTriggerPending = false;
            DataExfilTriggerUsed = true;
            return true;
        }

        /// <summary>Hostile emails the player let through today-of-run (0..3). Feeds the ending's read.</summary>
        public int EmailBreaches { get; private set; }

        /// <summary>Corruption added by answered-for-wrong nights (0..3), on top of the hires' own level.</summary>
        public int IncidentCorruption { get; private set; }

        private void CheckDefeat()
        {
            // ---- MEASURED AGAINST THE DAY, NOT THE RUN (v130.47). `CheckDefeat` is called after every stamp and
            // after every night, and the counter it reads is the one `EndDay` resets. A player who hires three
            // today is done today; tomorrow they get three more, and the run only ends when THIS day's budget
            // is spent.
            if (DaySyntheticHired >= HireLimitPerDay) { Outcome = RunOutcome.DefeatedPerfectEmployee; return; }
            if (Trust <= 0) { Outcome = RunOutcome.DefeatedGhostQuota; return; }
        }

        /// <summary>Closes the day and returns its debrief. Advances to the next day when possible.</summary>
        public DayResult EndDay()
        {
            var r = new DayResult();
            r.Day = Day;
            r.Approved = DayApproved;
            r.Rejected = DayRejected;
            r.WrongfulRejections = DayWrongful;
            r.SyntheticsHired = DaySyntheticHired;
            r.SyntheticsCaught = DaySyntheticCaught;
            r.EmployeesFired = DayEmployeesFired;
            r.QuotaMet = DayApproved >= QuotaPerDay;
            if (!r.QuotaMet) Trust = Math.Max(0, Trust - 6);
            r.TrustAfter = Trust;
            r.HintLine = BuildHint(r);
            r.TaughtConcept = "manual_day_" + Day;

            CheckDefeat();
            if (Outcome == RunOutcome.InProgress)
            {
                if (Day >= 5) Outcome = RunOutcome.Survived;
                else
                {
                    Day++;
                    CurrentIndex = 0;
                    DayApproved = DayRejected = DayWrongful = DaySyntheticHired = DaySyntheticCaught = DayEmployeesFired = 0;
                }
            }
            return r;
        }

        private string BuildHint(DayResult r)
        {
            if (r.SyntheticsHired > 0)
                return "Overtime access logs show a new badge on the archive floor at 03:14. No one was rostered.";
            if (!r.QuotaMet)
                return "The floor is short-staffed. Two desks sat empty through the entire shift.";
            if (r.WrongfulRejections > 0)
                return "A rejected applicant has filed a complaint. Their referee answered on the first ring.";
            return "Nothing unusual in the logs today.";
        }

        /// <summary>Restores a run from a save file (same seed => identical applicants).</summary>
        public static ShiftController FromSave(SaveData save)
        {
            var c = new ShiftController(save.runSeed);
            c.Day = Math.Max(1, Math.Min(5, save.day));
            c.CurrentIndex = Math.Max(0, Math.Min(c._days[c.Day].Count, save.applicantIndex));
            c.Trust = save.trust;
            c.SyntheticsHired = save.syntheticsHired;
            c.SyntheticsCaught = save.syntheticsCaught;
            c.WrongfulRejections = save.wrongfulRejections;
            c.DayApproved = save.dayApproved;
            c.DayRejected = save.dayRejected;
            c.DayWrongful = save.dayWrongful;
            c.DaySyntheticHired = save.daySyntheticHired;
            c.DaySyntheticCaught = save.daySyntheticCaught;
            c.Outcome = save.Outcome;
            // v130.18: the night's damage and the people the player put in a cell, restored with the run.
            c.PeopleContained = Math.Max(0, save.peopleContained);
            c.IncidentCorruption = Math.Max(0, Math.Min(3, save.incidentCorruption));
            c.CriticalGapDataAccessHireSeen = save.criticalGapDataAccessHireSeen;
            c.GrantDatabaseAccessBreachSeen = save.grantDatabaseAccessBreachSeen;
            c.DataExfilTriggerPending = save.dataExfilTriggerPending;
            c.DataExfilTriggerUsed = save.dataExfilTriggerUsed;
            c.EmployeesFired = Math.Max(0, save.employeesFired);
            c.DayEmployeesFired = Math.Max(0, Math.Min(1, save.dayEmployeesFired));
            c._hiredEmployeeIds.Clear();
            if (save.hiredEmployeeIds != null)
                for (int i = 0; i < save.hiredEmployeeIds.Count; i++)
                    if (!string.IsNullOrEmpty(save.hiredEmployeeIds[i]) && !c._hiredEmployeeIds.Contains(save.hiredEmployeeIds[i]))
                        c._hiredEmployeeIds.Add(save.hiredEmployeeIds[i]);
            return c;
        }

        public void WriteTo(SaveData save)
        {
            save.runSeed = Seed;
            save.day = Day;
            save.applicantIndex = CurrentIndex;
            save.trust = Trust;
            save.syntheticsHired = SyntheticsHired;
            save.syntheticsCaught = SyntheticsCaught;
            save.wrongfulRejections = WrongfulRejections;
            save.corruptionLevel = CorruptionLevel;
            save.dayApproved = DayApproved;
            save.dayRejected = DayRejected;
            save.dayWrongful = DayWrongful;
            save.daySyntheticHired = DaySyntheticHired;
            save.daySyntheticCaught = DaySyntheticCaught;
            save.Outcome = Outcome;
            save.peopleContained = PeopleContained;
            save.incidentCorruption = IncidentCorruption;
            save.criticalGapDataAccessHireSeen = CriticalGapDataAccessHireSeen;
            save.grantDatabaseAccessBreachSeen = GrantDatabaseAccessBreachSeen;
            save.dataExfilTriggerPending = DataExfilTriggerPending;
            save.dataExfilTriggerUsed = DataExfilTriggerUsed;
            save.employeesFired = EmployeesFired;
            save.dayEmployeesFired = DayEmployeesFired;
            save.hiredEmployeeIds = new List<string>(_hiredEmployeeIds);
        }
    }
}
