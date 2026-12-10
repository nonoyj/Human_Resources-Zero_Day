// HR//0D -- wires the desk scene to a seeded session. Drop-in for BE1's GameManager.
// Everything below is wiring: rules live in DeskSession/EvidenceLedger, scoring in Core.
// No truth flag or tell list is passed to any view.
// Owner: Agent (interaction layer).
using System;
using UnityEngine;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;

namespace HRZeroDay.Game.Interaction
{
    public sealed class DeskBootstrap : MonoBehaviour
    {
        public int seed = 1000;
#if HR0D_DEMO_MODE
        public bool deterministicDemoMode = true;
#else
        public bool deterministicDemoMode = false;
#endif
        public string watchCopy;             // supplied by content, never hardcoded here
        public bool autoAdvance = true;
        [Range(0.5f, 10f)] public float debriefSeconds = 3f;

        /// <summary>When true, Play resumes the newest save instead of starting a fresh shift.</summary>
        public bool resumeSavedRun = true;

        public SaveData Save { get; private set; }
        public bool ResumedFromSave { get; private set; }

        public DeskSession Session { get; private set; }
        public EvidencePresenter Presenter { get; private set; }
        public DecisionInputController Decision { get; private set; }
        public LetterView Letter { get; private set; }
        public GameHud Hud { get; private set; }
        /// <summary>
        /// THE HUD AS OBJECTS (v126). The plates, plaques, flag tabs and stamp pads the player presses. It
        /// is a separate component from GameHud because the two do different jobs: GameHud prints the two
        /// prose lines (the walk's receipt, the ending's verdict), GameHudObjects paints and hit-tests the
        /// clickable layer. Keeping them apart is what lets the object layer be tested headlessly.
        /// </summary>
        public GameHudObjects HudObjects { get; private set; }
        public SweepView Walk { get; private set; }
        public IntroView Intro { get; private set; }
        public HRZeroDay.Game.Audio.GameAudio Sound { get; private set; }
        public MenuView Menu { get; private set; }
        public TutorialView Tutorial { get; private set; }
        /// <summary>True while the front door is up. Input goes to it and nothing behind it moves.</summary>
        public bool ShowingMenu { get { return Menu != null && Menu.IsOpen; } }
        /// <summary>The isolated practice modal owns all input and freezes the live shift.</summary>
        public bool ShowingTutorial { get { return Tutorial != null && Tutorial.IsOpen; } }

        public bool LetterOpen { get { return Letter != null && Letter.gameObject.activeSelf; } }
        public bool StaffOpen { get { return _staffOpen; } }
        private bool _staffOpen;
        private int _staffIndex;
        private string _staffReceipt = string.Empty;
        public int StaffToggleCount { get; private set; }
        public bool ShowDebrief { get { return _showingDebrief; } }
        public bool ShowDaySummary { get { return _showingDaySummary; } }
        /// <summary>Seconds since the day summary opened -- the transition reads it, nothing else may.</summary>
        public float SummaryElapsed { get { return _summaryElapsed; } }
        public System.Collections.Generic.List<string> DaySummaryLines()
        {
            var lines = new System.Collections.Generic.List<string>();
            int day = LastDay != null ? LastDay.Day : (Session == null ? 1 : Math.Max(1, Session.LastClosedDay));
            string dayLine = "DAY " + day + " CLOSED";
            if (LastDay != null) dayLine += "   " + LastDay.Approved + " IN   " + LastDay.Rejected + " OUT";
            if (LastDay != null && LastDay.EmployeesFired > 0) dayLine += "   " + LastDay.EmployeesFired + " FIRED";
            lines.Add(dayLine);
            if (!string.IsNullOrEmpty(LastInboxLine) && LastInboxLine.StartsWith("MISSED ", System.StringComparison.Ordinal))
                lines.Add(LastInboxLine);
            if (!string.IsNullOrEmpty(_sweepLine)) lines.Add(_sweepLine);
            var night = IncidentSummaryLine();
            if (!string.IsNullOrEmpty(night)) lines.Add(night);
            var teaching = IncidentTeachingLine();
            if (!string.IsNullOrEmpty(teaching)) lines.Add(teaching);
            var ruin = Ledger != null ? Ledger.RuinLine() : null;
            if (!string.IsNullOrEmpty(ruin)) lines.Add(ruin);
            return lines;
        }
        private float _summaryElapsed;
        /// <summary>The after-hours walk is on screen. Input goes to the walk while this is true.</summary>
        public bool ShowingSweep { get { return Walk != null && Walk.IsOpen; } }
        /// <summary>
        /// The ending is on screen: the run is over AND nothing else owns the frame. Asked of the rule, not
        /// gathered here -- see HudRules.EndingNow for why (BUG-095: NEW RUN was being drawn mid-run, over
        /// the night's card, and over the day's own summary).
        /// </summary>
        public bool ShowEnding
        {
            get
            {
                return Session != null && HudRules.EndingNow(Session.Finished, _showingDebrief,
                                                             _showingDaySummary, IncidentOpen);
            }
        }

        /// <summary>
        /// Has the player already stamped the person in the chair (v120)? The HUD uses this to stop printing
        /// its key prompts after the one decision of the interview: the keys are instructions, and an
        /// instruction that is still on screen after it has been followed is a pixel that has not earned
        /// its place (docs/89 #7, rule 5).
        /// </summary>
        public bool StampedToday
        {
            get
            {
                if (Decision == null) return false;
                // `_lastStampedIndex` is set by OnCommitted; a new applicant clears it in OnApplicantChanged.
                return _lastStampedIndex >= 0 && Session != null && Session.Shift != null && Decision != null &&
                       _lastStampedIndex == Decision.DisplayedApplicantIndex;
            }
        }
        private int _lastStampedIndex = -1;
        public DecisionResult LastDecision { get; private set; }
        public DayResult LastDay { get; private set; }
        public bool HelpVisible { get { return _helpVisible; } }
        private bool _clipboardOpen;
        private int _clipboardPageIndex;
        private int _clipboardPageFromIndex;
        private int _clipboardPageTargetIndex;
        private float _clipboardPageTurnProgress = 1f;
        private string _clipboardObservation = string.Empty;
        private bool _clipboardKeyboardLowered;
        private int _clipboardPhotoRegion;
        public bool ClipboardLowered { get { return _clipboardKeyboardLowered; } }
        public int ClipboardPhotoRegion { get { return _clipboardPhotoRegion; } }
        public int ClipboardToggleCount { get; private set; }
        public bool ClipboardOpen { get { return _clipboardOpen; } }
        public int ClipboardPageIndex { get { return _clipboardPageIndex; } }
        public int ClipboardPageFromIndex { get { return _clipboardPageFromIndex; } }
        public int ClipboardPageTargetIndex { get { return _clipboardPageTargetIndex; } }
        public float ClipboardPageTurnProgress { get { return _clipboardPageTurnProgress; } }
        public string ClipboardObservation { get { return _clipboardObservation; } }
        public ApplicantViewData ClipboardApplicant { get { return Session == null ? null : Session.Current; } }
        private bool _interviewOpen, _interviewAnswered;
        public bool InterviewOpen { get { return _interviewOpen; } }
        public bool InterviewAnswered { get { return _interviewAnswered; } }

        /// <summary>
        /// Is the tube lit? The glass's own switch, as the player last set it (v130.28, BUG-113). The pointer
        /// needs to know because the tube's bottom row is a prompt: a lit tube with a letter still to read is
        /// the thing you tap to read it, and a dark tube is the thing you tap to switch on.
        /// </summary>
        public bool MonitorLit { get { return !_monitorOff; } }

        /// <summary>
        /// Can the letter still be opened this shift? The same three conditions `ToggleLetter` refuses on,
        /// asked once so a screen that offers the letter and the method that opens it cannot disagree
        /// (v130.28, BUG-113).
        /// </summary>
        public bool LetterReadable
        {
            get
            {
                if (Session == null || Session.Paperwork == null) return false;
                if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen) return false;
                if (_helpVisible || _inboxOpen || _alertsOpen || _clipboardOpen || _staffOpen) return false;
                return Session.Paperwork.CanOpen;
            }
        }

        /// <summary>Which Field Manual page is showing; A and D turn within the current page count.</summary>
        public int HelpPageIndex { get { return _helpPage; } }
        private int _helpPage;

        /// <summary>
        /// The help page's turn (v130.28 keys, v130.30 pads). Clamped HERE against the real page count, because
        /// "clamped by the painter" was an assumption this method used to make and then not keep: it clamped the
        /// floor at 0 and let the ceiling run away. The painter happened to clamp its drawn page at the end,
        /// while `HelpPageIndex` walked off -- a state the model reported and the screen did not. The pads are
        /// drawn dead at the ends now (HudRules.IsLive), and the index is clamped
        /// here as well, because a dead pad and an honest index should agree by construction, not by luck.
        /// </summary>
        public void HelpPageTurn(int delta)
        {
            if (!_helpVisible) return;
            int last = HelpCopy.PageCount - 1;
            _helpPage += delta;
            if (_helpPage < 0) _helpPage = 0;
            if (_helpPage > last) _helpPage = last;
            if (Hud != null) Hud.RefreshNow();
        }
        public float DebriefLeft { get { return _debriefLeft; } }
        /// <summary>The body part under the mouse, for the HUD's pointer line. Null when nothing is hovered.</summary>
        public string HoveredArtifact { get; private set; }

        /// <summary>Called by the router on hover. Names the target so the player knows what they found.</summary>
        public void SetHoveredArtifact(string artifact)
        {
            HoveredArtifact = artifact;
            if (Hud != null) Hud.RefreshNow();
        }

        /// <summary>The walk's one-line receipt for the summary screen; null when the walk was skipped.</summary>
        public string SweepLine { get { return _sweepLine; } }

        private float _debriefLeft;
        private bool _showingDebrief;
        private bool _showingDaySummary;
        private bool _helpVisible;
        private System.Collections.Generic.List<SweepTrace> _sweepTraces;
        /// <summary>The closed day's damage level, so the walk gets the building it grew (v130.68).</summary>
        private int _sweepCorruption = -1;
        private string _sweepLine;                 // the summary's receipt, null on a clean day

        /// <summary>
        /// The five days as one run (see Core/Rules/RunLedger.cs). The HUD reads it for the summary's arc
        /// line and for the ending, so those two screens can never disagree with the days just played.
        /// Rebuilt from the save on resume, so a quit on day 3 comes back knowing days 1 and 2.
        /// </summary>
        public RunLedger Ledger { get; private set; }

        /// <summary>The intro, when one is configured and not yet seen (see IntroView).</summary>
        public bool ShowingIntro { get { return Intro != null && Intro.IsOpen; } }

        /// <summary>The roster of the day that is closing. Captured before the shift advances.</summary>
        private System.Collections.Generic.List<HRZeroDay.Core.Data.ApplicantRecord> _closedRoster;

        private void Awake()
        {
            if (string.IsNullOrEmpty(watchCopy)) watchCopy = "HOLD STILL. THE TELL IS SMALL.";
            var layout = DeskLayout.Load();
            var overlay = GetComponentInChildren<DeskEvidenceOverlay>(true);
            var stamps = FindStamp();
            Letter = GetComponentInChildren<LetterView>(true);
            Decision = GetComponentInChildren<DecisionInputController>();
            Hud = GetComponentInChildren<GameHud>(true);
            HudObjects = GetComponentInChildren<GameHudObjects>(true);

            Save = resumeSavedRun ? SaveSystem.Read() : null;
            if (Save != null)
            {
                ResumedFromSave = true;
                seed = Save.runSeed;                 // the seed in the save wins, or the run changes
                Session = new DeskSession(Save);
            }
            else
            {
                seed = RunStartPolicy.SeedForNewRun(seed, deterministicDemoMode);
                Save = new SaveData();
                Save.runSeed = seed;
                Session = new DeskSession(seed);
            }
            // The arc's memory. On a resumed run it is rebuilt from the save (days already closed keep
            // their numbers); on a fresh run it starts empty and fills as days close.
            Ledger = Save != null && Save.days != null
                ? RunLedger.FromSave(Save.days, 0)
                : new RunLedger();

            Presenter = new EvidencePresenter(Session, layout, overlay, watchCopy);

            if (Decision != null)
            {
                Decision.session = Session;
                Decision.presenter = Presenter;
                Decision.stamps = stamps;
                Decision.Committed += OnCommitted;
            }

            var hotspots = GetComponentsInChildren<HotspotInteractor>();
            for (int i = 0; i < hotspots.Length; i++) hotspots[i].Tapped += OnHotspot;

            Session.ApplicantChanged += OnApplicantChanged;
            Session.BeginCurrent();            // the constructor fired before we subscribed
            if (Session.SideWorkForkOpen)
            {
                _showingDebrief = true;        // restore the pending A09 choice after an interrupted fork
                _debriefLeft = debriefSeconds;
            }
            // A carried lead survives quit/resume. Rebuild its visible alert from the saved case state.
            if (Save != null && HRZeroDay.Core.Rules.IdentityInvestigation.HasUnresolvedLead(Save.identityInvestigationStage))
                RaiseAlert(SecurityRules.IdentityLeadAlert(Save.identityInvestigationLead, Session.Day));
        }

        private void Start()
        {
            // THE TUBE ASKS THE DESK WHAT IT IS DOING (v120, request E). Wired here, not in Awake: the room
            // is built by DeskRuntimeScene and its ScreenLight may not exist yet when this component wakes.
            var tube = Tube;
            if (tube != null) tube.want = ScreenStateNow;

            if (Hud == null) Hud = GameHud.Attach(this);
            else Hud.Bind(this);
            if (HudObjects == null) HudObjects = GameHudObjects.Attach(this);
            else HudObjects.Bind(this);
            // built HERE, not in Awake: it is placed against the desk root and the canvas, and it must paint
            // with the session already up. (Awake ran before this method and produced an empty layer, which
            // is one of the three reasons the HUD was invisible on the player's screen in v126.)
            if (HudObjects != null) HudObjects.Build();
            BindGlass();             // the card on the tube gets the run the moment the session exists
            if (string.IsNullOrEmpty(watchCopy)) watchCopy = "HOLD STILL. THE TELL IS SMALL.";
            if (Letter != null) Letter.Close();
            EnsureSweep();

            // THE ROOM IS ALREADY THERE (v105). Built before the intro, because the intro card plays over a
            // room that is already running -- that is the difference between "a scene" and "a menu".
            EnsureAudio();

            // THE FRONT DOOR, THEN THE INTRO, THEN THE DESK (v110). The menu comes first because it is where
            // consent and the audio settings live -- the two things the save file had no home for. The intro
            // is shown after it, because the player has now said "start".
            bool atDoor = TryStartMenu();

            // THE INTRO, BEFORE THE FIRST SHIFT (v102). The words are the content team's
            // (content/intro/intro_01.json); this side shows them once per run and steps out of
            // the way if there is nothing to show. It runs AFTER the desk is built and AFTER the room is
            // running, so the first thing behind the card is the room the player is about to work in --
            // not an empty screen, and not a silent one.
            if (!atDoor)
            {
                TryStartIntro();
                if (!ShowingIntro) TryStartTutorial(false);
            }
            var pauseInput = GetComponent<PauseMenuEscapeInput>();
            if (pauseInput == null) pauseInput = gameObject.AddComponent<PauseMenuEscapeInput>();
            pauseInput.bootstrap = this;

            if (ResumedFromSave)
                watchCopy = "SHIFT RESUMED - DAY " + Session.Day + " / " + watchCopy;
            PersistSave();                  // a run that is quit on day 1 must still persist
        }

        // --------------------------------------------------------------- player actions
        public void OnHotspot(string artifact)
        {
            if (_showingDebrief || _showingDaySummary || ShowEnding || LetterOpen || _clipboardOpen || _interviewOpen || IncidentOpen) { Cue(Sfx.Deny); return; }
            Presenter.Inspect(artifact);
            Cue(Sfx.Drawer);            // the player just opened something on the desk
        }

        /// <summary>
        /// THE HELP PAGE (v130.28, BUG-112). The player: "I can't click help". He could -- the press flipped
        /// this flag and nothing painted it, so the screen never changed.
        ///
        /// It is a MODE now, not a badge: opening it closes the letter and the alerts panel first, because a
        /// help page with a letter open behind it would be two full-screen things at once (the rule the night
        /// and the ending already obey). Closing it puts the desk back exactly as it was.
        /// </summary>
        /// <summary>
        /// HOW MANY TIMES THE PLAYER ASKED FOR EACH PAGE (v130.45). Counted BEFORE any refusal, which is the
        /// whole point: "the press never arrived" and "the press arrived and was refused" are different bugs and
        /// both look identical on screen. The runtime state dump prints these two numbers next to the page state,
        /// so the next report answers the question instead of raising it.
        /// </summary>
        public int HelpToggleCount { get; private set; }
        public int LetterToggleCount { get; private set; }

        public void ToggleHelp()
        {
            HelpToggleCount++;
            if (_interviewOpen) CloseInterview();
            _helpVisible = !_helpVisible;
            _helpPage = 0;                       // always opens on page one
            if (_helpVisible)
            {
                CloseLetter();
                CloseClipboard();
                CloseStaff();
                if (_alertsOpen) _alertsOpen = false;
            }
        }

        // --------------------------------------------------------------- APPLICANT INTERVIEW (A48/v181)
        /// <summary>Open the separate, free applicant-statement panel from the visible desk action.</summary>
        public bool OpenInterview()
        {
            if (Session == null || Session.Current == null || StampedToday || _interviewOpen ||
                LetterOpen || _helpVisible || _clipboardOpen || _inboxOpen || _staffOpen || _alertsOpen ||
                IncidentOpen || _showingDebrief || _showingDaySummary || ShowEnding || ShowingSweep || ShowingMenu || ShowingIntro)
            { Cue(Sfx.Deny); return false; }
            if (!ApplicantInterviewRules.HasExperienceEntry(Session.Current.Employer, Session.Current.YearsExperience))
            { Cue(Sfx.Deny); return false; }
            _interviewOpen = true;
            _interviewAnswered = false;
            Cue(Sfx.Page);
            return true;
        }

        /// <summary>Record only the visible-field restatement on screen; no ledger, score, clock budget or decision changes.</summary>
        public bool AskInterviewExperience()
        {
            if (!_interviewOpen || _interviewAnswered || Session == null || Session.Current == null ||
                !ApplicantInterviewRules.HasExperienceEntry(Session.Current.Employer, Session.Current.YearsExperience) ||
                ApplicantInterviewRules.ExperienceStatement(Session.Current.YearsExperience,
                    Session.Current.Employer).Length == 0)
            { Cue(Sfx.Deny); return false; }
            _interviewAnswered = true;
            Cue(Sfx.Page);
            return true;
        }

        public void CloseInterview()
        {
            if (!_interviewOpen) return;
            _interviewOpen = false;
            _interviewAnswered = false;
            Cue(Sfx.Page);
        }

        // --------------------------------------------------------------- THE APPLICATION / ID CLIPBOARD (v132)
        public void ToggleClipboard()
        {
            ClipboardToggleCount++;
            if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen || ShowingSweep || ShowingMenu || ShowingTutorial)
            { DenyCue(); return; }
            if (_helpVisible || LetterOpen || _inboxOpen || _staffOpen || _alertsOpen) { DenyCue(); return; }
            if (_clipboardOpen) { CloseClipboard(); return; }
            if (ClipboardApplicant == null || StampedToday) { DenyCue(); return; }
            _clipboardObservation = string.Empty;
            _clipboardPhotoRegion = 0;
            _clipboardPageIndex = 0;
            _clipboardPageFromIndex = 0;
            _clipboardPageTargetIndex = 0;
            _clipboardPageTurnProgress = 1f;
            _clipboardOpen = true;
            Cue(Sfx.Page);
        }

        public void CloseClipboard()
        {
            if (!_clipboardOpen) return;
            _clipboardOpen = false;
            _clipboardKeyboardLowered = false;
            _clipboardPageIndex = 0;
            _clipboardPageFromIndex = 0;
            _clipboardPageTargetIndex = 0;
            _clipboardPageTurnProgress = 1f;
            Cue(Sfx.Page);
        }

        /// <summary>Turn the clipboard from the applicant record to its role-skill assessment and back.</summary>
        public void ToggleClipboardPage()
        {
            if (!_clipboardOpen || _clipboardPageTurnProgress < 1f) { DenyCue(); return; }
            _clipboardPageFromIndex = _clipboardPageIndex;
            _clipboardPageTargetIndex = _clipboardPageIndex == 0 ? 1 : 0;
            _clipboardPageTurnProgress = 0f;
            Cue(Sfx.Page);
        }

        /// <summary>Hold state for the keyboard equivalent of the visible lower/release control.</summary>
        public void SetClipboardLowered(bool lowered) { _clipboardKeyboardLowered = _clipboardOpen && lowered; }

        /// <summary>A free, descriptive art observation only; it never opens evidence or changes a score/budget.</summary>
        public void SelectClipboardRegion(int delta)
        {
            if (!_clipboardOpen) return;
            _clipboardPhotoRegion = (_clipboardPhotoRegion + delta + 4) % 4;
        }

        public void InspectSelectedClipboardRegion() { InspectClipboardRegion(_clipboardPhotoRegion); }

        public void InspectClipboardRegion(int region)
        {
            if (!_clipboardOpen || Session == null || Session.Shift == null || Session.Shift.Current == null) return;
            _clipboardPhotoRegion = Math.Max(0, Math.Min(3, region));
            _clipboardObservation = ClipboardObservationRules.Observation(_clipboardPhotoRegion);
            Cue(Sfx.Page);
        }

        // --------------------------------------------------------------- THE INBOX (v130.50, docs/95 row A07)
        //
        // WHAT THIS IS, IN THE PLAYER'S WORDS: "the email events where the player receives different emails
        // through out the day ... what to approve and what not to approve."
        //
        // THE EMAILS ARE THE EMAILS THE COMPANY SENDS ITS OWN STAFF. Not an abstract quiz: the mailbox at the
        // desk belongs to the hiring officer, the mail is addressed to him, and every one of the fifteen
        // templates is a thing a real office gets -- an IT password reset from a lookalike domain, a "urgent"
        // wire request from the CEO, an unexpected invoice attachment, three replies to a thread he never
        // started. The player's job is the job he was hired for: decide what this company is allowed to do.
        //
        // THE RULE IS IN CORE, the day is here, and the money is in `Session` next to every other price, so the
        // day summary and the arc card can print this day's inbox line beside the interviews' (A08's debt).
        //
        // ONE VERDICT PER EMAIL, AND A PRESS IS A COMMITMENT. There is no undo: the page turns to a receipt that
        // names the tell he should have read, and the pad goes dead. That is the same contract as the letter's
        // stamp -- the player asked for consequences he designs, and the consequence of a decision in this game
        // has always been that it counts.
        private InboxDay _inbox;
        private bool _inboxOpen;
        private int _inboxDayOf = -1;          // which shift day `_inbox` was built for, or -1 for none

        /// <summary>Today's mail, built once per shift day from (run seed, day) and never rebuilt.</summary>
        public InboxDay InboxToday
        {
            get
            {
                if (Session == null) return null;
                if (_inbox == null || _inboxDayOf != Session.Day) BuildInbox();
                return _inbox;
            }
        }

        public bool InboxOpen { get { return _inboxOpen; } }
        public bool InboxAvailable { get { var d = InboxToday; return d != null && d.Count > 0; } }

        /// <summary>
        /// What the desk's plate prints: the same string the page's heading prints, from the same function.
        ///
        /// IT USED TO COMPUTE ITS OWN. `"INBOX " + (Count - Unanswered)` is the number of emails ALREADY ANSWERED,
        /// so a fresh day's plate read "INBOX 0/2" -- the player's screenshot of v130.52, with two emails waiting
        /// and the plate telling him there was nothing to do. `InboxRules.ReadingLine` was fixed for exactly this
        /// in v130.52 (BUG-186) and this line was missed, because the plate kept a second copy of the arithmetic
        /// and no gate compared the two. It now calls the one function, so the plate and the page cannot disagree.
        ///
        /// The "done" branch is kept because the plate must not change SHAPE when the mail is finished, but it is
        /// built from ReadingLine too rather than printing a constant.
        /// </summary>
        public string InboxPlateLabel
        {
            get
            {
                var d = InboxToday;
                if (d == null || d.Count == 0) return "INBOX";
                return HRZeroDay.Core.Rules.InboxRules.ReadingLine(d);
            }
        }

        /// <summary>Which sheet of the open email is showing. The page reads it; the pads prove they can turn it.</summary>
        public int InboxSheet
        {
            get { var d = InboxToday; return d == null ? 0 : d.Sheet; }
        }

        public bool InboxReceiptView
        {
            get { var d = InboxToday; return d != null && d.ReceiptView; }
        }

        public bool InboxAnswered
        {
            get
            {
                var d = InboxToday;
                return d != null && d.Current != null &&
                       (!d.Current.requiresResponse || d.AnswerAt(d.Index) != InboxVerdict.None);
            }
        }

        public bool InboxLinkAvailable
        {
            get
            {
                var d = InboxToday;
                return d != null && d.Current != null && d.Current.requiresResponse &&
                       !string.IsNullOrEmpty(d.Current.linkUrl) && d.AnswerAt(d.Index) == InboxVerdict.None &&
                       (d.LinkOpened == null || d.Index >= d.LinkOpened.Count || !d.LinkOpened[d.Index]);
            }
        }

        /// <summary>Charges actionable unanswered mail when the current shift closes, before its summary is recorded.</summary>
        private void SettleInboxDeadlinesForDayClose(int nextDay)
        {
            var day = InboxToday;
            if (day == null) return;
            int delta = HRZeroDay.Core.Rules.InboxRules.ApplyMissedDeadlines(day, nextDay);
            if (delta == 0) return;
            int count = delta / HRZeroDay.Core.Rules.InboxRules.MissedDeadlineTrustCost;
            Session.Shift.ApplyEmailTrust(delta, 0);
            LastInboxLine = HRZeroDay.Core.Rules.InboxRules.DeadlineReceiptLine(count, delta);
            PersistSave();
        }

        private void BuildInbox()
        {
            if (Session == null) { _inbox = null; _inboxDayOf = -1; return; }
            int day = Session.Day;
            var pool = InboxLoader.All();
            int missedDeadlines;
            _inbox = HRZeroDay.Core.Rules.InboxRules.BuildWithCarryover(
                Session.Seed, day, pool, Save == null ? null : Save.inboxMessages, out missedDeadlines);
            _inboxDayOf = day;
            _inboxOpen = false;
            if (missedDeadlines > 0)
            {
                int delta = missedDeadlines * HRZeroDay.Core.Rules.InboxRules.MissedDeadlineTrustCost;
                Session.Shift.ApplyEmailTrust(delta, 0);
                LastInboxLine = HRZeroDay.Core.Rules.InboxRules.DeadlineReceiptLine(missedDeadlines, delta);
                PersistSave();
            }
            // A new day adds fresh mail without clearing unanswered actionable mail. The tube returns to the
            // applicant card, and the backlog's original arrival/deadline and action state stay in the save.
            ShowMailOnGlass(null);
        }

        /// <summary>
        /// OPENS THE MAIL. Refused -- with the same deny cue as every other refused press -- when another
        /// full-screen moment owns the desk, exactly the rule ToggleLetter obeys. A page opened behind the night
        /// card or the walk would be the two-full-screens bug the night was rebuilt to fix (BUG-100).
        /// </summary>
        public void ToggleInbox()
        {
            InboxToggleCount++;
            if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen) { DenyCue(); return; }
            if (_helpVisible) { DenyCue(); return; }
            if (LetterOpen || _clipboardOpen || _staffOpen || _alertsOpen || _helpVisible) { DenyCue(); return; }
            if (_inboxOpen) { CloseInbox(); return; }
            var d = InboxToday;
            if (d == null || d.Count == 0) { DenyCue(); return; }
            _inboxOpen = true;
            d.ReceiptView = false;                 // UI view state is transient; opening starts at the email
            d.Opened = true;
            PersistSave();
            // ---- THE TUBE SWITCHES, IT DOES NOT GET COVERED (v130.51). His words: "the monitor switch between
            // inbox and applicant details". So the mail is handed to the glass and the desk underneath is left
            // exactly as it was -- the applicant is still in the chair, the room still lit, and coming back is a
            // switch back, not a re-open. This also removes the reason the old page had to hide the presenter:
            // one screen, two cards, never two things painted at once.
            ShowMailOnGlass(d);
            Cue(Sfx.Page);
        }

        public void CloseInbox()
        {
            if (!_inboxOpen) return;
            _inboxOpen = false;
            var day = InboxToday;
            if (day != null) day.ReceiptView = false;
            ShowMailOnGlass(null);              // the tube goes back to whoever is sitting in front of it
            Cue(Sfx.Page);
        }

        /// <summary>
        /// Hand the day's mail to the CRT, or (null) take it back. One call so the glass and the desk's own
        /// `_inboxOpen` cannot disagree -- the defect class this project keeps catching: a flag written in two
        /// places and read by one painter.
        /// </summary>
        private void ShowMailOnGlass(InboxDay day)
        {
            var glass = Glass;
            if (glass == null) return;
            glass.ShowMail(day);
        }

        /// <summary>
        /// Turn the mail by one step. Refuses with the deny cue at either end.
        ///
        /// ONE STEP IS ONE SHEET, THEN ITS FULL RECEIPT, THEN THE NEXT EMAIL: `InboxRules.Turn` owns the order,
        /// so the pads and arrow keys walk one sequence. Answering opens the receipt view immediately; PREV returns
        /// to the email and NEXT can reopen the receipt without changing the email's own sheet count.
        /// </summary>
        public void InboxTurn(int delta)
        {
            var d = InboxToday;
            if (!_inboxOpen || d == null) return;
            if (!HRZeroDay.Core.Rules.InboxRules.Turn(d, delta)) { DenyCue(); return; }
            ShowMailOnGlass(d);                  // the next email is painted now, not on the next hover
            Cue(Sfx.Page);
        }

        /// <summary>Runs a safe, local-only link simulation. The URL remains text; this method never opens a URI.</summary>
        public void InboxSimulateOpen()
        {
            var d = InboxToday;
            if (!_inboxOpen || d == null || !InboxLinkAvailable) { DenyCue(); return; }
            var result = HRZeroDay.Core.Rules.InboxRules.SimulateLinkOpen(d, d.Index);
            if (!result.Opened) { DenyCue(); return; }
            if (result.TrustDelta != 0 || result.Breach > 0)
                Session.Shift.ApplyEmailTrust(result.TrustDelta, result.Breach);
            LastInboxLine = result.Receipt;
            ShowMailOnGlass(d);
            PersistSave();
            Cue(result.Breach > 0 ? Sfx.Thud : Sfx.Key);
        }

        /// <summary>
        /// THE PRESS THAT COUNTS. `said` is the PLAYER's verdict -- one of the three pads he chose -- and
        /// `InboxRules.Judge` prices it, names the tell if he was wrong, and decides whether it was a breach.
        /// The money lands in the session's own trust fields so the day summary, the arc card and the ending read
        /// it without knowing the inbox exists.
        ///
        /// ANSWERING ONCE IS THE POINT: a second press on an answered email is refused with the deny cue, not
        /// silently re-priced. The player can still turn back to a receipt and re-read the tell.
        /// </summary>
        public void InboxAnswer(InboxVerdict said)
        {
            var d = InboxToday;
            if (!_inboxOpen || d == null || d.Current == null) return;
            if (said == InboxVerdict.None || !d.Current.requiresResponse) return;
            if (d.AnswerAt(d.Index) != InboxVerdict.None) { DenyCue(); return; }

            int before = Session.CorruptionLevel;
            d.Answered[d.Index] = said;
            d.ReceiptView = true;                 // show the complete result immediately, not a clipped fragment
            string line;
            Session.ApplyInboxVerdict(d.Current, said, out line);
            LastInboxLine = line;
            if (Session.CorruptionLevel > before)
                RaiseAlert(SecurityRules.Alert(AlertKind.CorruptionRose, Session.Day, null));
            // THE CUE IS THE VERDICT, NOT THE PRICE: the stamp for a commitment, the deny tone for a press the
            // page refused. A right answer clicks; a wrong one is silent, because the receipt is what tells him.
            ShowMailOnGlass(d);                  // the receipt is a new picture, not the old one with a caption
            PersistSave();
            Cue(Sfx.Stamp);
            // the last email answered closes nothing by itself -- the page turns to a receipt, and the player
            // closes it. A page that slams shut on the last answer takes the receipt with it.
        }

        /// <summary>The line the day summary prints for this inbox. Written by the last verdict; the summary
        /// reads it beside the interview tally (A08).</summary>
        public string LastInboxLine { get; private set; }

        public int InboxToggleCount { get; private set; }

        // --------------------------------------------------------------- ALERTS (v119.6, docs/87 v110)
        /// <summary>
        /// The ALERTS panel is up. It is a POPUP OVER THE DESK, not a screen: the shift keeps running behind
        /// it and ESC/ALERTS closes it, because a player should be able to look at the number without
        /// stopping the day (and because a modal over a timed interview is a way to lose a shift to a menu).
        /// </summary>
        public bool AlertsOpen { get { return _alertsOpen; } }
        private bool _alertsOpen;
        private readonly System.Collections.Generic.List<SecurityAlert> _alerts =
            new System.Collections.Generic.List<SecurityAlert>();
        /// <summary>The alerts this run has raised, newest last. Read by the HUD's panel and by the tests.</summary>
        public System.Collections.Generic.IList<SecurityAlert> Alerts { get { return _alerts; } }

        public void ToggleAlerts()
        {
            if (!_alertsOpen && (_helpVisible || LetterOpen || _clipboardOpen || _inboxOpen || _staffOpen ||
                                 _showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen))
            { DenyCue(); return; }
            _alertsOpen = !_alertsOpen;
            if (_alertsOpen) Cue(Sfx.Drawer);
            if (Hud != null) Hud.RefreshNow();
        }

        public void CloseAlerts()
        {
            if (!_alertsOpen) return;
            _alertsOpen = false;
            if (Hud != null) Hud.RefreshNow();
        }

        /// <summary>
        /// Records an alert. Public so the interaction layer and, later, the inbox can raise one; it is the
        /// ONLY way an alert enters the run, which is what keeps the panel and the rating in step.
        /// </summary>
        public void RaiseAlert(SecurityAlert alert)
        {
            if (alert == null) return;
            _alerts.Add(alert);
            if (Hud != null) Hud.RefreshNow();
        }

        /// <summary>The security rating right now, derived from the live session and never stored.</summary>
        public int SecurityNow
        {
            get
            {
                if (Session == null) return SecurityRules.Start;
                // v130.17: retain the existing persistent human-cost rule. The HUD and Alerts panel share the
                // same finalization helper so the loss cannot appear on one surface but not the other.
                int baseRating = SecurityRules.Compute(Session.Trust, Session.CorruptionLevel,
                                                       Session.Shift.SyntheticsHired);
                return SecurityRules.AfterHumanRuin(baseRating, Session.HumanRuin);
            }
        }

        /// <summary>The ALERTS panel's model, built fresh so it can never show a stale rating.</summary>
        public SecurityPanelModel SecurityPanelModel()
        {
            if (Session == null) return SecurityPanel.Build(SecurityRules.Start, 0, 0, _alerts);
            return SecurityPanel.Build(Session.Trust, Session.CorruptionLevel,
                                       Session.Shift.SyntheticsHired, _alerts, Session.HumanRuin);
        }

        /// <summary>The hires count for the HUD's live line, and the day's own quota progress.</summary>
        public int HiresThisRun { get { return Session == null ? 0 : Session.Shift.SyntheticsHired; } }

        // --------------------------------------------------------------- after-hours sweep
        /// <summary>
        /// Builds the walk's page lazily, once. Lazy because most Play sessions never reach a summary,
        /// and a failed build must not stop the desk from working: it is caught and logged, and the day
        /// simply skips the walk.
        /// </summary>
        private void EnsureSweep()
        {
            if (Walk != null) return;
            try
            {
                var view = SweepView.Attach(this);
                if (view.Build(DeskLayout.Load().canvas)) Walk = view;
                else Destroy(view.gameObject);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[HR//0D] sweep unavailable: " + ex.Message + " -- the day summary continues without it.");
                Walk = null;
            }
        }

        /// <summary>Called by SweepView when the last page clocks out.</summary>
        public void OnSweepFinished()
        {
            AdvanceIdentityInvestigation();
            // THE WALK IS OVER, SO THE NIGHT MAY START (v130.21, BUG-100). This is the one place that knows the
            // day's receipt has been read, which is the condition HudRules.NightMayBegin states. If a night is
            // owed, it is raised HERE instead of on the frame the day closed, so the card and the walk are never
            // both on screen and the keys always belong to the thing the player can see.
            RaiseOwedNight();
            if (IncidentOpen)
            {
                // the alarm owns the frame; the day's summary follows the answer (AnswerIncident opens it)
                Hud.RefreshNow();
                return;
            }
            _showingDaySummary = true;
            _summaryElapsed = 0f;
            Hud.RefreshNow();          // the summary must appear with the walk's line on the first frame
        }

        /// <summary>
        /// Carries one non-identifying lead into the newly-opened shift. A subsequent completed walk is the
        /// corroborating investigation event; only then is the AI presence identified. No movement, TALK, or
        /// WATCH state is changed here.
        /// </summary>
        private void AdvanceIdentityInvestigation()
        {
            if (Save == null || _sweepTraces == null || _sweepTraces.Count == 0) return;
            SweepTrace evidence = null;
            for (int i = 0; i < _sweepTraces.Count; i++)
            {
                var candidate = _sweepTraces[i];
                if (HRZeroDay.Core.Rules.IdentityInvestigation.HasSubstantiveEvidence(candidate) &&
                    (evidence == null || candidate.Severity > evidence.Severity)) evidence = candidate;
            }
            if (evidence == null) return;

            int stage = Save.identityInvestigationStage;
            int next = HRZeroDay.Core.Rules.IdentityInvestigation.StageAfterWalk(stage, true);
            if (next == stage) return;
            Save.identityInvestigationStage = next;
            if (next == HRZeroDay.Core.Rules.IdentityInvestigation.LeadCarried)
            {
                Save.identityInvestigationLead = HRZeroDay.Core.Rules.IdentityInvestigation.LeadFor(evidence);
                _sweepLine = HRZeroDay.Core.Rules.IdentityInvestigation.AppendDaySummaryLead(_sweepLine, evidence);
                RaiseAlert(SecurityRules.IdentityLeadAlert(Save.identityInvestigationLead, Session == null ? 0 : Session.Day));
            }
            else if (next == HRZeroDay.Core.Rules.IdentityInvestigation.Corroborated)
            {
                RaiseAlert(SecurityRules.Alert(AlertKind.IdentityConfirmed, Session == null ? 0 : Session.Day, null));
            }
            PersistSave();
        }

        /// <summary>
        /// The night a closed day owes the player. Remembered when the day closed, raised when the screen is
        /// free -- never both at once. <see cref="Core.Rules.HudRules.NightMayBegin"/> is the rule; this only
        /// applies it, and the gate walks the same function.
        /// </summary>
        private int _nightOwedDay;
        private bool _nightOwed;

        /// <summary>Raises the night a closed day owed, if the screen is free. Idempotent.</summary>
        private void RaiseOwedNight()
        {
            if (!_nightOwed) return;
            if (!Core.Rules.HudRules.NightMayBegin(ShowingSweep, false)) return;
            _nightOwed = false;
            BeginNight(_nightOwedDay);
        }

        private void StartSweep()
        {
            EnsureSweep();
            if (Walk == null) { _showingDaySummary = true; _summaryElapsed = 0f; return; }
            if (!Walk.Open(_sweepTraces, _sweepCorruption)) { _showingDaySummary = true; _summaryElapsed = 0f; return; }
            CloseLetter();
            Presenter.Hide();
        }

        /// <summary>
        /// Legacy advance callback while the walk is on screen. It routes through SweepView's proximity ACTION
        /// path and cannot directly change floors; the live keyboard action uses SweepAct().
        /// </summary>
        public bool SweepAdvance()
        {
            if (!ShowingSweep) return false;
            Walk.Advance();
            return true;
        }

        // ---------------------------------------------------------------- v130.70, A40: WALKING
        //
        // His words: "during routine walk, can we allow the player to walk or to use the elevation when they
        // want?" and then "can the player look around?". `SweepView.Walk` holds a WalkState -- a floor index, an
        // X in canvas px, a facing. These four methods are the whole interface between the keys and that place;
        // every one of them refuses when the walk is not on screen, so no key can move a player who is at a desk.

        /// <summary>One step left or right. False when the wall was already there.</summary>
        public bool SweepStep(int dir)
        {
            if (!ShowingSweep) return false;
            bool moved = Walk.StepWalker(dir);
            if (moved) Cue(Sfx.Step);              // a footstep ONLY when a foot moved
            return true;                            // the key is consumed either way: the walk owns every key
        }

        /// <summary>
        /// ACTION: talk, watch, take the lift, go down, or leave the building.
        ///
        /// The lift is a PLACE. Standing anywhere else on the floor and pressing this says so on the strip instead
        /// of teleporting, which is the difference he asked for -- "when they want" means where they are, too.
        /// </summary>
        public bool SweepAct()
        {
            if (!ShowingSweep) return false;
            Walk.ActHere();
            return true;
        }

        /// <summary>
        /// STEP BACK, one press (v130.71). [S]/[DOWN]. There is no floor below your own, so this is a step
        /// backwards on the floor you are on -- and on a screen it is the walker's other foot, not a descent.
        /// </summary>
        public bool SweepStepBack()
        {
            if (!ShowingSweep) return false;
            bool moved = Walk.StepWalker(-1);
            if (moved) Cue(Sfx.Step);              // cue only when the backward step moves the walker
            return true;
        }

        /// <summary>
        /// READ THE BOARD, from the walk (v130.72, BUG-252). [TAB]. Prints the security line on the strip; it does
        /// not open a panel, because a panel over a composed page is a second painter over the same pixels.
        /// </summary>
        public bool SweepReadBoard()
        {
            if (!ShowingSweep) return false;
            Walk.ReadBoard();
            return true;
        }

        /// <summary>
        /// CLOCK OUT: the walk's only exit (v130.71, BUG-246). [X] or ESC.
        ///
        /// Before this the walk had no keyboard exit at all: [X] printed a page cue over a page that stayed up, and
        /// ESC did the same, so the only way out of a walk was to press SPACE once per floor and hope. Clocks out
        /// the same way the last floor does, so the day summary, the night and the save all follow the one path.
        /// </summary>
        public bool SweepClockOut()
        {
            if (!ShowingSweep) return false;
            Walk.ClockOut();
            return true;
        }

        /// <summary>LOOK AROUND: turns the walker. It never moves them -- see WalkRules.WalkState.Look.</summary>
        public bool SweepLook(int dir)
        {
            if (!ShowingSweep) return false;
            Walk.LookAround(dir);
            return true;
        }

        /// <summary>Where the player is in the walk, for the view and for the state dump. Null when not walking.</summary>
        public Core.Rules.WalkState WalkPlace { get { return ShowingSweep ? Walk.Place : null; } }

        /// <summary>
        /// WHO WAS IN THE BUILDING TONIGHT, from the CLOSED day's roster (v130.70, A40).
        ///
        /// The walk may only put somebody in a corridor if they were actually at the desk today -- the same rule
        /// the traces obey, and for the same reason: a face the player never met is not a receipt, it is a stranger
        /// to be suspicious of, which would make the walk a second game. Read from `_closedRoster`, which is the
        /// day that has just ended, not `Session.Shift.Today`, which is already tomorrow.
        /// </summary>
        public System.Collections.Generic.List<string> SweepRosterNames
        {
            get
            {
                var names = new System.Collections.Generic.List<string>();
                if (_closedRoster == null) return names;
                for (int i = 0; i < _closedRoster.Count; i++) names.Add(_closedRoster[i].fullName);
                return names;
            }
        }

        /// <summary>
        /// Which of those people put a MACHINE in your chair. The walk uses it to put the word WATCH on somebody
        /// instead of TALK -- a second look at a face, never a verdict: the rule says what is standing there, and
        /// the player still decides what it means.
        /// </summary>
        public System.Collections.Generic.List<bool> SweepRosterIsMachine
        {
            get
            {
                var flags = new System.Collections.Generic.List<bool>();
                if (_closedRoster == null) return flags;
                for (int i = 0; i < _closedRoster.Count; i++)
                    flags.Add(_closedRoster[i].IsSynthetic);
                return flags;
            }
        }

        public void ToggleStaff()
        {
            StaffToggleCount++;
            if (_staffOpen) { CloseStaff(); return; }
            if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen || ShowingSweep || ShowingMenu ||
                _helpVisible || LetterOpen || _clipboardOpen || _inboxOpen || _alertsOpen || Session == null ||
                Session.Shift == null || Session.Shift.HiredEmployeeIds.Count == 0)
            { DenyCue(); return; }
            _staffIndex = Math.Max(0, Math.Min(_staffIndex, Session.Shift.HiredEmployeeIds.Count - 1));
            _staffReceipt = string.Empty;
            _staffOpen = true;
            Cue(Sfx.Page);
            if (Hud != null) Hud.RefreshNow();
        }

        public void CloseStaff()
        {
            if (!_staffOpen) return;
            _staffOpen = false;
            _staffReceipt = string.Empty;
            Cue(Sfx.Page);
            if (Hud != null) Hud.RefreshNow();
        }

        public void TurnStaff(int delta)
        {
            if (!_staffOpen || Session == null || Session.Shift == null) return;
            int count = Session.Shift.HiredEmployeeIds.Count;
            int next = _staffIndex + delta;
            if (next < 0 || next >= count) { DenyCue(); return; }
            _staffIndex = next;
            _staffReceipt = string.Empty;
            if (Hud != null) Hud.RefreshNow();
        }

        public void FireSelectedEmployee()
        {
            if (!_staffOpen || Session == null || Session.Shift == null) { DenyCue(); return; }
            var shift = Session.Shift;
            var employee = shift.HiredEmployeeAt(_staffIndex);
            if (employee == null || !shift.FireEmployee(employee.id)) { DenyCue(); return; }
            _staffReceipt = "EMPLOYEE DISMISSED. TRUST -" + ShiftController.FireEmployeeTrustCost.ToString();
            if (shift.RunFinished) _staffOpen = false;
            else if (shift.HiredEmployeeIds.Count == 0) _staffIndex = 0;
            else if (_staffIndex >= shift.HiredEmployeeIds.Count) _staffIndex = shift.HiredEmployeeIds.Count - 1;
            PersistSave();
            if (Hud != null) Hud.RefreshNow();
        }

        public string StaffPageReceipt { get { return _staffReceipt; } }
        public int StaffSelectionIndex { get { return _staffIndex; } }

        public void ToggleLetter()
        {
            LetterToggleCount++;
            if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen) return;
            if (_helpVisible || _inboxOpen || _alertsOpen || _staffOpen) return;                    // the help page owns the screen (v130.28)
            if (_clipboardOpen) { DenyCue(); return; }
            if (LetterOpen) { CloseLetter(); return; }
            if (Letter == null || Session == null || Session.Paperwork == null) return;
            if (!Session.Paperwork.CanOpen) return;      // one read, then commit: no reopen after stamp
            if (!Letter.OpenPaperwork(Session.Paperwork)) return;
            Presenter.Hide();
        }

        /// <summary>Which sheet of the open letter is showing, and how many there are (v130.29). The page's turn
        /// pads read these; the keyboard's A and D drive the same two numbers, so there is one page index.</summary>
        public int LetterPageIndex { get { return Letter != null && Letter.session != null ? Letter.session.pageIndex : 0; } }
        public int LetterPageCount { get { return Letter != null && Letter.session != null ? Letter.session.pages.Count : 0; } }

        /// <summary>
        /// Turn the letter's page by one sheet (v130.29). Negative is back. This is what the two pads on the page
        /// press, and what A / D press: ONE method, so the printed line "A PREV  D NEXT" and the controls under
        /// it can never drift apart. It refuses with the deny cue when there is nothing to turn to, because a
        /// press that does nothing silently reads as a broken control.
        /// </summary>
        public void LetterTurn(int delta)
        {
            if (!LetterOpen || Letter == null || Letter.session == null) return;
            int want = Letter.session.pageIndex + delta;
            if (want < 0 || want >= Letter.session.pages.Count) { Cue(Sfx.Deny); return; }
            if (delta < 0) Letter.PrevPage(); else Letter.NextPage();
            Cue(Sfx.Page);
        }

        public void CloseLetter()
        {
            if (Letter != null) Letter.Close();
        }

        /// <summary>1..5 toggle a letter flag; 6 picks "insufficient" on the desk.</summary>
        public void NumberKey(int n)
        {
            if (n < 1 || n > 6) return;
            // THE NIGHT OWNS THE DIGITS WHILE IT IS UP (v130.18). A number pressed during an alarm answers the
            // alarm; it must never also flag a letter the player is not looking at, and it must never reach a
            // decision the player has already filed. The night is not the desk -- it interrupts it.
            if (IncidentOpen)
            {
                if (IncidentBriefOpen) Cue(Sfx.Deny);
                else if (n <= 3) AnswerIncidentSlot(n);
                else Cue(Sfx.Deny);
                return;
            }
            if (LetterOpen)
            {
                if (n > 5 || Session == null || Session.Paperwork == null) return;
                var flags = Session.Paperwork.flags;
                if (flags == null || n > flags.Count) return;
                Session.TogglePaperFlag(flags[n - 1].id);
                return;
            }
            if (Decision != null) Decision.ChooseReason(n - 1);
        }

        public void Approve()
        {
            if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen) { Cue(Sfx.Deny); return; }
            CloseLetter();
            if (Decision != null) Decision.Approve();
        }

        public void Reject()
        {
            if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen) { Cue(Sfx.Deny); return; }
            CloseLetter();
            if (Decision != null) Decision.Reject();
        }

        /// <summary>
        /// v130.16: CONTAIN. The pad is only clickable once a surface is open (HudRules.Available), and this
        /// method refuses on the same condition rather than trusting the pad: a dead control is drawn grey,
        /// and the rule behind it is a rule, not a paint.
        /// </summary>
        public void Contain()
        {
            if (_showingDebrief || _showingDaySummary || ShowEnding || IncidentOpen) { Cue(Sfx.Deny); return; }
            // NO alert here. A refused pad is not an event: it is the pad saying no, which is what grey
            // means everywhere else in this game. Raising HumanContained for a press that did nothing would
            // have put the loudest alert in the game on a player who had not done anything yet.
            if (!EvidenceOpen) { Cue(Sfx.Deny); return; }
            CloseLetter();
            if (Decision != null) Decision.Contain();
        }

        /// <summary>
        /// Has the player opened a surface on the applicant in the chair? The CONTAIN pad is painted from this
        /// on every frame, so it cannot disagree with the rule that refuses the click.
        /// </summary>
        public bool EvidenceOpen
        {
            get
            {
                if (Session == null) return false;
                var ledger = Session.Ledger;
                if (ledger == null) return false;
                return ledger.OpenedSurfaces.Count > 0 || ledger.FoundCount > 0;
            }
        }

        // ---- v130.17/v130.18: the night (docs/22) -----------------------------------------------------------
        /// <summary>
        /// Is the night's card on screen? While it is, the card owns the desk.
        ///
        /// v130.23 (BUG-102): this used to go false the instant the player answered, which handed the very
        /// next press to the day summary and then to the next day -- the player's "clicking anywhere takes me
        /// to day 5". The card now stays up, showing what the answer cost, until the player has read it; the
        /// alarm's clock stops at the answer (`_incidentSettled`), so nothing is ticking while he reads.
        /// </summary>
        public bool IncidentOpen { get; private set; }
        /// <summary>The untimed source-backed clue screen shown before the night answer clock begins.</summary>
        public bool IncidentBriefOpen { get; private set; }
        /// <summary>The outcome of the night, once answered. The day summary reads it.</summary>
        public Core.Rules.IncidentOutcome LastIncident { get; private set; }
        /// <summary>Seconds left on the night's alarm. It runs while the player is still reading the log.</summary>
        public int IncidentSecondsLeft { get; private set; }
        /// <summary>Is the Field Manual page up? One page, and opening it is the ONLY way to spend the 8 s.</summary>
        public bool IncidentHintOpen { get; private set; }
        private Core.Rules.IncidentPlan _incidentPlan;
        private Core.Rules.IncidentResponse _incidentAnswer;
        private bool _incidentAnswered;

        /// <summary>The alarm's own copy, for the answer card. Null when no night is happening.</summary>
        public Core.Rules.IncidentPlan IncidentPlan { get { return IncidentOpen ? _incidentPlan : null; } }

        /// <summary>
        /// Called when a day closes and a night begins. The rule decides WHETHER there is a night (day >= 3,
        /// seeded per run); this only asks it and opens the alarm. A night with no incident is the normal case
        /// and it says nothing at all.
        /// </summary>
        public void BeginNight(int day)
        {
            if (IncidentOpen) return;
            // ONE FULL-SCREEN SCREEN AT A TIME (v130.21). If a caller reaches this while the walk is still up,
            // the night is NOT dropped -- it stays owed and is raised when the walk clocks out.
            if (!Core.Rules.HudRules.NightMayBegin(ShowingSweep, false)) { _nightOwedDay = day; _nightOwed = true; return; }
            bool skillTriggeredDataExfil = Session != null && Session.Shift != null &&
                                            Session.Shift.ConsumeDataExfilTriggerForNight(day);
            var kind = Core.Rules.IncidentRules.ForNight(day, Session != null ? Session.Seed : 0,
                                                        Session != null ? Session.CorruptionLevel : 0,
                                                        skillTriggeredDataExfil);
            if (kind == Core.Rules.IncidentKind.None) return;
            _incidentPlan = Core.Rules.IncidentRules.Plan(kind, skillTriggeredDataExfil,
                Session != null ? Session.Seed : 0, day);
            _incidentAnswer = Core.Rules.IncidentResponse.None;
            _incidentAnswered = false;
            _incidentSettled = false;
            LastIncident = null;
            IncidentHintOpen = false;
            IncidentSecondsLeft = Core.Rules.IncidentRules.NightSeconds;
            IncidentOpen = true;
            IncidentBriefOpen = true;
            IncidentHintOpen = false;
            Cue(Sfx.Page);
        }

        /// <summary>Starts the actual 75-second alarm after the player has read the earlier-evidence brief.</summary>
        private void StartIncidentAlarm()
        {
            if (!IncidentOpen || !IncidentBriefOpen || _incidentPlan == null) return;
            IncidentBriefOpen = false;
            IncidentSecondsLeft = Core.Rules.IncidentRules.NightSeconds;
            IncidentHintOpen = false;
            Cue(Sfx.Phone);
            Hud.RefreshNow();
        }

        /// <summary>One entry point for the night's clock, so the view, the gate and the rule cannot disagree.</summary>
        private void TickNight(float deltaSeconds)
        {
            if (!IncidentOpen || IncidentBriefOpen) return;
            if (_incidentSettled) return;        // answered: the card is a receipt now, and a receipt does not tick
            IncidentSecondsLeft -= (int)Mathf.Floor(deltaSeconds);   // whole seconds: the card prints M:SS
            if (IncidentSecondsLeft > 0) return;
            IncidentSecondsLeft = 0;
            // THE ALARM RAN OUT, and the rule says that is the worst thing the player can do (docs/22: -8,
            // against a wrong answer's -6). It is recorded exactly like an answer, with None as the answer.
            AnswerIncident(Core.Rules.IncidentResponse.None);
        }

        /// <summary>
        /// v130.18: the manual key. Tab spends 8 of the night's 75 seconds to open one page of the concept
        /// behind tonight's incident, and the same key closes it for free -- a key that costs time to CLOSE
        /// would be a trap, and the point of the page is to teach, not to punish reading.
        /// </summary>
        public void ToggleIncidentHint()
        {
            if (!IncidentOpen || IncidentBriefOpen) return;
            if (IncidentHintOpen) { IncidentHintOpen = false; Cue(Sfx.Page); return; }
            int cost = HRZeroDay.Core.Rules.HudRules.HintCostSeconds;
            if (IncidentSecondsLeft <= cost) { Cue(Sfx.Deny); return; }   // it cannot be paid for
            IncidentSecondsLeft -= cost;
            IncidentHintOpen = true;
            Cue(Sfx.Page);
        }

        /// <summary>Answers row 1, 2 or 3 (the same rows the card's plates show, in the same order).</summary>
        public void AnswerIncidentSlot(int slot)
        {
            if (_incidentPlan == null) return;
            if (slot < 1 || slot > 3) return;
            AnswerIncident(_incidentPlan.Options[slot - 1]);
        }

        /// <summary>
        /// v130.17: answer the night's incident. The rule decides the numbers; this carries the answer, records
        /// it, and hands the trust and corruption to the run. Answering twice is impossible: the second call
        /// is the same night's second press, and there is no second chance.
        /// </summary>
        public void AnswerIncident(Core.Rules.IncidentResponse answer)
        {
            if (!IncidentOpen || IncidentBriefOpen || _incidentAnswered) return;
            _incidentAnswer = answer;
            _incidentAnswered = true;
            // the card STAYS (v130.23): the alarm is over, but the screen is not handed to the next day until
            // the player has read what the answer cost. See DismissIncidentReceipt.
            IncidentHintOpen = false;
            var outcome = Core.Rules.IncidentRules.Answer(_incidentPlan, answer, null);
            LastIncident = outcome;
            if (Session != null) Session.ApplyIncident(outcome);
            // The night has no new sounds: a right answer is the confirm ding the desk already owns, a
            // half answer is the page turn, and letting it all through is the deny buzz.
            Cue(outcome.Correct ? Sfx.Key : (outcome.DamageSuffered >= outcome.MaxDamage ? Sfx.Deny : Sfx.Page));
            if (outcome.CorruptionGained > 0)
                RaiseAlert(SecurityRules.Alert(AlertKind.CorruptionRose, Session != null ? Session.Day : 0, null));
            // THE ANSWER IS THE ONLY THING THAT STOPS THE CLOCK (v130.23, BUG-102).
            //
            // The player answered the night, read the summary, clicked to go on -- and the screen went to day
            // 5. It was not a click bug: `Update` calls `if (IncidentOpen) TickNight(...)`, this method set
            // `IncidentOpen = false` on the answer AND opened the day's summary, so the card vanished, the
            // summary was already dismissable, and the NEXT press -- any press -- spent the day. It read as
            // "clicking anywhere takes me to day 5", because that is what it was.
            //
            // One press, one thing. Answering settles the night and does nothing else; the card becomes a
            // receipt; and the press that closes the receipt is the only thing that opens the day's summary.
            _incidentSettled = true;
        }

        /// <summary>
        /// Has tonight's alarm been answered, and has the answer been read? (v130.23, BUG-102.)
        ///
        /// True from the moment `AnswerIncident` settles a night until the player's next press. While it is
        /// true the card keeps the frame and a press goes to the receipt, never to the next day.
        /// </summary>
        public bool IncidentSettled { get { return _incidentSettled; } }
        private bool _incidentSettled;

        /// <summary>
        /// WHAT THE CARD SAYS AFTER THE ANSWER (v130.23, BUG-102). The card used to vanish the instant a row was
        /// pressed: the alarm stopped, the summary slid in, and the player was left holding a click with
        /// nothing on screen that owned it -- so the click advanced the day. Now the answer is READ first, on
        /// the same card, in the same words the day summary will use later.
        /// </summary>
        public string IncidentReceiptLine()
        {
            if (LastIncident == null) return string.Empty;
            return LastIncident.DebriefLine;
        }

        /// <summary>
        /// THE PRESS THAT DISMISSES A SETTLED NIGHT. Returns true if this call consumed the press: the first
        /// press after the answer closes the receipt and hands the frame to the day's summary; a press while
        /// the alarm is still running is NOT this method's (it belongs to the rows).
        /// </summary>
        public bool DismissIncidentReceipt()
        {
            if (!_incidentSettled) return false;
            _incidentSettled = false;
            IncidentOpen = false;
            IncidentBriefOpen = false;
            _showingDaySummary = true;
            _summaryElapsed = 0f;
            if (Hud != null) Hud.RefreshNow();
            return true;
        }

        /// <summary>
        /// The night's outcome, as one line for the day summary. Empty when tonight was quiet.</summary>
        public string IncidentSummaryLine()
        {
            if (LastIncident == null) return string.Empty;
            return LastIncident.DebriefLine;
        }

        /// <summary>The concept behind the night, for the day summary. Empty when tonight was quiet.</summary>
        public string IncidentTeachingLine()
        {
            if (LastIncident == null) return string.Empty;
            return LastIncident.TeachingLine;
        }

        /// <summary>STEP OUT during the post-interview fork; costs 15 shared shift minutes and returns one clue.</summary>
        public bool StepOut()
        {
            if (Session == null || !_showingDebrief || !Session.SideWorkForkOpen || !Session.CanStepOut)
            {
                DenyCue();
                return false;
            }
            var clue = Session.StepOutForEvidence();
            if (clue == null) { DenyCue(); return false; }
            PersistSave();
            var overlay = GetComponentInChildren<DeskEvidenceOverlay>(true);
            if (overlay != null)
                overlay.ShowCallout(Presenter.DocumentRect(), "STEP OUT // EVIDENCE", clue.Source + ": " + clue.Text + "  SHIFT TIME LEFT: " + Session.ShiftMinutesRemaining + "M.");
            Cue(Sfx.Page);
            return true;
        }

        /// <summary>Space/Enter: advance the debrief, then the day summary, then the next applicant.</summary>
        public void Continue()
        {
            // THE ENDING'S ONE CONTROL IS NEW RUN, AND IT IS THIS BUTTON (v130.19, BUG-095). The router sends
            // SPACE/ENTER and the HUD's plate here, and this method used to fall off the end of the chain --
            // neither the debrief nor the summary was open, so nothing happened and the monitor stayed dark.
            // That is exactly what the player reported: "I can click new run button which turns off monitor and
            // nothing happens."
            if (ShowEnding) { Restart(); return; }
            // The night owns its own presses (v130.23, BUG-102). While the alarm is up, SPACE/ENTER and a press
            // on the card are not "go on": before the answer they are nothing, and after it they close the
            // receipt. Never the day.
            if (IncidentOpen)
            {
                if (IncidentBriefOpen) StartIncidentAlarm();
                else DismissIncidentReceipt();
                return;
            }
            if (_showingDebrief)
            {
                Session.CloseSideWorkFork();
                _showingDebrief = false;
                // The handled word impression belongs to the debrief only. Clear it as soon as Continue is
                // accepted, even when the next screen is a walk/summary and the next applicant is not opened yet.
                if (Decision != null) Decision.ClearCommittedImpression();
                if (Session.DayFinished || Session.Finished)
                {
                    // captured BEFORE CloseDay advances the shift: this is the roster of the day being
                    // closed, and the only one the walk and the summary may talk about
                    _closedRoster = new System.Collections.Generic.List<HRZeroDay.Core.Data.ApplicantRecord>(
                        Session.Shift.Today);
                    var closedDay = Session.LastClosedDay;
                    int corruptionBefore = Session.CorruptionLevel;
                    SettleInboxDeadlinesForDayClose(Session.Day + 1);
                    LastDay = Session.CloseDay();
                    RecordDay(LastDay, closedDay);
                    if (Session.CorruptionLevel > corruptionBefore)
                        RaiseAlert(SecurityRules.Alert(AlertKind.CorruptionRose, closedDay, null));
                    // THE NIGHT IS OWED, NOT RAISED -- YET (v130.21, BUG-100).
                    //
                    // v130.18 raised it here, on the reasoning that the night is what the receipt is for. That
                    // reasoning put two full-screen screens on the same frame: the alarm's card at order 70 and
                    // the walk at order 180, so the player saw the walk and the alarm silently owned the keys.
                    // The night is now REMEMBERED here and raised in OnSweepFinished (or right below, when the
                    // day has no walk), which is the only place that knows the receipt has been read.
                    _nightOwedDay = closedDay;
                    _nightOwed = true;
                    CloseAlerts();          // a closed day is a closed popup; the summary owns the screen now
                    RecordArc(LastDay, closedDay);
                    CloseLetter();
                    Presenter.Hide();

                    // DECIDED 2026-11-26: the walk happens only on a day when something got through.
                    // A quiet office is not a scene; that day goes straight to the summary.
                    //
                    // FROM THE CLOSED DAY'S ROSTER (v101). CloseDay() has already advanced the shift, so
                    // Session.Shift.Today is the NEXT roster -- building the walk from it could name
                    // somebody the player had not met. The walk is a receipt; it may only name people who
                    // were actually at the desk today.
                    _sweepCorruption = Session.CorruptionLevel;
                    _sweepTraces = Sweep.ForClosedDay(_sweepCorruption, _closedRoster,
                                                      LastDay == null ? 0 : LastDay.SyntheticsHired);
                    // The walk's building, traces and roaming cast all use the actual run infiltration level.
                    // A day number is chronology, not corruption: using it made a clean late shift look breached.
                    _sweepLine = SweepScript.SummaryLine(_sweepCorruption, _sweepTraces);
                    if (Sweep.HasSweep(closedDay) && Core.Rules.HudRules.WalkMayOpen(IncidentOpen)) StartSweep();
                    else
                    {
                        // no walk on this day, so the receipt is the summary: the night is raised now
                        RaiseOwedNight();
                        if (!IncidentOpen) { _showingDaySummary = true; _summaryElapsed = 0f; }
                    }
                }
                else if (Decision != null) Decision.NextApplicant();
                return;
            }
            if (_showingDaySummary)
            {
                if (!string.IsNullOrEmpty(LastInboxLine) && LastInboxLine.StartsWith("MISSED ", System.StringComparison.Ordinal))
                    LastInboxLine = string.Empty;
                _showingDaySummary = false;
                // the summary is done: a finished run hands over to the ending (ShowEnding is now true, so the
                // NEXT press of this same button restarts), and a finished DAY opens the next morning.
                if (Session.Finished) return;
                if (Decision != null) Decision.NextApplicant();
            }
        }

        /// <summary>The desk's ScreenLight, found once; null until the room is built.</summary>
        private ScreenLight Tube { get { return _tube != null ? _tube : (_tube = FindAnyObjectByType<ScreenLight>()); } }
        private ScreenLight _tube;

        /// <summary>
        /// The tube's live state (v120, request E). The desk reads this every frame; nothing else decides.
        /// Same three inputs the rest of the game uses for "is the desk being worked", so the screen can
        /// never be on during the ending or off during an interview.
        /// </summary>
        /// <summary>
        /// IS THE MONITOR SWITCHED ON BY THE PLAYER? (v130.4.)
        ///
        /// The player asked, literally: "How to turn on the monitor." Until now they could not -- the tube's
        /// state was decided entirely by the game (ON at the desk, IDLE over the walk, OFF at the ending), so
        /// the one light the brief said must be switchable *by the player* had no switch on it. This is that
        /// switch: F (or a tap on the monitor's glass) flips it, the same way L flips the letter.
        /// It is an OVERRIDE, not a replacement: `ScreenStateNow()` still owns the three automatic cases, and
        /// the override can only ever turn the tube OFF (never force it on during the ending or the walk).
        /// </summary>
        /// <summary>Set by the HR//0D menu or a key to force a state dump on the next frame (v130.45).</summary>
        public bool showStateDump;

        public bool MonitorSwitchOff { get { return _monitorOff; } }
        private bool _monitorOff;

        /// <summary>Flip the monitor's power. Returns the state it is in afterwards (true = lit).</summary>
        public bool ToggleMonitor()
        {
            _monitorOff = !_monitorOff;
            // THE SWITCH HAS TO REACH THE TUBE (v130.5, BUG-043). The player: "the table lights at the sides
            // while the monitor is the same when F is clicked". Flipping the flag alone changes NOTHING that
            // has been drawn: the glass keeps its last baked frame, and the only thing that visibly moved was
            // the light pool -- which is the spill, i.e. the effect, not the object. The tube is told here.
            var tube = Tube;
            if (tube != null)
            {
                tube.SetState(ScreenStateNow());     // the state the rest of the game would ask for, now
                tube.Repaint();                      // the room's surfaces re-baked against the new rig
            }
            // ---- AND THE GLASS ITSELF (v130.6, BUG-043). `ScreenLight` is the room's light; the CARD on the
            // glass is `MonitorScreenView`, a different object, and it was never told anything by anybody --
            // no power, no run, no refresh. So the tube's picture could not change no matter what was pressed.
            // The player has now reported this twice; it is not a light bug, it is an unwired object.
            SetGlass(_monitorOff ? ScreenState.Off : ScreenState.On);
            if (Hud != null) Hud.RefreshNow();
            Cue(Sfx.Key);
            return !_monitorOff;
        }

        // --------------------------------------------------------------- the glass (v130.6, BUG-043)
        /// <summary>The one object that draws the tube's card. Found lazily: the desk is built before we wake.</summary>
        private MonitorScreenView _glass;
        private MonitorScreenView Glass
        {
            get { return _glass != null ? _glass : (_glass = FindAnyObjectByType<MonitorScreenView>()); }
        }

        /// <summary>
        /// Tells the glass what it is: OFF (a dead tube, no card), ON (the card), or IDLE (the card, dimmed by
        /// the room's light as before). One call, one place, so the switch and the run cannot disagree.
        /// </summary>
        private void SetGlass(ScreenState s)
        {
            var glass = Glass;
            if (glass == null) return;
            glass.Lit = s != ScreenState.Off;
        }

        /// <summary>Hands the glass the live run and repaints it. Called at start and after a new shift.</summary>
        private void BindGlass()
        {
            var glass = Glass;
            if (glass == null || Session == null) return;
            glass.Bind(Session.Shift);
            glass.Lit = !_monitorOff;
        }

        // --------------------------------------------------------------- the lamp (v130.5, BUG-040)
        /// <summary>The desk lamp is ON. New shifts start with it on; the switch is `ToggleLamp`.</summary>
        public bool LampOn { get { return _lampOn; } }
        private bool _lampOn = true;

        /// <summary>Where the fixture stands on the canvas, TOP-DOWN rows, read off desk_layout.json:
        /// the lamp layer is 56x132 at bottom-left (420,55), i.e. rows 83..214. Handing a player a light
        /// they can see and no way to touch it is the same as not having the light.</summary>
        public const int LampBoxL = 420, LampBoxR = 476, LampBoxT = 83, LampBoxB = 215;

        public static bool InLampBox(int x, int y)
        {
            return x >= LampBoxL && x <= LampBoxR && y >= LampBoxT && y <= LampBoxB;
        }

        /// <summary>
        /// THE LAMP'S SWITCH (v130.5). Before this the desk lamp had no switch at all: `DeskLightDriver.lampOn`
        /// was a constant `true`, so the second practical was decoration. Now L, or a tap on the fixture,
        /// takes the room's warm light away and puts it back -- and because the lamp's pool is its own source
        /// in `LightRig`, its neighbours (the mug, the forms, the wood under the shade) gain and lose a ramp
        /// step as it goes. That is the player's rule: a light that produces light must be SEEN landing on the
        /// things around it, and the only way to be sure it is landing is to be able to turn it off.
        /// </summary>
        public bool ToggleLamp()
        {
            _lampOn = !_lampOn;
            DriveLamp();
            Cue(Sfx.Key);
            return _lampOn;
        }

        /// <summary>Pushes the lamp's state into the fixture, the driver and the light, all three.</summary>
        private void DriveLamp()
        {
            var driver = GetComponent<DeskLightDriver>();
            if (driver != null) driver.lampOn = _lampOn;
            var lamp = GetComponentInChildren<LampView>(true);
            if (lamp != null) lamp.SetOn(_lampOn);
            var tube = Tube;
            if (tube != null) tube.lampOn = _lampOn;      // repaints the desk's surfaces with the lamp out
        }

        /// <summary>The canvas rect of the monitor's glass, so a tap on it is a power button. Mirrors
        /// ScreenLight's measured glass (x 273..454, top-down rows 69..162 on the 480x270 canvas).</summary>
        public const int MonitorGlassL = 273, MonitorGlassR = 454, MonitorGlassT = 69, MonitorGlassB = 162;

        public ScreenState ScreenStateNow()
        {
            // A menu over a live run keeps the tube IDLE rather than OFF: the run is still behind the door,
            // and the door's own room is lit by MenuView, not by this light. The one case that is genuinely
            // dark is the ending, where the desk is not the thing on screen any more.
            var s = ScreenLight.StateFor(ShowEnding && !_showingDaySummary, ShowingSweep, _showingDaySummary,
                                         ShowingMenu);
            // the player's own switch only ever takes light away: OFF stays OFF, and an ON becomes IDLE
            // (a dark screen that still throws a little spill, which is what a monitor on standby does)
            if (_monitorOff && s != ScreenState.Off) return ScreenState.Idle;
            return s;
        }

        public void Restart()
        {
            if (Session == null) return;
            Session.ApplicantChanged -= OnApplicantChanged;
            if (Decision != null)
            {
                Decision.Committed -= OnCommitted;
                Decision.Reset();
            }
            // A NEW RUN IS A NEW RUN, NOT A NEW PLAYER. Preserve the profile's consent/audio/tutorial choices,
            // but reset the run-scoped intro flag so every new shift gets the skippable opening again.
            var playerProfile = Save != null && Save.profile != null ? Save.profile : new PlayerProfile();
            RunStartPolicy.ResetIntroForNewRun(playerProfile);
            seed = RunStartPolicy.SeedForNewRun(seed, deterministicDemoMode);
            Save = new SaveData();
            Save.profile = playerProfile;
            Save.runSeed = seed;
            Session = new DeskSession(seed);
            // A restart is a new run: the old save must not resurrect itself on next launch.
            SaveSystem.Delete();
            Presenter = new EvidencePresenter(Session, DeskLayout.Load(),
                                              GetComponentInChildren<DeskEvidenceOverlay>(), watchCopy);
            if (Decision != null)
            {
                Decision.session = Session;
                Decision.presenter = Presenter;
                Decision.Committed += OnCommitted;
            }
            Session.ApplicantChanged += OnApplicantChanged;
            Session.BeginCurrent();
            LastDecision = null;
            LastDay = null;
            Ledger = new RunLedger();
            _sweepTraces = null;
            _sweepLine = null;
            _showingDebrief = false;
            _showingDaySummary = false;
            _staffOpen = false;
            _staffIndex = 0;
            _staffReceipt = string.Empty;
            // A NEW RUN HAS NO YESTERDAY (v130.19). An alarm raised by the run that just ended must not still be
            // on the screen of the one that is starting, and its answer must not leak into the new ledger.
            IncidentOpen = false;
            IncidentBriefOpen = false;
            IncidentHintOpen = false;
            IncidentSecondsLeft = 0;
            _nightOwed = false;                 // a new run has no yesterday, owed or otherwise
            _nightOwedDay = 0;
            _incidentAnswered = false;
            _incidentSettled = false;
            _incidentPlan = null;
            _incidentAnswer = Core.Rules.IncidentResponse.None;
            LastIncident = null;
            CloseLetter();
            var stamps = FindStamp();
            if (stamps != null) stamps.Cancel();

            // ---- AND THE ROOM COMES BACK ON (v130.5, BUG-042).
            //
            // The player's report was four words: "Clicking new run does not do anything." He was right, and
            // the reason was not the button -- `Menu.Choose()` returned true, `Menu.Close()` ran, and this
            // method reset the whole session. What it did NOT do was tell anything on screen. `TryStartMenu`
            // disables every `ApplicantView` in the room so nothing ticks behind the door, and only
            // `AfterMenuClosed` switches them back on -- so a NEW SHIFT reset the run behind a room with no
            // applicant in it, no HUD refresh, no intro, and no save. Every gate passed: the session was
            // correct and the screen was empty. A reset the player cannot SEE is not a restart.
            //
            // `AfterMenuClosed` is called rather than copied, so the two ways out of the front door --
            // CONTINUE and NEW SHIFT -- run the same four steps and cannot drift apart again.
            _monitorOff = false;                     // a new shift starts with the tube on
            BindGlass();                             // ...and the glass is repainted for the new person
            var tube = Tube;
            if (tube != null) tube.want = ScreenStateNow;
            if (HudObjects != null) HudObjects.Build();
            AfterMenuClosed();
        }

        // --------------------------------------------------------------- the front door
        /// <summary>
        /// Shows the menu on boot. Failure is silent: no atlas, no menu, and the desk starts as before -- a
        /// front door that can stop the game opening is worse than no front door.
        /// </summary>
        private bool TryStartMenu()
        {
            try
            {
                if (Menu == null)
                {
                    Menu = MenuView.Attach(this);
                    if (!Menu.Build()) { Menu = null; return false; }
                }
                bool hasSave = Save != null;
                bool inProgress = Session != null && !Session.Finished;
                var p = Save == null ? null : Save.profile;
                bool decided = p != null && p.consentDecided;
                bool granted = p != null && p.consentGranted;
                float room = p == null ? 0.8f : p.bedVolume;
                float sfx = p == null ? 0.9f : p.sfxVolume;
                bool muted = p != null && p.muted;

                if (Menu.Open(hasSave, inProgress, decided, granted, room, sfx, muted))
                {
                    Presenter.Hide();
                    if (Hud != null) Hud.RefreshNow();
                    // the desk's own readers/animations must not tick behind the door either
                    var actors = GetComponentsInChildren<ApplicantView>(true);
                    for (int i = 0; i < actors.Length; i++)
                        if (actors[i] != null) actors[i].enabled = false;
                    return true;            // the intro waits: two full-screen cards must never stack
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[HR//0D] menu unavailable: " + ex.Message + " -- starting at the desk.");
                if (Menu != null) Menu.Close();
                return false;
            }
        }

        /// <summary>
        /// What happens when the door closes. If the player has never seen the intro, this is when they see
        /// it -- after the menu, never underneath it. Anything that goes wrong leaves the desk running.
        /// </summary>
        private void AfterMenuClosed()
        {
            // ...and the desk's actors come back on when the door closes (v118, BUG-071's other half)
            var actors = GetComponentsInChildren<ApplicantView>(true);
            for (int i = 0; i < actors.Length; i++)
                if (actors[i] != null) actors[i].enabled = true;
            TryStartIntro();
            if (!ShowingIntro) TryStartTutorial(false);
            if (Hud != null) Hud.RefreshNow();
            PersistSave();
        }

        /// <summary>
        /// The player's data decision, written to the save IMMEDIATELY: a consent that only exists in memory is
        /// not consent. Declining records a decision too -- "no" is an answer, and the game must not ask again.
        /// </summary>
        public void ApplyConsent(bool granted)
        {
            if (Save == null) Save = new SaveData();
            if (Save.profile == null) Save.profile = new PlayerProfile();
            Save.profile.consentDecided = true;
            Save.profile.consentGranted = granted;
            Save.profile.consentVersion = ConsentRules.Version;
            PersistSave();
        }

        /// <summary>True only at an idle desk, where pausing cannot cover an emergency or another page.</summary>
        public bool CanOpenPauseMenu
        {
            get
            {
                return Session != null && !Session.Finished && !ShowingMenu && !ShowingTutorial && !ShowingIntro &&
                       !_showingDebrief && !_showingDaySummary && !ShowEnding && !IncidentOpen && !ShowingSweep &&
                       !LetterOpen && !_clipboardOpen && !_inboxOpen && !_staffOpen && !_alertsOpen && !_helpVisible;
            }
        }

        /// <summary>Persist first, then show the existing in-world menu over the paused live shift.</summary>
        public bool OpenPauseMenu()
        {
            if (!CanOpenPauseMenu || Menu == null) return false;
            PersistSave();
            var p = Save == null ? null : Save.profile;
            bool decided = p != null && p.consentDecided;
            bool granted = p != null && p.consentGranted;
            float room = p == null ? 0.8f : p.bedVolume;
            float sfx = p == null ? 0.9f : p.sfxVolume;
            bool muted = p != null && p.muted;
            if (!Menu.OpenPause(decided, granted, room, sfx, muted)) return false;
            Presenter.Hide();
            var actors = GetComponentsInChildren<ApplicantView>(true);
            for (int i = 0; i < actors.Length; i++)
                if (actors[i] != null) actors[i].enabled = false;
            if (Hud != null) Hud.RefreshNow();
            return true;
        }

        /// <summary>UP/DOWN while the menu is up.</summary>
        public bool MenuMove(int delta)
        {
            if (!ShowingMenu) return false;
            Menu.NoteKeyboardUse();
            Menu.Move(delta);
            return true;
        }

        /// <summary>
        /// THE POINTER, while the menu is up (v119). The router has already converted the pointer to the
        /// layout's 480x270 pixels, so the menu's hit tests are the same arithmetic the art is drawn with.
        /// Hover selects the row under the pointer; a click either activates that row, or acts on the prop
        /// it is over.
        /// </summary>
        public bool MenuPointer(int x, int y)
        {
            if (!ShowingMenu) return false;
            Menu.SetPointer(x, y, Menu.Count);
            return true;
        }

        public bool MenuPointerLeave()
        {
            if (!ShowingMenu) return false;
            Menu.ClearPointer();
            return true;
        }

        /// <summary>
        /// A click on the front door, in canvas px. Row first (a row is what the player is pointing at), then
        /// the props. Returns true when it was consumed; false when it landed on nothing, so the caller can
        /// fall back to "any click chooses".
        /// </summary>
        public bool MenuClick(int x, int y) { return MenuClick(x, y, false); }

        /// <summary>
        /// The same click, told whether it came from a THUMB (v120). Touch has no hover, so a row needs two
        /// taps: the first arms it (and shows the armed state), the second confirms. Everything else -- the
        /// lamp, the keyboard, a click that lands on the room -- behaves exactly as it does with a mouse,
        /// because those are props, not decisions.
        /// </summary>
        public bool MenuClick(int x, int y, bool touch)
        {
            if (!ShowingMenu) return false;
            Menu.SetPointer(x, y, Menu.Count);
            if (Menu.HoverRow >= 0)
            {
                if (Menu.Screen == MenuScreen.Settings && Menu.HoverRow < 2)
                {
                    int volumeDelta = MenuLayout.VolumeAdjustAt(x);
                    if (volumeDelta != 0)
                    {
                        Menu.CancelArm();
                        MenuStep(volumeDelta);
                        return true;
                    }
                }
                if (!touch) return MenuChoose();
                if (Menu.ArmOrConfirm(Menu.HoverRow)) { Cue(Sfx.Key); return MenuChoose(); }
                Cue(Sfx.Key);                       // armed: the same key click a move makes, so it is felt
                return true;
            }
            Menu.CancelArm();                       // a tap elsewhere drops the armed row, visibly
            if (Menu.HoverLamp) { Menu.ToggleLamp(); Cue(Sfx.Key); return true; }
            // THE MAIN MONITOR IS A SWITCH TOO (v130.7). The player's sentence was about the big screen in
            // the middle: it must throw light at its surroundings. A light nobody can switch off is a light
            // nobody can prove -- clicking the screen takes its wash off the desk and its glow off the bezel
            // in the same frame.
            if (Menu.HoverMainMonitor) { Menu.ToggleTube(); Cue(Sfx.Key); return true; }
            // THE MONITOR CLUSTER IS A SWITCH TOO (v130.6). The player clicked it and nothing happened; a prop
            // that lights up must answer the pointer, or it reads as scenery.
            if (Menu.HoverCell >= 0) { Menu.ToggleMonitorStack(); Cue(Sfx.Key); return true; }
            if (Menu.HoverKeyboard) { Menu.TypeOnDesk(); Cue(Sfx.Key); return true; }
            return false;
        }

        /// <summary>LEFT/RIGHT (and A/D) while the menu is up: step the selected row down/up.</summary>
        public bool MenuStep(int delta)
        {
            if (!ShowingMenu) return false;
            if (Menu.Step(delta)) Cue(Sfx.Key);
            return true;
        }

        /// <summary>SPACE/ENTER while the menu is up. Returns true when the press was consumed.</summary>
        public bool MenuChoose()
        {
            if (!ShowingMenu) return false;
            if (!Menu.Choose())
            {
                Cue(Sfx.Key);
                return true;
            }

            // a row that leaves the menu: the bootstrap owns what happens next
            var action = Menu.SelectedAction();
            Menu.Close();
            switch (action)
            {
                case MenuAction.NewRun:
                    Restart();                  // a new run is a new first minute: the intro shows again
                    break;
                case MenuAction.Continue:
                    // already resumed in Awake: the desk is behind the menu, so closing it IS continuing
                    AfterMenuClosed();
                    break;
                case MenuAction.ReplayTutorial:
                    TryStartTutorial(true);
                    break;
                case MenuAction.ConfirmSurrender:
                    if (Session != null && Session.Shift != null && Session.Shift.Surrender())
                    {
                        PersistSave();
                        if (Hud != null) Hud.RefreshNow();
                    }
                    break;
            }
            return true;
        }

        /// <summary>ESC while the menu is up: back a screen, or close the menu and start playing.</summary>
        public bool MenuBack()
        {
            if (!ShowingMenu) return false;
            if (Menu.Back())
            {
                Menu.Close();
                AfterMenuClosed();
            }
            return true;
        }

        /// <summary>M while the menu is up: the six tubes on the wall behind the desk.</summary>
        public bool MenuToggleStack()
        {
            if (!ShowingMenu) return false;
            Menu.ToggleMonitorStack();
            Cue(Sfx.Key);
            return true;
        }

        /// <summary>T while the menu is up: the main monitor's own light, the same switch the click uses.</summary>
        public bool MenuToggleTube()
        {
            if (!ShowingMenu) return false;
            Menu.ToggleTube();
            Cue(Sfx.Key);
            return true;
        }

        /// <summary>K while the menu is up: the front door's lamp, the same switch the click uses.</summary>
        public bool MenuToggleLamp()
        {
            if (!ShowingMenu) return false;
            Menu.ToggleLamp();
            Cue(Sfx.Key);
            return true;
        }

        /// <summary>S while the menu is up: jump straight to settings.</summary>
        public bool MenuSettings()
        {
            if (!ShowingMenu) return false;
            if (Menu.Screen != MenuScreen.Settings) Menu.OpenSettings();
            return true;
        }

        // --------------------------------------------------------------- sound
        /// <summary>
        /// Builds the audio rig once and hands it the player's settings. Failure is silent by design: a
        /// missing audio kit must degrade to a quiet game, never to a broken one (see GameAudio).
        /// </summary>
        private void EnsureAudio()
        {
            try
            {
                if (Sound == null) Sound = HRZeroDay.Game.Audio.GameAudio.Attach(gameObject);
                if (Save != null && Save.profile != null)
                    Sound.Configure(Save.profile.bedVolume, Save.profile.sfxVolume, Save.profile.muted);
                Sound.SetCorruption(Save == null ? 0 : Save.corruptionLevel);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[HR//0D] audio disabled: " + ex.Message);
                Sound = null;
            }
        }

        /// <summary>Every cue in one place, so "what does the desk sound like" is answerable by reading.</summary>
        private void Cue(Sfx sfx)
        {
            if (Sound != null) Sound.Play(sfx);
        }

        /// <summary>A footstep. Called by SweepView per floor, so the walk has a body.</summary>
        public void CueStep() { Cue(Sfx.Step); }
        /// <summary>A quiet, optional cue for entering an architectural window-shadow band.</summary>
        public void CueShadow()
        {
            if (Sound != null) Sound.ShadowCue();
        }
        /// <summary>
        /// A hold that was not a press (v130.25, BUG-105). The player held a pad to see whether it was alive;
        /// the desk answers with the deny cue and nothing else -- no stamp, no day, no state. A control that
        /// punishes being looked at is a control the player learns not to touch.
        /// </summary>
        public void CueDeniedHold() { Cue(Sfx.Deny); }

        /// <summary>A key the night does not answer still answers: silence reads as a broken game (v130.19).</summary>
        public void DenyCue() { Cue(Sfx.Deny); }

        /// <summary>A page. Called by the walk's opening and by the desk's own page turns.</summary>
        public void CuePage() { Cue(Sfx.Page); }

        /// <summary>The player's audio settings changed (options screen, or a test). Applies immediately.</summary>
        public void ApplyAudioSettings(float bedVolume01, float sfxVolume01, bool muted)
        {
            if (Save == null) return;
            if (Save.profile == null) Save.profile = new HRZeroDay.Core.Data.PlayerProfile();
            Save.profile.bedVolume = bedVolume01;
            Save.profile.sfxVolume = sfxVolume01;
            Save.profile.muted = muted;
            if (Sound != null) Sound.Configure(bedVolume01, sfxVolume01, muted);
            PersistSave();
        }

        // --------------------------------------------------------------- the intro
        /// <summary>
        /// Shows the intro when there is one. Failure is silent by design: a missing or unusable story file
        /// must never stop the player from playing, so every path here ends with the desk running.
        /// </summary>
        private void TryStartIntro()
        {
            try
            {
                bool seen = Save != null && Save.profile != null && Save.profile.introSeen;
                var script = IntroLoader.Load();
                if (script == null || !script.HasBeats || seen) return;

                if (Intro == null)
                {
                    Intro = IntroView.Attach(this);
                    if (!Intro.Build()) { Intro = null; return; }
                }
                if (!Intro.Open(script, seen)) return;
                Presenter.Hide();
                if (Hud != null) Hud.RefreshNow();
            }
            catch (Exception ex)
            {
                // Never let the story layer be the reason the game does not start.
                Debug.LogWarning("[HR//0D] intro unavailable: " + ex.Message + " -- starting at the desk.");
                if (Intro != null) Intro.Close();
            }
        }

        /// <summary>Called by IntroView when the last beat ends or the player skips. Returns true if consumed.</summary>
        public void OnIntroFinished()
        {
            if (Save != null)
            {
                if (Save.profile == null) Save.profile = new PlayerProfile();
                Save.profile.introSeen = true;
                PersistSave();                  // a player who quits after the intro must not see it twice
            }
            if (Hud != null) Hud.RefreshNow();
            TryStartTutorial(false);
        }

        /// <summary>Opens the separate onboarding practice, optionally bypassing the first-run profile gate.</summary>
        private bool TryStartTutorial(bool replay)
        {
            if (!replay && Save != null && Save.profile != null && Save.profile.tutorialDone) return false;
            try
            {
                if (Tutorial == null)
                {
                    Tutorial = TutorialView.Attach(this);
                    if (!Tutorial.Build()) { Tutorial = null; return false; }
                }
                if (!Tutorial.Open()) return false;
                Presenter.Hide();
                if (Hud != null) Hud.RefreshNow();
                var actors = GetComponentsInChildren<ApplicantView>(true);
                for (int i = 0; i < actors.Length; i++)
                    if (actors[i] != null) actors[i].enabled = false;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[HR//0D] tutorial unavailable: " + ex.Message + " -- starting at the desk.");
                if (Tutorial != null) Tutorial.Close();
                return false;
            }
        }

        /// <summary>Called when the player completes or skips isolated practice; only profile state is changed.</summary>
        public void OnTutorialFinished()
        {
            if (Save != null)
            {
                if (Save.profile == null) Save.profile = new PlayerProfile();
                Save.profile.tutorialDone = true;
                PersistSave();
            }
            Presenter.Hide();
            var actors = GetComponentsInChildren<ApplicantView>(true);
            for (int i = 0; i < actors.Length; i++)
                if (actors[i] != null) actors[i].enabled = true;
            if (Hud != null) Hud.RefreshNow();
        }

        /// <summary>SPACE/ENTER while the intro is up. Returns true when the press was consumed.</summary>
        public bool IntroAdvance()
        {
            if (!ShowingIntro) return false;
            Intro.Advance();
            return true;
        }

        /// <summary>X/ESC while the intro is up.</summary>
        public bool IntroSkip()
        {
            if (!ShowingIntro) return false;
            Intro.Skip();
            return true;
        }

        // --------------------------------------------------------------- events
        /// <summary>Keeps the bed in step with the run: corruption detunes the room (AudioRules.BedPitch).</summary>
        private void SyncAudioToRun()
        {
            if (Sound != null && Save != null) Sound.SetCorruption(Save.corruptionLevel);
        }

        private void OnCommitted(DecisionResult result)
        {
            LastDecision = result;
            CloseClipboard();
            // the HUD stops printing its key prompts from here until the next person sits down
            _lastStampedIndex = Decision == null ? -1 : Decision.LastCommittedApplicantIndex;

            // ---- THE ALERTS THIS CALL RAISES (v119.6). Raised HERE, at the moment of the decision, from the
            // result the rules already computed -- not on the summary screen, and not by the HUD. One place,
            // so the popup, the debrief and the day's story cannot disagree about what just happened.
            if (result != null)
            {
                if (result.SyntheticHired > 0)
                    RaiseAlert(SecurityRules.Alert(AlertKind.SyntheticHired, Session.Day,
                                                   Session.Current == null ? null : Session.Current.Id));
                if (result.WrongfulRejection > 0)
                    RaiseAlert(SecurityRules.Alert(AlertKind.DoubleMismatch, Session.Day,
                                                   Session.Current == null ? null : Session.Current.Id));
            }
            // A09: fork only when another interview remains; set it before saving so resume restores the choice.
            Session.OpenSideWorkFork(!Session.DayFinished && !Session.Finished,
                                    Decision == null ? -1 : Decision.LastCommittedApplicantIndex);
            PersistSave();
            _showingDebrief = true;
            // THE VERDICT LANDS (v105). Wrong calls get the low thud FIRST, under the stamp, so the player
            // feels the mistake in the same instant they see it. Both sounds fire here, not in the view:
            // the view draws what happened, this is what it sounded like.
            if (result != null && !result.IsCorrect) Cue(Sfx.Thud);
            Cue(Sfx.Stamp);
            SyncAudioToRun();           // a run that got worse should sound worse from this moment
            _debriefLeft = debriefSeconds;
            CloseLetter();
            var overlay = GetComponentInChildren<DeskEvidenceOverlay>(true);
            if (overlay != null)
            {
                overlay.ShowCallout(Presenter.DocumentRect(),
                                    "DECISION RECORDED",
                                    result == null ? string.Empty : result.DebriefLine);
            }
        }

        private void Update()
        {
            if (_clipboardOpen && _clipboardPageTurnProgress < 1f)
            {
                const float PageTurnSeconds = 0.42f;
                _clipboardPageTurnProgress = Mathf.Min(1f,
                    _clipboardPageTurnProgress + Time.unscaledDeltaTime / PageTurnSeconds);
                if (_clipboardPageTurnProgress >= 1f)
                    _clipboardPageIndex = _clipboardPageTargetIndex;
            }

            // THE STATE DUMP, ONCE, FOUR SECONDS IN (v130.45). It asks the RUNNING scene what it has, because
            // six faults in the last report could not be settled from the source: the lamp says no renderer is
            // bound although the layout has a lamp layer, the glass is drawn but prints nothing, the pads are
            // drawn but do not answer. None of that is visible in the repo. It is wrapped, so a diagnostic can
            // never be the reason Play fails.
            if (showStateDump) { showStateDump = false; RuntimeStateDump.Dump(this, true); }
            else RuntimeStateDump.Tick(this);

            // THE SUMMARY'S CLOCK (v119.7). One float, advanced only while the summary is up, so the
            // transition is a function of how long the player has been looking at it and not of frame count.
            if (_showingDaySummary)
            {
                _summaryElapsed += Time.unscaledDeltaTime;
                if (Core.Rules.RunLedger.SummaryReady(_summaryElapsed, DaySummaryLines().Count)) Continue();
            }
            // THE NIGHT'S CLOCK (v130.18). It runs on unscaled time so a paused editor cannot give the player
            // free seconds, and it runs HERE -- not in UpdateDesk -- because the night is not the desk: the
            // shift clock, the applicant's patience and the observation timer are all stopped while it is up.
            if (IncidentOpen) TickNight(Time.unscaledDeltaTime);
            UpdateDesk();
            SyncGlass();
        }

        /// <summary>
        /// THE GLASS FOLLOWS THE GAME'S OWN STATE (v130.6). `ScreenStateNow()` already owns the three automatic
        /// cases (ending, walk, menu) and the player's switch is an override on top. Until now only the LIGHT
        /// read it; the picture did not. One call per frame is enough because `Lit` returns immediately when
        /// nothing changed.
        /// </summary>
        private void SyncGlass()
        {
            var glass = Glass;
            if (glass == null) return;
            bool lit = ScreenStateNow() != ScreenState.Off;
            if (glass.Lit != lit) glass.Lit = lit;
            else glass.Refresh();
        }

        private void UpdateDesk()
        {
            // THE FRONT DOOR STOPS THE CLOCK (v118, BUG-071). The player's report was literal: "the game is
            // playing while the menu is displaying". It was: Session.Tick ran every frame whether or not a
            // menu was up, so the shift clock, the observation timer and the applicant's patience all ran
            // behind the door -- and a player who read the settings screen for a minute lost a minute of
            // their shift before they had even pressed START. A menu is a pause with furniture in it.
            if (ShowingMenu || ShowingIntro || ShowingTutorial) return;

            if (Session != null && !_interviewOpen && !_showingDebrief && !_showingDaySummary && !ShowEnding && !IncidentOpen)
            {
                var clockState = LetterOpen ? ClockState.Reading : ClockState.Running;
                Session.Tick(Time.unscaledDeltaTime, clockState);
                var lightDriver = GetComponent<HRZeroDay.Game.DeskLightDriver>();
                if (lightDriver != null) lightDriver.currentApplicantRemaining = Session.ApplicantSecondsRemaining;
                if (Decision != null) Decision.Tick(Mathf.RoundToInt(Session.ObservationSeconds));
            }
            if (!_showingDebrief || autoAdvance == false || (Session != null && Session.SideWorkForkOpen)) return;
            _debriefLeft -= Time.unscaledDeltaTime;
            if (_debriefLeft <= 0f) Continue();
        }

        private void OnApplicantChanged(ApplicantViewData view)
        {
            if (_interviewOpen) CloseInterview();
            _interviewAnswered = false;
            CloseClipboard();
            _clipboardObservation = string.Empty;
            _showingDebrief = false;
            _lastStampedIndex = -1;
            // the file is slapped down on the desk
            Cue(Sfx.Page);
            CloseLetter();
            var applicant = transform.Find("L_applicant");
            if (applicant == null) return;
            var actor = applicant.GetComponent<ApplicantView>();
            if (actor == null) return;
            var manifest = SpriteManifest.Load();
            var entry = manifest.Find("art/kit/applicants/app_" + view.SpriteKey + "_192x216.png");
            actor.SetApplicant(view.SpriteKey, DeskSceneBuilder.LoadFrames(entry), null);
            if (Glass != null && Session != null) Glass.Bind(Session.Shift);   // the card names the new person
        }

        private StampAnimator FindStamp()
        {
            return GetComponentInChildren<StampAnimator>(true);
        }

        // --------------------------------------------------------------- persistence
        /// <summary>Snapshots the run. Cheap enough to call after every stamp (a few KB).</summary>
        public bool PersistSave()
        {
            if (Session == null || Save == null) return false;
            Session.WriteTo(Save);
            if (_inbox != null)
                Save.inboxMessages = HRZeroDay.Core.Rules.InboxRules.SaveState(_inbox);
            // The ending is stored so a resumed finished run shows the ending, not day 1.
            if (Session.Finished && Save.Outcome == RunOutcome.InProgress)
                Save.Outcome = Session.Shift.Outcome;
            return SaveSystem.Write(Save);
        }

        /// <summary>
        /// Adds the closed day to the run ledger. Separate from RecordDay because the ledger is what the
        /// PLAYER reads (summary arc line, ending verdict) and RecordDay is what the SAVE keeps; both get
        /// the same numbers, from the same DayResult, in the same place, so they cannot drift.
        /// </summary>
        private void RecordArc(DayResult day, int dayNumber)
        {
            if (day == null || Ledger == null) return;
            // Correct calls cannot be read off DayResult directly: it counts approvals and rejections but
            // not which were right. The shift knows. Rejection of a synthetic is a catch; approval of a
            // synthetic is a hire; a wrongful rejection is neither. Everything else was a correct call.
            var r = new RunDay
            {
                Day = dayNumber,
                Approved = day.Approved,
                Rejected = day.Rejected,
                WrongfulRejections = day.WrongfulRejections,
                SyntheticsHired = day.SyntheticsHired,
                SyntheticsCaught = day.SyntheticsCaught,
                QuotaMet = day.QuotaMet,
                TrustAtEnd = day.TrustAfter
            };
            r.CorrectCalls = System.Math.Max(0, (r.Approved + r.Rejected) - r.WrongfulRejections - r.SyntheticsHired);
            Ledger.Record(r);
            Ledger.WriteTo(Save.days);
            PersistSave();
        }

        private void RecordDay(DayResult day, int dayNumber)
        {
            if (day == null || Save == null) return;
            Save.days.Add(new DayRecord
            {
                day = dayNumber,
                completed = true,
                approved = day.Approved,
                rejected = day.Rejected,
                wrongfulRejections = day.WrongfulRejections,
                syntheticsHired = day.SyntheticsHired,
                trustAtEnd = day.TrustAfter,
            });
            PersistSave();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                MenuView.MarkApplicationInactive();
                PersistSave();                   // Android: the app is about to be backgrounded
            }
            else if (Menu != null && Menu.IsOpen)
            {
                Menu.ApplicationReturned();      // return from 10+ minutes away can reroll the window
            }
        }

        private void OnApplicationQuit()
        {
            MenuView.MarkApplicationInactive();
            // The run was persisted after every committed decision, so nothing is lost by skipping the
            // one write that cannot succeed: the file handle may already be closed under us.
            SaveSystem.MarkQuitting();
        }

        private void OnDisable()
        {
            // OnDisable also fires on Stop in the editor and on destruction -- both while the previous
            // write may still be in flight. Persist only if we are not shutting down.
            if (!SaveSystem.ApplicationIsQuitting) PersistSave();
            if (Session != null) Session.ApplicantChanged -= OnApplicantChanged;
            if (Decision != null) Decision.Committed -= OnCommitted;
            var hotspots = GetComponentsInChildren<HotspotInteractor>();
            for (int i = 0; i < hotspots.Length; i++) hotspots[i].Tapped -= OnHotspot;
        }
    }
}
