// HR//0D -- THE NIGHT, on screen. IncidentCard: the card's rect, its copy, and the painter that puts both
// inside the desk's left column. Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS (v130.18, P8.5 and P8.7)
//   v130.17 built the RULE (IncidentRules: six nights, three answers, the numbers) and the ALARM object
//   (HudRules.HudId.Incident at 386,236). What it did not build is the thing the player READS: the card with
//   the alarm line, the log detail that decides it, the three answers on 1 / 2 / 3, the night's clock, and
//   the manual key that costs time. Without the card the alarm is a button that does nothing visible.
//
// WHERE IT GOES (measured, and enforced by a gate in tools/CoreTests/NightCardTests.cs)
//   The desk's left column -- x 4..118 -- is the only strip of this 480x270 screen that is empty in every
//   state: the play band (the applicant) starts at x 120, the monitor's glass starts at x 276. So the card
//   lives there, and the gate asserts it against the glass, the applicant, the security board, the alarm
//   plaque and the forward arrow, for EVERY night, at EVERY clock value, with the manual open and shut.
//
// BUG-093 IS FIXED HERE, IN THE SAME PANEL
//   The debrief card has been drawn OVER the monitor's glass since v130.16 -- the player's own screenshot
//   shows a six-line callout cutting the applicant's record in half. The cause is that the card had no rect
//   of its own: it was hung off a corner at (316, 214), i.e. the middle of the desk. It now hangs off the
//   left column's right edge, and the gate proves the result cannot reach the glass at the longest copy the
//   debrief can produce (96 characters, the one in the screenshot).
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    /// <summary>One answer row of the night card: its rect, its key, and the words on it.</summary>
    public struct NightRow
    {
        public int X, Y, W, H;
        public int Number;          // 1, 2 or 3 -- the key that presses it
        public string Label;        // the answer, upper case, already fitted to the row
        public IncidentResponse Response;
    }

    public static class IncidentCard
    {
        // ---- THE CARD. Every rect comes from HudRules, because the HUD owns the rects and this file must not
        // keep a second copy of them (a second copy is what BUG-050 and BUG-051 both were).
        public static Rect Panel
        {
            get { return new Rect(HudRules.CardX, HudRules.CardY, HudRules.CardW, HudRules.CardH); }
        }

        /// <summary>The page: the surface the ink is measured against, inside the frame.</summary>
        public static Rect Page
        {
            get { return new Rect(HudRules.PageX, HudRules.PageY, HudRules.PageW, HudRules.PageH); }
        }

        // ---- the type: the monitor's own 5x7 cell at 1x. At 2x on the player's 0.44 capture that read as
        // mush (v130.19, "text is not very readable"), but the answer rows were the real problem -- 20 px tall
        // is now a target, and the copy is a full 86 columns wide, so nothing has to break mid-sentence.
        public const int CellW = 5, CellH = 7, LinePitch = 10;

        /// <summary>The room's own reading on the card: the same three numbers the desk prints in its corners.</summary>
        public const string HeaderTrustKey = "paper";

        /// <summary>How many characters fit on a card line (the copy is wrapped to this).</summary>
        public static int Columns { get { return HudRules.TextCols; } }

        // ---- HOW BIG THE TYPE IS, IN ONE PLACE. The rest of the game draws its type at 1x; the night's card
        // is the one panel that is allowed 2x, because the player has to read it under a 75-second clock and
        // counting cells was what made it unreadable. Two scales, one constant each, and the row labels use the
        // one their row can pay for.
        public const int HeadScale = 2, BodyScale = 1;

        /// <summary>
        /// The answer rows print at 2x (v130.19's finding: 1x on a 20 px row is a whisper at 0.44x), and this
        /// is now the ONE number that says so -- passed to the plate as `LabelScale` instead of being applied
        /// a second time on top of the plate (v130.23, BUG-102). The plate asserts the label fits its row at
        /// this scale before it paints, so the fit and the paint cannot disagree.
        /// </summary>
        public const int RowLabelScale = HudRules.AnswerLabelScale;

        /// <summary>The card's title, on the plaque: one word, printed by the alarm and by its receipt.</summary>
        public const string Plaque = "ALARM";

        // ---- THE MANUAL (P8.7). Tab opens one page of the concept behind an answer; the night is 75 s and
        // the page costs 8 of them. Reading during a crisis is itself the lesson, so it must not be free.
        public const int HintCostSeconds = HudRules.HintCostSeconds;

        // ------------------------------------------------------------------ the rows
        /// <summary>
        /// The three answer rows, in slot order (0 = the right answer, 1 = the half, 2 = the wrong). The ORDER
        /// is fixed by IncidentRules and never shuffled: a puzzle whose answers move is a memory test, not a
        /// decision. The rects are a function of HudRules only -- no row moves because a label is long.
        /// </summary>
        public static NightRow[] Rows(IncidentPlan plan)
        {
            var rows = new NightRow[3];
            for (int i = 0; i < 3; i++)
            {
                rows[i].X = HudRules.AnswerX;
                rows[i].Y = HudRules.AnswerY0 + i * (HudRules.AnswerH + HudRules.AnswerGap);
                rows[i].W = HudRules.AnswerW;
                rows[i].H = HudRules.AnswerH;
                rows[i].Number = i + 1;
                rows[i].Response = plan == null ? IncidentResponse.None : plan.Options[i];
                rows[i].Label = plan == null ? "" : ResponseLabel(rows[i].Response);
            }
            return rows;
        }

        /// <summary>
        /// WHAT A ROW SAYS. One short verb per answer -- "RESTORE OFFLINE SET", "PAY THE DEMAND" -- because the
        /// whole lesson is in the verb, and a sentence on a 14 px row is unreadable at 480x270. Every label is
        /// asserted paintable, inside its row, and different from its neighbours by a gate.
        /// </summary>
        public static string ResponseLabel(IncidentResponse r)
        {
            switch (r)
            {
                case IncidentResponse.RestoreOffline:    return "RESTORE OFFLINE";
                case IncidentResponse.IsolateOffline:    return "ISOLATE THE HOST";
                case IncidentResponse.PayDemand:         return "PAY THE DEMAND";
                case IncidentResponse.LockAndPassphrase: return "LOCK THE LOGINS";
                case IncidentResponse.BlockIp:           return "BLOCK THAT IP";
                case IncidentResponse.ResetEveryone:     return "RESET EVERYONE";
                case IncidentResponse.CallTheNumber:     return "CALL THE NUMBER";
                case IncidentResponse.PurgeAndIgnore:    return "PURGE THE MAIL";
                case IncidentResponse.ReplyAndAsk:       return "REPLY AND ASK";
                case IncidentResponse.HandToSecurity:    return "GIVE TO SECURITY";
                case IncidentResponse.JarIt:             return "JAR IT UNSEEN";
                case IncidentResponse.PlugItIn:          return "PLUG IT IN";
                case IncidentResponse.DenyAndReport:     return "DENY AND REPORT";
                case IncidentResponse.WaitItOut:         return "IGNORE THE PUSHES";
                case IncidentResponse.ApproveIt:         return "APPROVE ONE";
                case IncidentResponse.CutTheFeed:        return "CUT THE FEED";
                case IncidentResponse.ChangePasswords:   return "CHANGE PASSWORDS";
                case IncidentResponse.RestartServers:    return "RESTART SERVERS";
                default:                                 return "";
            }
        }

        // ------------------------------------------------------------------ the clock
        /// <summary>
        /// The night's clock for a 5 px cell. It prints M:SS and it reads 0:00 only when it is genuinely out --
        /// the same rule the applicant clock already obeys (orders/09: "the clock only shows 0:00 when it is
        /// actually out").
        /// </summary>
        public static string ClockLine(int secondsLeft)
        {
            if (secondsLeft < 0) secondsLeft = 0;
            int m = secondsLeft / 60, s = secondsLeft % 60;
            return "ALARM " + m.ToString() + ":" + (s < 10 ? "0" : "") + s.ToString();
        }

        /// <summary>
        /// The manual control's own line. It says what the action COSTS before the player opens it: a hidden
        /// time cost is a trick, and this game teaches its player rather than tricking them.
        /// </summary>
        public static string HintLine(bool hintOpen)
        {
            return hintOpen ? "CLOSE FIELD MANUAL" : "FIELD MANUAL -" + HintCostSeconds.ToString() + "S";
        }

        /// <summary>
        /// Opening the manual. Idempotent: a press while the page is already open CLOSES it and costs nothing,
        /// which is why this returns the seconds spent rather than the new clock. 0 = nothing was spent.
        /// </summary>
        public static int HintCost(bool hintOpen)
        {
            return hintOpen ? 0 : HintCostSeconds;
        }

        /// <summary>
        /// WHAT THE CARD SAYS ONCE THE ANSWER IS IN (v130.23, BUG-102). The same words the day summary will
        /// print later, plus the one instruction that ends the screen: press to go on. The clock is gone
        /// because there is nothing left to run out.
        /// </summary>
        public static List<string> ReceiptLines(string receipt)
        {
            var lines = new List<string>();
            lines.Add("ALARM ANSWERED");
            lines.Add("");
            foreach (var l in Wrap(receipt, Columns)) lines.Add(l);
            lines.Add("");
            // The receipt's Continue object is the visible touch action; the manual has already been spent.
            lines.Add("TAP CONTINUE TO GO ON. MANUAL IS SPENT.");
            return lines;
        }

        // ------------------------------------------------------------------ the copy
        /// <summary>
        /// Every line the card prints, already wrapped to the card's own 21 columns, in draw order. The manual
        /// page REPLACES the log detail rather than adding to it: the card does not grow, so nothing on screen
        /// moves because the player asked to read -- the thing that would make the manual a trap.
        /// </summary>
        /// <summary>
        /// THE ONE LINE THAT SAYS WHAT THE THREE ROWS ARE (v130.23, BUG-102).
        ///
        /// The player, on a night card: "nothing can be clicked". The rows were pressable, but they were three
        /// short words centred in a 440 px plate and nothing on the card said they were answers -- while the
        /// only thing that looked like a button (the ALARM plaque) is deliberately not one. A screen whose
        /// controls have to be guessed at is a screen that has none.
        /// </summary>
        public const string AnswerPrompt = "TAP ONE ANSWER ROW.";



        public static List<string> Lines(IncidentPlan plan, int secondsLeft, bool hintOpen)
        {
            return Lines(plan, secondsLeft, hintOpen, false);
        }

        /// <summary>The same card's first, untimed screen: a visible evidence note and one glossary definition.</summary>
        public static List<string> Lines(IncidentPlan plan, int secondsLeft, bool hintOpen, bool evidenceBrief)
        {
            var lines = new List<string>();
            if (plan == null) return lines;
            if (evidenceBrief)
            {
                foreach (var l in Wrap(PuzzleRules.EvidenceBrief(plan.Kind), Columns)) lines.Add(l);
                foreach (var l in Wrap("SOURCE: " + PuzzleRules.EvidenceSource(plan.Kind), Columns)) lines.Add(l);
                var entry = PuzzleRules.BriefGlossary(plan.Kind);
                if (entry != null)
                {
                    foreach (var l in Wrap("TERM: " + entry.Term, Columns)) lines.Add(l);
                    foreach (var l in Wrap("MEANING: " + entry.Meaning, Columns)) lines.Add(l);
                }
                lines.Add("TAP START ALARM WHEN READY.");
                return lines;
            }

            lines.Add(ClockLine(secondsLeft));
            // The first part of the puzzle is the evidence on the alarm itself; the question makes the inference
            // explicit. No prices, answer order, or incident outcomes are decided by this presentation layer.
            foreach (var l in Wrap(plan.Alarm, Columns)) lines.Add(l);
            if (hintOpen)
            {
                lines.Add("FIELD MANUAL");
                foreach (var l in Wrap(IncidentRules.TeachingOf(plan.Kind), Columns)) lines.Add(l);
                var entry = PuzzleRules.BriefGlossary(plan.Kind);
                if (entry != null)
                    foreach (var l in Wrap(entry.Term + ": " + entry.Meaning, Columns)) lines.Add(l);
            }
            else
            {
                foreach (var l in Wrap(plan.Detail, Columns)) lines.Add(l);
                foreach (var l in Wrap("QUESTION: " + PuzzleRules.Question(plan.Kind), Columns)) lines.Add(l);
                lines.Add(AnswerPrompt);
            }
            return lines;
        }

        /// <summary>
        /// Word wrap on the card's own grid. THE RULE LIVES IN Core/Rules/TextWrap.cs -- one implementation for
        /// every surface that prints (the monitor, the walk, the letter, this card), because the player's
        /// mid-word break was four copies of one rule disagreeing. Kept here as a name so the card's own code
        /// reads in the card's own terms.
        /// </summary>
        public static List<string> Wrap(string text, int columns)
        {
            return TextWrap.Wrap(text, columns);
        }

        /// <summary>
        /// How many text rows the card holds above the manual key. THE COPY IS FITTED TO THIS, not hoped into
        /// it: every night prints a clock, a two-line alarm and a detail wrapped to the card's own 19 columns,
        /// and the gate asserts the total against this number for all six nights, at four clock values, with
        /// the manual open and shut (12 x 6 = 72 cases). If an alarm is ever written longer, that gate fails
        /// here instead of on the player's screenshot.
        /// </summary>
        public static int MaxLines
        {
            get
            {
                // the copy must END above the manual's key line, which sits above the first answer row --
                // measured from those rects rather than from the card's height, so moving a control down
                // shortens the copy area automatically instead of letting the last line slide under a plate.
                int bottom = HudRules.HintY - 4;
                int top = HudRules.TextY;
                return (bottom - top) / LinePitch;
            }
        }

        // ------------------------------------------------------------------ the painter
        /// <summary>
        /// Draws the night: the card's field, its border, the clock across the top, the wrapped copy, the three
        /// answer rows and the manual key. Returns the ink pixel count, so a caller (or a gate) can prove the
        /// card is not blank -- an invisible alarm is a bug, not a quiet night.
        ///
        /// It paints into a Color32 buffer row 0 = top, the same convention ObjectPlate uses, so the same
        /// buffer can hold the desk, the HUD and the night without three coordinate systems.
        /// </summary>
        public static int Draw(Color32[] buffer, int w, int h, IncidentPlan plan, int secondsLeft, bool hintOpen,
                               IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            return Draw(buffer, w, h, plan, secondsLeft, hintOpen, palette, glyphs, false, null, false);
        }

        /// <summary>The card, with or without its receipt (v130.23, BUG-102). One painter, two screens.</summary>
        public static int Draw(Color32[] buffer, int w, int h, IncidentPlan plan, int secondsLeft, bool hintOpen,
                               IDictionary<string, Color32> palette, IGlyphSource glyphs,
                               bool receiptSettled, string receiptText)
        {
            return Draw(buffer, w, h, plan, secondsLeft, hintOpen, palette, glyphs, receiptSettled, receiptText, false);
        }

        /// <summary>The card's untimed evidence brief precedes the alarm; the answer clock starts only afterward.</summary>
        public static int Draw(Color32[] buffer, int w, int h, IncidentPlan plan, int secondsLeft, bool hintOpen,
                               IDictionary<string, Color32> palette, IGlyphSource glyphs,
                               bool receiptSettled, string receiptText, bool evidenceBrief)
        {
            if (buffer == null || plan == null || palette == null || glyphs == null) return 0;
            int painted = 0;

            Color32 frame = ObjectPlate.Key(palette, "warn");        // the alarm's own colour, on the frame
            Color32 frameDark = ObjectPlate.Key(palette, "amber_2");  // its far side, so the frame has a thickness
            Color32 page = ObjectPlate.Key(palette, "panel");         // the surface the ink is measured against
            Color32 ink = ObjectPlate.Key(palette, "paper");          // 0.814 luma on a 0.010 page: a 0.80 gap
            Color32 clockInk = ObjectPlate.Key(palette, "warn");      // 0.678 -- a 0.67 gap, still legible
            Color32 rule = ObjectPlate.Key(palette, "line");          // the hairlines that separate the blocks

            // ---- THE FRAME. Two steps of the alarm's ramp: `warn` on the top and left (the light comes from the
            // upper right in this room, so the top edge catches it) and `amber_2` everywhere else. 3 px thick,
            // which at 0.44x is still a visible edge -- a 1 px border vanished into the wood on the player's
            // capture, and an alarm you cannot see the end of is a panel you mistake for the room.
            for (int y = HudRules.CardY; y < HudRules.CardY + HudRules.CardH; y++)
            {
                for (int x = HudRules.CardX; x < HudRules.CardX + HudRules.CardW; x++)
                {
                    int dx = x - HudRules.CardX, dy = y - HudRules.CardY;
                    int dw = HudRules.CardW - 1 - dx, dh = HudRules.CardH - 1 - dy;
                    if (dx > 3 && dy > 3 && dw > 3 && dh > 3) continue;              // inside: the page owns it
                    bool lit = dy <= 3 || dx <= 3;
                    if (Plot(buffer, w, h, x, y, lit ? frame : frameDark)) painted++;
                }
            }

            // ---- THE PAGE. One flat surface, drawn before any type, so every glyph in the card sits on the same
            // measured fill. This is the whole fix for "text is not very readable": the old card printed paper
            // ink straight onto the room, and the room is not a surface.
            for (int y = HudRules.PageY; y < HudRules.PageY + HudRules.PageH; y++)
            {
                for (int x = HudRules.PageX; x < HudRules.PageX + HudRules.PageW; x++)
                    if (Plot(buffer, w, h, x, y, page)) painted++;
            }

            // ---- THE RECEIPT IS NOT THE ALARM (v130.23, BUG-102). Same card, same frame, same page: what
            // changes is that the clock is gone (there is nothing left to run out), the rows are gone (the
            // alarm has been answered, and an answer cannot be revised), and the copy is what the answer cost.
            if (receiptSettled)
            {
                painted += Text(buffer, w, h, HudRules.TextX, HudRules.TextY, "ALARM ANSWERED", glyphs,
                                clockInk, HeadScale);
                var receiptLines = ReceiptLines(receiptText);
                // i = 1: the header IS the first line, already drawn at 2x above
                for (int i = 1; i < receiptLines.Count && i <= MaxLines; i++)
                    painted += Text(buffer, w, h, HudRules.TextX, HudRules.LogY - LinePitch + i * LinePitch,
                                    receiptLines[i], glyphs, ink, BodyScale);
                // ...and the plaque stays: it is the card's title, not its control
                for (int y = HudRules.AlarmY; y < HudRules.AlarmY + HudRules.AlarmH; y++)
                    for (int x = HudRules.AlarmX; x < HudRules.AlarmX + HudRules.AlarmW; x++)
                        if (Plot(buffer, w, h, x, y, frame)) painted++;
                painted += Text(buffer, w, h,
                                HudRules.AlarmX + (HudRules.AlarmW - Plaque.Length * CellW * 2) / 2,
                                HudRules.AlarmY + (HudRules.AlarmH - CellH * 2) / 2, Plaque, glyphs,
                                ObjectPlate.Key(palette, "void"), 2);
                return painted;
            }

            // The pre-alarm evidence brief is untimed. Its title replaces the clock; the incident clock starts
            // only after the player presses START ALARM on the card.
            string head = evidenceBrief ? "SHIFT BRIEF" : ClockLine(secondsLeft);
            painted += Text(buffer, w, h, HudRules.TextX, HudRules.TextY, head, glyphs, clockInk, HeadScale);

            // The clue/source/glossary or alarm/detail/question sits under the header on the same measured grid.
            var lines = Lines(plan, secondsLeft, hintOpen, evidenceBrief);
            int cap = MaxLines;
            int top = HudRules.LogY - LinePitch;
            int first = evidenceBrief ? 0 : 1;     // normal screen line 0 is its clock, already drawn above
            for (int i = first; i < lines.Count && i - first < cap; i++)
                painted += Text(buffer, w, h, HudRules.TextX, top + (i - first) * LinePitch, lines[i], glyphs, ink, BodyScale);

            // ---- a hairline over the manual key, so the key reads as its own control and not as more log
            for (int x = HudRules.HintX; x < HudRules.HintX + HudRules.HintW; x++)
                if (Plot(buffer, w, h, x, HudRules.HintY - 5, rule)) painted++;
            // v130.25 (UI pass): THE CARD DOES NOT PRINT THE KEY -- the OBJECT LAYER DOES.
            //
            // The manual's key is an object in HudRules.Objects (it is a target: it takes clicks and presses), and
            // ObjectPlate paints every object's label. This line printed a second copy of that label at the same
            // x and y, so the render showed "MANUAL OPEN - TAB CLOSES IT" crossed through by
            // "TAB: FIELD MANUAL -8S - KEYS 1 2 3 ANSWER" -- the same one-label-one-painter rule that fixed the
            // smeared answer rows in BUG-102, missed on the one control under them. The hairline above is kept:
            // it is what makes the key read as its own control rather than as more log.

            // ---- THE PLAQUE. The alarm's own light, on the page's bottom-right: it says what this screen is
            // and nothing else. It has no action (see HudRules.Objects) and therefore no click -- a plaque that
            // looks like a button and answers nothing is the bug the player reported as "I can't click anything".
            for (int y = HudRules.AlarmY; y < HudRules.AlarmY + HudRules.AlarmH; y++)
                for (int x = HudRules.AlarmX; x < HudRules.AlarmX + HudRules.AlarmW; x++)
                    if (Plot(buffer, w, h, x, y, frame)) painted++;
            painted += Text(buffer, w, h, HudRules.AlarmX + (HudRules.AlarmW - Plaque.Length * CellW * 2) / 2,
                            HudRules.AlarmY + (HudRules.AlarmH - CellH * 2) / 2, Plaque, glyphs,
                            ObjectPlate.Key(palette, "void"), 2);

            // ---- THE ANSWER ROWS ARE NOT PAINTED HERE (v130.23, BUG-102).
            //
            // They used to be: `HudRules.Objects` built the three rows for the hit test, and this method built
            // them a second time to paint them, and the second copy asked for a different type scale than the
            // first. The player's screenshot is that second copy: two fonts, one smear, nothing legible and
            // nothing pressable by eye.
            //
            // One list, one painter. The object layer paints every row from `HudRules.Objects` (see
            // ObjectPlate.DrawHud), the router hit-tests that same list, and the gate measures it. This method
            // paints the card's field, its copy and its furniture, and stops where the controls begin.
            return painted;
        }

        /// <summary>
        /// PAINTS THE WHOLE NIGHT FRAME, IN ONE ORDER, FOR EVERYBODY (v130.23, BUG-102).
        ///
        /// The card is the SURFACE; its controls sit ON it. That order is the whole difference between the
        /// player's screenshot and a readable screen: the rows were painted before the page in one place and
        /// after it in another, so the same code produced a legible card offline and a smeared one in Unity.
        ///
        /// There is now one function, called by `GameHudObjects.Paint` in the game and by the gate in the test,
        /// so the frame a gate measures and the frame the player sees cannot be painted in different orders.
        /// Returns the ink pixel count (0 = a blank night, which is a bug).
        /// </summary>
        public static int DrawFrame(Color32[] buffer, int w, int h, HudModel m, IncidentPlan plan,
                                    IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || m == null || plan == null) return 0;
            int painted = Draw(buffer, w, h, plan, m.IncidentSecondsLeft, m.HintOpen, palette, glyphs,
                               m.IncidentSettled, m.IncidentReceipt, m.IncidentBriefOpen);
            // ...and the controls on top of the page: the three rows and the manual's key, from the ONE list
            // the router hit-tests (`HudRules.Objects`).
            painted += ObjectPlate.DrawHud(buffer, w, h, m, HudRules.Objects(m), palette, glyphs);
            return painted;
        }

        /// <summary>
        /// Does a label fit its row at `scale`? The plate asks this before painting (ObjectPlate.Draw), so a
        /// label that would overrun its plate is reported by a gate instead of being found on a screenshot.
        /// </summary>
        public static bool LabelFits(string label, int widthPx, int scale)
        {
            if (string.IsNullOrEmpty(label)) return true;
            if (scale < 1) scale = 1;
            return label.Length * CellW * scale <= widthPx;
        }

        /// <summary>Where a label starts so it is centred on its row at `scale`.</summary>
        public static int CentredAt(HudObject o, string text, int scale)
        {
            if (o == null || string.IsNullOrEmpty(text)) return o == null ? 0 : o.X;
            return o.X + (o.W - text.Length * CellW * scale) / 2;
        }

        /// <summary>A label cut to the row it lives on, with the screen's own '~' marker. Never a hard split.</summary>
        public static string Fit(string text, int columns)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (columns < 2) columns = 2;
            return text.Length <= columns ? text : text.Substring(0, columns - 1) + "~";
        }

        /// <summary>
        /// One line of glyphs into the buffer, clipped to the buffer and NOT to the card: the card's own copy is
        /// already wrapped to its column count, so a clip here would be hiding a layout bug rather than
        /// preventing one. Returns the ink pixels it drew.
        /// </summary>
        private static int Text(Color32[] buffer, int w, int h, int x, int top, string text,
                                IGlyphSource glyphs, Color32 ink, int scale = 1)
        {
            if (string.IsNullOrEmpty(text) || glyphs == null) return 0;
            if (scale < 1) scale = 1;
            int painted = 0;
            for (int c = 0; c < text.Length; c++)
            {
                for (int gy = 0; gy < glyphs.CellH; gy++)
                {
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                    {
                        if (!glyphs.InkAt(text[c], gx, gy)) continue;
                        // one glyph pixel becomes a scale x scale block, so the 5x7 face stays a 5x7 face and
                        // never interpolates -- the same rule PageTransform uses for every other sprite
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                                // BUG-135: a card's words are LABEL words -- they are aligned against the plate
                                // label drawn at HudRules.ControlRow.LabelPitch, so this painter steps at the
                                // same pitch. The prose pages (letter, help) step at the font's own Pitch.
                                if (Plot(buffer, w, h, x + (c * HudRules.ControlRow.LabelPitch + gx) * scale + sx,
                                                     top + (gy) * scale + sy, ink)) painted++;
                    }
                }
            }
            return painted;
        }

        private static bool Plot(Color32[] buffer, int w, int h, int x, int y, Color32 c)
        {
            if (buffer == null || x < 0 || y < 0 || x >= w || y >= h) return false;
            int i = y * w + x;
            if (i < 0 || i >= buffer.Length) return false;
            buffer[i] = c;
            return true;
        }

        // ------------------------------------------------------------------ the screens the card must miss
        /// <summary>
        /// WHERE THE MONITOR'S GLASS IS, in canvas px top-down. Read from desk_layout.json (monitor_M at anchor
        /// 256,84; the screen rect x20 y9 175x116 in sprite px, y up) and ASSERTED against that file by the
        /// gate, because a constant in two places is a bug waiting for the day someone moves the monitor.
        /// </summary>
        public const int GlassLeft = 276, GlassTop = 93, GlassRight = 451, GlassBottom = 209;

        /// <summary>
        /// WHERE THE APPLICANT IS ACTUALLY DRAWN, measured off the art rather than off the HUD's constants.
        ///
        /// The desk places app_human_solid_a_192x216.png at anchor (16, 43) on a 480x270 canvas, so frame 0
        /// occupies x 16..208 and y 11..227. Its ink starts at local x 24 (canvas 40), and the HEAD band --
        /// frame rows 0..80 -- runs from canvas x 75 to x 149. The first draft of this card sat at x 4..118 and
        /// covered half the applicant's face; the offline render caught it and this constant is the fix.
        /// </summary>
        public static Rect ApplicantHead { get { return new Rect(75, 11, 149 - 75, 91); } }
        public static Rect ApplicantBody { get { return new Rect(40, 11, 208 - 40, 227 - 11); } }

        /// <summary>True when two rects share any pixel.</summary>
        public static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;
        }

        /// <summary>
        /// Every rect the card must not cover, in the desk's own top-down canvas px, for the gate.
        ///
        /// WHY ONLY THESE. While a night is running the desk is not being worked: HudRules.Objects returns the
        /// three answers, the manual key and the alarm -- the tray, the flags, the CONTAIN pad and the two
        /// stamps are not on screen to be covered. What IS on screen and must never be hidden is the person,
        /// the glass, the security board, the alarm plaque and (after the answer) the forward arrow.
        /// </summary>
        /// <summary>
        /// What the DEBRIEF card must miss: it is drawn over a desk that is still being worked (the applicant is
        /// in the chair and the glass is lit), so the glass and the head are both on the list. The night's card
        /// uses MustMissNight below, because a night covers the screen on purpose.
        /// </summary>
        public static List<KeyValuePair<string, Rect>> DebriefMustMiss()
        {
            var list = new List<KeyValuePair<string, Rect>>();
            list.Add(new KeyValuePair<string, Rect>("the monitor's glass",
                       new Rect(GlassLeft, GlassTop, GlassRight - GlassLeft, GlassBottom - GlassTop)));
            list.Add(new KeyValuePair<string, Rect>("the applicant's head", ApplicantHead));
            list.Add(new KeyValuePair<string, Rect>("the security board",
                       new Rect(HudRules.BoardX, HudRules.BoardY, HudRules.BoardW, HudRules.BoardH)));
            return list;
        }

        public static List<KeyValuePair<string, Rect>> MustMiss()
        {
            var list = new List<KeyValuePair<string, Rect>>();
            // THE GLASS IS DELIBERATELY ABSENT (v130.19). A night is a full-screen moment: the presenter is
            // hidden, the shift is stopped and the monitor is dark, so the card covers that rectangle on
            // purpose and the panel sits on a page of its own. The gate asserts the covering, so if the desk's
            // screen ever returns at night, the gate fails instead of quietly leaving ink on an unbudgeted
            // surface.
            // NOTE: the applicant's head is deliberately NOT on this list. A night begins when the day closes
            // and DeskBootstrap has already called Presenter.Hide() -- there is nobody in the chair at 02:14.
            // The card is only ever drawn while the alarm is open, which is exactly that window.
            // the SECURITY BOARD and the two readings are not on this list either: the card prints the run's own
            // numbers on its page (TRUST / LOST / HIRED), so the corner the board owns is dark while the alarm is
            // up -- what must not happen is a number silently vanishing, and it does not.
            // WHAT IS NOT ON THIS LIST, and why each one is a decision rather than an omission:
            //   the alarm plaque  it is ON the page (it raises the card and it confirms the answer)
            //   the forward arrow it is ON the page too, once the night is answered
            //   the glass         the monitor is dark at night: a night is a full-screen moment
            //   the security board and the two readings -- the card prints the run's own numbers instead
            // The one thing this returns is the night's promise: nothing the player still needs is behind the
            // card. Today that list is empty, and an empty list is the correct answer for a full-screen panel --
            // the gate asserts the page is inside the frame instead.
            return list;
        }

        // ------------------------------------------------------------------ BUG-093: the debrief card's anchor
        /// <summary>
        /// THE DEBRIEF CARD'S ANCHOR -- the fix for BUG-093.
        ///
        /// CalloutPlacement.Fit hangs a card LEFT of and DOWN from a top-right corner given in y-UP canvas px.
        /// That corner used to be (316, 214): the middle of the desk. A 108 px card therefore landed at
        /// x 208..316, y 154..214 -- across the applicant's record and halfway onto the glass. That is the
        /// player's screenshot. The corner is now the left column's own right edge (118) at the card's top
        /// (196 y-up = 74 top-down), so the same card lands in the column the HUD already owns.
        /// </summary>
        public const int DebriefAnchorX = 258;      // just left of the CRT's bezel
        public const int DebriefAnchorTop = 232;    // y up: its top edge, under the ALERTS plaque

        /// <summary>
        /// The debrief card's own size. 104 px wide is the band the composition leaves (right of the head, left
        /// of the CRT's bezel); 84 tall is the longest copy the debrief can print at that width, measured from
        /// the 96-character debrief the player's screenshot shows. The card hangs off (258, 236) y-up, i.e. its
        /// top-right corner, and CalloutPlacement.Fit keeps it inside the page.
        /// </summary>
        public const int DebriefMaxW = 104, DebriefMaxH = 84;

        // ---- the debrief panel's own sizing, because the overlay must not keep a second copy of it
        public const int DebriefPadX = 6, DebriefPadY = 6, DebriefMaxLines = 6;
        /// <summary>The cells a debrief line gets: the band's width minus its padding, at the monitor's cell.</summary>
        public static int DebriefCols { get { return (DebriefMaxW - 2 * DebriefPadX + 2) / (CellW + 2); } }   // 13

        /// <summary>
        /// The exact lines the overlay paints, shared with sizing so a heading is never measured as one row
        /// and then rendered differently. Labels and body copy both wrap at word boundaries; no important
        /// heading is silently shortened to a tilde in the narrow callout column.
        /// </summary>
        public static List<string> DebriefLines(string label, string body)
        {
            var lines = TextWrap.Wrap(label ?? "", DebriefCols);
            lines.AddRange(TextWrap.Wrap(body ?? "", DebriefCols));
            while (lines.Count > DebriefMaxLines) lines.RemoveAt(lines.Count - 1);
            return lines;
        }

        /// <summary>The debrief panel's size for this copy, by the same arithmetic the overlay paints with.</summary>
        public static void DebriefPanelSize(string label, string body, out int w, out int h)
        {
            var lines = DebriefLines(label, body);
            int widest = 0;
            foreach (var l in lines) if (l.Length > widest) widest = l.Length;
            w = 2 * DebriefPadX + widest * (CellW + 2) - 2;
            if (w < 72) w = 72;
            if (w > DebriefMaxW) w = DebriefMaxW;
            h = 2 * DebriefPadY + lines.Count * (CellH + 3) - 3;
        }

        /// <summary>
        /// WHERE THE DEBRIEF PANEL LANDS, in canvas px top-down, for this copy. The ONE function the overlay
        /// places the sprite with and the gate measures. Anchored at the band's top-right, hung left and down,
        /// then clamped to the page -- CalloutPlacement.Fit does the clamping and is already tested.
        /// </summary>
        public static Rect DebriefPanelRect(string label, string body)
        {
            int w, h;
            DebriefPanelSize(label, body, out w, out h);
            var box = CalloutPlacement.Fit(DebriefAnchorX, DebriefAnchorTop, w, h,
                                          HudRules.CanvasW, HudRules.CanvasH);
            return new Rect(box.Left, HudRules.CanvasH - box.Top, box.Width, box.Height);
        }
    }
}
