// HR//0D -- the playable minute: one session owns the shift, the notebook and the tool budget.
// Pure C#: no UnityEngine references. Unity views subscribe to the events; they never receive
// groundTruth, so the only way to win is to prove something from what is on screen.
// Owner: Agent (interaction layer).
using System;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Interaction
{
    /// <summary>Only the fields the player may see. This DTO deliberately has no truth/tells.</summary>
    public sealed class ApplicantViewData
    {
        public string Id;
        public string FullName;
        public int Age;
        public string IdNumber;
        public string University;
        public int GraduationYear;
        public string Employer;
        public int EmployerFounded;
        public int EmploymentStartYear;
        public int YearsExperience;
        public string Role;
        public int RoleSkillRatingRaw;
        public string Referral;
        public string CoverLetterId;
        public string PortraitId;
        /// <summary>Art file key for the sprite; never render or speak this as text.</summary>
        public string SpriteKey;

        public static ApplicantViewData From(ApplicantRecord a)
        {
            var v = new ApplicantViewData();
            v.Id = a.id;
            v.FullName = a.fullName;
            v.Age = a.age;
            v.IdNumber = a.idNumber;
            v.University = a.university;
            v.GraduationYear = a.graduationYear;
            v.Employer = a.employer;
            v.EmployerFounded = a.employerFounded;
            v.EmploymentStartYear = a.employmentStartYear;
            v.YearsExperience = a.yearsExperience;
            v.Role = a.role;
            v.RoleSkillRatingRaw = a.roleSkillRatingRaw;
            v.Referral = a.referral;
            v.CoverLetterId = a.coverLetterId;
            v.PortraitId = a.portraitId;
            v.SpriteKey = Appearances.KeyFor(a);
            return v;
        }

        // ArtKey(archetype) lived here and returned ONE file per archetype: six faces for 23 people.
        // Appearances.KeyFor(a) is the same question asked of the PERSON (v130).
    }

    public sealed class DeskSession
    {
        private readonly ShiftController _shift;
        private readonly EvidenceLedger _ledger = new EvidenceLedger();
        private readonly ToolBudget _tools = new ToolBudget();
        private Paperwork _paperwork;
        private float _observationSeconds;
        private double _applicantSecondsRemaining = ShiftClock.SecondsPerApplicant;
        private int _shiftMinutesRemaining = SideWorkRules.MinutesPerDay;
        private bool _sideWorkForkOpen;
        private bool _sideWorkUsedThisFork;
        private int _sideWorkForkApplicantIndex = -1;
        private readonly System.Collections.Generic.HashSet<string> _claimedSideWorkEvidenceIds =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        private string _latestSideWorkEvidenceText = string.Empty;

        public event Action<ApplicantViewData> ApplicantChanged;
        public event Action<DecisionResult, ApplicantViewData> DecisionCommitted;
        public event Action<DayResult> DayClosed;

        public DeskSession(int seed)
        {
            _shift = new ShiftController(seed);
            BeginCurrent();
        }

        /// <summary>Resumes a run from a save file. Same seed => the same people at the same desk,
        /// so nothing the player already saw can change under them mid-run.</summary>
        public DeskSession(SaveData save)
        {
            _shift = ShiftController.FromSave(save);
            if (save != null)
            {
                _shiftMinutesRemaining = save.sideWorkBudgetInitialized
                    ? Math.Max(0, Math.Min(SideWorkRules.MinutesPerDay, save.shiftMinutesRemaining))
                    : SideWorkRules.MinutesPerDay;
                _sideWorkForkOpen = save.sideWorkForkOpen;
                _sideWorkUsedThisFork = save.sideWorkUsedThisFork;
                _sideWorkForkApplicantIndex = save.sideWorkForkApplicantIndex;
                if (save.claimedSideWorkEvidenceIds != null)
                    foreach (string id in save.claimedSideWorkEvidenceIds)
                        if (!string.IsNullOrEmpty(id)) _claimedSideWorkEvidenceIds.Add(id);
                _latestSideWorkEvidenceText = save.latestSideWorkEvidenceText ?? string.Empty;
            }
            _tools.AdvanceToDay(_shift.Day);
            BeginCurrent();
            _observationSeconds = 0f;
        }

        /// <summary>Copies everything needed to resume into <paramref name="save"/>.
        /// The profile/intro flags are owned by the bootstrap, not by the shift.</summary>
        public void WriteTo(SaveData save)
        {
            if (save == null) return;
            _shift.WriteTo(save);
            save.day = _shift.Day;
            save.applicantIndex = _shift.CurrentIndex;
            save.trust = _shift.Trust;
            save.corruptionLevel = _shift.CorruptionLevel;
            save.sideWorkBudgetInitialized = true;
            save.shiftMinutesRemaining = _shiftMinutesRemaining;
            save.sideWorkForkOpen = _sideWorkForkOpen;
            save.sideWorkUsedThisFork = _sideWorkUsedThisFork;
            save.sideWorkForkApplicantIndex = _sideWorkForkApplicantIndex;
            save.claimedSideWorkEvidenceIds = new System.Collections.Generic.List<string>(_claimedSideWorkEvidenceIds);
            save.latestSideWorkEvidenceText = _latestSideWorkEvidenceText;
            if (save.days == null) save.days = new System.Collections.Generic.List<DayRecord>();
        }

        public ShiftController Shift { get { return _shift; } }
        public EvidenceLedger Ledger { get { return _ledger; } }
        public ToolBudget Tools { get { return _tools; } }
        /// <summary>The generated letter. The UI may show its text and flags, never the hidden isReal.</summary>
        public Paperwork Paperwork { get { return _paperwork; } }
        public int PaperScore { get { return _paperwork == null ? 0 : _paperwork.Score; } }
        public int PaperTrustDelta { get { return _paperwork == null ? 0 : _paperwork.TrustDelta; } }
        public int Seed { get { return _shift.Seed; } }
        public int Day { get { return _shift.Day; } }
        public int Trust { get { return _shift.Trust; } }
        public int CorruptionLevel { get { return _shift.CorruptionLevel; } }
        public int ShiftMinutesRemaining { get { return _shiftMinutesRemaining; } }
        public bool SideWorkForkOpen { get { return _sideWorkForkOpen; } }
        public bool SideWorkUsedThisFork { get { return _sideWorkUsedThisFork; } }
        public string LatestSideWorkEvidenceText { get { return _latestSideWorkEvidenceText; } }
        public bool CanStepOut { get { return SideWorkRules.CanStepOut(_sideWorkForkOpen, _sideWorkUsedThisFork, _shiftMinutesRemaining); } }

        public void OpenSideWorkFork(bool mayFork, int applicantIndex)
        {
            _sideWorkForkOpen = mayFork;
            _sideWorkUsedThisFork = false;
            _sideWorkForkApplicantIndex = mayFork ? applicantIndex : -1;
        }

        /// <summary>Spend once in the open fork and claim one clue from the committed applicant's visible record.</summary>
        public SideWorkEvidence StepOutForEvidence()
        {
            if (!CanStepOut || _sideWorkForkApplicantIndex < 0 || _sideWorkForkApplicantIndex >= _shift.Today.Count) return null;
            var clue = SideWorkRules.EvidenceFromApplicant(_shift.Today[_sideWorkForkApplicantIndex]);
            if (clue == null || _claimedSideWorkEvidenceIds.Contains(clue.Id)) return null;
            _shiftMinutesRemaining -= SideWorkRules.StepOutCostMinutes;
            _sideWorkUsedThisFork = true;
            _claimedSideWorkEvidenceIds.Add(clue.Id);
            _latestSideWorkEvidenceText = clue.Source + ": " + clue.Text;
            return clue;
        }

        public void CloseSideWorkFork() { _sideWorkForkOpen = false; _sideWorkUsedThisFork = false; _sideWorkForkApplicantIndex = -1; }

        /// <summary>
        /// v130.17 (the player's ask): how much a wrongful containment is still costing the run AFTER the
        /// stamp. Derived from the shift's ledger -- never a stored number, so a save/resume cannot disagree
        /// with it -- and read by the HUD's own security figure (DeskBootstrap.SecurityNow).
        /// </summary>
        public int HumanRuin { get { return _shift.PeopleContained > 0 ? _shift.PeopleContainedPenalty : 0; } }

        /// <summary>
        /// v130.17: the night's incident lands in the run, through the one place trust and corruption are
        /// already changed. Nothing here re-decides the numbers -- IncidentRules did that.
        /// </summary>
        /// <summary>
        /// v130.50: one answered email. The price is `InboxRules.Price`'s, the movement is
        /// `ShiftController.ApplyEmailTrust`'s, and the line written here is the one the day summary prints --
        /// built from the email itself, so the receipt says WHICH mail and WHAT it was, not just a number.
        /// </summary>
        public void ApplyInboxVerdict(HRZeroDay.Core.Rules.InboxItem item, HRZeroDay.Core.Rules.InboxVerdict said,
                                      out string line)
        {
            line = string.Empty;
            if (item == null) return;
            // ONE judgement, priced once, at the press: `Judge` is the only place a verdict becomes a number,
            // so the page's receipt and the shift's trust cannot be two different opinions.
            var result = HRZeroDay.Core.Rules.InboxRules.Judge(item, said);
            bool grantedDatabaseAccess = result.Breach > 0 && item.malicious &&
                                         item.kind == "grant_database_access" && said == HRZeroDay.Core.Rules.InboxVerdict.Allow;
            _shift.ApplyEmailTrust(result.TrustDelta, result.Breach, grantedDatabaseAccess);
            line = result.DebriefLine;
        }

        public void ApplyIncident(HRZeroDay.Core.Rules.IncidentOutcome outcome)
        {
            if (outcome == null) return;
            _shift.ApplyIncidentTrust(outcome.TrustDelta, outcome.CorruptionGained);
        }
        public bool Finished { get { return _shift.RunFinished; } }
        public bool DayFinished { get { return _shift.DayFinished; } }
        public float ObservationSeconds { get { return _observationSeconds; } }
        /// <summary>Seconds left in this applicant's visual shift-clock slice; it never expires gameplay.</summary>
        public double ApplicantSecondsRemaining { get { return _applicantSecondsRemaining; } }

        /// <summary>The person in the chair, or null between applicants -- see ShiftController.Current (BUG-038).</summary>
        public ApplicantViewData Current
        {
            get { var rec = _shift.Current; return rec == null ? null : ApplicantViewData.From(rec); }
        }

        public void Tick(float unscaledDeltaTime, ClockState clockState = ClockState.Running)
        {
            if (unscaledDeltaTime > 0f) _observationSeconds += unscaledDeltaTime;
            _applicantSecondsRemaining = ShiftClock.Advance(_applicantSecondsRemaining, unscaledDeltaTime, clockState);
        }

        public ObservationResult Inspect(string artifact)
        {
            return _ledger.InspectArtifact(artifact, _shift.Day, _observationSeconds);
        }

        public System.Collections.Generic.List<ObservationResult> Open(RevealSurface surface)
        {
            // v130.18 (P8.8): the reference line reads the run's own relationship ruin, so containing a real
            // person really does make this desk's witness dry up. It is passed in, never read from a clock.
            return _ledger.OpenSurface(surface, _shift.Day, RelationshipRuin);
        }

        /// <summary>
        /// -4 per real person contained: how much goodwill this desk has left with its references. Derived from
        /// the shift's own count, so a save/resume cannot hand it back.
        /// </summary>
        public int RelationshipRuin
        {
            get { return _shift != null && _shift.PeopleContained > 0
                         ? _shift.PeopleContained * RunLedger.RelationshipRuinEach : 0; }
        }

        public bool UseTool(ToolKind tool)
        {
            return _tools.TryUse(tool, _shift.Day);
        }

        /// <summary>One read, then commit: the flag panel locks at the stamp (user decision 2026-11-26).</summary>
        public bool TogglePaperFlag(string flagId)
        {
            return _paperwork != null && _paperwork.CanOpen && _paperwork.Toggle(flagId);
        }

        public DecisionResult Stamp(Decision decision, EvidenceCategory? reason, int secondsOnCard)
        {
            if (Finished || DayFinished) return null;
            if (_paperwork != null) _paperwork.CloseForStamp();
            var input = _ledger.BuildDecision(decision, reason, secondsOnCard);
            // Paperwork is a rule, not a view: right flags pay trust, wrong flags take it.
            // ScoringService folds this into TrustDelta before ShiftController applies it.
            input.PaperworkTrustDelta = PaperTrustDelta;
            // The receipt varies with run/day/applicant, not truth, quality, selected reason or evidence.
            input.ReceiptVariant = unchecked(Seed * 397 ^ _shift.Day * 31 ^ _shift.CurrentIndex * 17) & 3;
            var result = _shift.Submit(input);
            if (DecisionCommitted != null) DecisionCommitted(result, ApplicantViewData.From(input.Applicant));
            return result;
        }

        /// <summary>The day number that the last CloseDay() closed (the shift has already advanced).</summary>
        public int LastClosedDay { get; private set; }

        public DayResult CloseDay()
        {
            if (Finished) return null;
            LastClosedDay = _shift.Day;
            var day = _shift.EndDay();
            _shiftMinutesRemaining = SideWorkRules.MinutesPerDay;
            _sideWorkForkOpen = false;
            _sideWorkUsedThisFork = false;
            if (DayClosed != null) DayClosed(day);
            return day;
        }

        /// <summary>Call after a stamp (or after a day summary) to put the next person in the chair.</summary>
        public bool BeginCurrent()
        {
            if (Finished || DayFinished) return false;
            _observationSeconds = 0f;
            var rec = _shift.Current;
            if (rec == null) return false;                  // the day is over; there is nobody to begin
            _applicantSecondsRemaining = ShiftClock.SecondsPerApplicant;
            _ledger.Begin(rec);
            _paperwork = Paperwork.For(rec, Seed);
            _tools.AdvanceToDay(_shift.Day);
            if (ApplicantChanged != null) ApplicantChanged(Current);
            return true;
        }
    }
}
