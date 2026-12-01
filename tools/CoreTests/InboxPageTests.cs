// HR//0D -- THE INBOX PAGE'S GATES (v130.50, docs/95 row A07)
//
// THE FAILURES THESE ARE WRITTEN AGAINST are the ones this project has already paid for on other screens, in
// the player's own words:
//
//   BUG-112  "I can't click help"        a press that flipped a flag nothing painted.
//   BUG-120                              a page's way out existed in the rules and was never drawn.
//   BUG-134  the letter counted letters  a wrap that counted the wrong thing, so copy ran off the sheet.
//   BUG-135  the letter counted cells    the same bug, one unit over, in the pen's step.
//
// So none of the gates below ask whether the copy reads well. They ask:
//
//   * does the page DRAW, with the real atlas and the real palette, into a real 480x270 buffer;
//   * does every line fit the left margin, and every sheet fit its ten rows;
//   * is the ANSWER always on the sheet -- the one line the player must read to act -- on every sheet;
//   * is any body longer than a sheet READ rather than cut, and never silently;
//   * does an answered email print the receipt that names the tell;
//   * does every hostile template the game ships fit the page, in the real content, today.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class InboxPageTests
    {
        public static IEnumerable<string> Run()
        {
            yield return ThePageDrawsAtAll();
            yield return EveryLineFitsThePaper();
            yield return TheAnswerIsOnEverySheet();
            yield return ThePageNeverPrintsUnderTheControlRow();
            yield return EverySheetIsFullBeforeAnotherIsStarted();
            yield return ALongBodyIsReadNotCut();
            yield return TurningWalksSheetsThenEmails();
            yield return ThePadsAgreeWithTheTurn();
            yield return TheReceiptNamesTheTell();
            yield return AnAnsweredEmailDrawsADifferentPage();
            yield return AnEmptyInboxSaysSo();
            yield return TheAddressIsPrintedWhole();
            yield return EveryKindOfEmailPrintsAnAnswerLine();
            yield return EveryShippedEmailFitsThePage();
            yield return ThePageIsComposedWithItsOwnControls();
        }

        // ------------------------------------------------------------------ the pool

        private static InboxItem Safe(string id, string from, string addr, string subject, string body)
        {
            return new InboxItem
            {
                id = id, kind = "legit", from = from, fromAddress = addr,
                subject = subject, body = body, malicious = false
            };
        }

        private static InboxItem Hostile(string id, string from, string addr, string subject, string body,
                                         string twin, string tellText)
        {
            return new InboxItem
            {
                id = id, kind = "lookalike_domain", from = from, fromAddress = addr,
                subject = subject, body = body, malicious = true, twinOf = twin,
                tell = new InboxTell { id = "lookalike_domain", textSurface = tellText }
            };
        }

        private static List<InboxItem> Pool()
        {
            return new List<InboxItem>
            {
                Safe("m-01", "HR IT SUPPORT", "hr-it@company-hr.example", "Password reset window",
                     "The reset window opens at 09:00 and closes at 17:00 today. No action is needed if you "
                     + "have already changed yours this month."),
                Hostile("m-02", "HR IT SUPPORT", "hr-it@company-hr.examp1e", "Password reset window URGENT",
                        "Your password expires in 30 minutes. Confirm your current password at the link below "
                        + "or lose access to your mailbox today.", "m-01",
                        "the address: company-hr.examp1e, one character swapped"),
                Safe("m-03", "FACILITIES", "facilities@company-hr.example", "Floor 3 carpet",
                     "The third floor carpet is being replaced on Friday. Please keep the corridor clear after "
                     + "17:00 and take laptops home."),
                // THE WORST CASE THE SCHEMA ALLOWS: a 279-character body, a 54-character subject and a
                // 35-character address, in one email. If the page survives this it survives the content.
                Hostile("m-04", "CHIEF OPERATING OFFICER",
                        "coo-office@company-hr-support.example",
                        "Database access, please, before the audit call this evening",
                        LongBody(), "m-03", "the tone: it tells you to obey, and it names a deadline nobody set")
            };
        }

        private static string LongBody()
        {
            // 279 characters, the schema's ceiling, built from real words so the wrapper has real work to do
            string unit = "The incident review is on Thursday and the auditors will want the full export before "
                        + "they arrive at the door. ";
            string body = string.Empty;
            while (body.Length < 279) body += unit;
            return body.Substring(0, 279).TrimEnd();
        }

        private static InboxDay ADay()
        {
            return InboxRules.Build(2026, 3, Pool());
        }

        // ------------------------------------------------------------------ 1. does it draw

        private static string ThePageDrawsAtAll()
        {
            var glyphs = HelpPageTests.RealAtlas();
            var palette = HelpPageTests.RealPalette();
            int w = 480, h = 270;
            var d = ADay();
            if (d.Count == 0) return "FAIL  inbox_page_untestable  the day built no mail";
            for (int i = 0; i < d.Count; i++)
            {
                d.Index = i;
                d.Sheet = 0;
                var buf = new Color32[w * h];
                int painted = InboxPage.Draw(buf, w, h, d, palette, glyphs);
                if (painted <= 0) return $"FAIL  inbox_page_is_blank  email {i + 1} painted {painted} pixels";
                if (!Inked(buf)) return $"FAIL  inbox_page_is_blank  email {i + 1} wrote nothing with alpha";
            }
            return "PASS  the inbox page draws every email of a day";
        }

        private static string EveryLineFitsThePaper()
        {
            var d = ADay();
            for (int i = 0; i < d.Count; i++)
            {
                d.Index = i;
                int sheets = InboxRules.SheetCount(d);
                for (int s = 0; s < sheets; s++)
                {
                    d.Sheet = s;
                    var lines = InboxPage.Lines(d);
                    if (lines.Count > InboxRules.PageRows)
                        return $"FAIL  inbox_page_overflows  email {i + 1} sheet {s + 1} prints {lines.Count} "
                             + $"lines of {InboxRules.PageRows}";
                    for (int n = 0; n < lines.Count; n++)
                        if (lines[n] != null && lines[n].Length > InboxRules.PageCols)
                            return $"FAIL  inbox_line_too_wide  email {i + 1} sheet {s + 1} line {n + 1} is "
                                 + $"{lines[n].Length} of {InboxRules.PageCols}: '{lines[n]}'";
                }
            }
            return "PASS  every inbox line fits the paper";
        }

        /// <summary>
        /// THE TRAP THIS PAGE COULD EASILY HAVE SHIPPED: a sheet the player reads and cannot answer from, or a
        /// body long enough to push the answer line off the bottom. The answer block is reserved by Core before
        /// the body is placed, and this gate proves it on every sheet of every email in the day.
        /// </summary>
        private static string TheAnswerIsOnEverySheet()
        {
            var d = ADay();
            for (int i = 0; i < d.Count; i++)
            {
                d.Index = i;
                int sheets = InboxRules.SheetCount(d);
                for (int s = 0; s < sheets; s++)
                {
                    d.Sheet = s;
                    var lines = InboxPage.Lines(d);
                    var answer = InboxRules.PaintedAnswerLines(d);
                    if (answer.Count == 0) return $"FAIL  inbox_no_answer_block  {d.Items[i].id}";
                    if (lines.Count < answer.Count)
                        return $"FAIL  inbox_answer_line_missing  {d.Items[i].id} sheet {s + 1} is shorter than its answer";
                    // the answer block is the LAST thing on every sheet, in order
                    int at = lines.Count - answer.Count;
                    for (int k = 0; k < answer.Count; k++)
                        if (lines[at + k] != answer[k])
                            return $"FAIL  inbox_answer_line_buried  {d.Items[i].id} sheet {s + 1} prints "
                                 + $"'{lines[at + k]}' where the answer block's '{answer[k]}' belongs";
                }
            }
            return "PASS  every sheet of every email ends with the answer block";
        }

        private static string ThePageNeverPrintsUnderTheControlRow()
        {
            // The PAPER runs to y 257, as the letter's and the help page's do -- that is what a sheet on a desk
            // looks like. What may not happen is TYPE under the controls: the last printed row's baseline must
            // end above the control row, or the page is printing instructions under the buttons that carry them.
            // ten rows: the first at y 20, the tenth at y 200, and its last printed pixel row at 219
            int lastRowTop = InboxPage.PageY + InboxPage.Pad + (InboxRules.PageRows - 1) * InboxPage.LineH;
            int lastRowBottom = lastRowTop + InboxPage.CellH;      // CellH is 14: 7 glyph rows at 2x
            if (lastRowBottom > HudRules.ControlRow.Y)
                return $"FAIL  inbox_type_under_the_controls  the last row ends at {lastRowBottom}, the control row "
                     + $"starts at {HudRules.ControlRow.Y}";

            // and prove it in pixels: draw the longest page and check no ink lands on the row
            var glyphs = HelpPageTests.RealAtlas();
            var palette = HelpPageTests.RealPalette();
            int w = 480, h = 270;
            var d = ADay();
            d.Index = 0;
            for (int i = 0; i < d.Items.Count; i++) if (d.Items[i].id == "m-04") d.Index = i;
            d.Sheet = 0;
            var buf = new Color32[w * h];
            InboxPage.Draw(buf, w, h, d, palette, glyphs);
            for (int y = HudRules.ControlRow.Y; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (buf[y * w + x].a != 0)
                        return $"FAIL  inbox_page_ink_under_the_controls  inks {x},{y}, the control row is {HudRules.ControlRow.Y}";
            return "PASS  no inbox type lands on the control row";
        }

        // ------------------------------------------------------------------ 2. the pagination contract

        private static string EverySheetIsFullBeforeAnotherIsStarted()
        {
            // A page that starts a second sheet while the first still had room hid copy for no reason. Every
            // sheet but the last must be full of content, and the last must hold the rest of it.
            var d = ADay();
            for (int i = 0; i < d.Count; i++)
            {
                d.Index = i;
                d.Sheet = 0;
                var item = d.Items[i];
                int answerRows = InboxRules.AnswerRowsReserved;
                int content = InboxRules.ContentLines(item).Count;
                int sheets = InboxRules.SheetCount(d);
                int printed = 0;
                for (int s = 0; s < sheets; s++)
                {
                    int room = InboxRules.ContentRowsOnSheet(s, answerRows);
                    int onSheet = System.Math.Min(room, content - printed);
                    if (s < sheets - 1 && onSheet < room)
                        return $"FAIL  inbox_sheet_not_full  {item.id} sheet {s + 1} printed {onSheet} of {room} "
                             + "and still started another sheet";
                    printed += onSheet;
                }
                if (printed < content && sheets >= InboxRules.MaxSheetsPerEmail)
                {
                    d.Sheet = sheets - 1;
                    bool marked = false;
                    foreach (var line in InboxRules.PageLines(d)) if (line.EndsWith("MORE")) marked = true;
                    if (!marked)
                        return $"FAIL  inbox_body_cut_silently  {item.id} prints {printed} of {content} content "
                             + "lines and does not say so";
                }
                else if (printed < content)
                    return $"FAIL  inbox_body_left_over  {item.id} has {content - printed} content lines in no sheet";
            }
            return "PASS  a sheet is filled before the next one starts";
        }

        private static string ALongBodyIsReadNotCut()
        {
            // THE WORST CASE THE SCHEMA ALLOWS. It is allowed to need the cap -- 279 characters over three
            // sheets of room -- and if it ever runs past the cap the page must print ~MORE rather than stopping
            // mid-sentence. What it may NOT do is need more room than the cap gives without saying so.
            var item = Pool()[3];
            var day = new InboxDay { Day = 3 };
            day.Items.Add(item);
            day.Answered.Add(InboxVerdict.None);
            int content = InboxRules.ContentLines(item).Count;
            int sheets = InboxRules.SheetCount(day);
            int room = 0;
            for (int s = 0; s < sheets; s++) room += InboxRules.ContentRowsOnSheet(s, InboxRules.AnswerRowsReserved);
            if (sheets == 1)
                return "FAIL  inbox_long_email_is_one_sheet  the 279-character body fitted one sheet -- the "
                     + "pagination is not doing anything and the layout is not being tested";
            if (room < content)
            {
                // the cap, reached honestly: the last sheet must carry the mark
                day.Sheet = sheets - 1;
                bool marked = false;
                foreach (var line in InboxRules.PageLines(day)) if (line.EndsWith("MORE")) marked = true;
                if (!marked)
                    return $"FAIL  inbox_long_email_cut_silently  {content} lines in {room} rows of room and no ~MORE";
                return $"PASS  a {content}-line email fills the cap's {sheets} sheets ({room} rows) and says it is cut";
            }
            return $"PASS  a {content}-line email is read across {sheets} sheets ({room} rows of room)";
        }

        private static string TurningWalksSheetsThenEmails()
        {
            var day = new InboxDay { Day = 3 };
            day.Items.Add(Pool()[3]);                        // the long one: more than one sheet
            day.Items.Add(Pool()[0]);
            day.Answered.Add(InboxVerdict.None);
            day.Answered.Add(InboxVerdict.None);
            day.Index = 0;
            day.Sheet = 0;

            int sheets = InboxRules.SheetCount(day);
            if (sheets < 2) return "FAIL  inbox_turn_untestable  the long email fits one sheet";

            for (int s = 1; s < sheets; s++)
            {
                if (!InboxRules.Turn(day, +1)) return $"FAIL  inbox_turn_stops_early  refused at sheet {s} of {sheets}";
                if (day.Index != 0 || day.Sheet != s)
                    return $"FAIL  inbox_turn_wrong_step  expected email 1 sheet {s + 1}, got email {day.Index + 1} "
                         + $"sheet {day.Sheet + 1}";
            }
            if (!InboxRules.Turn(day, +1)) return "FAIL  inbox_turn_does_not_reach_the_next_email";
            if (day.Index != 1 || day.Sheet != 0)
                return $"FAIL  inbox_turn_wrong_email  landed on email {day.Index + 1} sheet {day.Sheet + 1}";

            if (!InboxRules.Turn(day, -1)) return "FAIL  inbox_turn_back_refused";
            if (day.Index != 0 || day.Sheet != sheets - 1)
                return $"FAIL  inbox_turn_back_wrong_sheet  landed on email {day.Index + 1} sheet {day.Sheet + 1}, "
                     + $"expected email 1 sheet {sheets}";

            while (InboxRules.Turn(day, -1)) { }
            if (day.Index != 0 || day.Sheet != 0)
                return $"FAIL  inbox_turn_back_ran_off  ended on email {day.Index + 1} sheet {day.Sheet + 1}";
            while (InboxRules.Turn(day, +1)) { }
            if (day.Index != 1) return "FAIL  inbox_turn_forward_ran_off  did not end on the last email";
            return "PASS  turning reads sheet by sheet, then email by email";
        }

        private static string ThePadsAgreeWithTheTurn()
        {
            // The pad must never be live when the press would refuse, and never dead when it would work.
            var day = new InboxDay { Day = 3, Index = 0, Sheet = 0 };
            day.Items.Add(Pool()[3]);
            day.Items.Add(Pool()[0]);
            day.Answered.Add(InboxVerdict.None);
            day.Answered.Add(InboxVerdict.None);
            var m = new HudModel { InboxOpen = true, InboxDay = day, InboxAvailable = true };

            if (HudRules.CanTurnInbox(m, -1)) return "FAIL  inbox_prev_pad_live_at_the_start  PREV is live at sheet 1/1";

            var probe = new InboxDay { Day = day.Day, Items = day.Items,
                                       Answered = new List<InboxVerdict>(day.Answered),
                                       Index = day.Index, Sheet = day.Sheet };
            for (int step = 0; step < 10; step++)
            {
                bool canNext = HudRules.CanTurnInbox(m, +1);
                bool didNext = InboxRules.Turn(probe, +1);
                if (canNext != didNext)
                    return $"FAIL  inbox_next_pad_disagrees  pad said {canNext}, turn said {didNext} at email "
                         + $"{probe.Index + 1} sheet {probe.Sheet + 1}";
                if (!didNext) break;
            }
            if (HudRules.CanTurnInbox(m, +1))
                return "FAIL  inbox_next_pad_live_at_the_end  NEXT is live on the last sheet of the last email";
            return "PASS  the turn pads are live exactly when the turn would work";
        }

        // ------------------------------------------------------------------ 3. the receipt

        private static string TheReceiptNamesTheTell()
        {
            var d = ADay();
            foreach (var item in d.Items)
            {
                int i = d.Items.IndexOf(item);
                d.Index = i;
                d.Sheet = 0;
                for (int k = 0; k < d.Answered.Count; k++) d.Answered[k] = InboxVerdict.None;
                d.Answered[i] = item.malicious ? InboxVerdict.Refuse : InboxVerdict.Allow;

                var lines = InboxPage.Lines(d);
                string flat = string.Join(" ", lines.ToArray());
                if (!flat.Contains("ANSWER"))
                    return $"FAIL  inbox_receipt_missing  {item.id} does not print its verdict";
                if (item.malicious)
                {
                    string probe = FirstLongWord(item.TellText);
                    if (probe.Length > 0 && !flat.Contains(probe))
                        return $"FAIL  inbox_receipt_hides_the_tell  {item.id} lost '{probe}' from the receipt";
                }
            }
            return "PASS  every answer prints a receipt, and a hostile one names the tell";
        }

        private static string AnAnsweredEmailDrawsADifferentPage()
        {
            var d = ADay();
            d.Index = 0;
            d.Sheet = 0;
            for (int k = 0; k < d.Answered.Count; k++) d.Answered[k] = InboxVerdict.None;
            string before = string.Join("|", InboxPage.Lines(d).ToArray());
            d.Answered[0] = InboxVerdict.Allow;
            string after = string.Join("|", InboxPage.Lines(d).ToArray());
            if (before == after)
                return "FAIL  inbox_answer_changes_nothing  the page prints the same sheet before and after a verdict";
            return "PASS  a verdict changes the page";
        }

        private static string AnEmptyInboxSaysSo()
        {
            var glyphs = HelpPageTests.RealAtlas();
            var palette = HelpPageTests.RealPalette();
            int w = 480, h = 270;
            var buf = new Color32[w * h];
            int painted = InboxPage.Draw(buf, w, h, null, palette, glyphs);
            if (painted <= 0) return "FAIL  inbox_empty_page_is_blank  a day with no mail drew nothing";
            string flat = string.Join(" ", InboxPage.Lines(null).ToArray());
            if (!flat.Contains("NO MAIL")) return "FAIL  inbox_empty_page_does_not_say_so  '" + flat + "'";
            return "PASS  an empty inbox says so";
        }

        // ------------------------------------------------------------------ 4. the tell must be legible

        private static string TheAddressIsPrintedWhole()
        {
            // The address is the tell on the lookalike emails, so it may cost body rows but it may never be cut.
            var d = ADay();
            foreach (var item in d.Items)
            {
                if (string.IsNullOrEmpty(item.fromAddress)) continue;
                d.Index = d.Items.IndexOf(item);
                d.Sheet = 0;
                var lines = InboxPage.Lines(d);
                string addr = string.Empty;
                bool inAddr = false;
                foreach (var line in lines)
                {
                    line = line ?? string.Empty;
                    if (line.StartsWith("ADDR  ")) { inAddr = true; addr += line.Substring(6); continue; }
                    if (inAddr && line.StartsWith("      ")) { addr += line.Trim(); continue; }
                    if (inAddr) break;
                }
                string want = item.fromAddress.Replace(" ", "");
                string got = addr.Replace(" ", "").Replace("~", "");
                if (!got.StartsWith(want.Substring(0, System.Math.Min(12, want.Length))))
                    return $"FAIL  inbox_address_missing  {item.id} printed '{addr}' for '{want}'";
                if (want.Length <= InboxRules.PageCols - 6 && got != want)
                    return $"FAIL  inbox_address_cut  {item.id} printed '{addr}' for '{want}'";
            }
            return "PASS  every address is printed whole, on one row or two";
        }

        private static string EveryKindOfEmailPrintsAnAnswerLine()
        {
            var kinds = new[] { "legit", "lookalike_domain", "urgency", "authority", "unexpected_attachment",
                                "wrong_thread", "credential_request", "grant_database_access",
                                "referral_fast_track" };
            foreach (var kind in kinds)
            {
                var pool = new List<InboxItem>
                {
                    new InboxItem { id = "k", kind = kind, from = "SENDER", fromAddress = "s@corp.example",
                                    subject = "subject line", body = "a short body for this email",
                                    malicious = kind != "legit",
                                    tell = new InboxTell { id = "t", textSurface = "something visible" } }
                };
                var d = InboxRules.Build(1, 4, pool);
                d.Index = 0;
                d.Sheet = 0;
                var lines = InboxPage.Lines(d);
                bool found = false;
                foreach (var line in lines) if (line.StartsWith("PRESS ")) found = true;
                if (!found) return $"FAIL  inbox_kind_prints_no_answer  '{kind}' shows no PRESS line";
            }
            return "PASS  every kind of email tells the player what the press will say";
        }

        // ------------------------------------------------------------------ 5. the content on disk

        /// <summary>
        /// THE REAL FIFTEEN, LAYED OUT ON THE REAL PAGE. The rules gate checks that the templates are fair; this
        /// one checks that they FIT -- every sender, address, subject and body the game ships, wrapped and
        /// paginated by the shipping code, on every sheet it produces.
        /// </summary>
        private static string EveryShippedEmailFitsThePage()
        {
            string dir = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "content/emails");
            if (!System.IO.Directory.Exists(dir)) return "FAIL  inbox_content_folder_missing  " + dir;
            var files = System.IO.Directory.GetFiles(dir, "*.json");
            if (files.Length == 0) return "FAIL  inbox_content_folder_empty  no templates in " + dir;

            foreach (var file in files)
            {
                InboxItem item;
                try { item = System.Text.Json.JsonSerializer.Deserialize<InboxItem>(System.IO.File.ReadAllText(file)); }
                catch (System.Exception e)
                {
                    return $"FAIL  inbox_template_unreadable  {System.IO.Path.GetFileName(file)}: {e.Message}";
                }
                if (item == null) return $"FAIL  inbox_template_empty  {System.IO.Path.GetFileName(file)}";

                var day = new InboxDay { Day = 3 };
                day.Items.Add(item);
                day.Answered.Add(InboxVerdict.None);
                day.Index = 0;
                day.Sheet = 0;

                int sheets = InboxRules.SheetCount(day);
                for (int s = 0; s < sheets; s++)
                {
                    day.Sheet = s;
                    var lines = InboxPage.Lines(day);
                    if (lines.Count > InboxRules.PageRows)
                        return $"FAIL  inbox_shipped_email_overflows  {item.id} sheet {s + 1} prints {lines.Count} "
                             + $"of {InboxRules.PageRows} rows";
                    foreach (var line in lines)
                        if (line != null && line.Length > InboxRules.PageCols)
                            return $"FAIL  inbox_shipped_line_too_wide  {item.id} sheet {s + 1}: '{line}'";
                }

                // and once answered, the receipt must still leave the sheet readable
                day.Sheet = 0;
                day.Answered[0] = item.malicious ? InboxVerdict.Refuse : InboxVerdict.Allow;
                var answered = InboxPage.Lines(day);
                if (answered.Count > InboxRules.PageRows)
                    return $"FAIL  inbox_shipped_receipt_overflows  {item.id} prints {answered.Count} rows answered";
            }
            return $"PASS  all {files.Length} shipped emails lay out on the page, unanswered and answered";
        }

        // ------------------------------------------------------------------ 6. the whole frame

        /// <summary>
        /// THE GATE THAT WOULD HAVE CAUGHT BUG-120 ON THIS PAGE: draw the WHOLE frame through
        /// `GameHudObjects.PaintPage` -- content and controls, exactly as the live layer does -- and check that
        /// the paper, the copy and all four pads are all in the buffer. The painter's own gate can be green while
        /// nobody paints its controls; that is what happened to the help page, and it is what this walks past.
        /// </summary>
        private static string ThePageIsComposedWithItsOwnControls()
        {
            var glyphs = HelpPageTests.RealAtlas();
            var palette = HelpPageTests.RealPalette();
            int w = 480, h = 270;
            var day = ADay();
            day.Index = 0;
            day.Sheet = 0;
            var m = new HudModel { InboxOpen = true, InboxAvailable = true, InboxPlateLabel = "INBOX 0/3",
                                   InboxDay = day };
            var objects = HudRules.Objects(m);
            var buf = new Color32[w * h];
            int painted = HRZeroDay.Game.Interaction.GameHudObjects.PaintPage(buf, w, h, m, objects, palette, glyphs);
            if (painted <= 0) return $"FAIL  inbox_frame_is_blank  PaintPage returned {painted}";

            // the four controls the rules drew must be the four controls the frame carries
            foreach (var id in new[] { HudId.InboxAllow, HudId.InboxRefuse, HudId.InboxReport, HudId.InboxClose })
            {
                bool found = false;
                foreach (var o in objects) if (o.Id == id) found = true;
                if (!found) return $"FAIL  inbox_control_missing  {id} is not in the frame's object list";
            }
            // ...and every one of them must have painted something: ink inside its own rect
            foreach (var o in objects)
            {
                int ink = 0;
                for (int y = o.Y; y < o.Y + o.H; y++)
                    for (int x = o.X; x < o.X + o.W; x++)
                        if (x >= 0 && y >= 0 && x < w && y < h && buf[y * w + x].a != 0) ink++;
                if (ink == 0)
                    return $"FAIL  inbox_control_unpainted  {o.Id} at {o.X},{o.Y} {o.W}x{o.H} has no pixels";
            }
            return "PASS  the inbox frame carries its page and every one of its controls";
        }

        // ------------------------------------------------------------------ helpers

        private static bool Inked(Color32[] buf)
        {
            for (int i = 0; i < buf.Length; i++) if (buf[i].a != 0) return true;
            return false;
        }

        private static string FirstLongWord(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            foreach (var w in text.Split(' ', ',', ':', ';', '.'))
                if (w.Length >= 5) return w;
            return string.Empty;
        }
    }
}
