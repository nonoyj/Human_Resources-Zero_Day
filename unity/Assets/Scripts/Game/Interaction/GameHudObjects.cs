// HR//0D -- the play HUD as CLICKABLE OBJECTS, drawn as one painted layer.
// Assembly: HRZeroDay.Game
//
// THE PLAYER'S REQUEST (v126, Q): "It should not be displayed as text but rather as clickable objects."
//
// WHAT WAS THERE BEFORE
//     GameHud: one TextMesh in the engine's font, sixteen lines of prose in the top-left corner, plus a
//     TextMesh in the bottom-right for the score. The key legend "[L] LETTER  [1-5] FLAGS  [A] APPROVE
//     [S] REJECT  [TAB] ALERTS" was the sixth line of that prose. Every one of those five things is an
//     ACTION the game already had -- and the player had to read a sentence to discover it.
//
// WHAT REPLACES IT
//     Core/Rules/HudRules decides WHAT the objects are, WHERE they are, what STATE each is in, and what
//     they look like (palette keys). This file draws exactly that, once per state change, into a texture
//     the size of the desk canvas -- one sprite for the whole HUD, so a state change is one texture upload
//     and the HUD can never be half-repainted (the class of bug that produced a void-on-void selected row).
//     Clicks come in through the same screen->canvas mapping the hotspot router already uses, hit-test with
//     HudRules.Hit, and are forwarded to DeskBootstrap's existing actions. Every object's action is a call
//     the keyboard also makes, so the two input paths cannot disagree.
//
// WHY A PAINTED LAYER AND NOT SPRITE PER BUTTON
//     Because the plates are 12-24 px tall and this camera is 16 px per unit: eight SpriteRenderers at
//     fractional positions and eight sorting orders is eight chances to land on a half pixel and blur, and
//     the palette-gated 16-bit look cannot survive a blur. One texture at 480x270, point-filtered, integer
//     canvas coordinates, zero scale.
//
// WHAT THE PLAYER SEES, IN ORDER (this is also what a screenshot check should look for):
//     top-left      the SHIFT PLATE -- a painted plate, "DAY 2/5 SUBJECT 1/4" and the applicant's name
//     top-right     the SECURITY BOARD -- five pips, a band word, the score: shape before number
//     under it      two plaques, ALERTS and HELP
//     left edge     five FLAG TABS, only while the letter is open (amber when set, ticked)
//     bottom-left   APPROVE and REJECT pads, side by side, like a stamp rack
//     bottom-right  one big forward object: CONTINUE / NEXT DAY / NEW RUN
//     and NOTHING in the middle band, because that is the applicant's face.
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class GameHudObjects : MonoBehaviour
    {
        public int referenceWidth = HudRules.CanvasW;
        public int referenceHeight = HudRules.CanvasH;
        public float pixelsPerUnit = 16f;

        private DeskBootstrap _game;
        private SpriteRenderer _renderer;
        private Texture2D _tex;
        private Color32[] _buffer;
        private IGlyphSource _glyphs;
        private Dictionary<string, Color32> _palette;
        private bool _ready;

        private readonly List<HudObject> _objects = new List<HudObject>();
        private HudId? _hovered;
        private HudId? _armed;
        private string _paintedSignature;      // the state we last painted, so repaint is once per change
        private float _clipboardLowerProgress;
        private bool _lastPaintEmpty = true;

        public static GameHudObjects Attach(DeskBootstrap game)
        {
            var go = new GameObject("HR_HudObjects");
            if (game != null) go.transform.SetParent(game.transform, false);
            var hud = go.AddComponent<GameHudObjects>();
            hud.Bind(game);
            return hud;
        }

        public void Bind(DeskBootstrap game) { _game = game; }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null) _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.color = Color.white;

            _palette = MonitorScreenView.PaletteReadOnly;
            _glyphs = MonitorScreenView.Load("fonts/monitor_font_5x7", _palette);
            _buffer = new Color32[referenceWidth * referenceHeight];
            _tex = new Texture2D(referenceWidth, referenceHeight, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Point;
            _tex.wrapMode = TextureWrapMode.Clamp;
            _tex.name = "HudObjects";
            _renderer.sprite = Sprite.Create(_tex, new Rect(0, 0, referenceWidth, referenceHeight),
                                             PageTransform.TopLeftPivot, pixelsPerUnit);
            _renderer.sortingOrder = HudOrder;
            _ready = _palette != null && _palette.Count > 0 && _glyphs != null;
            if (!_ready)
                Debug.LogWarning("[HR//0D] the HUD objects cannot paint: palette or glyphs missing. " +
                                 "Run HR//0D > Import Art Kit.");
        }

        /// <summary>
        /// THE HUD WAS INVISIBLE, AND THIS IS WHY (v127, the player's screenshot). Three bugs, each one
        /// enough on its own, found by measuring the frame instead of reading the code:
        ///
        ///   1. SORTING ORDER. The plate was set to 221 "below nothing", with a comment saying so. The menu is
        ///      240 -- and DeskBootstrap builds the front door at Start(), so the menu's card was drawn OVER
        ///      the HUD for the whole game. Correct: just above the desk and the letter (10 / 60), just below
        ///      the after-hours walk (140) and the menu (240), so every full-screen screen still wins.
        ///   2. WHERE IT SITS. A top-left-pivot sprite placed at localPosition.zero puts its corner at the
        ///      WORLD origin, which is the bottom-left of a desk root that sits at (0,0) -- so the whole HUD
        ///      drew from the bottom-left corner upward, i.e. mostly off the left and bottom of the frame.
        ///      It is now placed at the canvas transform's top-left, through the one conversion the rest of the
        ///      game uses (PageTransform.TopLeftToWorld).
        ///   3. WHEN IT BUILT. Awake ran once, before DeskBootstrap.Start had built the desk, so even after 1
        ///      and 2 were right the layer would have been empty until the first state change. Build() is
        ///      idempotent and called from Start, after everything it positions against exists.
        ///
        /// The rule, since this has now cost two rounds: a HUD that is not in the screenshot is not a HUD.
        /// </summary>
        public const int HudOrder = 70;

        private bool _built;

        /// <summary>Places the layer on the canvas's top-left. Safe to call more than once.</summary>
        public void Place()
        {
            // The desk root is built in canvas units with the page's bottom-left at the world origin (the
            // camera is centred on the page, so origin = page bottom-left). A top-left-pivot sprite therefore
            // belongs at (0, H/ppu) -- not at (0,0), which is where it was, putting the whole layer below the
            // bottom of the frame. Nothing here reads a parent: this component's parent chain is the desk,
            // and its scale is already 1.
            transform.localPosition = new Vector3(0f, referenceHeight / pixelsPerUnit, 0f);
            transform.localScale = PageTransform.NaturalScale;
        }

        private void Start() { Build(); }

        /// <summary>Builds the layer, once, after the desk exists. Idempotent.</summary>
        public void Build()
        {
            if (_built) return;
            _built = true;
            Place();
            _paintedSignature = null;      // force a paint on the next Update
            Update();
        }

        // ------------------------------------------------------------------ state
        /// <summary>
        /// The model the HUD draws. Every field is READ from the run; nothing here decides anything. Built
        /// fresh each frame so a stale counter is impossible -- this is the bug class the old GameHud had to
        /// work around with RefreshNow().
        /// </summary>
        /// <summary>
        /// The model this layer would paint RIGHT NOW (v130.45). The runtime dump asks for it so the objects the
        /// pointer can press can be printed beside the objects the RULES say exist: if those two lists differ,
        /// the live layer is stale, and that alone explains pads that are drawn and do not answer.
        /// </summary>
        public HudModel ModelNow() { return BuildModel(); }

        private HudModel BuildModel()
        {
            var m = new HudModel();
            if (_game == null || _game.Session == null) { m.ShowingWalk = true; return m; }   // draws nothing
            var s = _game.Session;
            m.Day = s.Day;
            m.DayCount = RunLedger.ArcLength;
            m.Subject = (_game.Decision == null ? s.Shift.CurrentIndex : _game.Decision.DisplayedApplicantIndex) + 1;
            m.SubjectCount = s.Shift.Today.Count;
            var v = _game.Decision == null ? s.Current : _game.Decision.DisplayedApplicant;
            if (v != null) { m.Name = v.FullName; m.Role = v.Role; }
            m.Trust = s.Trust;
            m.Security = _game.SecurityNow;
            // ---- THE COUNTER ON THE TUBE IS TODAY'S BUDGET, NOT THE RUN'S TALLY (v130.47).
            //
            // The player's rule: "3 per day, not for the whole game." The rule changed in ShiftController; this
            // is the half the player can SEE, and the two must not disagree -- a tube that said HIRED 0/3 on day
            // three while the run total was 2 would be describing a limit the game no longer enforces.
            m.Hired = s.Shift.DaySyntheticHired;
            m.HireLimit = ShiftController.HireLimitPerDay;
            m.LetterOpen = _game.LetterOpen;
            m.LetterAvailable = s.Paperwork != null && s.Paperwork.CanOpen;
            m.StampedToday = _game.StampedToday;
            // A fresh decision defaults to the existing Insufficient fallback; selected reason chips repaint from
            // this one model value and never own or duplicate the scoring decision.
            m.SelectedReason = _game.Decision == null || !_game.Decision.Reason.HasValue
                ? 5 : (int)_game.Decision.Reason.Value;
            if (_game.Decision != null && _game.Decision.LastCommittedDecision.HasValue)
            {
                m.StampImpressionVisible = true;
                m.StampImpressionApproved = _game.Decision.LastCommittedDecision.Value == HRZeroDay.Core.Data.Decision.Approve;
            }
            // v130.16: the CONTAIN pad's one and only condition, read from the live evidence ledger. It is
            // the same property the click path refuses on, so the paint and the rule cannot disagree.
            m.EvidenceOpen = _game.EvidenceOpen;
            // v130.18: the night. Read from the bootstrap's own live state so the card, the click and the
            // clock cannot disagree -- the same rule the CONTAIN pad already obeys.
            m.IncidentOpen = _game.IncidentOpen;
            m.IncidentBriefOpen = _game.IncidentBriefOpen;
            m.IncidentSettled = _game.IncidentSettled;              // v130.23: the card is a receipt now
            m.IncidentReceipt = _game.IncidentReceiptLine();
            m.IncidentSecondsLeft = _game.IncidentSecondsLeft;
            m.HintOpen = _game.IncidentHintOpen;
            if (_game.IncidentPlan != null)
            {
                m.IncidentAnswer1 = IncidentCard.ResponseLabel(_game.IncidentPlan.Options[0]);
                m.IncidentAnswer2 = IncidentCard.ResponseLabel(_game.IncidentPlan.Options[1]);
                m.IncidentAnswer3 = IncidentCard.ResponseLabel(_game.IncidentPlan.Options[2]);
            }
            m.AlertsOpen = _game.AlertsOpen;
            m.StaffOpen = _game.StaffOpen;
            m.StaffReceipt = _game.StaffPageReceipt;
            m.StaffIndex = _game.StaffSelectionIndex;
            if (_game.Session != null && _game.Session.Shift != null)
            {
                var shift = _game.Session.Shift;
                m.StaffCount = shift.HiredEmployeeIds.Count;
                m.StaffHasEmployees = m.StaffCount > 0;
                m.StaffCanFire = !shift.RunFinished && !shift.DayFinished && shift.DayEmployeesFired < 1;
                var employee = shift.HiredEmployeeAt(m.StaffIndex);
                if (employee != null)
                {
                    m.StaffName = employee.fullName ?? "EMPLOYEE";
                    m.StaffRole = employee.role ?? "ROLE NOT LISTED";
                }
            }
            // v130.25: the panel's numbers, built by the rules, carried to the painter
            m.SecurityPanel = _game.AlertsOpen ? _game.SecurityPanelModel() : null;
            m.HelpVisible = _game.HelpVisible;
            m.ClipboardOpen = _game.ClipboardOpen;
            m.ClipboardPageIndex = _game.ClipboardPageIndex;
            m.ClipboardPageFromIndex = _game.ClipboardPageFromIndex;
            m.ClipboardPageTargetIndex = _game.ClipboardPageTargetIndex;
            m.ClipboardPageTurnProgress = _game.ClipboardPageTurnProgress;
            m.ClipboardLowered = _game.ClipboardLowered;
            m.ClipboardPhotoRegion = _game.ClipboardPhotoRegion;
            m.ClipboardApplicant = _game.ClipboardApplicant;
            m.ClipboardObservation = _game.ClipboardObservation;
            m.InterviewOpen = _game.InterviewOpen;
            m.InterviewAnswered = _game.InterviewAnswered;
            var interviewApplicant = _game.Session == null ? null : _game.Session.Current;
            m.InterviewApplicant = interviewApplicant;
            m.InterviewTopicAvailable = interviewApplicant != null &&
                HRZeroDay.Core.Rules.ApplicantInterviewRules.HasExperienceEntry(interviewApplicant.Employer,
                    interviewApplicant.YearsExperience);
            // v130.29: the letter is a PAGE THE HUD DRAWS, not a sprite beside it (BUG-111).
            m.LetterPage = _game.LetterOpen && _game.Letter != null ? _game.Letter : null;
            m.LetterPageIndex = _game.LetterPageIndex;
            m.LetterPageCount = _game.LetterPageCount;
            m.HelpPageIndex = _game.HelpPageIndex;
            // ---- THE INBOX (v130.50, docs/95 row A07). Read from the bootstrap's live day, never rebuilt here:
            // the page the player answers and the day the rules price must be the same object.
            m.InboxOpen = _game.InboxOpen;
            m.InboxAvailable = _game.InboxAvailable;
            m.InboxDay = _game.InboxToday;
            m.InboxPlateLabel = _game.InboxPlateLabel;
            m.InboxAnswered = _game.InboxAnswered;
            m.InboxLinkAvailable = _game.InboxLinkAvailable;
            m.InboxReceiptView = _game.InboxReceiptView;
            m.InboxSheet = _game.InboxSheet;
            // the page count comes from the copy itself, so a third help page needs no edit here (v130.30)
            m.HelpPageCount = HelpCopy.PageCount;
            m.ShowingDebrief = _game.ShowDebrief;
            m.ShowingSummary = _game.ShowDaySummary;
            m.ShowingEnding = _game.ShowEnding;
            m.ShowingWalk = _game.ShowingSweep || _game.ShowingMenu || _game.ShowingIntro;
            m.SideWorkForkOpen = s.SideWorkForkOpen;
            m.CanStepOut = s.CanStepOut;
            m.SideWorkMinutesRemaining = s.ShiftMinutesRemaining;
            m.Hovered = _hovered;
            m.KeyboardArmed = _armed;
            // v130.25: a hold is drawn as a hold. The seconds are measured HERE, from the moment the button went
            // down, so the plate arms itself after PointerRules.LongPressSeconds with no timer anywhere else.
            m.Pressed = _pressed;
            m.HeldSeconds = _pressed.HasValue ? Time.unscaledTime - _pressStartedAt : 0f;
            var p = s.Paperwork;
            if (p != null && p.flags != null)
            {
                int n = Mathf.Min(5, p.flags.Count);
                m.FlagCount = n;
                for (int i = 0; i < n; i++) m.Flagged[i] = p.flagged.Contains(p.flags[i].id);
                // ---- AND THEIR NAMES (v130.32, BUG-128). The tabs print what they flag; that word comes from
                // the same flag list the page was opened with, so a tab can never name a flag the letter does
                // not have.
                var names = new List<string>(n);
                for (int i = 0; i < n; i++) names.Add(p.flags[i] == null ? string.Empty : p.flags[i].label);
                m.FlagLabels = names;
            }
            return m;
        }

        private void Update()
        {
            if (!_ready || _game == null) return;
            var m = BuildModel();
            bool wantsLower = m.ClipboardOpen && (m.ClipboardLowered || _pressed == HudId.ClipboardLower);
            float target = wantsLower ? 1f : 0f;
            const float LowerMotionSeconds = 0.36f;
            float step = (float)System.Math.Max(0.0, Time.unscaledDeltaTime) / LowerMotionSeconds;
            if (_clipboardLowerProgress < target) _clipboardLowerProgress = System.Math.Min(target, _clipboardLowerProgress + step);
            else if (_clipboardLowerProgress > target) _clipboardLowerProgress = System.Math.Max(target, _clipboardLowerProgress - step);
            m.ClipboardLowerProgress = _clipboardLowerProgress;
            var list = HudRules.Objects(m);
            _objects.Clear();
            _objects.AddRange(list);

            string sig = Signature(m, list);
            if (sig == _paintedSignature) return;
            _paintedSignature = sig;
            Paint(m, list);

            // A layer that never becomes visible is the bug this whole class is being fixed for, so the
            // renderer is switched on HERE, after a paint that produced pixels -- not in Awake, where the
            // texture is still blank and `painted == 0` would have disabled it for good.
            if (_renderer != null)
            {
                _renderer.enabled = !_lastPaintEmpty;
                _renderer.sortingOrder = HudOrder;      // re-asserted every paint: nothing else may own it
            }
        }

        /// <summary>
        /// Everything that can change a pixel, as a string. Cheap, and it means the HUD repaints on a real
        /// change instead of every frame -- 480x270 of texture upload per frame would be a fine way to make
        /// a 16-bit game run at nine frames a second.
        /// </summary>
        private static bool IsAnimatedPressControl(HudId id)
        {
            return id == HudId.Approve || id == HudId.Reject ||
                   id == HudId.Letter || id == HudId.Alerts || id == HudId.Help ||
                   id == HudId.Inbox || id == HudId.Clipboard || id == HudId.ClipboardFlip ||
                   id == HudId.PrevPage || id == HudId.NextPage || id == HudId.HelpPage ||
                   id == HudId.HelpPrev || id == HudId.HelpNext || id == HudId.InboxClose ||
                   id == HudId.InboxPrev || id == HudId.InboxNext ||
                   id == HudId.Reason1 || id == HudId.Reason2 || id == HudId.Reason3 ||
                   id == HudId.Reason4 || id == HudId.Reason5 || id == HudId.Reason6;
        }

        private static string Signature(HudModel m, List<HudObject> list)
        {
            var sb = new System.Text.StringBuilder(64);
            sb.Append(m.Day).Append('/').Append(m.DayCount)
              .Append(',').Append(m.Subject).Append('/').Append(m.SubjectCount)
              .Append(',').Append(m.Security).Append(',').Append(m.Trust)
              // v130.30: the day's PROGRESS and the hire count are painted (the readings line, the limit line)
              // and neither was in the signature, so a subject that ran out, or a third hire, could leave the
              // previous frame's numbers on the plate.
              .Append(m.Hired).Append('/').Append(m.HireLimit)
              .Append(m.SideWorkForkOpen ? 'F' : '-').Append(m.CanStepOut ? 'S' : '-').Append(m.SideWorkMinutesRemaining)
              .Append(m.SelectedReason)
              .Append(m.LetterAvailable ? 'a' : '-').Append(m.EvidenceOpen ? 'e' : '-')
              .Append(m.IncidentSettled ? 'r' : '-').Append(m.IncidentReceipt)
              .Append(',').Append(m.Name).Append(',').Append(m.Role)
              .Append(m.LetterOpen ? 'L' : '-').Append(m.StampedToday ? 'S' : '-')
              .Append(m.StampImpressionVisible ? (m.StampImpressionApproved ? "IA" : "IR") : "I-")
              .Append(m.AlertsOpen ? 'A' : '-').Append(m.HelpVisible ? 'H' : '-')
              // THE LETTER'S SHEET INDEX MUST REPAINT (v130.29). It was added to the model and NOT to this
              // signature, so tapping NEXT changed a number nothing drew: the page would have stood still while
              // the pad reported a press. This is BUG-105's exact class (a state change nothing paints), found
              // by reading the signature against the model instead of by waiting for the player to report it.
              .Append(m.LetterOpen ? 'P' : '-').Append(m.LetterPage != null ? 'p' : '-')
              .Append(m.LetterPageIndex).Append('/').Append(m.LetterPageCount)
              .Append(m.HelpPageIndex).Append('/').Append(m.HelpPageCount)
              .Append(m.ClipboardOpen ? 'C' : '-').Append(m.ClipboardLowered ? 'L' : '-')
              .Append(m.ClipboardPageIndex).Append(m.ClipboardPageFromIndex).Append(m.ClipboardPageTargetIndex)
              .Append((int)(m.ClipboardPageTurnProgress * 12f)).Append((int)(m.ClipboardLowerProgress * 120f))
              .Append(m.ClipboardPhotoRegion).Append(m.ClipboardObservation)
              .Append(m.ClipboardApplicant == null ? "-" : ((ApplicantViewData)m.ClipboardApplicant).Id)
              .Append(m.InterviewOpen ? 'V' : '-').Append(m.InterviewAnswered ? 'Q' : '-')
              .Append(m.InterviewTopicAvailable ? 'T' : '-')
              .Append(m.InterviewApplicant == null ? "-" : ((ApplicantViewData)m.InterviewApplicant).FullName +
                      ((ApplicantViewData)m.InterviewApplicant).Employer + ((ApplicantViewData)m.InterviewApplicant).YearsExperience)
              // v130.50: the inbox changes the screen in four ways at once -- open, which email, whether it is
              // answered, and what its pad is called -- and every one of them has to repaint. This is BUG-105's
              // class exactly (a state change nothing paints), so all four are in the signature.
              .Append(m.InboxOpen ? 'B' : '-').Append(m.InboxAvailable ? 'b' : '-')
              .Append(m.InboxAnswered ? 'k' : '-').Append(m.InboxLinkAvailable ? 'u' : '-').Append(m.InboxPlateLabel)
              .Append(HudRules.InboxIndexOf(m)).Append('/').Append(HudRules.InboxCountOf(m))
              .Append('/').Append(m.InboxSheet).Append(m.InboxReceiptView ? 'R' : '-')
              // A24's roster changes the full-screen ledger, not just the desk plate. Include every field it
              // paints so firing or moving between hires always repaints on the next frame.
              .Append(m.StaffOpen ? 'F' : '-').Append(m.StaffCanFire ? 'f' : '-')
              .Append(m.StaffHasEmployees ? 'e' : '-').Append(m.StaffIndex).Append('/').Append(m.StaffCount)
              .Append(m.StaffTrustCost).Append(m.StaffName).Append(m.StaffRole).Append(m.StaffReceipt)
              .Append(m.ShowingDebrief ? 'D' : '-').Append(m.ShowingSummary ? 'Y' : '-')
              .Append(m.ShowingEnding ? 'E' : '-').Append(m.ShowingWalk ? 'W' : '-')
              .Append(m.IncidentOpen ? 'I' : '-').Append(m.IncidentBriefOpen ? 'b' : '-')
              .Append(m.IncidentSecondsLeft).Append(',')
              // the panel's own headline and rating, so a new alert repaints the panel instead of leaving the
              // previous frame's numbers on the glass
              .Append(m.SecurityPanel == null ? "-" : m.SecurityPanel.Headline + m.SecurityPanel.BarFilled)
              .Append(m.SecurityPanel == null ? "0" : m.SecurityPanel.Alerts.Count.ToString())
              .Append(m.HintOpen ? 'M' : '-')
              .Append(m.IncidentAnswer1).Append(m.IncidentAnswer2).Append(m.IncidentAnswer3);
            sb.Append(m.Hovered.HasValue ? m.Hovered.Value.ToString() : ".");
            sb.Append(m.KeyboardArmed.HasValue ? m.KeyboardArmed.Value.ToString() : ".");
            // v130.25: THE HOLD HAS TO REPAINT (BUG-105). The signature decides whether the layer repaints at
            // all, and it did not carry the press -- so a pad that armed itself after 0.45 s of holding would
            // have kept the pixels it had when the button went down, and the "hover animation while long
            // pressed" the player asked for would have been a state change nothing drew. The seconds are kept as
            // a BUCKET (past the bar or not) so a hold repaints once, at the threshold, not every frame.
            sb.Append(m.Pressed.HasValue ? m.Pressed.Value.ToString() : ".");
            // Repaint only at four time buckets during the short 120 ms travel, not on every frame.
            // This keeps the raster upload bounded while the physical page control visibly seats itself.
            int pressPhase = m.Pressed.HasValue && IsAnimatedPressControl(m.Pressed.Value)
                ? System.Math.Min(4, (int)System.Math.Ceiling(System.Math.Max(0f, m.HeldSeconds) / 0.12f * 4f)) : 0;
            sb.Append(pressPhase);
            sb.Append(PointerRules.IsLongPress(true, m.Pressed.HasValue,
                                               m.Pressed.HasValue ? m.HeldSeconds : 0f) ? "H" : "-");
            // how many flag tabs exist TODAY is painted (the letter's spine), so it repaints too
            sb.Append(m.FlagCount);
            for (int i = 0; i < 5; i++) sb.Append(m.Flagged[i] ? '1' : '0');
            return sb.ToString();
        }

        /// <summary>
        /// PAINT THE OPEN PAGE, IF THERE IS ONE (v130.31, BUG-120). Returns -1 when no page is open, so `Paint`
        /// can carry on to the night or the desk.
        ///
        /// This exists for ONE reason: the page branch used to live inline in `Paint`, which meant no test could
        /// call it without a MonoBehaviour, a camera and a frame. The bug this round -- a page drawn without its
        /// controls -- was therefore invisible to every gate: the rules were tested, the painter was not reachable.
        /// A branch that cannot be called cannot be tested, so it is a function now, and the pixel gate calls this
        /// exact function. There is no second copy of the order to drift.
        /// </summary>
        public static int PaintPage(Color32[] buffer, int w, int h, HudModel m, List<HudObject> list,
                                    Dictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || m == null || list == null) return -1;

            // ---- THE INBOX IS NOT A PAGE ANY MORE (v130.51, and the player said so twice).
            //
            //     "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant
            //      details"
            //
            // The mail is printed on the CRT (`MonitorScreenView.ShowMail` -> `InboxGlass`), which is the screen
            // this game already reads everything on. So there is deliberately NO branch here: `PaintPage` paints
            // full-screen SHEETS, and an inbox that took one would cover the desk it is supposed to sit on -- the
            // overlap he reported. What this object layer still owns is the inbox's row of controls, and that
            // comes from `HudRules.Objects(m)` below like every other pad.
            //
            // This deletion is the whole point of the round: a second surface for the same mail was the bug.

            // ---- A48 applicant interview: distinct screen/presentation; no after-hours speech or verdict data.
            if (m.InterviewOpen)
            {
                var applicant = m.InterviewApplicant as ApplicantViewData;
                int painted = ApplicantInterviewPage.Draw(buffer, w, h, palette, glyphs,
                                                          applicant, m.InterviewAnswered);
                if (painted == 0)
                    painted = HelpPage.Draw(buffer, w, h, palette, glyphs,
                        new List<string> { "APPLICANT INTERVIEW", "", "NO VISIBLE APPLICANT RECORD." });
                return PageSurface.Compose(buffer, w, h, m, list, palette, glyphs, painted);
            }

            // ---- THE PERSONNEL LEDGER (v168): a page, composed with the same page control band as every other sheet.
            if (m.StaffOpen)
            {
                var staffLines = StaffPage.Lines(m);
                int painted = HelpPage.Draw(buffer, w, h, palette, glyphs, staffLines);
                return PageSurface.Compose(buffer, w, h, m, list, palette, glyphs, painted);
            }

            // ---- THE CLIPBOARD (v132): one composition, with close, selectable photo quadrants and a hold control.
            if (m.ClipboardOpen)
            {
                int painted = ClipboardPage.Draw(buffer, w, h, palette, glyphs,
                    m.ClipboardApplicant as ApplicantViewData, m.ClipboardObservation,
                    m.ClipboardLowerProgress, m.ClipboardPhotoRegion, list,
                    m.ClipboardPageFromIndex, m.ClipboardPageTargetIndex, m.ClipboardPageTurnProgress);
                return PageSurface.Compose(buffer, w, h, m, list, palette, glyphs, painted,
                                           controlsPaintedWithClipboard: true);
            }

            // ---- THE HELP PAGE (v130.28, BUG-112). Checked FIRST: it is the page the player opens when he does
            // not know what anything is, so a help page drawn under anything else is not help.
            if (m.HelpVisible)
            {
                int painted = HelpPage.Draw(buffer, w, h, palette, glyphs, m.HelpPageIndex);
                if (painted == 0)
                {
                    // the same rule as the letter: a page that prints nothing says so, it does not go blank
                    painted = HelpPage.Draw(buffer, w, h, palette, glyphs,
                                            new List<string> { "THE HELP PAGE COULD NOT BE PRINTED.", "",
                                                               "TAP CLOSE PAGE TO GO BACK." });
                }
                // THE PAGE IS THE BACKGROUND; ITS CONTROLS GO ON TOP (v130.31, BUG-120). This branch used to
                // RETURN here, so CLOSE PAGE, NEXT and PREV -- three controls the rules had drawn and every gate
                // had blessed since v130.30 -- were never painted. The player's screenshot is the proof, and his
                // report was "the next button can't be tapped": it could not be tapped because it was not there.
                return PageSurface.Compose(buffer, w, h, m, list, palette, glyphs, painted);
            }

            // ---- THE LETTER (v130.29, BUG-111), painted into THIS plate.
            var letterPage = m.LetterPage as LetterView;
            if (letterPage != null && m.LetterOpen)
            {
                int painted = letterPage.Paint(buffer, w, h, palette, glyphs);
                if (painted <= 0)
                {
                    Debug.LogError("[HR//0D] the letter page painted nothing (" + painted + "). " +
                                   "The desk is shown instead of a blank sheet.");
                    return -1;      // the caller paints the desk; better a desk than a blank sheet
                }
                return PageSurface.Compose(buffer, w, h, m, list, palette, glyphs, painted);
            }
            return -1;
        }

        private void Paint(HudModel m, List<HudObject> list)
        {
            // clear to fully transparent: the HUD is an overlay, not a picture of the room
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < _buffer.Length; i++) _buffer[i] = clear;

            // ONE PAINTER, ALSO USED BY THE OFFLINE DUMP (see ObjectPlate.DrawHud): if the dump and the
            // live layer had separate code, the screenshot would stop being evidence of what Unity draws.
            int painted;
            // ---- A PAGE, IF ONE IS OPEN: content first, its controls last, in ONE place (v130.31).
            painted = PaintPage(_buffer, referenceWidth, referenceHeight, m, list, _palette, _glyphs);
            if (painted >= 0)
            {
                _lastPaintEmpty = painted == 0;
                MonitorScreenRaster.FlipToTextureOrder(_buffer, referenceWidth, referenceHeight);
                _tex.SetPixels32(_buffer);
                _tex.Apply(false);
                _renderer.enabled = painted > 0;
                return;
            }
            if (m.IncidentOpen && _game != null && _game.IncidentPlan != null)
            {
                // THE NIGHT IS ONE FRAME, PAINTED BY ONE FUNCTION (v130.23, BUG-102). The card is the
                // surface and its three rows sit on top of it -- and that order is decided INSIDE
                // IncidentCard.DrawFrame, which the gate also calls. Before this, the object layer painted
                // the rows and then the card painted its page over them in one build and under them in
                // another; the player's screenshot is what "under them" looks like.
                painted = IncidentCard.DrawFrame(_buffer, referenceWidth, referenceHeight, m,
                                                 _game.IncidentPlan, _palette, _glyphs);
            }
            else
            {
                painted = ObjectPlate.DrawHud(_buffer, referenceWidth, referenceHeight, m, list, _palette, _glyphs);
            }

            _lastPaintEmpty = painted == 0;
            MonitorScreenRaster.FlipToTextureOrder(_buffer, referenceWidth, referenceHeight);
            _tex.SetPixels32(_buffer);
            _tex.Apply(false);
            _renderer.enabled = painted > 0;
        }

        // ------------------------------------------------------------------ input
        /// <summary>
        /// A pointer position in canvas px (y UP, as the rest of the desk uses). Returns true when the HUD
        /// consumed the click -- the router checks this BEFORE the desk hotspots, because the HUD is on top
        /// of the room and a stamp pad that let a click through to the applicant behind it would be a way to
        /// inspect a person by pressing APPROVE.
        /// </summary>
        public bool Click(int canvasX, int canvasYTopDown)
        {
            var hit = HudRules.Hit(_objects, canvasX, canvasYTopDown);
            if (hit == null) return false;
            if (hit.Id == HudId.ClipboardFace && _game != null)
                _game.InspectClipboardRegion(ClipboardPage.RegionAt(canvasX, canvasYTopDown));
            else Act(hit.Id);
            return true;
        }

        /// <summary>Hover: which object the pointer is over. Repaints only on a change of target.</summary>
        public void Hover(int canvasX, int canvasYTopDown)
        {
            var hit = HudRules.Hit(_objects, canvasX, canvasYTopDown);
            var id = hit == null ? (HudId?)null : hit.Id;
            if (id.Equals(_hovered)) return;
            // v130.25: this ONLY moves the hover. It must not touch the press -- the router calls Hover right
            // after Press on the same frame, and a hover that cleared `_pressed` would un-arm the pad the player
            // is holding in the same breath it armed it (which is exactly what the first draft did).
            _hovered = id;
        }

        /// <summary>The object under a canvas point, without acting on it (v130.25). The router asks this to
        /// decide whether a press started and ended on the same pad.</summary>
        public HudId? IdAt(int canvasX, int canvasYTopDown)
        {
            var hit = HudRules.Hit(_objects, canvasX, canvasYTopDown);
            return hit == null ? (HudId?)null : hit.Id;
        }

        /// <summary>
        /// THE POINTER IS DOWN ON A PAD (v130.25, BUG-105). This is the hover animation the player asked for:
        /// from here until Release the plate is drawn ARMED, which is the loudest state a plate has -- so a hold
        /// says "I can see you" and does nothing else.
        /// </summary>
        public void Press(HudId? id, Vector2 screenPoint)
        {
            _pressStartedAt = Time.unscaledTime;
            _pressed = id;
            _pressedPoint = screenPoint;
            if (id.HasValue) _hovered = id;      // a press is also a hover: the pad is under the finger
        }

        /// <summary>The button came up without completing a tap: un-arm the plate, keep the hover.</summary>
        public void Release()
        {
            _pressed = null;
        }

        private HudId? _pressed;
        private float _pressStartedAt;
        private Vector2 _pressedPoint;

        /// <summary>The keyboard's selection, so the one object a key would press is the one that lights up.</summary>
        public void Arm(HudId? id)
        {
            if (id.Equals(_armed)) return;
            _armed = id;
        }

        /// <summary>
        /// THE ACTION TABLE. One switch, and every branch calls the SAME method the keyboard calls. If a
        /// branch ever grows its own logic, the two input paths start disagreeing and this stops being a HUD.
        /// </summary>
        public void Act(HudId id)
        {
            if (_game == null) return;
            switch (id)
            {
                case HudId.PauseMenu: _game.OpenPauseMenu(); break;
                case HudId.Letter:
                    if (_game.LetterOpen) _game.CloseLetter(); else _game.ToggleLetter();
                    break;
                case HudId.Clipboard: _game.ToggleClipboard(); break;
                case HudId.ClipboardClose: _game.CloseClipboard(); break;
                case HudId.ClipboardFace: _game.InspectSelectedClipboardRegion(); break;
                case HudId.ClipboardFlip: _game.ToggleClipboardPage(); break;
                case HudId.ClipboardLower: break; // hold state is read continuously; release raises the page
                case HudId.Staff: _game.ToggleStaff(); break;
                case HudId.Interview: _game.OpenInterview(); break;
                case HudId.InterviewAsk: _game.AskInterviewExperience(); break;
                case HudId.InterviewClose: _game.CloseInterview(); break;
                case HudId.StaffClose: _game.CloseStaff(); break;
                case HudId.StaffPrev: _game.TurnStaff(-1); break;
                case HudId.StaffNext: _game.TurnStaff(+1); break;
                case HudId.StaffFire: _game.FireSelectedEmployee(); break;
                case HudId.Flag1: _game.NumberKey(1); break;
                case HudId.Flag2: _game.NumberKey(2); break;
                case HudId.Flag3: _game.NumberKey(3); break;
                case HudId.Flag4: _game.NumberKey(4); break;
                case HudId.Flag5: _game.NumberKey(5); break;
                case HudId.Reason1: _game.NumberKey(1); break;
                case HudId.Reason2: _game.NumberKey(2); break;
                case HudId.Reason3: _game.NumberKey(3); break;
                case HudId.Reason4: _game.NumberKey(4); break;
                case HudId.Reason5: _game.NumberKey(5); break;
                case HudId.Reason6: _game.NumberKey(6); break;
                case HudId.Approve: _game.Approve(); break;
                case HudId.Reject: _game.Reject(); break;
                case HudId.Contain: _game.Contain(); break;
                case HudId.Answer1: _game.AnswerIncidentSlot(1); break;
                case HudId.Answer2: _game.AnswerIncidentSlot(2); break;
                case HudId.Answer3: _game.AnswerIncidentSlot(3); break;
                case HudId.Hint: _game.ToggleIncidentHint(); break;
                case HudId.Alerts:
                    if (_game.AlertsOpen) _game.CloseAlerts(); else _game.ToggleAlerts();
                    break;
                case HudId.Help: _game.ToggleHelp(); break;
                // ---- THE INBOX (v130.50, docs/95 row A07)
                case HudId.Inbox:
                    if (_game.InboxOpen) _game.CloseInbox(); else _game.ToggleInbox();
                    break;
                case HudId.InboxClose: _game.CloseInbox(); break;
                case HudId.InboxPrev: _game.InboxTurn(-1); break;
                case HudId.InboxNext: _game.InboxTurn(+1); break;
                case HudId.InboxAllow: _game.InboxAnswer(InboxVerdict.Allow); break;
                case HudId.InboxRefuse: _game.InboxAnswer(InboxVerdict.Refuse); break;
                case HudId.InboxReport: _game.InboxAnswer(InboxVerdict.Report); break;
                case HudId.InboxSimOpen: _game.InboxSimulateOpen(); break;
                case HudId.HelpPage: _game.ToggleHelp(); break;   // v130.28: the page's own CLOSE
                // v130.30 (BUG-116): the help page's turn pads. The page printed "A PREV  D NEXT" and a phone
                // has neither key; these are the printed line's teeth.
                case HudId.HelpPrev: _game.HelpPageTurn(-1); break;
                case HudId.HelpNext: _game.HelpPageTurn(+1); break;
                case HudId.Continue: _game.Continue(); break;
                // A09: keep the visible STEP OUT plate on the same live action table as every keyboard/touch action.
                case HudId.StepOut: _game.StepOut(); break;
                // v130.29: the letter's own turn pads. On a phone there is no A or D, and the page prints
                // "A PREV  D NEXT" -- words with no control under them. These give the printed line teeth.
                case HudId.PrevPage: _game.LetterTurn(-1); break;
                case HudId.NextPage: _game.LetterTurn(+1); break;
                default:
                    // A DEAD CONTROL IS A BUG, NOT A NO-OP (v130.19, BUG-096). This switch used to fall through
                    // silently, so an object the rules drew and the pointer hit could answer nothing at all.
                    // The deny cue at least tells the player the press arrived; the gate is what stops the
                    // object from being drawn in the first place.
                    _game.DenyCue();
                    break;
            }
        }

        /// <summary>True when the last paint drew nothing (walk / menu / intro): the router can skip the HUD.</summary>
        public bool IsEmpty { get { return _lastPaintEmpty; } }

        /// <summary>For the screenshot checks and the tests: the objects as they were last painted.</summary>
        public IList<HudObject> Painted { get { return _objects; } }
    }
}
