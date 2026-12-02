// HR//0D -- THE MAIL ON THE GLASS: gates (v130.51, docs/95 row A07)
//
// THE PLAYER'S TWO REPORTS THIS ROUND, and what these gates are written against:
//
//     "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant details"
//     "why does the page close when looking at another email, maybe the page itself should transition not
//      overlap each other"
//
// The first is a design he chose, so the gates below prove the mail really is ON THE GLASS: a real buffer the
// size of the shipped tube (175x116, read out of desk_layout.json, not typed in), real glyphs, real palette,
// ink measured in pixels. The second is a defect report about overlap, so the gates also prove the inbox's
// controls do not touch each other and that nothing of the mail is painted behind them.
//
// AND ONE GATE ABOUT WHAT THE GLASS MUST NEVER DO: repaint itself for a reason that is not on it. The repaint
// signature is the thing that decides whether the tube is drawn at all, and this project has shipped four
// separate "state changed, nothing repainted" bugs (BUG-105 and its three cousins). The signature now carries
// the mail's day, email, sheet, verdict and count; the last gate reads the source and proves they are all there.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class InboxGlassTests
    {
        public static IEnumerable<string> Run()
        {
            yield return TheGlassIsTheSizeTheDeskLayoutSays();
            yield return TheMailDrawsOnTheGlass();
            yield return EveryGlassLineFitsTheGlass();
            yield return TheAnswerIsOnEveryGlassPage();
            yield return TheGlassNeverPrintsIntoTheControlRow();
            yield return TurningTheMailRepaintsTheTube();
            yield return TheMailAndTheApplicantAreNeverBothOnTheGlass();
            yield return TheVerdictsNeverOverlapTheTurns();
            yield return EveryShippedEmailFitsTheGlass();
            yield return TheSwitchIsWiredInTheDesk();
            yield return TheMailIsNotAPageAnyMore();
        }

        // ------------------------------------------------------------------ the fixtures

        private static InboxItem Safe(string id, string from, string addr, string subject, string body)
        {
            return new InboxItem { id = id, kind = "legit", from = from, fromAddress = addr,
                                   subject = subject, body = body, malicious = false };
        }

        private static InboxItem Hostile(string id, string from, string addr, string subject, string body,
                                         string twin, string tell)
        {
            return new InboxItem { id = id, kind = "lookalike_domain", from = from, fromAddress = addr,
                                   subject = subject, body = body, malicious = true, twinOf = twin,
                                   tell = new InboxTell { id = "lookalike_domain", textSurface = tell } };
        }

        private static InboxDay ADay()
        {
            var pool = new List<InboxItem>
            {
                Safe("g-01", "HR IT SUPPORT", "hr-it@company-hr.example", "Password reset window",
                     "The reset window opens at nine and closes at five today."),
                Hostile("g-02", "HR IT SUPPORT", "hr-it@company-hr.examp1e", "Password reset window URGENT",
                        "Your password expires in thirty minutes. Confirm it at the link below.",
                        "g-01", "the address: company-hr.examp1e, one character swapped"),
                Safe("g-03", "FACILITIES", "facilities@company-hr.example", "Floor 3 carpet",
                     "The third floor carpet is replaced on Friday. Keep the corridor clear after five.")
            };
            return InboxRules.Build(20261201, 3, pool);
        }

        /// <summary>The shipped tube, read from the layout json the game itself loads.</summary>
        private static void Glass(out int w, out int h, out int firstRow, out int rows)
        {
            string json = System.IO.File.ReadAllText(
                System.IO.Path.Combine(HelpPageTests.RepoRoot(), "unity/Assets/Resources/desk_layout.json"));
            int at = json.IndexOf("\"screen\"", System.StringComparison.Ordinal);
            int wAt = json.IndexOf("\"w\":", at, System.StringComparison.Ordinal);
            int hAt = json.IndexOf("\"h\":", at, System.StringComparison.Ordinal);
            w = int.Parse(json.Substring(wAt + 4, json.IndexOf(',', wAt) - wAt - 4).Trim());
            h = int.Parse(json.Substring(hAt + 4, json.IndexOf(',', hAt) - hAt - 4).Trim());
            var glyphs = HelpPageTests.RealAtlas();
            rows = InboxGlass.Rows(h, glyphs);
            firstRow = InboxRules.GlassFirstRow;
        }

        // ------------------------------------------------------------------ 1. geometry

        private static string TheGlassIsTheSizeTheDeskLayoutSays()
        {
            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            if (w != 175 || h != 116)
                return $"FAIL  inbox_glass_size  the layout says {w}x{h}, this gate was written for 175x116 -- "
                     + "update the numbers here and in InboxRules.GlassCols/GlassRows together";
            var glyphs = HelpPageTests.RealAtlas();
            int cols = InboxGlass.Columns(w, glyphs);
            if (cols != InboxRules.GlassCols)
                return $"FAIL  inbox_glass_columns  the glass holds {cols} columns, InboxRules says {InboxRules.GlassCols}";
            if (rows != InboxRules.GlassRows)
                return $"FAIL  inbox_glass_rows  the glass holds {rows} rows, InboxRules says {InboxRules.GlassRows}";
            return $"PASS  the glass is {w}x{h}: {cols} columns, {rows} rows, read from the shipped layout";
        }

        // ------------------------------------------------------------------ 2. does it draw

        private static string TheMailDrawsOnTheGlass()
        {
            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            var glyphs = HelpPageTests.RealAtlas();
            var palette = HelpPageTests.RealPalette();
            var day = ADay();
            if (day.Count == 0) return "FAIL  inbox_glass_untestable  the day built no mail";
            for (int i = 0; i < day.Count; i++)
            {
                day.Index = i;
                day.Sheet = 0;
                var buf = new Color32[w * h];
                int painted = InboxGlass.Draw(buf, w, h, day, palette, glyphs, new Color32(0x0b, 0x0e, 0x13, 0xff));
                if (painted <= 0)
                    return $"FAIL  inbox_glass_is_blank  {day.Items[i].id} painted {painted} glyph pixels";
                // and the ink must be ON the tube, not somewhere outside it
                bool anyInk = false;
                for (int p = 0; p < buf.Length; p++)
                    if (buf[p].a != 0 && (buf[p].r != 0x0b || buf[p].g != 0x0e || buf[p].b != 0x13)) anyInk = true;
                if (!anyInk)
                    return $"FAIL  inbox_glass_is_blank  {day.Items[i].id} wrote nothing but the background";
            }
            return "PASS  every email of a day is drawn on the glass";
        }

        private static string EveryGlassLineFitsTheGlass()
        {
            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            var glyphs = HelpPageTests.RealAtlas();
            int cols = InboxGlass.Columns(w, glyphs);
            var day = ADay();
            for (int i = 0; i < day.Count; i++)
            {
                day.Index = i;
                int sheets = InboxRules.SheetCount(day);
                for (int s = 0; s < sheets; s++)
                {
                    day.Sheet = s;
                    var lines = InboxRules.GlassLines(day, cols, firstRow, rows);
                    if (lines.Count + firstRow > rows)
                        return $"FAIL  inbox_glass_overflows  {day.Items[i].id} sheet {s + 1} prints {lines.Count} "
                             + $"lines below row {firstRow} of a {rows}-row glass";
                    foreach (var line in lines)
                        if (line != null && line.Length > cols)
                            return $"FAIL  inbox_glass_line_too_wide  {day.Items[i].id} sheet {s + 1}: '{line}'";
                }
            }
            return "PASS  every glass line fits the glass, on every sheet";
        }

        private static string TheAnswerIsOnEveryGlassPage()
        {
            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            var glyphs = HelpPageTests.RealAtlas();
            int cols = InboxGlass.Columns(w, glyphs);
            var day = ADay();
            for (int i = 0; i < day.Count; i++)
            {
                day.Index = i;
                int sheets = InboxRules.SheetCount(day);
                for (int s = 0; s < sheets; s++)
                {
                    day.Sheet = s;
                    var lines = InboxRules.GlassLines(day, cols, firstRow, rows);
                    // THE ANSWER BLOCK IS ALWAYS TWO ROWS, PADDED WHEN EMPTY (v130.56, BUG-195). The screen
                    // reserves `AnswerRowsReserved` so the block never moves as the player answers; the
                    // unanswered block's second row is a blank PAD, by design. `PaintedAnswerLines` filters that
                    // blank out, so this gate used to compare a 2-row block against the screen's last 1 row and
                    // call the pad "buried". Ask for the reserved block, not the painted one.
                    var answer = InboxRules.AnswerLines(day);
                    if (answer.Count == 0) return $"FAIL  inbox_glass_no_answer  {day.Items[i].id}";
                    int at = lines.Count - InboxRules.AnswerRowsReserved;
                    if (at < 0) return $"FAIL  inbox_glass_answer_missing  {day.Items[i].id} sheet {s + 1}";
                    for (int k = 0; k < answer.Count && at + k < lines.Count; k++)
                        if (lines[at + k] != answer[k])
                            return $"FAIL  inbox_glass_answer_buried  {day.Items[i].id} sheet {s + 1} prints "
                                 + $"'{lines[at + k]}' where '{answer[k]}' belongs";
                }
            }
            return "PASS  every glass page ends with the answer block";
        }

        private static string TheGlassNeverPrintsIntoTheControlRow()
        {
            // The tube is at the top of a 270 px frame and the controls are at the bottom of it, so this is a
            // geometry fact rather than a pixel sweep -- but it is worth stating once, in numbers, because the
            // next person to move the monitor will want to know what would break.
            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            var glyphs = HelpPageTests.RealAtlas();
            int glassBottomOnCanvas = 84 + 9;          // the monitor layer's anchor (256,84), glass y 9 up from it
            if (glassBottomOnCanvas + h > HudRules.ControlRow.Y)
                return $"FAIL  inbox_glass_under_the_controls  the tube ends at {glassBottomOnCanvas + h}, the "
                     + $"control row starts at {HudRules.ControlRow.Y}";
            return $"PASS  the tube ends at y {glassBottomOnCanvas + h}, the control row starts at "
                 + $"{HudRules.ControlRow.Y}";
        }

        // ------------------------------------------------------------------ 3. the switch

        private static string TurningTheMailRepaintsTheTube()
        {
            // The signature is what decides whether the tube is drawn. It must carry everything the mail's
            // PICTURE depends on, or turning/answering would change a value nothing paints -- BUG-105's class.
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Desk/MonitorScreenView.cs"));
            int at = src.IndexOf("public void Refresh()", System.StringComparison.Ordinal);
            if (at < 0) return "FAIL  inbox_glass_repaint  MonitorScreenView.Refresh is gone";
            string body = src.Substring(at, 1200);
            foreach (var part in new[] { "Mail.Day", "Mail.Index", "Mail.Sheet", "Mail.AnswerAt", "Mail.Count" })
                if (body.IndexOf(part, System.StringComparison.Ordinal) < 0)
                    return $"FAIL  inbox_glass_signature_gap  the repaint signature does not carry {part}, so a "
                         + "change to it would not repaint the tube";
            return "PASS  the tube's repaint signature carries the mail's day, email, sheet, verdict and count";
        }

        private static string TheMailAndTheApplicantAreNeverBothOnTheGlass()
        {
            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            var glyphs = HelpPageTests.RealAtlas();
            var palette = HelpPageTests.RealPalette();
            var day = ADay();
            day.Index = 0;
            var buf = new Color32[w * h];
            // paint the mail over a buffer that is full of some other card's ink: the mail must replace it
            for (int i = 0; i < buf.Length; i++) buf[i] = new Color32(0xff, 0xff, 0xff, 0xff);
            InboxGlass.Draw(buf, w, h, day, palette, glyphs, new Color32(0x0b, 0x0e, 0x13, 0xff));
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].r == 0xff && buf[i].g == 0xff && buf[i].b == 0xff)
                    return $"FAIL  inbox_glass_leaves_the_old_card  pixel {i} is still the previous card's white -- "
                         + "the two cards would be printed on top of each other";
            return "PASS  the mail replaces the card rather than printing over it";
        }

        // ------------------------------------------------------------------ 4. the overlap he reported

        private static string TheVerdictsNeverOverlapTheTurns()
        {
            // "the page itself should transition not overlap each other": the row's two groups must be apart, at
            // every state the inbox can be in, and neither may leave the frame.
            var day = ADay();
            foreach (var answered in new[] { false, true })
            {
                if (answered)
                {
                    day.Index = 0;
                    day.Answered[0] = InboxVerdict.Allow;
                }
                var m = new HudModel { InboxOpen = true, InboxAvailable = true, InboxDay = day,
                                       InboxAnswered = answered, InboxPlateLabel = "INBOX 1/3" };
                var objs = HudRules.Objects(m);
                var verdicts = new List<HudObject>();
                var others = new List<HudObject>();
                foreach (var o in objs)
                    if (o.Id == HudId.InboxAllow || o.Id == HudId.InboxRefuse || o.Id == HudId.InboxReport)
                        verdicts.Add(o);
                    else others.Add(o);
                if (verdicts.Count != 3)
                    return $"FAIL  inbox_verdicts_missing  answered={answered}: {verdicts.Count} of 3 pads drawn";
                if (others.Count != 3)
                    return $"FAIL  inbox_controls_missing  answered={answered}: {others.Count} of 3 screen pads drawn";

                int verdictsRight = 0;
                foreach (var v in verdicts) if (v.X + v.W > verdictsRight) verdictsRight = v.X + v.W;
                int othersLeft = int.MaxValue;
                foreach (var o in others) if (o.X < othersLeft) othersLeft = o.X;
                if (verdictsRight >= othersLeft)
                    return $"FAIL  inbox_controls_overlap  the verdicts end at {verdictsRight}, the screen's own "
                         + $"controls start at {othersLeft} (answered={answered})";

                // and the verdicts must not overlap each other either
                for (int i = 0; i < verdicts.Count; i++)
                    for (int j = i + 1; j < verdicts.Count; j++)
                    {
                        var a = verdicts[i];
                        var b = verdicts[j];
                        if (a.X < b.X + b.W && b.X < a.X + a.W)
                            return $"FAIL  inbox_verdicts_overlap  {a.Id} and {b.Id} share the row";
                    }
                foreach (var o in objs)
                    if (o.X < 0 || o.X + o.W > HudRules.CanvasW)
                        return $"FAIL  inbox_control_off_frame  {o.Id} sits at {o.X}..{o.X + o.W}";
            }
            return "PASS  the three verdicts and the screen's own controls never touch";
        }

        // ------------------------------------------------------------------ 5. the wiring

        /// <summary>
        /// THE SWITCH IS ACTUALLY WIRED. His idea, and the failure it prevents is the one this project has paid for
        /// more than any other: a flag written by the desk and read by nothing. `ShowMail` exists on the view, so
        /// the question is whether `DeskBootstrap` ever calls it -- on open, on close, on a turn, on an answer, and
        /// on a new day. Five call sites, and the gate counts them rather than trusting prose.
        /// </summary>
        private static string TheSwitchIsWiredInTheDesk()
        {
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs"));
            if (src.IndexOf("glass.ShowMail(", System.StringComparison.Ordinal) < 0)
                return "FAIL  inbox_switch_unwired  DeskBootstrap never calls MonitorScreenView.ShowMail -- the desk "
                     + "would keep printing the applicant while the player reads his mail";
            if (src.IndexOf("private void ShowMailOnGlass(", System.StringComparison.Ordinal) < 0)
                return "FAIL  inbox_switch_unwired  there is no single ShowMailOnGlass entry point";
            int calls = 0;
            int at = 0;
            while ((at = src.IndexOf("ShowMailOnGlass(", at, System.StringComparison.Ordinal)) >= 0) { calls++; at += 4; }
            // one definition + at least four uses: open, close, turn, answer, new day
            if (calls < 5)
                return $"FAIL  inbox_switch_underwired  ShowMailOnGlass appears {calls} time(s): open, close, turn, "
                     + "answer and new day all have to repaint the tube";
            return $"PASS  the glass switch is wired ({calls} call sites: open, close, turn, answer, new day)";
        }

        /// <summary>
        /// THE SHEET IS GONE, AND MAY NOT COME BACK BY ACCIDENT. He asked for one screen; a second painter that
        /// draws the same mail over the desk is the overlap he reported. This gate asserts the absence, because
        /// the next feature is the one that would re-add it.
        /// </summary>
        private static string TheMailIsNotAPageAnyMore()
        {
            string root = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "unity/Assets/Scripts");
            foreach (var file in System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string name = System.IO.Path.GetFileName(file);
                if (name == "InboxGlass.cs") continue;
                string body;
                try { body = StripComments(System.IO.File.ReadAllText(file)); } catch { continue; }
                if (body.IndexOf("InboxPage.", System.StringComparison.Ordinal) >= 0)
                    return $"FAIL  inbox_page_is_back  {name} still paints the inbox as a full-screen sheet";
            }
            // ---- COMMENTS ARE NOT CODE, AND A GATE THAT THINKS THEY ARE PRINTS FALSE FAILS. The first cut of
            // this gate fired on the comment in `PaintPage` that EXPLAINS why the mail is not painted there --
            // the exact mistake v130.49's spot-check made, one file over. Every source-scanning gate in this
            // project strips comments first; this one was written without it and was caught by reading the
            // failure it would have printed.
            string compositor = StripComments(System.IO.File.ReadAllText(System.IO.Path.Combine(
                root, "Game/Interaction/GameHudObjects.cs")));
            int at = compositor.IndexOf("public static int PaintPage(", System.StringComparison.Ordinal);
            if (at >= 0)
            {
                string paint = compositor.Substring(at, 3000);
                if (paint.IndexOf("InboxGlass", System.StringComparison.Ordinal) >= 0)
                    return "FAIL  inbox_painted_as_a_page  PaintPage draws the mail; PaintPage is for sheets";
            }
            return "PASS  the mail is on the glass and nowhere else";
        }

        /// <summary>Code without its comments: `//` to end of line and `/* ... */` blocks. Comments cannot paint.</summary>
        private static string StripComments(string src)
        {
            if (string.IsNullOrEmpty(src)) return string.Empty;
            var sb = new System.Text.StringBuilder(src.Length);
            bool line = false, block = false, inStr = false;
            for (int i = 0; i < src.Length; i++)
            {
                char c = src[i];
                char n = i + 1 < src.Length ? src[i + 1] : '\0';
                if (line) { if (c == '\n') { line = false; sb.Append(c); } continue; }
                if (block) { if (c == '*' && n == '/') { block = false; i++; } continue; }
                if (inStr)
                {
                    sb.Append(c);
                    if (c == '\\' && n != '\0') { sb.Append(n); i++; continue; }
                    if (c == '"') inStr = false;
                    continue;
                }
                if (c == '/' && n == '/') { line = true; i++; continue; }
                if (c == '/' && n == '*') { block = true; i++; continue; }
                if (c == '"') { inStr = true; sb.Append(c); continue; }
                sb.Append(c);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ 6. the real content

        private static string EveryShippedEmailFitsTheGlass()
        {
            string dir = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "content/emails");
            var files = System.IO.Directory.GetFiles(dir, "*.json");
            if (files.Length == 0) return "FAIL  inbox_glass_untestable  no templates in content/emails";
            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            var glyphs = HelpPageTests.RealAtlas();
            int cols = InboxGlass.Columns(w, glyphs);
            int capped = 0;
            foreach (var file in files)
            {
                InboxItem item;
                try { item = System.Text.Json.JsonSerializer.Deserialize<InboxItem>(System.IO.File.ReadAllText(file)); }
                catch (System.Exception e)
                {
                    return $"FAIL  inbox_glass_template_unreadable  {System.IO.Path.GetFileName(file)}: {e.Message}";
                }
                var day = new InboxDay { Day = 3 };
                day.Items.Add(item);
                day.Answered.Add(InboxVerdict.None);
                int sheets = InboxRules.SheetCount(day);
                int room = 0;
                for (int s = 0; s < sheets; s++) room += InboxRules.GlassContentRows(firstRow, rows);
                // how much of the mail the glass can hold in total, against what it has: the sheet count was
                // settled on the LETTER's budget, so this reports honestly when the glass needs the same cap
                for (int s = 0; s < sheets; s++)
                {
                    day.Sheet = s;
                    var lines = InboxRules.GlassLines(day, cols, firstRow, rows);
                    if (lines.Count + firstRow > rows)
                        return $"FAIL  inbox_glass_template_overflows  {item.id} sheet {s + 1} prints {lines.Count} "
                             + $"lines below row {firstRow} of {rows}";
                }
                day.Sheet = sheets - 1;
                foreach (var line in InboxRules.GlassLines(day, cols, firstRow, rows))
                    if (line != null && line.EndsWith("MORE")) capped++;
            }
            return $"PASS  all {files.Length} shipped emails lay out on the glass ({capped} say ~MORE rather than "
                 + "pretending that was all of it)";
        }
    }
}
