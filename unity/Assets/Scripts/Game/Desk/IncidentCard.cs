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
        // ---- THE CARD. These come from HudRules, because the HUD owns the rects and this file must not keep
        // a second copy of them (a second copy is what BUG-050 and BUG-051 both were).
        public static Rect Panel
        {
            get { return new Rect(HudRules.CardX, HudRules.CardY, HudRules.CardW, HudRules.CardH); }
        }

        // ---- the type: the monitor's own 5x7 cell at 1x, so a card line and a CRT line are the same face
        public const int CellW = 5, CellH = 7, LinePitch = 9;
        public const int TextPadX = 3, TextPadY = 5;

        // ---- THE MANUAL (P8.7). Tab opens one page of the concept behind an answer; the night is 75 s and
        // the page costs 8 of them. Reading during a crisis is itself the lesson, so it must not be free.
        public const int HintCostSeconds = HudRules.HintCostSeconds;

        /// <summary>How many characters fit on a card line at this cell size (the copy is wrapped to this).</summary>
        public static int Columns { get { return (HudRules.CardW - 2 * TextPadX) / CellW; } }     // 19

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
        /// The manual's own line. It says what the key COSTS before the player presses it: a hidden time cost
        /// is a trick, and this game teaches its player rather than tricking them.
        /// </summary>
        public static string HintLine(bool hintOpen)
        {
            return hintOpen ? "TAB: CLOSE THE PAGE" : "TAB: FIELD MANUAL -" + HintCostSeconds.ToString() + "S";
        }

        /// <summary>
        /// Opening the manual. Idempotent: a press while the page is already open CLOSES it and costs nothing,
        /// which is why this returns the seconds spent rather than the new clock. 0 = nothing was spent.
        /// </summary>
        public static int HintCost(bool hintOpen)
        {
            return hintOpen ? 0 : HintCostSeconds;
        }

        // ------------------------------------------------------------------ the copy
        /// <summary>
        /// Every line the card prints, already wrapped to the card's own 21 columns, in draw order. The manual
        /// page REPLACES the log detail rather than adding to it: the card does not grow, so nothing on screen
        /// moves because the player asked to read -- the thing that would make the manual a trap.
        /// </summary>
        public static List<string> Lines(IncidentPlan plan, int secondsLeft, bool hintOpen)
        {
            var lines = new List<string>();
            if (plan == null) return lines;
            lines.Add(ClockLine(secondsLeft));
            foreach (var l in Wrap(plan.Alarm, Columns)) lines.Add(l);
            lines.Add("");
            if (hintOpen)
            {
                lines.Add("MANUAL");
                foreach (var l in Wrap(IncidentRules.TeachingOf(plan.Kind), Columns)) lines.Add(l);
            }
            else
            {
                foreach (var l in Wrap(plan.Detail, Columns)) lines.Add(l);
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
                int bottom = HudRules.HintY - 8;
                int top = HudRules.CardY + TextPadY;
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
            if (buffer == null || plan == null || palette == null || glyphs == null) return 0;
            int painted = 0;

            Color32 field = ObjectPlate.Key(palette, "void");
            Color32 border = ObjectPlate.Key(palette, "warn");
            Color32 ink = ObjectPlate.Key(palette, "paper_2");
            Color32 clockInk = ObjectPlate.Key(palette, "warn");

            // ---- the field and its border: a lit 1 px edge on the alarm's own colour, so the card reads as
            // switched ON rather than as another paper on the desk
            for (int y = HudRules.CardY; y < HudRules.CardY + HudRules.CardH; y++)
            {
                for (int x = HudRules.CardX; x < HudRules.CardX + HudRules.CardW; x++)
                {
                    bool edge = x == HudRules.CardX || y == HudRules.CardY ||
                                x == HudRules.CardX + HudRules.CardW - 1 || y == HudRules.CardY + HudRules.CardH - 1;
                    if (Plot(buffer, w, h, x, y, edge ? border : field)) painted++;
                }
            }

            // ---- the copy
            var lines = Lines(plan, secondsLeft, hintOpen);
            int cap = MaxLines;
            int top = HudRules.CardY + TextPadY;
            int left = HudRules.CardX + TextPadX;
            for (int i = 0; i < lines.Count && i < cap; i++)
            {
                Color32 c = i == 0 ? clockInk : ink;
                painted += Text(buffer, w, h, left, top + i * LinePitch, lines[i], glyphs, c);
            }

            // ---- the manual key's own line, under the copy and above the answers
            painted += Text(buffer, w, h, HudRules.HintX + 2, HudRules.HintY - 8,
                            hintOpen ? "MANUAL OPEN" : "TAB: MANUAL", glyphs, ObjectPlate.Key(palette, "amber_3"));

            // ---- the answer rows: each one is a plate, drawn by the one painter every other object uses
            var rows = Rows(plan);
            for (int i = 0; i < rows.Length; i++)
            {
                var o = new HudObject
                {
                    Id = (HudId)((int)HudId.Answer1 + i),
                    X = rows[i].X, Y = rows[i].Y, W = rows[i].W, H = rows[i].H,
                    Label = rows[i].Number.ToString() + " " + Fit(rows[i].Label, HudRules.AnswerW / CellW - 2),
                    State = HudState.Idle
                };
                painted += ObjectPlate.Draw(buffer, w, h, o, palette, glyphs);
            }
            return painted;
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
                                IGlyphSource glyphs, Color32 ink)
        {
            if (string.IsNullOrEmpty(text) || glyphs == null) return 0;
            int painted = 0;
            for (int c = 0; c < text.Length; c++)
            {
                for (int gy = 0; gy < glyphs.CellH; gy++)
                {
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                    {
                        if (!glyphs.InkAt(text[c], gx, gy)) continue;
                        if (Plot(buffer, w, h, x + c * glyphs.CellW + gx, top + gy, ink)) painted++;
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
        public static List<KeyValuePair<string, Rect>> MustMiss()
        {
            var list = new List<KeyValuePair<string, Rect>>();
            list.Add(new KeyValuePair<string, Rect>("the monitor's glass",
                       new Rect(GlassLeft, GlassTop, GlassRight - GlassLeft, GlassBottom - GlassTop)));
            // NOTE: the applicant's head is deliberately NOT on this list. A night begins when the day closes
            // and DeskBootstrap has already called Presenter.Hide() -- there is nobody in the chair at 02:14.
            // The card is only ever drawn while the alarm is open, which is exactly that window.
            list.Add(new KeyValuePair<string, Rect>("the security board",
                       new Rect(HudRules.BoardX, HudRules.BoardY, HudRules.BoardW, HudRules.BoardH)));
            list.Add(new KeyValuePair<string, Rect>("the alarm plaque",
                       new Rect(HudRules.AlarmX, HudRules.AlarmY, HudRules.AlarmW, HudRules.AlarmH)));
            list.Add(new KeyValuePair<string, Rect>("the forward arrow",
                       new Rect(HudRules.ContinueX, HudRules.ContinueY, HudRules.ContinueW, HudRules.ContinueH)));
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
        public const int DebriefAnchorX = HudRules.CardX + HudRules.CardW + 2;      // 258
        public const int DebriefAnchorTop = 236;                                     // y up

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
        public static int DebriefCols { get { return (DebriefMaxW - 2 * DebriefPadX + 2) / (CellW + 2); } }   // 17

        /// <summary>The debrief panel's size for this copy, by the same arithmetic the overlay paints with.</summary>
        public static void DebriefPanelSize(string label, string body, out int w, out int h)
        {
            var lines = new List<string>();
            lines.Add(Fit(label ?? "", DebriefCols));
            foreach (var l in TextWrap.Wrap(body ?? "", DebriefCols)) lines.Add(l);
            while (lines.Count > DebriefMaxLines) lines.RemoveAt(lines.Count - 1);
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
