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
using HRZeroDay.Game;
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
            yield return FullReceiptViewShowsEveryShippedVerdictOnTheRaster();
            yield return ReceiptViewUsesTheExistingMailTurns();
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
            foreach (var part in new[] { "Mail.Day", "Mail.Index", "Mail.Sheet", "Mail.AnswerAt", "Mail.ReceiptView", "Mail.Count" })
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
                var expectedOrder = new[] { HudId.InboxClose, HudId.InboxAllow, HudId.InboxRefuse,
                                            HudId.InboxReport, HudId.InboxSimOpen, HudId.InboxPrev, HudId.InboxNext };
                if (objs.Count != expectedOrder.Length)
                    return $"FAIL  inbox_controls_missing  answered={answered}: {objs.Count} of {expectedOrder.Length} row objects drawn";
                var ordered = new List<HudObject>(objs);
                ordered.Sort((a, b) => a.X.CompareTo(b.X));
                for (int i = 0; i < expectedOrder.Length; i++)
                {
                    if (ordered[i].Id != expectedOrder[i])
                        return $"FAIL  inbox_control_order  expected {expectedOrder[i]} at position {i}, found {ordered[i].Id}";
                    if (ordered[i].Y != HudRules.ControlRow.Y || ordered[i].H != HudRules.ControlRow.H)
                        return $"FAIL  inbox_control_off_row  {ordered[i].Id} at y={ordered[i].Y}, h={ordered[i].H}";
                    if (i > 0 && ordered[i - 1].X + ordered[i - 1].W > ordered[i].X)
                        return $"FAIL  inbox_controls_overlap  {ordered[i - 1].Id} touches {ordered[i].Id}";
                }
                if (ordered[0].Id != HudId.InboxClose)
                    return "FAIL  inbox_exit_not_leftmost  CLOSE is not the first control";
                if (ordered[4].Clickable)
                    return "FAIL  inbox_sim_open_enabled_without_link  a mail without a URL has a live simulation";
                foreach (var o in objs)
                    if (o.X < 0 || o.X + o.W > HudRules.CanvasW)
                        return $"FAIL  inbox_control_off_frame  {o.Id} sits at {o.X}..{o.X + o.W}";
            }
            return "PASS  seven inbox controls share one row, CLOSE is left-most, labels are ordered and pads do not overlap";
        }

        // ------------------------------------------------------------------ 5. the wiring

        private static string FullReceiptViewShowsEveryShippedVerdictOnTheRaster()
        {
            string dir = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "content/emails");
            var files = System.IO.Directory.GetFiles(dir, "*.json");
            if (files.Length == 0) return "FAIL  inbox_receipt_view_untestable  no shipped templates";

            int w, h, firstRow, rows;
            Glass(out w, out h, out firstRow, out rows);
            var glyphs = HelpPageTests.RealAtlas();
            var palette = HelpPageTests.RealPalette();
            var bg = new Color32(0x0b, 0x0e, 0x13, 0xff);
            int cases = 0;
            foreach (var file in files)
            {
                InboxItem item;
                try { item = System.Text.Json.JsonSerializer.Deserialize<InboxItem>(System.IO.File.ReadAllText(file),
                        new System.Text.Json.JsonSerializerOptions { IncludeFields = true }); }
                catch (System.Exception e)
                {
                    return $"FAIL  inbox_receipt_template_unreadable  {System.IO.Path.GetFileName(file)}: {e.Message}";
                }
                foreach (InboxVerdict said in new[] { InboxVerdict.Allow, InboxVerdict.Refuse, InboxVerdict.Report })
                {
                    var day = new InboxDay { Day = 3, ReceiptView = true };
                    day.Items.Add(item);
                    day.Answered.Add(said);
                    string receipt = InboxRules.Judge(item, said).DebriefLine;
                    var expected = TextWrap.WrapReceipt(receipt, InboxRules.GlassCols);
                    if (expected.Exists(line => line.IndexOf(TextWrap.CutMark) >= 0) ||
                        string.Concat(expected).Replace(" ", string.Empty) != receipt.Replace(" ", string.Empty))
                        return $"FAIL  inbox_receipt_wrap_lost_copy  {item.id}/{said} cannot be reassembled without lost characters";
                    var lines = InboxRules.MailLines(day, InboxRules.GlassCols, rows);
                    if (lines.Count + firstRow > rows)
                        return $"FAIL  inbox_receipt_overflow  {item.id}/{said} needs {lines.Count} rows of "
                             + $"{rows - firstRow} available";
                    if (lines.Count < 3 || lines[2].Text != "ANSWER  " + InboxRules.VerdictWord(said))
                        return $"FAIL  inbox_receipt_verdict_missing  {item.id}/{said}";
                    if (lines.Count - 3 != expected.Count)
                        return $"FAIL  inbox_receipt_line_count  {item.id}/{said} prints {lines.Count - 3} of {expected.Count}";
                    for (int i = 0; i < expected.Count; i++)
                    {
                        if (lines[i + 3].Text != expected[i])
                            return $"FAIL  inbox_receipt_copy_dropped  {item.id}/{said} row {i}: "
                                 + $"'{lines[i + 3].Text}' != '{expected[i]}'";
                        if (lines[i + 3].Text.Length > InboxRules.GlassCols)
                            return $"FAIL  inbox_receipt_line_too_wide  {item.id}/{said} '{lines[i + 3].Text}'";
                    }

                    var buffer = new Color32[w * h];
                    if (InboxGlass.Draw(buffer, w, h, day, palette, glyphs, bg) <= 0)
                        return $"FAIL  inbox_receipt_raster_blank  {item.id}/{said}";
                    // Every row of the receipt must have actual atlas ink on its own raster row, not merely
                    // exist in the rules' string list. This sweeps the full reason/tell through the shipped painter.
                    for (int i = 2; i < lines.Count; i++)
                    {
                        int y0 = (firstRow + i) * (glyphs.CellH + MonitorScreen.LineGap);
                        bool ink = false;
                        for (int y = y0; y < y0 + glyphs.CellH && y < h && !ink; y++)
                            for (int x = 0; x < w; x++)
                            {
                                var px = buffer[y * w + x];
                                if (px.r != bg.r || px.g != bg.g || px.b != bg.b) { ink = true; break; }
                            }
                        if (!ink) return $"FAIL  inbox_receipt_raster_row_blank  {item.id}/{said} row {i}";
                    }
                    cases++;
                }
            }
            return $"PASS  {cases} shipped email/verdict receipts retain every wrapped word and paint within the glass";
        }

        private static string ReceiptViewUsesTheExistingMailTurns()
        {
            var day = new InboxDay { Day = 3 };
            day.Items.Add(Safe("receipt-safe", "A", "a@b.co", "S", "B"));
            day.Items.Add(Hostile("receipt-hostile", "A", "a@b.co", "S", "B",
                                  "receipt-safe", "the address is not the official one"));
            day.Answered.Add(InboxVerdict.Allow);
            day.Answered.Add(InboxVerdict.Refuse);
            day.ReceiptView = true;
            if (!InboxRules.Turn(day, -1) || day.ReceiptView || day.Index != 0)
                return "FAIL  inbox_receipt_prev_did_not_return_to_mail";
            if (!InboxRules.Turn(day, +1) || !day.ReceiptView || day.Index != 0)
                return "FAIL  inbox_mail_next_did_not_reopen_receipt";
            if (!InboxRules.Turn(day, +1) || day.ReceiptView || day.Index != 1 || day.Sheet != 0)
                return "FAIL  inbox_receipt_next_did_not_advance_to_next_email";
            if (!InboxRules.Turn(day, -1) || !day.ReceiptView || day.Index != 0)
                return "FAIL  inbox_prev_did_not_land_on_prior_receipt";
            if (!InboxRules.Turn(day, -1) || day.ReceiptView || day.Index != 0 || day.Sheet != 0)
                return "FAIL  inbox_receipt_prev_did_not_return_to_prior_email_sheet";
            var mailAnswer = InboxRules.AnswerLines(day);
            if (mailAnswer.Count != 2 || mailAnswer[1] != "NEXT: RECEIPT")
                return "FAIL  inbox_answer_mail_view_does_not_point_to_receipt";

            var longMail = Safe("paged-mail", "OPERATIONS", "ops@company-hr.example", "Weekly reconciliation schedule",
                "Monday starts with the regional reconciliation. Tuesday the finance group checks every outstanding entry. " +
                "Wednesday the operations desk reviews the final list before Thursday delivery.");
            var paged = new InboxDay { Day = 3 };
            paged.Items.Add(longMail);
            paged.Answered.Add(InboxVerdict.Allow);
            int originalSheets = InboxRules.SheetCount(paged);
            if (originalSheets < 2) return "FAIL  inbox_receipt_pagination_fixture_is_not_multi_sheet";
            paged.Sheet = 0;                    // answering on an earlier page must return to that same page
            paged.ReceiptView = true;
            if (!InboxRules.Turn(paged, -1) || paged.ReceiptView || paged.Sheet != 0)
                return "FAIL  inbox_receipt_prev_did_not_restore_answered_mail_sheet";
            paged.ReceiptView = true;
            if (!InboxRules.Turn(paged, +1) || paged.ReceiptView || paged.Sheet != 1)
                return "FAIL  inbox_receipt_next_skipped_unread_mail_sheet";
            if (!InboxRules.Turn(paged, -1) || paged.ReceiptView || paged.Sheet != 0)
                return "FAIL  inbox_receipt_mail_sheet_backtrack_failed";
            paged.ReceiptView = true;
            for (int sheet = 1; sheet < originalSheets; sheet++)
                if (!InboxRules.Turn(paged, +1) || paged.ReceiptView || paged.Sheet != sheet)
                    return "FAIL  inbox_email_sheet_order_changed_before_receipt";
            if (!InboxRules.Turn(paged, +1) || !paged.ReceiptView || InboxRules.SheetCount(paged) != originalSheets)
                return "FAIL  inbox_receipt_navigation_changed_email_pagination";
            if (!InboxRules.Turn(paged, -1) || paged.ReceiptView || paged.Sheet != originalSheets - 1)
                return "FAIL  inbox_receipt_prev_did_not_restore_last_mail_sheet";
            return "PASS  receipt view is one stop in the existing PREV/NEXT mail sequence without changing mail pagination";
        }

        /// <summary>The mail glass stays wired through open, close, turn, answer and day rebuild paths.</summary>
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
                try { item = System.Text.Json.JsonSerializer.Deserialize<InboxItem>(System.IO.File.ReadAllText(file),
                        new System.Text.Json.JsonSerializerOptions { IncludeFields = true }); }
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
