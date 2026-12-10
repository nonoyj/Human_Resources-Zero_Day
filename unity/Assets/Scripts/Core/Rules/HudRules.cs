// HR//0D -- the HUD as OBJECTS, not text.
// Assembly: HRZeroDay.Core
//
// WHY THIS FILE EXISTS (v126, the player's request Q)
//     The play HUD was a run of prose in the top-left corner: "DAY 2/5 SUBJECT 1/4 / MIRA VOSS / OPEN ROLE /
//     TRUST 65 HIRED 0/3 / [L] LETTER [1-5] FLAGS [A] APPROVE ...". The player's words: "It should not be
//     displayed as text but rather as clickable objects." They are right twice over. A key legend is a
//     list of things the game already knows how to do, printed instead of offered; and every one of those
//     affordances -- open the letter, flag, stamp, look at the score -- is a THING on a desk, not a line of
//     a paragraph. The desk this game is set at has a letter tray, a stamp, a security board, a badge. The
//     HUD should be those.
//
// WHAT IS AND IS NOT AN OBJECT (docs/89 #7, and the deep research in docs/89's source list)
//     Objects: things the player can PRESS, plus the two readings a player looks at without pressing
//     (the day and the subject count, and the security score -- which is a SHAPE first: a bar and a band,
//     then a number). Text left as text: a name and a role. A name is a noun, not a button; making it
//     clickable would be a lie about what the click does.
//
// WHY THE GEOMETRY IS HERE, IN CORE
//     Because it has to be checked without a renderer. Every layout bug this project has had -- the HUD
//     drawing over the menu, the corner landing under a phone's rounded corner, the text growing 23x -- was
//     arithmetic nobody had written down. So: the canvas is 480x270 (the whole desk's canvas), every object
//     is a rect on it, the states are a table, the hit test is one function, and the tests read this file.
//     The view (GameHudObjects.cs) does nothing but draw what this file says and forward clicks.
//
// THE FIVE RULES THIS ENCODES (from the HUD research; each one is enforced by a test)
//     1. ANCHOR TO EDGES, KEEP THE CENTRE CLEAR. The centre of this screen is a person's face across a
//        table. Nothing here may enter the middle band.
//     2. SHAPE BEFORE NUMBER. The score is five pips and a band word; the number is secondary.
//     3. NEVER MOVE A RESTING POSITION. An object's rect is a function of the view state only, never of
//        its own contents -- a button that jumps when a counter passes 9 is a bug, not a flourish.
//     4. EVERY OBJECT HAS FOUR STATES. idle / hover / armed / disabled, each with its own ink and fill.
//     5. NO OBJECT WITHOUT AN ACTION, AND NO ACTION WITHOUT AN OBJECT. A rect that does nothing must not
//        be clickable, and every action the keyboard can reach must be reachable by a click.

using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    public enum HudId
    {
        Letter,       // the letter tray: opens / closes the paperwork
        Flag1, Flag2, Flag3, Flag4, Flag5,   // the five flag tabs on the letter's edge
        Approve,      // the stamp pad, green
        Reject,       // the stamp pad, red
        Contain,      // v130.16: the CONTAIN pad, above the two stamps -- grey until a surface is opened
        Incident,     // v130.17: the alarm, bottom-right -- press it to answer, or let the night run out
        Alerts,       // the security board: the ALERTS panel
        Help,         // the ? plaque
        Continue,     // the big forward arrow (debrief / summary / ending)
        // v130.18: the night's three answers. Appended at the END on purpose: a HudId is persisted in a
        // scene's serialised state, so inserting one above an existing id would silently reassign every
        // object below it. Append only, forever.
        Answer1, Answer2, Answer3,
        Hint,         // the Field Manual key: costs 8 of the night's 75 seconds (docs/22 section 3)
        // v130.28 (BUG-112): the help page's own CLOSE plaque. Appended, never inserted -- a HudId is
        // persisted in a scene's serialised state.
        HelpPage,
        // v130.29: the letter's own page-turn pads. On a phone there is no A/D key, and the page's printed
        // way out ("X DESK  A PREV  D NEXT") named keys only -- a promise with no control under it.
        PrevPage, NextPage,
        // ---- THE HELP PAGE'S OWN TURN PADS (v130.30, BUG-116). Same rects as the letter's, same reason:
        // the page prints "A PREV  D NEXT" and a phone has no A and no D.
        HelpPrev, HelpNext,
        // ---- THE INBOX (v130.50, docs/95 row A07). The plate that opens the day's mail, the page's own way
        // out and its two turns, and the ONE verdict pad the open email asks for. Appended after HelpNext on
        // the standing rule: a HudId is persisted in a scene's serialised state, so inserting one above an
        // existing id silently reassigns every object below it. Append only, forever.
        Inbox,
        InboxClose,
        InboxPrev,
        InboxNext,
        /// <summary>
        /// THE THREE VERDICTS, AND THEY ARE THE PLAYER'S TO CHOOSE (v130.50, docs/95 row A07).
        ///
        /// These were ONE pad first -- `InboxAnswer`, labelled with the verdict the email "asked for" -- and that
        /// was wrong in a way worth writing down: a pad that only ever prints the CORRECT answer is not a
        /// decision, it is a formality, and the whole feature is the player's judgement about what this company
        /// is allowed to do. Three pads, the letter's own three words, and the receipt is what teaches.
        /// </summary>
        InboxAllow,
        InboxRefuse,
        InboxReport,
        // v132 clipboard controls. Appended: HudId values persist in scene state.
        Clipboard,
        ClipboardClose,
        ClipboardFace,
        ClipboardLower,
        // v159 mobile parity: six individually tappable reason selectors, appended to preserve saved HudId values.
        Reason1, Reason2, Reason3, Reason4, Reason5, Reason6,
        // v161: page tab on the physical clipboard, appended to preserve serialized HudId values.
        ClipboardFlip,
        // v168 staff roster controls. Appended to preserve serialized HudId values.
        Staff, StaffClose, StaffPrev, StaffNext, StaffFire,
        // v170: explicit local-only in-game link simulation; appended to preserve serialized HudId values.
        InboxSimOpen,
        // v172: explicit live-shift route into the pause menu; appended to preserve serialized IDs.
        PauseMenu,
        StepOut,                // v178 A09: appended to preserve serialized HudId values
        Interview, InterviewAsk, InterviewClose // v181 A48: appended; applicant interview is informational and separate
    }

    public enum MonitorTapAction { None, TogglePower, ReturnToApplicant, Swallow }

    public enum HudState
    {
        Idle,
        Hover,
        Armed,       // pressed/held, or "this is the one the keyboard has selected"
        Disabled     // visible but not actionable: it says why by being grey, never by vanishing
    }

    /// <summary>One clickable thing on the desk. Rect in canvas px, top-left origin, y down.</summary>
    public sealed class HudObject
    {
        public HudId Id;
        public int X, Y, W, H;
        public string Label;
        public HudState State;

        /// <summary>
        /// HOW BIG TO PAINT THIS OBJECT'S WORDS, 1 = the desk's own 5x7 cell (v130.23, BUG-102).
        ///
        /// The night's answer rows are the one place in the game that wanted 2x: at 0.44x on the player's
        /// capture a 5 px label on a 20 px row was a whisper. It was done WRONG -- the plate painted the label
        /// at 1x and `IncidentCard` then painted the same label again at 2x on top, and because 2x is wider the
        /// two copies were centred at different x. The result is the screenshot that produced this bug: a
        /// doubled, smeared label on every row ("RESTORE OFFLINE" over "RESTORE OFFLINE"). One label, one
        /// painter, one scale -- carried on the object, so the plate that draws it and the gate that measures
        /// it read the same number.
        /// </summary>
        public int LabelScale;

        /// <summary>
        /// A FLAT CONTROL: drawn as its own words, with no plate under them (v130.23). The night's manual key
        /// is a line of type that costs 8 seconds, not a button -- and once the object layer paints it, a key
        /// with a 440 px plate around it reads as a fourth answer (the player's screenshot had no plate at all,
        /// which is why the key looked like more copy). Flat says: this is type, and it is still a target.
        /// </summary>
        public bool Flat;

        public int Scale { get { return LabelScale < 1 ? 1 : LabelScale; } }
        public bool Clickable { get { return State != HudState.Disabled; } }

        public bool Contains(int px, int py)
        {
            return px >= X && px < X + W && py >= Y && py < Y + H;
        }
    }

    /// <summary>What the desk looks like right now, as far as the HUD is concerned. Plain data.</summary>
    public sealed class HudModel
    {
        public int Day = 1, DayCount = 5, Subject = 1, SubjectCount = 1;
        public string Name = "APPLICANT", Role = "OPEN ROLE";
        public int Trust = 50, Security = 50;
        public int Hired, HireLimit = 3;
        public bool LetterOpen, LetterAvailable, StampedToday;
        public bool StaffOpen, StaffCanFire, StaffHasEmployees;
        public int StaffIndex, StaffCount, StaffTrustCost = 4;
        public string StaffName = "", StaffRole = "", StaffReceipt = "";
        /// <summary>APPROVE/REJECT transfer mark for the still-visible, just-decided applicant during debrief.</summary>
        public bool StampImpressionVisible, StampImpressionApproved;
        /// <summary>
        /// v130.16 (docs/20): has the player opened a surface on THIS applicant? The CONTAIN pad is drawn
        /// grey and refuses the click until they have. This is the same "grey means dead" rule the disabled
        /// objects already obey -- the pad is visible, and it says no by being grey.
        /// </summary>
        public bool EvidenceOpen;
        /// <summary>
        /// v130.17 (docs/22): is a night incident on screen? While it is, the alarm object exists, the clock
        /// stops, and the only thing the player can do is answer it or ignore it. Ignoring it is a choice with
        /// a price, so the object is ALWAYS pressable -- unlike the contain pad, there is no rule refusing it.
        /// </summary>
        public bool IncidentOpen;
        /// <summary>The untimed, source-backed evidence brief shown before the night clock starts.</summary>
        public bool IncidentBriefOpen;
        /// <summary>
        /// Has tonight's alarm been answered, and is the card still showing what that cost? (v130.23,
        /// BUG-102.) While it is true the card prints the receipt instead of the alarm, and the one press it
        /// answers is the one that dismisses it -- the day itself does not move until then.
        /// </summary>
        public bool IncidentSettled;
        /// <summary>The receipt's own words, filled from the answer's outcome.</summary>
        public string IncidentReceipt = "";
        /// <summary>The three answers, as labels. Read from IncidentPlan in the view, never decided here.</summary>
        public string IncidentAnswer1 = "", IncidentAnswer2 = "", IncidentAnswer3 = "";
        /// <summary>Seconds left on the night's alarm. Ignoring it costs more than a wrong answer (docs/22).</summary>
        public int IncidentSecondsLeft;
        /// <summary>Is the Field Manual page open? It is one page, and it is the only way to spend the 8 s.</summary>
        public bool HintOpen;

        /// <summary>
        /// THE POINTER, AS THE MODEL SEES IT (v130.25, BUG-105). `Pressed` is the object the pointer went DOWN
        /// on; `HeldSeconds` is how long its button has been down. `PointerRules` turns the pair into hover /
        /// long press / tap, and `StateOf` is the only place that decides which of the three a plate is drawn in.
        /// A view that keeps its own copy of this is the second copy this project keeps getting bitten by.
        /// </summary>
        public HudId? Pressed;
        public float HeldSeconds;
        public bool AlertsOpen, HelpVisible;
        /// <summary>
        /// The open letter page, when there is one (v130.29, BUG-111). The HUD paints it into its own plate
        /// instead of the letter owning a sprite, because the HUD's plate is the ONLY path on which a
        /// full-screen page has ever been readable on the player's machine (the help page, same screenshot).
        /// Typed `object` so this file stays pure C#; a null simply means "no letter open".
        /// </summary>
        public object LetterPage;
        /// <summary>Which sheet of the letter is showing, and how many there are (v130.29, the turn pads).</summary>
        public int LetterPageIndex, LetterPageCount;
        /// <summary>Which help page is up (v130.28, BUG-112). Two pages; A and D turn them.</summary>
        public int HelpPageIndex;
        /// <summary>
        /// THE INBOX (v130.50, docs/95 row A07). `InboxOpen` is the full-screen page, `InboxPlateLabel` is what
        /// the desk's plate prints, and `InboxDay` is the live day itself (boxed, so this file stays pure C# --
        /// a null simply means "no inbox open").
        /// </summary>
        public bool InboxOpen, InboxAvailable;
        /// <summary>v132: the application/ID clipboard owns the frame while open.</summary>
        public bool ClipboardOpen;
        public int ClipboardPageIndex;
        public int ClipboardPageFromIndex;
        public int ClipboardPageTargetIndex;
        public float ClipboardPageTurnProgress = 1f;
        public bool ClipboardLowered;
        public float ClipboardLowerProgress;
        public int ClipboardPhotoRegion;
        /// <summary>Player-safe applicant details for the clipboard painter; deliberately typed object.</summary>
        public object ClipboardApplicant;
        /// <summary>Only set after the free face/ID comparison has been tapped.</summary>
        public string ClipboardObservation = "";
        public object InboxDay;
        public string InboxPlateLabel = "INBOX";
        /// <summary>Has the open email been answered? Then the page is a receipt and the pad is gone.</summary>
        public bool InboxAnswered;
        public bool InboxLinkAvailable;
        /// <summary>The full-receipt subview is distinct even when the email sheet index stays unchanged.</summary>
        public bool InboxReceiptView;
        /// <summary>Which sheet of the open email (v130.50). In the signature below, or the page does not repaint
        /// when the player turns it -- BUG-105's class, which is the one this project keeps re-learning.</summary>
        public int InboxSheet;
        /// <summary>
        /// How many pages the help copy is (v130.30). It lives in the MODEL, not read from the copy, because Core
        /// must not reference the Game assembly that holds the page -- and because the letter's own turn pads
        /// already work this way (`LetterPageCount`). `GameHudObjects` fills it from `HelpCopy.PageCount`, so
        /// there is still exactly one source of truth: the copy.
        /// </summary>
        public int HelpPageCount;
        /// <summary>
        /// THE ALERTS PANEL'S OWN NUMBERS (v130.25). The panel is a model in Core/Rules/SecurityPanel and the
        /// HUD carries it, rather than the painter reaching into the run: the same rule the night's card obeys.
        /// Null when the panel is shut, so a closed panel cannot be drawn by accident.
        /// </summary>
        public SecurityPanelModel SecurityPanel;
        public bool ShowingDebrief, ShowingSummary, ShowingEnding, ShowingWalk;
        public bool SideWorkForkOpen, CanStepOut;
        public int SideWorkMinutesRemaining;
        /// <summary>Separate applicant-interview panel; statement text uses only visible clipboard fields.</summary>
        public bool InterviewOpen, InterviewAnswered, InterviewTopicAvailable;
        public object InterviewApplicant;
        // v130.30: `AutoAdvance` was here, assigned every frame from DeskBootstrap and read by NOTHING -- not the
        // rules, not a painter, not a gate. A field that nothing reads is a promise the code does not keep; it is
        // removed rather than left to look like a feature. (BUG-113's class, caught by the audit instead of by
        // the player.) If auto-advance is ever wanted, it needs a reader first.
        public int FlagCount = 5;
        public bool[] Flagged = new bool[5];
        /// <summary>Selected decision-reason index (0..5); 5 is the existing Insufficient fallback.</summary>
        public int SelectedReason = 5;
        /// <summary>
        /// The open letter's flag labels, in tab order (v130.32, BUG-128). The tab prints its flag's name, so the
        /// HUD needs the names -- and it reads them from the page the player is looking at, not from a second
        /// list kept beside the picture.
        /// </summary>
        public IList<string> FlagLabels;
        // v130.30: `FlagArmed` was here with the comment "the flag the pointer or the keyboard is on" and was
        // never assigned anywhere in the tree. The flag a press would toggle is `Flagged[i]` plus `Hovered`, both
        // of which are real; a third, empty one only made it look like the letter remembered an armed flag.
        public HudId? Hovered;              // which object the pointer is over, if any
        public HudId? KeyboardArmed;        // which object the keyboard would press

        /// <summary>
        /// The night is an OVERLAY like the debrief and the walk: while it is up the desk is not being worked,
        /// the chair is empty and the glass is off. Everything that asks "is a full-screen moment on?" must
        /// include it, or the HUD keeps drawing a desk under a panel that covers it (v130.19).
        /// </summary>
        public bool AnyOverlay { get { return LetterOpen || AlertsOpen || ShowingDebrief || ShowingSummary || ShowingEnding || IncidentOpen || ClipboardOpen || InterviewOpen; } }
    }

    public static class HudRules
    {
        // ---- the canvas. The desk's own, so a HUD rect can always be compared to a desk rect.
        public const int CanvasW = 480, CanvasH = 270;

        // Clipboard asset geometry is checked against desk_layout.json and its PNG by ClipboardTests. The
        // invisible target has a small, deliberate 5 px hit slop beyond the 38x46 desk prop.
        // DeskLayout anchor [208,56] is bottom-left y-up; the 38x46 prop occupies top-down y=168..213.
        // The image's opaque board is inset x=3..34, so this padded 44x46 target follows its real silhouette.
        public const int ClipboardPropX = 205, ClipboardPropY = 168, ClipboardPropW = 44, ClipboardPropH = 46;
        // The hand-held clipboard is a contained object, not a paper-coloured full-screen modal.
        public const int ClipboardBoardX = 135, ClipboardBoardY = 8, ClipboardBoardW = 210, ClipboardBoardH = 252;
        public const int ClipboardPhotoX = 160, ClipboardPhotoY = 66, ClipboardPhotoSize = 56;
        // Exit is left-most, followed by the held lower control, all on the board's own bottom rail.
        public const int ClipboardCloseX = 149, ClipboardCloseY = 232, ClipboardCloseW = 50, ClipboardCloseH = 26;
        public const int ClipboardLowerX = 203, ClipboardLowerY = 232, ClipboardLowerW = 128, ClipboardLowerH = 26;
        // Upper-right page tab, above the applicant's face/play band; owned by the clipboard itself.
        public const int ClipboardFlipX = 282, ClipboardFlipY = 18, ClipboardFlipW = 46, ClipboardFlipH = 22;

        // ---- WHERE THE OBJECTS ARE.
        //
        // The composition keeps read-only metrics and the security board above the play field. The front desktop
        // carries four distinct openables in their own resting spots: file folder, mail tray, status console, and
        // handbook. Existing stamp/decision and movement/interaction affordances keep their own treatment.
        //
        // The broad central band x 120..380, y 40..230 protects the applicant/monitor interaction area. The
        // four explicitly approved openable desk props sit lower on the desktop; page overlays own their own band.
        public const int MiddleX0 = 120, MiddleX1 = 380, MiddleY0 = 40, MiddleY1 = 230;

        // Two bare desk readings -- day/subject, then the person. They stay above the physical object row and
        // are painted as text, not interactive surfaces.
        public const int ReadX = 8, ReadY1 = 6, ReadY2 = 16;
        /// <summary>
        /// THE THIRD READING -- the one v130.24 added (v130.25, BUG-104). The 6..22 reading band remains a
        /// deliberate two-row budget above the desk props; there is no room for a third line in that column,
        /// so `ReadRows` below is the whole budget and a gate refuses any state that prints four.
        /// </summary>
        public const int ReadRows = 2;
        /// <summary>
        /// HOW MANY CELLS A READING MAY BE (v130.25, UI pass). It was 13 -- the LETTER plate's own width,
        /// because the readings used to be assumed to have to sit inside the plate's column. They do not: the
        /// plate is BELOW them at y 26, and nothing else exists above it until the security board at x 372. The
        /// band therefore runs 21 cells (105 px) from x 8, and the two rows carry the day, the subject, the hire
        /// count and the person: `D5/5 S5/5 HIRED 3/3` is 19 cells (95 px), and the long-name case --
        /// `WENCESLAO BUENAVENTURA  T62` -- is cut to `WENCESLAO BUENAVE~  T62` at 21. It stopped at 21 and not
        /// at the frame's own edge because `MiddleX0` is the play band and the gate measures against THAT.
        /// </summary>
        public const int ReadCols = 21;
        /// <summary>
        /// The band's width: the longest reading the rules will ever print, in pixels, plus the 2 px pad either
        /// side: `ReadCols` (21) x 5 px = 105, plus 2 + 2 = 109, from x 6 to x 115 -- which stops 5 px short of
        /// the monitor's frame at `MiddleX0` (the frame's own left edge is at x 120 and the readings sit in the
        /// margin beside it) and 257 px short of the security board at x 372. The line that may not be crossed is
        /// the PLAY BAND: a reading that reaches into it is drawn across the room, which is what the greeting
        /// chip did before this round.
        /// </summary>
        public const int ReadBandW = ReadCols * 5 + 4;   // 124 px
        /// <summary>The bottom of the reading band, exclusive: the row the plate's top edge sits on.</summary>
        public const int ReadBottom = 26;

        // v173: the MENU plate is deliberately below STAFF and outside the later-painted status/read band.
        // Its 56x20 target fits the left gutter without reaching the applicant art or the protected play band.
        public const int PauseMenuX = 8, PauseMenuY = 54, PauseMenuW = 56, PauseMenuH = 20;

        // ---- THE GREETING CHIP (v130.19, BUG-098). The name and the role used to be printed straight onto the
        // room, so a two-word surname ran out of the left column and into the LETTER tab beside it: the player's
        // first screenshot has "ENRIQUE GALLARDO / SYSTEMS ADMINISTRATOR" crossing a 74 px plate and covering
        // the tab's own letter. A label that is printed on nothing has no edge to respect -- so it gets a CHIP,
        // the box below, and the copy is wrapped into it by TextWrap, the same wrapper the card and the letter
        // use. 74 px wide = 14 cells at the 5 px font, and the chip is as tall as three lines can be.
        public const int GreetX = 6, GreetY = 4, GreetW = 112, GreetH = 20;
        // 112 px is the widest the chip may be: the play band starts at 120 and a chip that reaches into the
        // applicant's face is the bug it is meant to fix, one column over. At 21 cells the longest name in the
        // roster ("MARIA CLARA DE LOS REYES") still wraps, and "ENRIQUE GALLARDO" fits on its own line.
        /// <summary>How many 5 px cells fit inside the greeting chip, with a 2 px pad either side.</summary>
        public static int GreetCols { get { return (GreetW - 4) / 5; } }
        /// <summary>The greeting, wrapped to its own chip: the name, then the role.</summary>
        public static List<string> GreetLines(string name, string role)
        {
            var lines = new List<string>();
            var who = TextWrap.Wrap(string.IsNullOrEmpty(name) ? "APPLICANT" : name, GreetCols);
            if (who.Count > 1) { who.RemoveRange(1, who.Count - 1); }   // the chip is 20 px: one line each
            lines.AddRange(who);
            var what = TextWrap.Wrap(string.IsNullOrEmpty(role) ? "OPEN ROLE" : role, GreetCols);
            if (what.Count > 1) { what.RemoveRange(1, what.Count - 1); }
            lines.AddRange(what);
            return lines;
        }
        // The four desk openables are physical, labeled objects; each tap target follows its complete silhouette.
        // The desk slab itself is crowded with authored cup/forms/keyboard/mouse art (desk_layout rows 170..213),
        // so these controls now live below the 14 px front lip (rows 214..227), on a separate, visually clear
        // lower strip. Four full-height 74x34 targets sit at y=232 with four-pixel horizontal gaps and margins.
        // Their added width preserves the full live "INBOX 2/3" label and the bespoke physical silhouettes.
        // The rail starts at x=160, just beyond the stamp/contain cluster, and ends at x=476. Baked-in art is never edited.
        // HudRules uses top-left/y-down pixels; positions, hit targets, draw bounds and test fixtures share these
        // constants. Full-page controls still own their own control row at y=232 when a tab is open.
        public const int ControlRailX = 160, ControlRailY = 230, ControlRailW = 316, ControlRailH = 38;
        public const int OpenableY = 232, OpenableW = 74, OpenableH = 34, OpenableGap = 4;
        public const int LetterX = ControlRailX + 4, LetterY = OpenableY, LetterW = OpenableW, LetterH = OpenableH;
        public const int InboxX = LetterX + OpenableW + OpenableGap, InboxY = OpenableY,
                         InboxW = OpenableW, InboxH = OpenableH;
        public const int AlertsX = InboxX + OpenableW + OpenableGap, AlertsY = OpenableY,
                         AlertsW = OpenableW, AlertsH = OpenableH;
        public const int HelpX = AlertsX + OpenableW + OpenableGap, HelpY = OpenableY,
                        HelpW = OpenableW, HelpH = OpenableH;
        public const int BoardX = 372, BoardY = 6, BoardW = 102, BoardH = 30;

        // ---- THE ALERTS PANEL (v130.25). The panel's rect lives HERE, in the rules, for one reason: the CLOSE
        // plaque that shuts it is an OBJECT, and an object's rect is Core's business. The painter reads these
        // numbers rather than keeping a copy, so the frame the player sees and the control he presses cannot
        // drift apart. Placed over the room's top-right, clear of the play band (x 120..380) and of the monitor's
        // frame at x 120: the panel is a popup over the corner the ALERTS plaque lives in.
        public const int PanelX = 258, PanelY = 12, PanelW = 214, PanelH = 150;
        /// <summary>Where CLOSE sits while the panel is open: its own bottom-right corner, inside the frame.</summary>
        public const int PanelCloseX = PanelX + PanelW - PlaqueW - 6,
                         PanelCloseY = PanelY + PanelH - PlaqueH - 6;
        // The inbox is now painted as a real wire tray on the desktop. Its bounds live with the other three
        // desk props above; InboxW is wide enough for the longest existing label ("INBOX 3/3").
        // (`InboxAnswerW = 70` stood here in v130.50 for a single answer pad. There is no single answer pad any
        // more -- the mail asks three questions and the player chooses -- and a constant nothing reads is the
        // spare-part defect the monitor layer's field was deleted for in v130.30. It is gone, not commented out.)
        /// <summary>
        /// WHERE THE VERDICT PADS START (v130.51): the left column the letter's text and the sheet's text both use,
        /// 20 px in from the frame. It is the one column in this game that reads as "the start of the page", and
        /// the mail on the glass is printed from the same place, so the pads sit under the words they belong to.
        /// </summary>
        public const int InboxPageX = 12, InboxPagePad = 8;
        /// <summary>Legacy page-close plaque dimensions. The four desk openables use their physical-object bounds above.</summary>
        public const int PlaqueW = 46, PlaqueH = 12;

        // ---- THE FLAG SPINE (v130.31, BUG-123). The player's own question, sent with the letter's screenshot:
        // "we have a 1 2 3 4 5 buttons on the left side which I'm wondering about".
        //
        // MEASURED, and this is why he was wondering. The page's prose starts at x 20 (the paper's 12 + its 8 px
        // inset), and the tabs were at x 6..24 -- so 4 px of every tab printed ON THE FIRST LETTER of every line,
        // which is the smear in his screenshot ("[CAR [NAME]," with "2" and "4" inside it). And they were numerals
        // on black with no word saying what they flag.
        //
        // A thumb target is 24 px and the margin between the frame and the prose is 14 px, so the tabs cannot be
        // wider than 13 and stay clear of the type. The standard from v130.31 is that the PLATE prints the number
        // and the PAGE prints the words -- LetterView now lists all five flags by name under its prompt, on every
        // sheet -- and the tab keeps the number because that is what the number keys press.
        //
        // 13x13 at a 2 px gap: five tabs run y 46..121, and the spine stays inside the prose's own top edge. The
        // words are on the page; the tab is the target.
        // ---- THE FLAG SPINE IS A GUTTER WITH THUMB-SIZED, NAMED TABS (v130.32, BUG-128).
        //
        // MEASURED, on the player's own screenshot: the five tabs were 13x13 at x 6..18 -- a 13 px target, half
        // of it off the paper (which starts at x 14 in the page's own frame, 12 + a 2 px border), sitting
        // DIRECTLY ON the first letter of every prose line. His screenshot reads "EAR [NAME]." because tab 1 is
        // standing on the D, and the tabs print 1 2 3 4 5 with nothing anywhere that says what they flag -- the
        // standing order he has given three times ("a control that has a name prints it").
        //
        // So: 24 px wide (a TAP_MIN-sized target), one per flag, in a gutter of their own at x 14..38, starting
        // at the first prose row (y 46) so a tab lines up with the line it flags. The prose starts at canvas
        // x 55 (LetterLayout.PROSE_LEFT), so there are 17 px of clear paper between the widest tab and the pen.
        // Compact letter folio maps its content into PageSurface's dock. Keep these 24x20 targets in the
        // transformed left gutter, four pixels clear of the first scaled prose column.
        public const int FlagX = 48, FlagY0 = 51, FlagW = 24, FlagH = 20, FlagGap = 4;
        /// <summary>The spine's own bottom (5 tabs): 46 + 5*20 + 4*4 = 162, well clear of the prompt row.</summary>
        public const int FlagBottom = FlagY0 + 5 * FlagH + 4 * FlagGap;
        /// <summary>Every target in this game is at least this big on both axes -- a thumb, not a cursor.</summary>
        public const int TapMin = 20;
        /// <summary>
        /// The letter's page-turn pads (v130.29). They sit INSIDE the page's own paper (the page is 12..468 by
        /// 12..258), on the row the printed key line occupies, one at each end so a thumb reaches either without
        /// crossing the page. 56x16 is a real thumb target at 480x270 and it is above the stamp rack, so no pad
        /// covers another.
        /// </summary>
        // WHERE THE TURN PADS GO, measured off the other objects rather than chosen (two earlier drafts landed
        // on the prose and on CONTAIN, and the overlap gate named it both times):
        //
        //   the prose owns x 20..454, y 12..232   (11 printed rows of 20 px)
        //   the disabled flag tabs run x 6..24, y 46..178
        //   CONTAIN is x 6..80 y 212..232, the stamps x 6..160 y 240..264
        //
        // so the only strip that touches none of them is the SPINE under the last flag tab: x 6..72,
        // y 182..208. Two pads of 32x12 fit there one above the other, and that column is the letter's own
        // edge -- the same edge the flag tabs hang off -- so a thumb finds them without crossing the page.
        //
        // THE BOTTOM-RIGHT CORNER OF THE SHEET is the one band that is empty in every letter state:
        //   the prose ends at y 232, the stamps are x 6..160, CONTAIN is x 6..80 -- so x 388..464, y 240..252
        // is clear of all of them, sits inside the paper (12..258), and is where a right thumb already rests.
        // (The spine under the flag tabs was tried first; the render showed it sitting on the last two text
        // rows, because the prose runs to y 232 and the flags only to 178.)
        // ---- THE ROW MOVED IN v130.31 (BUG-121), AND THE MOVE IS THE PLAYER'S REPORT.
        //
        // He sent two screenshots: the HELP page with no controls at all, and the LETTER page with NEXT and
        // PREV sitting at x 392..460, y 240..252 -- 8 px above the paper's bottom edge, on top of its own printed
        // hint row, printed at 1x in an 11 px box. "The letter tab is the one that has a next and prev button
        // ... not the help tab", and separately: "it should be highlighted that it is tappable".
        //
        // So the pads were on the sheet but they were not ON THE SHEET'S CONTROL ROW: they floated over the
        // prose with nothing lining them up, and nothing in the game said pads live in one place. There is now
        // one control row for every full-screen page (ControlRow.Y = 240), and every pad in the game
        // lands on it, right-aligned from x 464. The letter's pads keep their order -- NEXT then PREV, reading
        // left to right -- and gain 24 px of width each, which is the difference between a target a finger can
        // find and a target it has to aim at.
        //
        // MEASURED against everything else on the paper (nothing below y 232 is prose):
        //   the prose ends at y 232, the stamps are x 6..160, CONTAIN is x 6..80 at y 212..232
        //   so x 336..464, y 240..252 touches none of them and sits inside the paper (12..258).
        /// <summary>
        /// THE CONTROL ROW: one band, at the bottom of every full-screen page, where that page's controls live
        /// (v130.31, BUG-121). This is the standard the player asked for in the same message as the bug report
        /// ("Run a full standardization through out the game interfaces and make it a rule").
        ///
        /// MEASURED off the frame: the paper is 12..468 x 12..258; the prose's last printed row ends at y 232;
        /// the desk's stamp rack is 6..160 x 240..264 and is NOT drawn while a page is up (this method returns
        /// only the page's own objects in those states). So y 240..252 is free in every page state, and it is
        /// 6 px above the paper's bottom edge -- a thumb resting at the bottom of a phone screen is already on
        /// it.
        ///
        /// THE RULES THIS ROW MAKES, and they are the interface standard from v130.31 on:
        ///   1. every full-screen page's controls sit ON this row, right-aligned against ControlRight;
        ///   2. a control is as wide as its own label needs (BandFor) and no wider;
        ///   3. the way OUT is always the left-most control of the group, in reading order; the turns follow it;
        ///   4. a control that cannot act is DRAWN DEAD, never omitted;
        ///   5. the page's own printed hint row names these controls, never the keys.
        /// </summary>
        public static class ControlRow
        {
            /// <summary>
            /// THE BAND IS 26 PX TALL, NOT 12 (v130.32, BUG-127). Measured: the page's own copy row is printed at
            /// 2x -- 20 px of glyph -- and it sat ONE ROW ABOVE a 12 px pad. The player's words were "unclickable
            /// text prev and next while also having an actual button": he pressed the word, because the word was
            /// the bigger target and it was where his eye already was. A control that a 20 px line of type can
            /// cover is not a control. The band is now the height of the stamp rack's pads (24) plus the 2 px
            /// frame, it holds no type but its own labels, and it is the only thing printed below the prose.
            ///
            /// 232..258 sits INSIDE the paper (12..258) and on its bottom margin, which is the one band a sheet
            /// does not print prose on: the page's copy now stops at y 220 (row 10 of 11).
            /// </summary>
            public const int Y = 232;
            public const int H = 26;
            /// <summary>The right edge of the row: 4 px in from the paper's right edge at 468.</summary>
            public const int Right = 464;
            public const int Gap = 4;
            /// <summary>
            /// One band per label: 6 px of type per character (a 5 px glyph and its 1 px advance, the same step
            /// the hint row prints at) plus 5 px of margin either side. CLOSE FILE (10) = 70, CLOSE (5) = 40,
            /// PREV/NEXT (4) = 34. Measured -- the first draft gave every pad 56 px and "CLOSE FILE" came out
            /// 60 px of type wider than its own plate.
            /// </summary>
            /// <summary>
            /// HOW FAR A PLATE'S LABEL STEPS, per character, before its scale: 6 px. `BandFor` is built from this
            /// number (6 per character + 5 either side) and every painter that draws a label on a plate must step
            /// by it, or the label and its band disagree and one of them overflows (v130.33, BUG-135).
            /// </summary>
            public const int LabelPitch = 6;

            public static int BandFor(string label)
            {
                int cells = label == null ? 0 : label.Length;
                return cells * 6 + 10;
            }
            /// <summary>
        /// One band for any label at LabelPitch: 6 px per character plus 5 px either side. `BandFor` and
        /// `WidestBand` are both built from it, so a plaque can never be sized by one pitch and printed at another
        /// (v130.33, BUG-135: ALERTS was measured at 5 px a cell and printed at 6).
        /// </summary>
        public static int BandAtLabelPitch(string label)
        {
            int cells = label == null ? 0 : label.Length;
            return cells * LabelPitch + 10;
        }

        /// <summary>The widest band the row will ever need: CLOSE FILE, 70 px.</summary>
            public const int WidestBand = 70;
            /// <summary>Where the index-th control from the right of the row starts (0 = the right-most).</summary>
            public static int X(int indexFromRight, int width)
            {
                return Right - width - indexFromRight * (width + Gap);
            }
        }

        /// <summary>
        /// The turn pads are 74 px -- the stamp rack's own width -- because they are the two controls a thumb uses
        /// most on the page and the row under the paper is 456 px of empty margin. Measured: 2 x 74 + a 4 px gap
        /// = 152 px of the row, right-aligned from x 464, so they start at x 312 and stop at 464, clear of the
        /// prose (which ends at y 232) and clear of the paper's edge at 468.
        /// </summary>
        public const int TurnW = 74, TurnH = ControlRow.H, TurnY = ControlRow.Y;
        public const int TurnNextX = 390, TurnPrevX = 312;

        /// <summary>
        /// WHY THE WAY OUT IS ON THE ROW AND NOT IN THE CORNER (v130.31, BUG-124) -- measured, after trying it.
        ///
        /// The player said of the help page: "There is no tap close page button on the top left". So the corner was
        /// tried: CLOSE at 16,16, the paper's own top-left interior. The render of the LETTER with that change put
        /// the plaque straight through the letterhead -- "CLOSE FILE  LETTER  MARIA SANTOS" -- which is *the exact
        /// fault in the second screenshot he sent*, where a black CLOSE FILE plaque cuts the title in half. The
        /// corner is not free: at 2x type the title's first row starts at y 20 and a 12 px plaque at y 16 lands on
        /// top of it, and the page has 10 px of spare height in its whole 11-row budget.
        ///
        /// The one band on a full-screen page that carries no copy in any state is the row under the prose, so
        /// every page action lives there -- the exit left-most, the turns after it, right-aligned as a group. That
        /// is one place to look, it covers nothing, and it is the same place on the letter and on the help page. The
        /// "top-left" he was looking at was where the OLD build drew nothing at all (BUG-120): he was not asking for
        /// a corner, he was reporting an empty screen.
        /// </summary>
        public const int PageExitW = 70;      // CLOSE FILE's band; CLOSE on the help page is 40


        public const int StampY = 240, StampW = 74, StampH = 24;
        public const int ApproveX = 6, RejectX = 86;
        // Six touch reason choices occupy the left desk rail, clear of the reserved applicant band (x >= 120)
        // and above CONTAIN. Targets meet the 20 px page-pixel floor; labels stay short, with full explanations
        // on the Field Manual page. Existing stamp/contain positions and all world geometry remain unchanged.
        public const int ReasonX0 = 6, ReasonY0 = 144;
        public const int ReasonW = 56, ReasonH = TapMin, ReasonGapX = 2, ReasonGapY = 2;
        public const int ReasonX1 = ReasonX0 + ReasonW + ReasonGapX;
        private static readonly string[] ReasonLabels =
            { "MEDIA", "DOCS", "IMPERSON", "COERCION", "SOCIAL", "INSUFF." };

        public static string ReasonLabel(int index)
        {
            return index >= 0 && index < ReasonLabels.Length ? ReasonLabels[index] : string.Empty;
        }

        public static int ReasonIndex(HudId id)
        {
            return id >= HudId.Reason1 && id <= HudId.Reason6 ? (int)id - (int)HudId.Reason1 : -1;
        }
        // v130.16: the CONTAIN pad gets its OWN STRIP above the stamps (y 212..234), not a third slot in the
        // row: 480 px only fits two 74 px pads plus the arrow, and the two stamps must not move -- the player
        // has months of muscle memory for where APPROVE is. Same width, same height, one row up.
        public const int ContainX = 6, ContainY = 212, ContainW = 74, ContainH = 20;

        // ---- THE NIGHT'S OWN OBJECTS (v130.18). NOTHING ELSE MOVED.
        //
        // WHERE THE CARD GOES, AND WHY IT IS NOT IN THE LEFT COLUMN (measured, not guessed).
        //   The first draft put the night's card in the left column (x 4..118), which is empty of HUD objects
        //   in every state. The offline render (tools/comp/preview_night.py) then measured where the applicant
        //   is ACTUALLY drawn: the frame is 192 px wide, its ink starts at local x 24, and the HEAD band
        //   (frame rows 0..80) runs from canvas x 75 to x 149. The left column covers half his face. The "play
        //   band starts at x 120" number is a HUD constant, not where the art lands, and the art wins.
        //
        //   So the card takes the gap the composition already leaves: right of the head (x 149), left of the
        //   CRT's bezel (x 256), above the desk's wood. 152..256 x 56..214 covers no face and no glass.
        //   AND it does not matter that the applicant is behind it: a night begins when the day closes, and
        //   the presenter is already hidden -- the chair is empty at 02:14. The card may occupy the middle
        //   band for the one state in which there is nobody in it.
        //
        // The card's body is painted text; these four are the things in it a player can press, and they are
        // the LAST rects of the card, under the copy.
        //
        // WHY IT IS NOT AT 152 ANY MORE (v130.19). 152..256 x 42..222 is clear of the glass -- but it is drawn
        // OVER THE BACK OF THE MONITOR'S OWN CABINET: monitor_M stands at anchor 256 and is 200 px wide, so the
        // case occupies x 256..456 -- no. Read the measurement instead of the guess: on the player's Play-mode
        // capture the card's right half lands on the CRT's dark case, and the whole of it sits in the middle of
        // the frame, where a popup has no business being. The night is a full-screen moment (the chair is empty,
        // the presenter is hidden), so the card owns the frame like the note and the read-out do, and the alarm
        // plaque still sits where it always has -- this is the panel, not the button.
        //
        // The rect is now a framed panel with a 14 px margin: 8 px of wooden frame, 4 px of gutter, and the
        // page inside. Nothing is behind it but the room, so the ink contrast is measurable and the copy can be
        // printed at the size the monitor uses for everything else.
        public const int CardX = 10, CardY = 10, CardW = 460, CardH = 250;

        // ---- the card's BODY. The frame is the room's; the page is the surface the ink is measured against,
        // which is the fix for the player's "text is not very readable" (v130.19): paper_2 ink on the room's
        // steel measured 0.045, far under the 0.30 the rest of the game already enforces. The page is `panel`
        // (0.010) and the ink is `paper` (0.814), the same pair the CRT's own card uses.
        public const int PageX = CardX + 4, PageY = CardY + 4, PageW = CardW - 8, PageH = CardH - 8;

        // the copy's own grid, inside the page
        public const int TextX = PageX + 6, TextY = PageY + 6;
        /// <summary>Where the log starts: under the clock (2x) and one blank line.</summary>
        public const int LogY = 60;
        /// <summary>The card's text column count: measured off the page, so a wider page prints longer lines.</summary>
        public static int TextCols { get { return (PageW - 12) / 5; } }        // 86 cells at 452 px wide

        // the three answers: one column of three full-width rows under the copy
        public const int AnswerX = PageX + 6, AnswerY0 = 126, AnswerW = PageW - 12,
                         AnswerH = 26, AnswerGap = 6;
        /// <summary>
        /// HOW BIG A ROW'S WORDS ARE (v130.23, BUG-102). 2x, because 1x on a 26 px row is a whisper at the
        /// 0.44x scene view the player was looking at -- and because this is the ONE number the object layer
        /// paints with and the gate measures against. It used to be applied twice: the plate painted the label
        /// at 1x and IncidentCard painted it again at 2x, centred for a different width, which is the doubled
        /// smear in the player's screenshot. One row, one painter, one scale.
        /// </summary>
        public const int AnswerLabelScale = 2;
        // the manual's key, on the last line of the copy, right-aligned against it
        // the manual's key sits on its own rule under the copy
        // v130.23: one line pitch of air between the log and the key (the measured gap was 10 px, and the key
        // is a different colour -- two kinds of type one line apart read as one crowded block).
        public const int HintX = PageX + 6, HintY = 112, HintW = PageW - 12, HintH = 12;
        // v130.17: the ALARM sits bottom-right, in the desk's furniture band, clear of the play band's right
        // edge and clear of the CONTINUE arrow's row. It must never cover the applicant or the glass.
        // v130.19: the night is a full-screen card now, so the alarm plaque is drawn ON the card's own page
        // (bottom-right of the page) instead of in the desk's furniture band. Same size, same key, same place
        // relative to the corner it has always owned -- it just belongs to the panel while the panel is up.
        public const int AlarmX = PageX + PageW - 100, AlarmY = PageY + PageH - 30, AlarmW = 88, AlarmH = 24;
        /// <summary>What the Field Manual page costs out of the night's 75 seconds (docs/22 section 3). It
        /// lives in Core because the RULE that refuses the key when the clock cannot pay for it lives here.</summary>
        public const int HintCostSeconds = 8;

        // v130.19: the night's card owns the whole frame, so the arrow that dismisses it is drawn ON the card,
        // above the page's bottom edge (PageY+PageH = 250) instead of hanging off it. Same size, same corner.
        public const int ContinueX = PageX + 6, ContinueY = PageY + PageH - 30, ContinueW = 88, ContinueH = 24;
        public const int ForkContinueW = 118;
        public const int StepOutX = ContinueX + ForkContinueW + 12, StepOutY = ContinueY, StepOutW = 150, StepOutH = ContinueH;
        // A48/v181: a distinct neutral action in the left gutter, below MENU and STAFF and outside the applicant play band.
        public const int InterviewX = 8, InterviewY = 78, InterviewW = 74, InterviewH = 20;

        /// <summary>
        /// DOES THE ENDING OWN THE SCREEN? One rule, called by the bootstrap and by the gate, so a screen that
        /// is drawable and a screen that is reachable cannot disagree (BUG-095).
        ///
        /// The player's report: "finishing night one ends on being stuck on the new run button", and "new run
        /// is drawn mid-run at day 4". Both had one cause -- the ending was a property of the RUN being over,
        /// and the run can be over while something else is on screen. The ending may only be drawn when the
        /// run is over AND nothing else has the screen: not the debrief card, not the day summary (the day's
        /// receipt, which is where the night's teaching line is printed), and not a night -- an alarm raised
        /// by the last decision must be answered, not skipped by the run ending underneath it.
        /// </summary>
        public static bool EndingNow(bool runFinished, bool debriefOpen, bool daySummaryOpen, bool nightOpen)
        {
            return runFinished && !debriefOpen && !daySummaryOpen && !nightOpen;
        }

        /// <summary>
        /// WHICH SCREEN DOES 2 A.M. BELONG TO? (v130.21, BUG-100.)
        ///
        /// The player, on his fourth night: "Getting to the 4th night walk nothing happens when I press any of the
        /// keys." The walk was on screen and dead, because the alarm had been raised UNDERNEATH it: the night was
        /// opened the moment the day closed, and the walk -- the smaller screen, raised one line later -- was
        /// drawn on top of the card at order 180 against the HUD's 70. Every key went to the walk first, the walk
        /// is a stack of pages the player cannot see, and the card underneath owned everything else.
        ///
        /// Two full-screen moments cannot both be up, so there is now an order between them, and it is the one
        /// the fiction already implies: the walk is the RECEIPT for the day, the alarm is the EMERGENCY, and an
        /// emergency does not wait for a receipt to be read. The night is raised when the walk clocks out, i.e.
        /// in the one place that already knows the walk finished (DeskBootstrap.OnSweepFinished).
        ///
        /// This function is the rule, and the gate calls it: a night may not begin while the walk is on screen,
        /// and a walk may not open while a night is running.
        /// </summary>
        public static bool NightMayBegin(bool walkOnScreen, bool walkWillOpen)
        {
            return !walkOnScreen && !walkWillOpen;
        }

        /// <summary>And the converse: the walk does not start over a live alarm.</summary>
        public static bool WalkMayOpen(bool nightOpen)
        {
            return !nightOpen;
        }

        // ---- THE ENDING'S OWN LINES (v130.22, BUG-101). What the run's last screen SAYS is a rule, not a
        // string in a view: the player's screenshot showed a card of numbers and no sentence telling him the
        // run was over, which is most of why "clicking next plays the intro and goes back to day 1" was the
        // only way he could report it. These lines are the same palette of truth the day summary uses.
        /// <summary>The verdict, in words the player can act on: what happened and why.</summary>
        public static string EndingVerdict(bool tooManyHired, bool trustCollapsed, bool survived)
        {
            if (tooManyHired) return "YOU HIRED ONE SYNTHETIC TOO MANY.";
            if (trustCollapsed) return "NOBODY TRUSTS THIS DESK ANY MORE.";
            if (survived) return "FIVE DAYS. THE LINE HELD.";
            return "THE FILE IS CLOSED.";
        }

        /// <summary>What the ending's screen is FOR: the run is over, and NEW RUN is the only thing to do.</summary>
        public static List<string> EndingHeader()
        {
            return new List<string> { "SHIFT OVER" };
        }

        /// <summary>
        /// THE MANUAL BUTTON'S OWN WORDS. It names the action and shows its cost before the player spends it;
        /// `HintLabel` is what the object layer draws, so the price cannot drift from `HintCostSeconds`.
        /// </summary>
        public static string HintLabel(bool hintOpen)
        {
            // The three answer rows remain individually visible and tappable; this label belongs only to the
            // manual control, so it names that action and its time cost without keyboard-only coaching.
            return hintOpen ? "CLOSE FIELD MANUAL"
                            : "FIELD MANUAL -" + HintCostSeconds.ToString() + "S";
        }

        /// <summary>The one control on the ending, and the key that presses it.</summary>
        public const string EndingButton = "NEW RUN";

        /// <summary>
        /// THE OBJECT LIST for this frame. Order is draw order (later on top). Resting positions depend only
        /// on the VIEW, never on the numbers: rule 3.
        /// </summary>
        /// <summary>Monitor glass never opens the cover letter. A modal owns misses; open inbox returns to card.</summary>
        public static MonitorTapAction ResolveMonitorTap(bool insideGlass, bool inboxOpen, bool modalOpen)
        {
            if (!insideGlass) return MonitorTapAction.None;
            if (modalOpen) return MonitorTapAction.Swallow;
            if (inboxOpen) return MonitorTapAction.ReturnToApplicant;
            return MonitorTapAction.TogglePower;
        }

        public static List<HudObject> Objects(HudModel m)
        {
            if (m == null) return new List<HudObject>();
            var list = new List<HudObject>();

            // ---- the walk draws its own page and its own strip; the desk HUD stays off it entirely.
            if (m.ShowingWalk) return list;

            if (m.ShowingSummary) return list; // the summary is a timed sequence, not a Continue-button screen

            if (m.ShowingEnding || m.ShowingDebrief)
            {
                // The ending restarts; the debrief is read before the day closes. The summary itself advances
                // automatically after its final card fades, so it deliberately has no desk object here.
                bool hasFork = m.ShowingDebrief && m.SideWorkForkOpen;
                list.Add(Make(HudId.Continue, ContinueX, ContinueY,
                              hasFork ? ForkContinueW : ContinueW, ContinueH,
                              m.ShowingEnding ? "NEW RUN" : (hasFork ? "NEXT APPLICANT" : "CONTINUE"), m));
                if (hasFork)
                {
                    var stepOut = Make(HudId.StepOut, StepOutX, StepOutY, StepOutW, StepOutH,
                                       "STEP OUT -15M / LEFT " + m.SideWorkMinutesRemaining + "M", m);
                    if (!m.CanStepOut) stepOut.State = HudState.Disabled;
                    list.Add(stepOut);
                }
                return list;
            }

            // ---- THE NIGHT (v130.18, docs/22). While an incident is open the desk is not being worked:
            // the applicant is not in the chair, the letter is filed, and the only things that exist are the
            // card's three answers, the manual key and the alarm plaque itself. Everything else is gone --
            // not greyed -- because a stamp pad that is merely grey while a building is on fire reads as
            // "answer the alarm later", and there is no later.
            if (m.IncidentOpen)
            {
                // The source-backed clue is a separate, untimed first screen. It has one real action and no
                // answer rows or manual key; the alarm clock starts only after that action.
                if (m.IncidentBriefOpen)
                {
                    list.Add(Make(HudId.Continue, AnswerX, AnswerY0, AnswerW, AnswerH, "START ALARM", m));
                    return list;
                }
                // ANSWERED IS NOT ANSWERABLE (v130.23, BUG-102). Once the night is settled the card is a
                // receipt: there are no rows, nothing on it can be pressed but the press that dismisses it, and
                // the alarm cannot be answered twice. Returning here (rather than greying the rows) is the same
                // rule the walk and the ending already obey -- a screen that is finished shows nothing to press.
                if (m.IncidentSettled) return list;
                for (int i = 0; i < 3; i++)
                {
                    int top = AnswerY0 + i * (AnswerH + AnswerGap);
                    var answer = Make((HudId)((int)HudId.Answer1 + i), AnswerX, top, AnswerW, AnswerH,
                                      (i + 1).ToString() + "  " + AnswerLabel(m, i), m);
                    // 2x: the row is a target 440 px wide and 26 px tall, and its words must read from across
                    // a room. The painter centres and scales from this one value (BUG-102).
                    answer.LabelScale = AnswerLabelScale;
                    list.Add(answer);
                }
                // ...and the manual's key, as its own words on the page rather than a plate: the player has to
                // be able to read what it costs before he spends 8 of the night's 75 seconds on it.
                var hint = Make(HudId.Hint, HintX, HintY, HintW, HintH, HintLabel(m.HintOpen), m);
                hint.Flat = true;
                list.Add(hint);
                // THE PLAQUE IS NOT ON THIS LIST (v130.19, BUG-096). It was an object with no action: drawn as
                // a button, pressable as far as the pointer was concerned, and `Act` had no case for it -- so a
                // press on it did nothing at all. It is the alarm's own light and the card's title; IncidentCard
                // paints it, and nothing clicks it.
                return list;
            }

            // ---- the ALERTS panel is a popup: it owns the corner and closes itself. The rest of the desk
            // is not hidden -- the shift keeps running -- but the objects it covers are not clickable, and
            // the only object that IS is its own close plaque, which sits where ALERTS was.
            if (m.AlertsOpen)
            {
                // v130.25: CLOSE is the panel's own bottom-right corner, not the plaque's old rect -- that rect
                // sits on the panel's headline, and a close button printed over the number you opened the panel
                // to read is the "unreadable screen" bug wearing a different hat.
                list.Add(Make(HudId.Alerts, PanelCloseX, PanelCloseY, PlaqueW, PlaqueH, "CLOSE", m));
                // ONE CONTROL, AND IT IS THE WAY OUT. A second one (HELP, in the corner where the desk puts it)
                // landed on the panel's own headline -- the number the player opened the panel to read -- which
                // is the same pile-up this round exists to remove. The panel has nothing to teach and nowhere to
                // go: CLOSE is the whole of its interaction.
                return list;
            }

            // ---- PERSONNEL LEDGER (v168, A24). The roster owns the frame while selecting a prior hire.
            if (m.StaffOpen)
            {
                // Keep the established, exclusive four-control rail and hit rectangles; the ledger copy
                // states the trust cost before the destructive stamp is touched.
                list.Add(Make(HudId.StaffClose, 258, ControlRow.Y, 52, ControlRow.H, "CLOSE", m));
                list.Add(Make(HudId.StaffFire, 314, ControlRow.Y, 48, ControlRow.H, "FIRE-4", m));
                list.Add(Make(HudId.StaffPrev, 366, ControlRow.Y, 48, ControlRow.H, "PREV", m));
                list.Add(Make(HudId.StaffNext, 418, ControlRow.Y, 48, ControlRow.H, "NEXT", m));
                return list;
            }

            // ---- APPLICANT INTERVIEW (A48/v181). This is a separate informational page, not a letter flag, walk speech or verdict.
            if (m.InterviewOpen)
            {
                int closeW = ControlRow.BandFor("CLOSE");
                int askW = ControlRow.BandFor("ASK");
                int askX = ControlRow.Right - askW;
                int closeX = askX - ControlRow.Gap - closeW;
                list.Add(Make(HudId.InterviewClose, closeX, ControlRow.Y, closeW, ControlRow.H, "CLOSE", m));
                if (!m.InterviewAnswered)
                    list.Add(Make(HudId.InterviewAsk, askX, ControlRow.Y, askW, ControlRow.H, "ASK", m));
                return list;
            }

            // ---- THE APPLICATION / ID CLIPBOARD (v132). It owns the frame; only photo inspection, hold-lower and close remain.
            if (m.ClipboardOpen)
            {
                if (m.ClipboardPageIndex == 0)
                {
                    var faceTarget = Make(HudId.ClipboardFace, ClipboardPhotoX, ClipboardPhotoY,
                                          ClipboardPhotoSize, ClipboardPhotoSize, "", m);
                    faceTarget.Flat = true; // the page paints the face; this object supplies only its broad hit area
                    list.Add(faceTarget);
                }
                list.Add(Make(HudId.ClipboardFlip, ClipboardFlipX, ClipboardFlipY,
                              ClipboardFlipW, ClipboardFlipH,
                              m.ClipboardPageIndex == 0 ? "TASK >" : "< FILE", m));
                // The hold control stays on the clipboard's rail while the board swings around the wrist pivot.
                list.Add(Make(HudId.ClipboardLower, ClipboardLowerX, ClipboardLowerY,
                              ClipboardLowerW, ClipboardLowerH, "HOLD TO LOWER", m));
                list.Add(Make(HudId.ClipboardClose, ClipboardCloseX, ClipboardCloseY,
                              ClipboardCloseW, ClipboardCloseH, "CLOSE", m));
                return list;
            }

            // ---- THE HELP PAGE OWNS THE SCREEN WHILE IT IS UP (v130.28, BUG-112).
            //
            // It is a page the player opened to find out how to press things; leaving the desk's pads live
            // underneath it would mean a press meant for the page could stamp a person behind it. So the desk
            // goes away entirely and the page puts ONE object on the screen: its own CLOSE plate, in the same
            // place the LETTER plate lives, because that is where the player last pressed to get here.
            // ---- AND IT TURNS WITH A THUMB TOO (v130.30, BUG-116).
            //
            // The gate that guards this branch asserts -- correctly -- that a page you cannot leave must never be
            // the whole of the screen's interaction, so CLOSE PAGE was the ONE object here. But the page is TWO
            // pages, and the way to the second one was printed as "A PREV  D NEXT": two letters, no control,
            // on a game the player plays on a phone. The reading that fixes both: the way OUT is CLOSE PAGE, the
            // way ON is the same two pads the letter carries, in the same rects. Nothing else comes back --
            // the desk is still gone, so no press meant for the page can stamp the applicant behind it.
            if (m.HelpVisible)
            {
                // ---- ALL THREE ON THE CONTROL ROW, WHERE A THUMB ALREADY IS (v130.31, BUG-120 + BUG-121).
                //
                // CLOSE PAGE used to be a 74x16 plate in the top-left corner -- `PlateX/PlateY`, the LETTER
                // plate's rect on the desk -- and the player could not find it: "There is no tap close page
                // button on the top left, only a x keyboard shortcut." He was right about the corner and wrong
                // about the reason: the button EXISTED in the rules and was never painted (BUG-120). Nothing in
                // the top-left corner of a page looks like a control, and a page's way out should not be the one
                // thing that follows a different idiom from everything else on it.
                //
                // So the page's three controls are one row at the bottom right, in reading order, the same row
                // the letter uses: CLOSE on the left of the group, then PREV, then NEXT. Dead ends stay dead and
                // visible (a grey pad says "nothing this way"; a missing pad says "there was never anything").
                // laid out from the right: NEXT is index 0, PREV 1, CLOSE 2 -- then read left to right as
                // CLOSE / PREV / NEXT. Each band is its own label's width, so no label is wider than its plate.
                // THE WAY OUT IS IN THE CORNER, THE TURNS ARE ON THE ROW -- the same split the letter uses
                // (v130.31, BUG-124). One page cannot teach the player one habit and the next page another.
                //   464 - 74 (NEXT) - 4 - 74 (PREV) - 4 - 40 (CLOSE) = 268
                AddPageNavigation(list, m, HudId.HelpPage, HudId.HelpPrev, HudId.HelpNext, "CLOSE");
                return list;
            }

            // ---- THE INBOX: THE MAIL IS ON THE GLASS, NOT ON A SHEET (v130.51, docs/95 row A07).
            //
            // His report, and his design, in his own words:
            //
            //     "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant
            //      details"
            //     "why does the page close when looking at another email, maybe the page itself should transition
            //      not overlap each other"
            //
            // So there is no sheet any more. The tube prints the mail -- `InboxGlass`, through
            // `MonitorScreenView.ShowMail` -- and the desk underneath stays a desk. What the HUD owns is the row
            // of controls, and there are exactly two kinds:
            //
            //   THE VERDICTS are the MAIL's, so they sit under the mail, left, in the sheet's own text column:
            //     20, 64, 114 at widths 40/46/46 (BandFor measures them), ending at 160.
            //   THE WAY OUT AND THE TURNS are the SCREEN's, so they stay where every other screen in this game
            //     keeps them, right-aligned from 464: CLOSE at 268..308, PREV at 312..386, NEXT at 390..464.
            //     That ordering is not a coincidence -- the old draft put the turns right where the verdicts are
            //     now, which is the overlap he reported -- and the 108 px between REPORT's right edge (160) and
            //     CLOSE's left edge (268) is the whole of the separation.
            //
            // THE VERDICTS GO DEAD ONCE ANSWERED, not away: "grey means dead" is the standing rule, and the
            // receipt on the glass is what explains why.
            if (m.InboxOpen && !m.HelpVisible)
            {
                bool answered = m.InboxAnswered;
                // One shared row, ordered by job: leave first, then judge, optional safe simulation, then turn.
                // Every plate is independently sized from its label and separated by the standard 4 px gap.
                int x = 60;
                list.Add(Make(HudId.InboxClose, x, ControlRow.Y, 40, ControlRow.H, "CLOSE", m));
                x += 40 + ControlRow.Gap;
                string[] verdicts = { "ALLOW", "REFUSE", "REPORT" };
                HudId[] ids = { HudId.InboxAllow, HudId.InboxRefuse, HudId.InboxReport };
                for (int i = 0; i < verdicts.Length; i++)
                {
                    int w = ControlRow.BandFor(verdicts[i]);
                    list.Add(VerdictPad(ids[i], x, verdicts[i], answered, m));
                    x += w + ControlRow.Gap;
                }
                list.Add(Make(HudId.InboxSimOpen, x, ControlRow.Y, 60, ControlRow.H, "SIM OPEN", m));
                x += 60 + ControlRow.Gap;
                list.Add(Make(HudId.InboxPrev, x, ControlRow.Y, 74, ControlRow.H, "PREV", m));
                x += 74 + ControlRow.Gap;
                list.Add(Make(HudId.InboxNext, x, ControlRow.Y, 74, ControlRow.H, "NEXT", m));
                return list;
            }

            // ---- letter mode: the page is open. Its spine gets the five flag tabs, and the stamp pads stay
            // (a player must be able to stamp without closing the letter -- that is the whole gesture: read,
            // flag, stamp). The tray becomes CLOSE, in the same rect, because a tray you cannot close is a trap.
            int n = Math.Max(0, Math.Min(5, m.FlagCount));
            if (m.LetterOpen)
            {
                for (int i = 0; i < n; i++)
                {
                    var id = (HudId)((int)HudId.Flag1 + i);
                    // A TAB THAT HAS A NAME PRINTS IT (v130.32, BUG-128). This label was the digit alone --
                    // "1" .. "5" -- which is the defect the player has now reported three times: five unlabelled
                    // boxes down the edge of the letter, and the only thing that ever said what they meant was a
                    // prompt row that changed while his finger was on a tab. The label is the flag's own short
                    // name ("MONEY", "URGENCY", "GRAMMAR", "SENDER", "DETAILS"), fitted to the 24 px band.
                    list.Add(Make(id, FlagX, FlagY0 + i * (FlagH + FlagGap), FlagW, FlagH,
                                  FlagTabLabel(m.FlagLabels, i), m));
                }
                // ---- CLOSE FILE MOVES OUT OF THE CORNER AND ONTO THE ROW (v130.31, BUG-121).
                //
                // On the desk, the LETTER plate belongs in the top-left where it has always been. ON THE PAGE it
                // was the odd control out: at PlateX/PlateY (6,26) it hovered over the letter's own title and
                // dashed rule -- the player's screenshot shows "COVER LETTER  ENRIQUE GALLARDO" cut through by a
                // black CLOSE FILE plaque. A page's controls belong on the page's control row, under the copy,
                // not on top of it.
                // ---- CLOSE FILE GOES TOP-LEFT, WHERE HE LOOKED FOR IT (v130.31, BUG-124).
                //
                // The player said, of the help page: "There is no tap close page button on the top left". He was
                // looking in the corner because a full-screen page's way out lives in the corner -- and this game
                // had put it in the corner for one version (v130.28..130.30) and never painted it (BUG-120).
                // Rather than train him out of a correct habit, the corner is now the standard for the way out:
                // the page's exit sits at the paper's top-left, clear of the prose, and the TURNS stay on the
                // control row at the bottom right where a thumb rests. Two places, because they are two
                // different jobs: leaving, and reading on.
                // the group, right-aligned as a whole: CLOSE FILE / PREV / NEXT, read left to right
                //   464 - 74 (NEXT) - 4 - 74 (PREV) - 4 - 70 (CLOSE FILE) = 238
                AddPageNavigation(list, m, HudId.Letter, HudId.PrevPage, HudId.NextPage, "CLOSE FILE");
                // ---- THE PAGE TURNS WITH A THUMB (v130.29). The page prints "X DESK   A PREV  D NEXT" and on a
                // phone two of those three are unreachable words. These two pads sit on the page's bottom edge,
                // where the printed line is, so the words and the controls are in the same place. PREV is drawn
                // dead on page 1 and NEXT dead on the last page -- grey means dead, it never vanishes.
                // PREV and NEXT are the WHOLE row: two 74 px pads, the stamp rack's own width, one at each end of
                // the paper's bottom margin. The first draft gave them 34 px each, right-aligned, and the render
                // showed two small dark chips in a 456 px empty strip -- a target you have to aim at, which is the
                // complaint this round exists to answer ("it should be highlighted that it is tappable").
                // ---- THE DESK'S PADS ARE NOT ON THE PAGE (v130.32, BUG-127).
                //
                // APPROVE, REJECT and CONTAIN used to be added HERE, because "a player must be able to stamp
                // without closing the letter -- that is the whole gesture: read, flag, stamp". Measured, that
                // intent and the screen disagreed: the three pads land at y 212..264, which is exactly the
                // page's prompt row and its control row, so CONTAIN's plate printed UNDER the word PREV and the
                // two stamps covered the bottom left of the sheet. The player's report is literal -- "contain,
                // reject, and approve is still visible in the Letter tab" -- and this is the THIRD round it has
                // been reported, because the first two fixes moved the pads instead of removing them.
                //
                // The standing order that settles it: a full-screen surface OWNS the screen. The letter is read,
                // flagged, and closed; the stamp happens on the desk, which is one press of CLOSE FILE away and
                // is where the two pads have lived since v126. A page's objects are its own controls, nothing
                // else -- the same list the help page and the night already return.
                return list;
            }

            // ---- the desk, idle.
            // The old MENU bounds (8,4,74,20) sat directly under the later-painted day/person read band (y 5..26).
            // The screenshot showed the status text where the plate was supposed to be. Keep the approved shared
            // plate treatment, but put the touch target in the left gutter below STAFF and above the reason rail.
            // At x=8..64 it stays left of the applicant art; y=54..74 clears both the read band and STAFF.
            list.Add(Make(HudId.PauseMenu, PauseMenuX, PauseMenuY, PauseMenuW, PauseMenuH, "MENU", m));
            // Staff management remains in the upper-left margin, clear of the status band and play area.
            // It is a labeled in-world desk plate; the roster itself uses the shared page compositor.
            list.Add(Make(HudId.Staff, 8, 28, 74, 20, "STAFF", m));
            if (Available(HudId.Interview, m))
                list.Add(Make(HudId.Interview, InterviewX, InterviewY, InterviewW, InterviewH, "INTERVIEW", m));
            // The letter tray is DISABLED (not hidden) once the stamp has landed: the letter is read once
            // and committed, and Rule 4 says a target that has become unavailable says so by going grey.
            // Vanishing would leave the player hunting for the thing they used a moment ago.
            list.Add(Make(HudId.Letter, LetterX, LetterY, LetterW, LetterH,
                          m.StampedToday ? "CLOSED" : (m.LetterAvailable ? "LETTER" : "CLOSED"), m));
            list.Add(Make(HudId.Alerts, AlertsX, AlertsY, AlertsW, AlertsH, "ALERTS", m));
            list.Add(Make(HudId.Help, HelpX, HelpY, HelpW, HelpH, "HELP", m));
            // v130.50: the day's mail, under the two plaques. Its label is the model's, so the plate can say
            // "INBOX 2/3" without a second string being kept in step, and it is as wide as the widest label the
            // plate can ever print, so the plate does not change size as the day is answered.
            //
            // IT IS NOT LISTED WHILE THE ALERTS PANEL IS UP. The panel is the one popup that owns this corner and
            // it returns its own single CLOSE from above -- a plate drawn under it would be an object the player
            // can press without seeing, which is the pile-up the panel's CLOSE was moved to fix in v130.25.
            if (!m.AlertsOpen)
                list.Add(Make(HudId.Inbox, InboxX, InboxY, InboxW, InboxH,
                              string.IsNullOrEmpty(m.InboxPlateLabel) ? "INBOX" : m.InboxPlateLabel, m));
            // Each evidence reason is a named, directly tappable choice. They share the same six meanings and
            // 1..6 order as NumberKey; no scoring, evidence, or eligibility rule is implemented in the HUD.
            for (int i = 0; i < ReasonLabels.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int x = col == 0 ? ReasonX0 : ReasonX1;
                int y = ReasonY0 + row * (ReasonH + ReasonGapY);
                list.Add(Make((HudId)((int)HudId.Reason1 + i), x, y,
                              ReasonW, ReasonH, ReasonLabel(i), m));
            }
            list.Add(Make(HudId.Approve, ApproveX, StampY, StampW, StampH, "APPROVE", m));
            list.Add(Make(HudId.Reject, RejectX, StampY, StampW, StampH, "REJECT", m));
            list.Add(Make(HudId.Contain, ContainX, ContainY, ContainW, ContainH, "CONTAIN", m));
            if (m.IncidentOpen) list.Add(Make(HudId.Incident, AlarmX, AlarmY, AlarmW, AlarmH, "ALARM", m));
            // The printed desk prop is the affordance; this adds only its transparent input region. ObjectAt()
            // and the release-on-same-target tap path must both see it, otherwise a tap is silently discarded.
            if (Available(HudId.Clipboard, m))
                list.Add(Make(HudId.Clipboard, ClipboardPropX, ClipboardPropY,
                              ClipboardPropW, ClipboardPropH, string.Empty, m));
            return list;
        }

        /// <summary>
        /// <summary>
        /// THE WORDS ON A FLAG TAB, and never the digit alone (v130.32, BUG-128).
        ///
        /// `labels` is the open letter's own flag list, in tab order. The tab is 24 px wide, which is FOUR cells
        /// at the desk's 5 px font -- 21 px of type and 3 px of frame. Measured on the first render of this fix:
        /// "MON~" / "URG~" / "GRA~" in a 20 px button is not a name, it is a truncation, and a truncation on a
        /// control is the same defect as a digit. So the label is a WORD (three letters, six when the tab's own
        /// width is the six-letter band), from a table that is checked against the shipping flag set by a gate.
        /// </summary>
        public static string FlagTabLabel(IList<string> labels, int index)
        {
            string full = labels != null && index >= 0 && index < labels.Count ? labels[index] : string.Empty;
            string word = ShortWord(full);
            if (string.IsNullOrEmpty(word)) return (index + 1).ToString();
            int cells = FlagW / 6;                       // 24 px -> 4 cells, but keep a frame
            if (cells < 3) cells = 3;
            if (cells > 6) cells = 6;
            if (word.Length > cells - 1) word = word.Substring(0, cells - 1);
            return word;
        }

        /// <summary>
        /// THE ONE NAMED WORD FOR EACH SHIPPING FLAG (v130.32, BUG-128). Three letters is what a 24 px tab holds,
        /// so the word is chosen to be unmistakable at three: MONEY, PRESSURE, TEMPLATE, REFERENCE, SIGNATURE ->
        /// MON, PRE, TEM, REF, SIG. A gate asserts every label in `LetterFlags.Build` resolves to a word that
        /// FITS COMPLETE -- no tab is ever allowed to print a truncation.
        /// </summary>
        public static string ShortWord(string label)
        {
            string up = (label ?? string.Empty).Trim().ToUpperInvariant();
            if (up.Length == 0) return string.Empty;
            if (up.IndexOf("MONEY", StringComparison.Ordinal) >= 0) return "MON";
            if (up.IndexOf("FEES", StringComparison.Ordinal) >= 0) return "MON";
            if (up.IndexOf("PRESSURE", StringComparison.Ordinal) >= 0) return "PRE";
            if (up.IndexOf("URGENCY", StringComparison.Ordinal) >= 0) return "PRE";
            if (up.IndexOf("TEMPLATE", StringComparison.Ordinal) >= 0) return "TEM";
            if (up.IndexOf("REFERENCE", StringComparison.Ordinal) >= 0) return "REF";
            if (up.IndexOf("SIGNATURE", StringComparison.Ordinal) >= 0) return "SIG";
            if (up.IndexOf("CONTACT", StringComparison.Ordinal) >= 0) return "SIG";
            // nothing named it: the first word, cut to the tab, marked as cut so it cannot be read as a name
            string first = up;
            int cut = first.IndexOfAny(new[] { ' ', '/', ',' });
            if (cut > 0) first = first.Substring(0, cut);
            return first.Length > 3 ? first.Substring(0, 3) : first;
        }

        /// The words on an answer row: "1 RESTORE OFFLINE SET". The number is drawn on the plate because the
        /// key that presses it is 1, 2 or 3 -- a control whose shortcut is not on it is a control half the
        /// players never learn. Fitted to the row's own width; a label that would overrun is cut with the
        /// screen's own '~' marker rather than wrapping into the row beneath it.
        /// </summary>
        public static string AnswerLabel(HudModel m, int index)
        {
            string text = index == 0 ? m.IncidentAnswer1 : (index == 1 ? m.IncidentAnswer2 : m.IncidentAnswer3);
            if (string.IsNullOrEmpty(text)) text = "ANSWER " + (index + 1).ToString();
            int cols = AnswerW / 5 - 2;                      // the "N " prefix takes two cells
            if (text.Length > cols) text = text.Substring(0, cols - 1) + "~";
            return text;
        }

        /// <summary>
        /// THE SAME PAGE-NAVIGATION GEOMETRY FOR LETTER, INBOX, AND FIELD MANUAL.
        /// Keep the three page owners' actions and IDs separate, but derive their shared CLOSE / PREV / NEXT
        /// rectangles from one layout rule. This is a source-level consistency guard: future copy or layout edits
        /// cannot quietly make one page teach a different location/order. `closeLabel` preserves the letter's
        /// longer CLOSE FILE wording and its existing 70 px band; the other pages keep CLOSE and its 40 px band.
        /// The 74 x 26 turn targets, 4 px gaps, y=232, and right edge=464 remain the established bounds.
        /// </summary>
        private static void AddPageNavigation(List<HudObject> list, HudModel m,
                                             HudId closeId, HudId prevId, HudId nextId, string closeLabel)
        {
            int closeW = ControlRow.BandFor(closeLabel);
            int nextX = ControlRow.Right - TurnW;
            int prevX = nextX - ControlRow.Gap - TurnW;
            int closeX = prevX - ControlRow.Gap - closeW;
            list.Add(Make(closeId, closeX, ControlRow.Y, closeW, ControlRow.H, closeLabel, m));
            list.Add(Make(nextId, nextX, ControlRow.Y, TurnW, TurnH, "NEXT", m));
            list.Add(Make(prevId, prevX, ControlRow.Y, TurnW, TurnH, "PREV", m));
        }

        /// <summary>
        /// One verdict pad: its own word, its own width, dead once the email has been answered. A separate
        /// helper rather than three copies of the same six arguments, because the three must stay identical in
        /// every way except which verdict they carry.
        /// </summary>
        private static HudObject VerdictPad(HudId id, int x, string label, bool answered, HudModel m)
        {
            var pad = Make(id, x, ControlRow.Y, ControlRow.BandFor(label), ControlRow.H, label, m);
            if (answered) pad.State = HudState.Disabled;
            return pad;
        }

        /// <summary>Builds one object and applies its state. States are computed, never stored twice.</summary>
        private static HudObject Make(HudId id, int x, int y, int w, int h, string label, HudModel m)
        {
            var o = new HudObject { Id = id, X = x, Y = y, W = w, H = h, Label = label };
            o.State = StateOf(o, m);
            return o;
        }

        /// <summary>
        /// THE STATE TABLE. One place, so a state can never be "mostly" applied.
        ///   Disabled  -- the action is not available now (grey; still drawn, still hit-tested as nothing)
        ///   Armed     -- the keyboard is on it, or the pointer is held down on it
        ///   Hover     -- the pointer is over it
        ///   Idle      -- everything else
        /// Disabled outranks Armed: a grey button must not light up when the keyboard walks over it, because
        /// that is exactly how a player presses a dead control and concludes the game is broken.
        /// </summary>
        public static HudState StateOf(HudObject o, HudModel m)
        {
            if (!Available(o.Id, m)) return HudState.Disabled;
            if (m.KeyboardArmed.HasValue && m.KeyboardArmed.Value == o.Id) return HudState.Armed;
            // The reason remains selected until the player picks another. Keep that state visible with the same
            // selected treatment as a keyboard choice; the painter adds a small shape cue as well as color.
            int reasonIndex = ReasonIndex(o.Id);
            if (reasonIndex >= 0 && m.SelectedReason == reasonIndex) return HudState.Armed;
            bool over = m.Hovered.HasValue && m.Hovered.Value == o.Id;
            bool down = m.Pressed.HasValue && m.Pressed.Value == o.Id;
            // A HOLD IS THE LOUDEST STATE (v130.25, BUG-105). It outranks hover and the keyboard, because the
            // player's hand is on it -- and it is the answer to "does this thing see me" without acting.
            if (PointerRules.IsLongPress(over, down, m.HeldSeconds))
                return HudState.Armed;
            // ...AND A PRESS IS A HOVER UNTIL IT IS A HOLD. This is the animation the player asked for: the pad
            // lights the instant the pointer is on it, warms one step further at the long-press bar, and only a
            // short release commits. Without this line a pad went DARK during the first 0.45 s of every press,
            // because "hover" was defined as "no button down" -- a control that blinks out when you touch it
            // reads as a control that broke. (The gate caught this too: `Pressed` at 0.10 s came back Idle.)
            if (over) return HudState.Hover;
            return HudState.Idle;
        }

        /// <summary>
        /// DOES THIS OBJECT DO ANYTHING WHEN PRESSED? (v130.19.) The night's ALARM plaque was drawn, hit-tested
        /// and acted on by nothing: `Act` had no branch for it, so the click vanished. GameHudObjects.Act now
        /// refuses an id that is not on this list (and answers with the deny cue), and a gate walks every state
        /// the HUD can be in and fails on an object that is not here.
        /// </summary>
        public static bool HasAction(HudId id)
        {
            switch (id)
            {
                case HudId.Letter: case HudId.Flag1: case HudId.Flag2: case HudId.Flag3: case HudId.Flag4:
                case HudId.Flag5: case HudId.Approve: case HudId.Reject: case HudId.Contain:
                case HudId.Interview: case HudId.InterviewAsk: case HudId.InterviewClose:
                case HudId.Answer1: case HudId.Answer2: case HudId.Answer3: case HudId.Hint:
                case HudId.Alerts: case HudId.Help: case HudId.Continue: case HudId.PauseMenu: case HudId.StepOut:
                case HudId.HelpPage:          // v130.28: the help page's own CLOSE
                case HudId.PrevPage: case HudId.NextPage:   // v130.29: the letter's turn pads
                case HudId.HelpPrev: case HudId.HelpNext:   // v130.30: the help page's own turn pads
                case HudId.Inbox: case HudId.InboxClose:    // v130.50: the day's mail
                case HudId.InboxPrev: case HudId.InboxNext:
                case HudId.InboxAllow: case HudId.InboxRefuse: case HudId.InboxReport:
                case HudId.InboxSimOpen:
                case HudId.Clipboard: case HudId.ClipboardClose: case HudId.ClipboardFace:
                case HudId.ClipboardLower: case HudId.ClipboardFlip:
                case HudId.Staff: case HudId.StaffClose: case HudId.StaffPrev: case HudId.StaffNext: case HudId.StaffFire:
                case HudId.Reason1: case HudId.Reason2: case HudId.Reason3:
                case HudId.Reason4: case HudId.Reason5: case HudId.Reason6:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Can this object's action be performed in this state at all?</summary>
        public static bool Available(HudId id, HudModel m)
        {
            switch (id)
            {
                case HudId.Interview: return m.InterviewApplicant != null && m.InterviewTopicAvailable && !m.InterviewOpen && !m.StampedToday &&
                                             !m.LetterOpen && !m.HelpVisible && !m.ClipboardOpen && !m.InboxOpen &&
                                             !m.AlertsOpen && !m.IncidentOpen && !m.ShowingDebrief &&
                                             !m.ShowingSummary && !m.ShowingEnding && !m.ShowingWalk;
                case HudId.InterviewAsk: return m.InterviewOpen && !m.InterviewAnswered && m.InterviewApplicant != null;
                case HudId.InterviewClose: return m.InterviewOpen;
                case HudId.Staff: return !m.StaffOpen && m.StaffHasEmployees && !m.LetterOpen && !m.HelpVisible &&
                                         !m.ClipboardOpen && !m.InboxOpen && !m.AlertsOpen && !m.IncidentOpen &&
                                         !m.ShowingDebrief && !m.ShowingSummary && !m.ShowingEnding && !m.ShowingWalk;
                case HudId.StaffClose: return m.StaffOpen;
                case HudId.StaffPrev: return m.StaffOpen && m.StaffCount > 1 && m.StaffIndex > 0;
                case HudId.StaffNext: return m.StaffOpen && m.StaffCount > 1 && m.StaffIndex + 1 < m.StaffCount;
                case HudId.StaffFire: return m.StaffOpen && m.StaffCanFire && m.StaffHasEmployees;
                case HudId.Clipboard: return m.ClipboardApplicant != null && !m.StampedToday && !m.LetterOpen && !m.ClipboardOpen;
                case HudId.ClipboardClose: return m.ClipboardOpen;
                case HudId.ClipboardFace: return m.ClipboardOpen && m.ClipboardPageIndex == 0 &&
                                                 m.ClipboardPageTurnProgress >= 1f && m.ClipboardApplicant != null;
                case HudId.ClipboardLower: return m.ClipboardOpen && m.ClipboardPageTurnProgress >= 1f;
                case HudId.ClipboardFlip: return m.ClipboardOpen && m.ClipboardPageTurnProgress >= 1f;
                case HudId.Letter:
                    if (m.LetterOpen) return true;              // it is CLOSE FILE
                    return m.LetterAvailable && !m.StampedToday;
                case HudId.Flag1:
                case HudId.Flag2:
                case HudId.Flag3:
                case HudId.Flag4:
                case HudId.Flag5:
                    return m.LetterOpen && IndexOf(id) < m.FlagCount;
                case HudId.Reason1: case HudId.Reason2: case HudId.Reason3:
                case HudId.Reason4: case HudId.Reason5: case HudId.Reason6:
                    return !m.StampedToday && !m.ShowingDebrief && !m.ShowingSummary && !m.ShowingEnding
                           && !m.IncidentOpen && !m.LetterOpen && !m.HelpVisible && !m.ClipboardOpen
                           && !m.InboxOpen && !m.AlertsOpen && !m.ShowingWalk;
                case HudId.Approve:
                case HudId.Reject:
                    return !m.StampedToday && !m.ShowingDebrief && !m.ShowingSummary && !m.ShowingEnding
                           && !m.IncidentOpen;
                case HudId.Contain:
                    // THE REFUSAL IS THE LESSON (docs/20 section 2). Not "you are out of charges" -- that
                    // would be a resource. It is "you have not looked at anything, so you cannot claim
                    // anything". Drawn always, clickable only once a surface is open.
                    return !m.StampedToday && !m.ShowingDebrief && !m.ShowingSummary && !m.ShowingEnding
                           && !m.IncidentOpen && m.EvidenceOpen;
                case HudId.Answer1:
                case HudId.Answer2:
                case HudId.Answer3:
                    // Every answer is always pressable while the night is on: the night has no wrong answer
                    // that cannot be pressed, because "wrong" is the lesson. What it does NOT have is a
                    // second chance.
                    return m.IncidentOpen;
                case HudId.Hint:
                    // Only while the night is on, and only if the hint's cost leaves time on the clock.
                    // v130.19: ONCE IT IS OPEN IT IS ALWAYS PRESSABLE. Closing the page costs nothing (docs/22
                    // section 3), so a clock that has fallen under the 8 s price must not lock the player inside
                    // the page they already paid for -- that is a trap, and it was a dead control on the card.
                    if (m.HintOpen) return true;
                    return m.IncidentOpen && m.IncidentSecondsLeft > HintCostSeconds;
                case HudId.Incident:
                    // v130.17: present only while the night is happening, and ALWAYS pressable while it is.
                    // There is no "you may not answer" state: ignoring the alarm is a legitimate move that
                    // costs 8 trust, so the control must not refuse it.
                    return m.IncidentOpen;
                case HudId.Alerts:
                    return true;                                 // always: it is CLOSE while it is open
                case HudId.Help:
                case HudId.Continue:
                case HudId.PauseMenu:
                    return true;
                case HudId.StepOut:
                    return m.ShowingDebrief && m.SideWorkForkOpen && m.CanStepOut;
                case HudId.PrevPage:  return m.LetterOpen && m.LetterPageIndex > 0;
                case HudId.NextPage:  return m.LetterOpen && m.LetterPageIndex + 1 < Math.Max(1, m.LetterPageCount);
                case HudId.HelpPage:
                    // v130.28: the help page's own CLOSE is pressable exactly while the page is up. Like the
                    // letter's CLOSE FILE: a page you cannot leave is the trap BUG-109 was reported for.
                    return m.HelpVisible;
                case HudId.HelpPrev:
                    return m.HelpVisible && m.HelpPageIndex > 0;
                case HudId.HelpNext:
                    return m.HelpVisible && m.HelpPageIndex + 1 < Math.Max(1, m.HelpPageCount);
                // ---- THE INBOX (v130.50). The plate is live whenever the day has mail and no other
                // full-screen moment owns the desk; the page's turns are dead at the ends exactly as the
                // letter's and the help page's are; and the answer pad is dead once the email is answered.
                case HudId.Inbox:
                    if (m.InboxOpen) return true;                     // it is CLOSE
                    return m.InboxAvailable && !m.StampedToday && !m.LetterOpen && !m.HelpVisible
                           && !m.IncidentOpen && !m.ShowingDebrief && !m.ShowingSummary && !m.ShowingEnding
                           && !m.ShowingWalk;
                case HudId.InboxClose:
                    return m.InboxOpen;
                // ---- PREV and NEXT are live on a SHEET boundary as well as an email one (v130.50): an email
                // too long for one page is read across sheets, and a pad that greys out halfway through the mail
                // tells the player the rest of it does not exist. `CanTurn` is the one answer to "is there more".
                case HudId.InboxPrev:
                    return m.InboxOpen && CanTurnInbox(m, -1);
                case HudId.InboxNext:
                    return m.InboxOpen && CanTurnInbox(m, +1);
                case HudId.InboxAllow: case HudId.InboxRefuse: case HudId.InboxReport:
                    // one verdict, once. After the press the page is a receipt and all three pads are grey --
                    // "grey means dead" is the standing rule, and pressing again cannot re-price a decision.
                    return m.InboxOpen && !m.InboxAnswered && InboxCountOf(m) > 0;
                case HudId.InboxSimOpen:
                    return m.InboxOpen && m.InboxLinkAvailable && !m.InboxAnswered;
                default:
                    return false;
            }
        }

        /// <summary>
        /// WHICH EMAIL IS UP and HOW MANY THERE ARE, read from the live day the model carries (v130.50). The
        /// inbox's `object` is an `InboxDay` in practice; these two read it through the same cast the painter
        /// uses, and answer 0 for anything else so a model with no inbox cannot crash the rules.
        /// </summary>
        public static int InboxIndexOf(HudModel m)
        {
            var d = m == null ? null : m.InboxDay as InboxDay;
            return d == null ? 0 : d.Index;
        }

        /// <summary>
        /// IS THERE ANOTHER SHEET OR EMAIL IN THAT DIRECTION? Asked of a copy of the day so asking never moves it
        /// -- `InboxRules.Turn` is the same function the pad and the key use, so the pad cannot be live when the
        /// press would refuse, or dead when it would work.
        /// </summary>
        public static bool CanTurnInbox(HudModel m, int delta)
        {
            var d = m == null ? null : m.InboxDay as InboxDay;
            if (d == null) return false;
            var probe = new InboxDay { Day = d.Day, Items = d.Items, Answered = new List<InboxVerdict>(d.Answered),
                                       Index = d.Index, Sheet = d.Sheet, ReceiptView = d.ReceiptView, Opened = d.Opened };
            return InboxRules.Turn(probe, delta);
        }

        public static int InboxCountOf(HudModel m)
        {
            var d = m == null ? null : m.InboxDay as InboxDay;
            return d == null ? 0 : d.Count;
        }

        public static int IndexOf(HudId id)
        {
            return (int)id - (int)HudId.Flag1;
        }

        /// <summary>
        /// THE HIT TEST: which object is at (px,py)? Points outside every rect return null, and a point on a
        /// DISABLED object returns null too -- the click lands on the desk and does nothing, which is the
        /// standing rule ("clicks must be scoped to what they land on").
        /// </summary>
        public static HudObject Hit(List<HudObject> objects, int px, int py)
        {
            if (objects == null) return null;
            // last drawn wins: the list is in draw order, so scan it backwards
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                var o = objects[i];
                if (o == null || !o.Clickable) continue;
                if (o.Contains(px, py)) return o;
            }
            return null;
        }

        /// <summary>
        /// THE GUTTERS ARE REAL. Two objects that share an edge make a click ambiguous by one pixel, and at
        /// 480x270 one pixel is a visible target. This returns the pair that are too close, or null.
        /// </summary>
        public static string GutterViolation(List<HudObject> objects)
        {
            if (objects == null) return null;
            for (int i = 0; i < objects.Count; i++)
            {
                for (int j = i + 1; j < objects.Count; j++)
                {
                    var a = objects[i];
                    var b = objects[j];
                    if (a == null || b == null) continue;
                    bool xOverlap = a.X < b.X + b.W + 2 && b.X < a.X + a.W + 2;
                    bool yOverlap = a.Y < b.Y + b.H + 2 && b.Y < a.Y + a.H + 2;
                    if (xOverlap && yOverlap &&
                        RectOverlap(a, b))
                    {
                        return a.Id + " overlaps " + b.Id;
                    }
                }
            }
            return null;
        }

        private static bool RectOverlap(HudObject a, HudObject b)
        {
            return a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H;
        }

        /// <summary>True when the rect lies wholly inside the canvas and outside the play band.</summary>
        public static bool IsAllowed(HudObject o)
        {
            if (o == null) return false;
            if (o.X < 0 || o.Y < 0 || o.X + o.W > CanvasW || o.Y + o.H > CanvasH) return false;
            // THE NIGHT IS THE ONE EXCEPTION, AND IT IS NOT A LOOPHOLE. Rule 1 keeps the play band clear
            // because the band is a person's face across a table. A night begins when the day has closed and
            // the presenter is already behind the door -- there is nobody in the chair at 02:14, so the card
            // may use the middle of the screen. The exemption is scoped to the four objects that exist only
            // while the alarm is up; every desk object still has to stay out of the band.
            // v130.19: the night is a full-screen moment, so its four controls AND the alarm plaque may sit in
            // the middle band -- the applicant is behind the door at 02:14 and the band is the card's own page.
            // v138: only the four exact visible desk-prop bounds may occupy the lower desktop strip. This does
            // not exempt close controls with the same HudId on their open pages.
            if ((o.Id == HudId.Letter && o.X == LetterX && o.Y == LetterY && o.W == LetterW && o.H == LetterH) ||
                (o.Id == HudId.Inbox && o.X == InboxX && o.Y == InboxY && o.W == InboxW && o.H == InboxH) ||
                (o.Id == HudId.Alerts && o.X == AlertsX && o.Y == AlertsY && o.W == AlertsW && o.H == AlertsH) ||
                (o.Id == HudId.Help && o.X == HelpX && o.Y == HelpY && o.W == HelpW && o.H == HelpH))
                return true;
            // v130.50: the inbox page's controls are the fifth full-screen moment. Its three verdict pads sit on
            // the sheet's own left margin, inside the play band -- and the band is clear on the desk, not on a
            // page: there is no applicant in the chair while the player is reading his mail, the same reading
            // that lets the night's card use the middle of the screen.
            if (o.Id == HudId.Answer1 || o.Id == HudId.Answer2 || o.Id == HudId.Answer3 ||
                o.Id == HudId.Hint || o.Id == HudId.Incident || o.Id == HudId.Continue ||
                o.Id == HudId.InboxAllow || o.Id == HudId.InboxRefuse || o.Id == HudId.InboxReport ||
                o.Id == HudId.InboxPrev || o.Id == HudId.InboxNext || o.Id == HudId.InboxClose ||
                o.Id == HudId.InboxSimOpen || o.Id == HudId.Clipboard || o.Id == HudId.ClipboardFace ||
                o.Id == HudId.ClipboardLower || o.Id == HudId.ClipboardClose)
                return true;
            bool inBand = o.X < MiddleX1 && o.X + o.W > MiddleX0 && o.Y < MiddleY1 && o.Y + o.H > MiddleY0;
            return !inBand;
        }

        // ---- the score as a SHAPE (rule 2). Five pips: filled, half or empty, by band.
        public const int Pips = 5;

        /// <summary>0..5 filled pips for a 0..100 score. Rounded, not floored, so 90 reads as full.</summary>
        public static int FilledPips(int score)
        {
            if (score < 0) score = 0;
            if (score > 100) score = 100;
            return (int)Math.Round(score / 20.0, MidpointRounding.AwayFromZero);
        }

        /// <summary>The security rating's band, shared with the ALERTS panel.</summary>
        public static string BandWord(int score)
        {
            return SecurityRules.BandWord(score);
        }

        /// <summary>
        /// The board's one-line SECURITY reading: band, then rating. The pips are drawn as PIXEL BLOCKS by the
        /// view (see PipRect), which is what a shape-first reading needs: five solid 4x6 blocks read across a room.
        /// </summary>
        /// <summary>
        /// A COUNT, IN FIVE CHARACTERS OR FEWER (v130.25, BUG-104). The top-left column is 74 px of type and
        /// three readings have to fit two rows, so the numbers are printed as `2/3` and `58` -- never as
        /// `HIRED 2 OF 3` and `TRUST 58`. Two functions here (this one and `HireLine`) are the only places the
        /// pair is spelled, so the plate, the board and the board's own test read the same words.
        /// </summary>
        public static string Ratio(int a, int b)
        {
            return a.ToString() + "/" + b.ToString();
        }

        public static string BoardLine(int score)
        {
            return BandWord(score) + " " + score;
        }

        /// <summary>Formats the same security value used by the HUD pips, never the separate trust input.</summary>
        public static string SecurityBoardLine(HudModel model)
        {
            return BoardLine(model.Security);
        }

        /// <summary>The rect of pip `index` (0-based) in the security board, in canvas px, top-down.</summary>
        public static void PipRect(int index, out int x, out int y, out int w, out int h)
        {
            x = BoardX + 4 + index * 6;
            y = BoardY + 14;
            w = 4;
            h = 7;
        }

        /// <summary>True when pip `index` is filled for this score: the SHAPE of the number.</summary>
        public static bool PipFilled(int score, int index)
        {
            return index < FilledPips(score);
        }

        /// <summary>The shift plate's two lines: the day and the subject, then the person.</summary>
        public static string PlateLine(HudModel m)
        {
            return "DAY " + m.Day + "/" + m.DayCount + "  SUBJECT " + m.Subject + "/" + m.SubjectCount;
        }

        /// <summary>
        /// HOW CLOSE THE RUN IS TO ENDING, on the desk, in the same sentence as the day (v130.24, BUG-103).
        ///
        /// The player, after a day-4 run ended: "on day 4 I have to choose reject on all of the ai or it will
        /// bring me back to day 1". Neither of those things was a bug -- rejecting every synthetic was the right
        /// call, and a run that ends returns to the ending -- but the desk never told him the run was two
        /// hires from over, so a defeat looked like a restart. The HUD printed `DAY 4/5 SUBJECT 2/5` and nothing
        /// about the number that actually ends a run.
        ///
        /// This is that number, said plainly, on the plate: `HIRED 2/3` -- and at the limit, `HIRED 3/3 - RUN
        /// ENDS AT THE NEXT HIRE`. Always present, never a surprise.
        /// </summary>
        public static string HireLine(HudModel m)
        {
            if (m == null) return "";
            int limit = m.HireLimit > 0 ? m.HireLimit : 3;
            return "HIRED " + Ratio(m.Hired, limit);
        }

        /// <summary>
        /// ROW ONE OF THE TOP-LEFT COLUMN (v130.25, BUG-104): the day, the subject, and the number that ends a
        /// run -- all three, because the player needed all three and the column only has two rows. At ten, nine
        /// and seven characters the line is 32 px of a 74 px column, which is why it fits where the old
        /// `DAY 4/5 SUBJECT 2/5` (20 characters, 100 px) could not.
        /// </summary>
        public static string DayHireLine(HudModel m)
        {
            if (m == null) return "";
            // MEASURED THE ROUND A DAY BECAME FIFTEEN (v130.69), and NOT changed, on purpose. The two-digit
            // subject count is the first thing that has grown in this line since BUG-104: the worst state is now
            // `D5/5 S15/15 HIRED 3/3` = 20 cells of the column's 21, so it still fits -- by one cell. The
            // tempting "fix" was to pad the subject to `S05/15`, which is what a 21-cell line invites; the honest
            // answer is that the line already fits and the padding only spends a cell to feel safer. What did get
            // fixed was the GATE: `DeskReadTests` measured one hand-picked five-person row, so it could not have
            // caught a fifteen-person one either way. It now walks every (day, applicant, hired) state.
            return "D" + Ratio(m.Day, m.DayCount) + " S" + Ratio(m.Subject, m.SubjectCount) + " " + HireLine(m);
        }

        /// <summary>
        /// ROW TWO: the person and the trust score, the two things a shift is actually about -- FIT to the column
        /// (v130.25, UI pass). The longest name in the roster is not this build's problem to hope about: the line
        /// is cut at <see cref="ReadCols"/> with the screen's own `~`, the same marker every other fitted label in
        /// this game uses, so a long surname shortens the name instead of running under the LETTER plate.
        /// </summary>
        public static string PersonLine(HudModel m)
        {
            if (m == null) return "";
            // THE SCORE IS THE PART THAT MAY NOT BE CUT: a name that does not fit is shortened (`WOLFGANG AMADEUS
            // MOZART-OKONKWO` -> `WOLFGANG AMADEUS~`), because the trust score is the number the whole shift is
            // played against and the surname is the part the player already knows. The first draft cut the tail
            // and the gate caught it: the line came back `WOLFGANG AMADEUS MOZART~`, with no score at all.
            string tail = "  T" + m.Trust.ToString();
            string name = string.IsNullOrEmpty(m.Name) ? "APPLICANT" : m.Name;
            int room = ReadCols - tail.Length;
            if (room < 4) return Fit(name, ReadCols);              // absurd column: say the name, lose the score
            return Fit(name, room) + tail;
        }

        /// <summary>
        /// THE LAST ROW OF THE COLUMN WHEN THE RUN IS AT ITS HIRE LIMIT (v130.25). The player's complaint was
        /// that a run ended without warning; the count alone (`HIRED 3/3`) is a number, and a number is not a
        /// warning. This is the sentence, on the row under the count, in the alarm's own colour -- and it is
        /// only on screen in the one state it describes.
        /// </summary>
        // ---- "NEXT HIRE ENDS IT" IS NO LONGER TRUE, SO THE SENTENCE IS GONE (v130.47).
        //
        // It said the RUN ends at the next hire, which was the rule until the player changed it: three per DAY,
        // not three per run. A sentence that threatens an ending the game no longer produces is worse than no
        // sentence -- it teaches the player to hoard hires, which is the opposite of the choice the limit is
        // there to create. The replacement says what the number above it now means, and it fits the same
        // 21-cell column as `DayHireLine`: measured 20 cells, 100 px, against a 105 px column.
        public const string LimitLine = "3 HIRES MAX PER DAY";
        /// <summary>
        /// Where that sentence goes (v130.25). NOT under the column: the row under `ReadY2` is the LETTER plate's
        /// own top edge at y 26, which is the exact collision this round exists to remove -- so the warning is
        /// drawn across the quiet strip above the monitor, left of the security board. Measured: 17 cells = 85
        /// px from x 150 to x 235, which is 137 px clear of the board at x 372 and 35 px clear of the band, and
        /// it is inside the column's own 21 cells so the reading budget and this sentence share one number.
        /// </summary>
        public const int LimitX = 150, LimitY = 8;

        /// <summary>
        /// WHAT OPENS THE CONTAIN PAD, SAID ON THE DESK (v130.70).
        ///
        /// He reported: *"contain is unclickable even if I have read the letter and check alerts"*. The rule is
        /// right and deliberate -- you cannot claim somebody is a machine you have not looked at -- but it had
        /// never been SAID anywhere. Reading the paperwork is not looking at the person: the letter, the ALERTS
        /// panel and the INBOX all seal nothing. What opens the pad is the evidence tools (reference, background)
        /// or any hotspot on the applicant -- the hairline, the ear, the hands, the badge, the cast shadow, the jaw,
        /// or the eyes.
        ///
        /// It is printed ONLY while the pad is dead, which is the moment it is needed and the only moment it can be
        /// true. MEASURED: 29 cells = 145 px from x150, so its right edge is x295 -- clear of the security board at
        /// x372 by 77 px, and its row (y18) is the one under the hire warning's (y8), both inside the quiet strip
        /// above the monitor. The gate measures the string; this comment is not what makes it true.
        /// </summary>
        public const string ContainLockedLine = "EYES OR HANDS: CONTAIN LOCKED";
        /// <summary>Where that sentence goes: the same quiet strip as the hire warning, one row down.</summary>
        public const int ContainHintX = 150, ContainHintY = 18;

        /// <summary>Is the container sentence owed right now? Dead pad, nobody stamped yet, nothing owning the frame.</summary>
        public static bool SaysWhyContainIsLocked(HudModel m)
        {
            if (m == null) return false;
            if (m.EvidenceOpen) return false;                       // the pad is live: nothing to explain
            if (m.StampedToday || m.ShowingDebrief || m.ShowingSummary || m.ShowingEnding) return false;
            if (m.IncidentOpen || m.LetterOpen || m.HelpVisible || m.InboxOpen) return false;  // a page owns the frame
            return true;
        }

        public static bool AtHireLimit(HudModel m)
        {
            if (m == null) return false;
            int limit = m.HireLimit > 0 ? m.HireLimit : 3;
            return m.Hired >= limit;
        }

        /// <summary>Cut a string to `cols` cells, marking the cut with the screen's own `~` (never mid-word noise).</summary>
        public static string Fit(string text, int cols)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (cols < 1 || text.Length <= cols) return text;
            return text.Substring(0, cols - 1) + "~";
        }

        /// <summary>The column in cells, as a property for the callers that want it as a number (v130.25).</summary>
        public static int Columns { get { return ReadCols; } }



        public static string NameLine(HudModel m)
        {
            return (string.IsNullOrEmpty(m.Name) ? "APPLICANT" : m.Name) + " / " +
                   (string.IsNullOrEmpty(m.Role) ? "OPEN ROLE" : m.Role);
        }

        // ---- INK. The palette's own keys, by name, resolved by the view against palette.json. Kept as names
        // here so Core never holds a Color.
        /// <summary>
        /// An object's FILL by state. Idle is the object's own colour, not void: the first draft painted idle
        /// plates void, and the render showed two black holes where the stamp pads should be -- a pad whose
        /// colour only appears once you are already on it is a pad nobody presses. Hover lifts one step,
        /// Armed lifts two (so a held or keyboard-selected object is unmistakable), Disabled drops to void.
        /// </summary>
        public static string FillKey(HudId id, HudState s)
        {
            switch (s)
            {
                // v130.25 (UI pass): a disabled pad was `void` fill with `steel_0` ink -- luma 0.019 on 0.064, a
                // 0.04 gap. "Grey means dead" is the rule, and dead does not mean UNREADABLE: the player's own
                // screenshot has CONTAIN as a black word on a black desk, and a control he cannot read is
                // indistinguishable from a control that is not there. Disabled is now its own quiet pair,
                // steel_0 fill under steel_3 ink (0.06 under 0.28, a 0.22 gap): clearly dimmer than any live
                // pad, clearly legible, and the gate below measures it rather than taking my word for it.
                case HudState.Disabled: return "steel_0";
                case HudState.Armed: return ArmedFillKey(id);
                case HudState.Hover: return HoverFillKey(id);
                default: return FillKey(id);
            }
        }

        public static string HoverFillKey(HudId id)
        {
            switch (id)
            {
                case HudId.Approve: return "cyan_2";
                // v130.25 (UI pass): the NO pad's idle was amber_3, which was ALSO its hover step -- pointing at
                // REJECT changed nothing at all. Its idle cannot go darker (its ink is `void`, and amber_2's 0.23
                // leaves a 0.21 gap where a 5x7 font needs 0.30 -- the InkKey gate caught that draft), so the
                // HOVER is the step that moves: 0.37 idle -> 0.55 hover -> 0.64 chosen.
                case HudId.Reject: return "amber_4";
                // v130.16: CONTAIN is the SIGNAL colour, not a third cyan or a second amber. It is the only
                // verdict that needs evidence, so it is the only pad in the alarm's own ramp.
                case HudId.Contain: return "synthdim";
                // v130.17: the ALARM is `warn`, the palette's amber-4 alarm step (luma 0.83). It is the only
                // object on the desk that is itself an alarm, so it is the only one allowed warn.
                case HudId.Incident: return "warn";
                // v130.25 (UI pass): the night's rows had the same fill hovered, armed AND resting (steel_2), so
                // the only gesture they answered was the one that committed. Rest 0.21 -> hover 0.28 -> held 0.32.
                case HudId.Answer1:
                case HudId.Answer2:
                case HudId.Answer3: return "steel_3";
                case HudId.Hint: return "steel_3";
                case HudId.Continue: return "cyan_3";     // hover: 0.80, one step over its idle cyan_2 (v130.25)
                case HudId.StepOut: return "amber_4";
                case HudId.Letter: return "steel_2";
                // v130.25 (UI pass): HOVER MUST LIFT, NOT SINK. These three fell through to `paper_0` (luma 0.108),
                // which is DARKER than the plates' idle steel_2 (0.204) -- so hovering ALERTS, HELP or a flag tab
                // made it go dim, the exact opposite of what a hover is for, and on the player's screenshot the
                // corner looked dead until you were on it. One step UP from idle for each, and the default is the
                // step above the plates' own idle rather than a paper dark.
                case HudId.Alerts: return "amber_2";
                case HudId.Help: return "steel_3";
                default: return "steel_3";
            }
        }

        /// <summary>
        /// The fill of a pad that has been chosen (keyboard-armed). v130.4, BUG-040: the default here was
        /// `white`, and InkKey returns `white` for an armed pad -- so every armed pad that is not Approve,
        /// Reject or Continue printed WHITE ON WHITE. It was invisible on a keyboard and it is invisible on a
        /// screenshot, which is how it survived: the mouse never lands there. Armed is not "the brightest
        /// thing", it is "the same pad, chosen", so it keeps its ramp and gains one step.
        /// </summary>
        public static string ArmedFillKey(HudId id)
        {
            switch (id)
            {
                case HudId.Approve: return "cyan_3";
                // v130.25 (UI pass): chosen must be brighter than hovered, and the amber ramp's next step is the
                // alarm's own `warn` -- which stays the alarm's. `orange` (0.64) is the warm ramp's hot step and
                // has no other meaning on this desk, so a chosen NO pad lands there.
                case HudId.Reject: return "orange";
                // v130.4: cyan_4 does not exist -- the cyan ramp is four steps, 0..3. A key the palette has
                // never had paints MAGENTA and logs a warning per frame, which is exactly what the player saw
                // on the Continue pad. Every key written here must exist in art/kit/palette.json; CoreTests
                // now asserts that for all three fill tables, so the next one cannot be invented silently.
                // v130.25: chosen must outrank its hovered cyan_3 (0.83), and the cyan ramp ends there -- so a
                // chosen CONTINUE goes to the palette's top step. It is a bright pad with void ink in every state
                // (see InkKey), so white is the one step that is unmistakably "this is the one".
                case HudId.Continue: return "white";
                case HudId.StepOut: return "white";
                // v130.16: CONTAIN, chosen. 'signal' is the alarm's bright step (luma 0.698, against void
                // ink at 0.019 -- a 0.68 gap), so a pad that has been picked is the brightest thing on the
                // rack without ever becoming a third cyan.
                case HudId.Contain: return "signal";
                case HudId.Incident: return "warn";
                // v130.25 (BUG-105): the night's rows had the SAME fill hovered and armed (steel_2, 0.20), so
                // holding a row looked exactly like pointing at it -- the one gesture the player asked to see
                // on the loudest screen in the game. Armed is now paper_2 (0.32, a 0.62 gap to its white ink)
                // and the held row is drawn inset on top of that, so hover, hold and rest are three looks.
                case HudId.Answer1:
                case HudId.Answer2:
                case HudId.Answer3: return "paper_2";
                case HudId.Hint: return "paper_2";
                case HudId.Letter: return "steel_2";
                // v130.25 (UI pass): the ALERTS plaque's armed step was amber_2 -- DARKER than its own hover, so
                // holding it made it go quiet. Chosen is one step up from hovered, always: amber_3 (0.37) over
                // amber_2 (0.23), and the held plate is then drawn inset on top of that.
                case HudId.Alerts: return "amber_3";
                case HudId.Help: return "steel_3";
                default: return "amber_3";     // the flag tabs: their own warm ramp, one step up
            }
        }

        public static string FillKey(HudId id)
        {
            switch (id)
            {
                case HudId.Approve: return "cyan_1";     // the pad that says yes is the cold bright one
                // v130.4: amber_2 is luma 0.23 -- the label on it was measured at a 0.21 gap, and a 5x7 font
                // needs 0.30. The pad that says no is one step brighter (amber_3, 0.36) so its ink clears the
                // bar; still warm, still never red-on-red, and still the quieter of the two pads.
                case HudId.Reject: return "amber_3";      // the NO pad is already dark-inked; see InkKey
                case HudId.Continue: return "cyan_2";     // the same ladder as its hover/armed steps (v130.25)
                case HudId.StepOut: return "amber_3";
                // v130.16: the CONTAIN pad's body is the PALETTE'S OWN violet (synth / synthdim). It is the
                // only pad that is neither cyan (yes) nor amber (no) -- and it is the game's synthetic colour,
                // which is exactly right for a pad that says "this one is a machine". Measured: synth luma
                // 0.447 vs white ink 0.941 = a 0.49 gap, and synthdim 0.662 vs white = 0.28 -- under the bar,
                // so the hover step uses the darker of the two and the idle step the darker still.
                case HudId.Contain: return "synth";
                case HudId.Incident: return "amber_4";
                case HudId.Letter: return "steel_1";
                default: return "steel_2";               // the plaques: a lit edge, dark body
            }
        }

        /// <summary>
        /// Ink by state. A BRIGHT fill needs DARK ink and a dark fill needs bright ink, or the label
        /// disappears -- which is the failure that took the menu's selected row two rounds to shake.
        /// </summary>
        public static string InkKey(HudId id, HudState s)
        {
            if (s == HudState.Disabled) return "muted";
            // v130.4, BUG-040 -- "Texts are hardly visible", measured rather than argued.
            //   The label on a bright pad used to be `void` when idle and `white` when hovered/armed. On the
            //   HOVERED/ARMED fill (cyan_3, luma 0.74) white is a 0.20 gap and void is 0.72; on a plain pad
            //   (steel_1, 0.13) void is nearly the fill and white is 0.81. So the rule is not "bright pads get
            //   dark ink" -- it is "ink goes the opposite way from the fill", and the three big pads are the
            //   only objects whose fill is bright enough to need dark ink in EVERY state.
            // v130.16: CONTAIN is on this list too. Its fills are synth 0.447 (white clears it at 0.49) and
            // signal 0.698 (white manages only 0.24 -- under the bar), and ink must go the opposite way from
            // the fill, not "bright pads get dark ink": see the note below.
            bool bright = id == HudId.Approve || id == HudId.Reject || id == HudId.Continue ||
                          id == HudId.StepOut || id == HudId.Contain || id == HudId.Incident;
            return bright ? "void" : "white";
        }

        public static string EdgeKey(HudId id, HudState s)
        {
            if (s == HudState.Disabled) return "steel_1";
            if (s == HudState.Hover || s == HudState.Armed) return "white";
            return "steel_2";
        }

        /// <summary>
        /// IS THIS PLATE DRAWN AS HELD? (v130.25, BUG-105.) HOVER and ARMED have to be different at a glance, not
        /// by a luma step: Approve's hover is cyan_2 (0.65) and its armed is cyan_3 (0.80), which is two very
        /// light cyans side by side, and the render showed the difference -- it did not show it from across a
        /// room. The held plate is therefore drawn INSET (the body pulls in a pixel, the fill stays the armed
        /// fill): the pad visibly goes down under the finger, which is the animation the player asked for, and
        /// it reads as depth rather than as one more shade of the same colour.
        /// A KEYBOARD-armed pad is not held -- it is chosen -- so it keeps the flush, bright look.
        /// </summary>
        public static bool DrawnHeld(HudId id, HudState s, HudModel m)
        {
            if (m == null || s != HudState.Armed) return false;
            return m.Pressed.HasValue && m.Pressed.Value == id;
        }

        /// <summary>A flag tab's ink: ticked or not. Ticked is the ARMED fill, so a set flag is visible.</summary>
        public static string FlagFillKey(bool flagged, HudState s)
        {
            // ---- MEASURED, THE SAME WAY AS InkKey (v130.31, BUG-126): `steel_3` on `steel_0` is a 2.10 ratio, and
            // the words on it are the only thing that tells the player WHY a control is grey. `muted` is 4.48. A
            // dead control keeps the dimmest FILL in the game; it no longer keeps the dimmest words.
            if (s == HudState.Disabled) return "steel_0";      // v130.25: same quiet pair as a dead pad
            if (flagged) return "amber_2";
            return s == HudState.Idle ? "steel_1" : "paper_1";
            // (a flag tab's idle ink below is paper_2 on steel_1 -- 0.72 vs 0.22 value, which measures fine;
            //  it is only the two bright PADS that were ink-on-same-value, because their fill is a mid step.)
        }

        public static string FlagInkKey(bool flagged, HudState s)
        {
            if (s == HudState.Disabled) return "muted";
            // a TICKED flag is amber_2 fill (0.23): void ink on it is a 0.21 gap, i.e. the tick was invisible
            // exactly when it mattered. The tick is white on amber, 0.71.
            return "white";
        }
    }
}
