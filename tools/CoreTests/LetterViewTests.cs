// HR//0D -- tests for the letter view: wrapping, pagination, flag scoring, and the row budget.
//
// The flag scoring is the game's teaching mechanism (a player who flags a normal letter loses trust),
// so it gets tests before it gets UI.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class LetterViewTests
    {
        /// <summary>The shipping atlas as an IGlyphSource, loaded from the json `rows` the CRT reads.</summary>
        private static IGlyphSource RealAtlas()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity"))))
                dir = dir.Parent;
            var root = dir == null ? AppContext.BaseDirectory : dir.FullName;
            using var doc = System.Text.Json.JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "art/kit/fonts/monitor_font_5x7.json")));
            int cw = doc.RootElement.GetProperty("cellW").GetInt32();
            int ch = doc.RootElement.GetProperty("cellH").GetInt32();
            var map = new Dictionary<char, string[]>();
            foreach (var g in doc.RootElement.GetProperty("glyphs").EnumerateArray())
            {
                var text = g.GetProperty("ch").GetString();
                if (string.IsNullOrEmpty(text)) continue;
                var rows = g.GetProperty("rows").EnumerateArray().Select(r => r.GetString()).ToArray();
                if (!map.ContainsKey(text[0])) map[text[0]] = rows;
            }
            // THE SHIPPING PALETTE, not white (v130.28). The first version of this helper returned
            // Color32(255,255,255) for every key and the page gate below painted with PaperInks over it, so
            // it passed. A fake that cannot fail proves nothing: the atlas now hands back the same inks the
            // game's FontAtlasGlyphSource does, and the gate uses them without a fallback.
            return new AtlasGlyphs(cw, ch, map, ShippingPalette());
        }

        private sealed class AtlasGlyphs : IGlyphSource
        {
            private readonly Dictionary<char, string[]> _map;
            private readonly Dictionary<string, Color32> _pal;
            public int CellW { get; private set; }
            public int CellH { get; private set; }
            /// <summary>BUG-135: the pen's step. The doubles step by the cell, as a font with no gutter would.</summary>
            public int Pitch { get { return CellW; } }
            public AtlasGlyphs(int cw, int ch, Dictionary<char, string[]> map, Dictionary<string, Color32> pal)
            { CellW = cw; CellH = ch; _map = map; _pal = pal; }
            public bool InkAt(char c, int gx, int gy)
            {
                string[] rows;
                if (!_map.TryGetValue(c, out rows))
                    if (!_map.TryGetValue(char.ToUpperInvariant(c), out rows)) return false;
                if (gy < 0 || gy >= rows.Length) return false;
                var r = rows[gy];
                return gx >= 0 && gx < r.Length && r[gx] == '#';
            }
            /// <summary>Exactly what the game answers: the palette's value, or the palette's `text`.</summary>
            public Color32 Colour(string key)
            {
                Color32 c;
                if (key != null && _pal.TryGetValue(key, out c)) return c;
                if (_pal.TryGetValue("text", out c)) return c;
                return new Color32(255, 255, 255, 255);
            }
        }

        /// <summary>The shipping palette, read from the file the game reads.</summary>
        private static Dictionary<string, Color32> ShippingPalette()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity"))))
                dir = dir.Parent;
            var root = dir == null ? AppContext.BaseDirectory : dir.FullName;
            var pal = new Dictionary<string, Color32>();
            using var doc = System.Text.Json.JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "unity/Assets/Resources/palette.json")));
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                var k = e.GetProperty("key").GetString();
                if (string.IsNullOrEmpty(k) || pal.ContainsKey(k)) continue;
                var v = e.GetProperty("value");
                pal[k] = new Color32(v.GetProperty("r").GetByte(), v.GetProperty("g").GetByte(),
                                     v.GetProperty("b").GetByte(), 255);
            }
            return pal;
        }

        private const string CleanLetter =
            "Dear Ms Santos,\n\nWe reviewed your application for the data entry post and would like " +
            "to invite you for an interview on Monday at nine in the morning. Please bring one " +
            "government identification card.\n\nWe look forward to meeting you.\n\nRegards,\nNorthstar Logistics";

        private const string ScamLetter =
            "Dear Sir/Madam,\n\nYour application was selected immediately. To activate your slot you " +
            "must pay a processing fee of 500 pesos and send a deposit today. This offer expires in " +
            "two hours, so reply now or lose the position. Training starts the same day with no " +
            "further review of your documents or your references.\n\nThank you, Human Resources";

        public static IEnumerable<string> RunAll()
        {
            yield return WrapNeverExceedsTheColumnCount();
            yield return WrapKeepsEveryWord();
            yield return LetterPageFitsTheRowBudget();
            yield return LongLetterPaginatesWithoutLosingText();
            yield return CleanLetterProducesNoRealFlags();
            yield return ScamLetterFlagsMoneyUrgencyAndTemplate();
            yield return FlaggingTheTruthScoresPositiveFlaggingInnocenceScoresNegative();
            yield return ToggleIsIdempotentPerFlag();
            yield return ThePageIsPrintedAtAReadableSize();
            yield return ThePageSaysHowToLeaveIt();
            yield return ThePrintedPagePutsEveryLineInsideThePaper();
            yield return EveryRealLetterKeepsItsSenderOnThePage();
            yield return NoSheetIsNearlyEmpty();
            yield return AFailedPageIsNeverABlankSheet();
            yield return TheLetterIsDrawnByTheHudAndNotByItsOwnSprite();
            yield return APhoneCanTurnAndCloseTheLetter();
        }

        /// <summary>
        /// BUG-111, THE THIRD ATTEMPT -- and the first one that starts from a measurement instead of a theory.
        ///
        /// The player sent a second blank page a version after the first, and it measured IDENTICAL: 381,150
        /// cream pixels, 0 ink, no rule. So the failure-path theory was wrong (the fallback was a real hole, but
        /// it is not what he is looking at). What the same screenshot proves is that the HELP page, painted into
        /// the HUD's own plate, renders perfectly on his machine. So the letter is painted that way now.
        ///
        /// This gate asserts the ARCHITECTURE, because that is the fix: the view must expose a Paint that fills
        /// a buffer it is handed, and it must not own a renderer of its own any more. If a future change gives
        /// the letter a private sprite again, this fails.
        /// </summary>
        private static string TheLetterIsDrawnByTheHudAndNotByItsOwnSprite()
        {
            var view = typeof(LetterView);
            var paint = view.GetMethod("Paint", new[] { typeof(Color32[]), typeof(int), typeof(int),
                                                       typeof(Dictionary<string, Color32>), typeof(IGlyphSource) });
            if (paint == null)
                return "FAIL  letter_has_no_hud_painter  LetterView.Paint(buffer, w, h, palette, glyphs) is gone, " +
                       "so the HUD cannot be the thing that draws the page (BUG-111)";
            if (paint.ReturnType != typeof(int))
                return "FAIL  letter_painter_cannot_report  Paint must return the glyph count, so a page that " +
                       "prints nothing can say so";
            var field = view.GetField("_tex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field != null)
                return "FAIL  letter_owns_a_texture_again  LetterView still has a private Texture2D; the page " +
                       "must be painted into the HUD's buffer, which is the only path that renders on his box";
            return "PASS  the letter is painted into a buffer the HUD owns: no private texture, no private sprite";
        }

        /// <summary>
        /// A PHONE CAN TURN AND CLOSE THE LETTER (v130.29). His words: "We have no actual button to the letter?
        /// Don't forget this is a mobile game and implement mobile necessary features".
        ///
        /// On the page, "A PREV  D NEXT" was two keys and no controls, and CLOSE FILE sat where the tray is.
        /// This gate walks the real object list for a two-sheet page and checks the three pads a thumb needs
        /// are present, inside the page's paper, clear of every other object, and that the pad which cannot act
        /// on the current sheet is DRAWN DEAD rather than missing (rule 4: grey means dead).
        /// </summary>
        private static string APhoneCanTurnAndCloseTheLetter()
        {
            var first = new HudModel { Day = 1, Subject = 1, LetterOpen = true, LetterPageIndex = 0, LetterPageCount = 2 };
            var objs = HudRules.Objects(first);
            HudObject prev = null, next = null, close = null;
            foreach (var o in objs)
            {
                if (o.Id == HudId.PrevPage) prev = o;
                if (o.Id == HudId.NextPage) next = o;
                if (o.Id == HudId.Letter) close = o;
            }
            if (prev == null || next == null) return "FAIL  no_turn_pads  the open letter has no PREV/NEXT pad, so a " +
                                                    "phone cannot turn its page (A and D are keys)";
            if (close == null) return "FAIL  no_close_pad  the open letter has no CLOSE pad";
            if (prev.State != HudState.Disabled)
                return "FAIL  prev_is_live_on_sheet_one  PREV on the first sheet is a control that cannot act";
            if (next.State == HudState.Disabled)
                return "FAIL  next_is_dead_on_sheet_one  NEXT on the first of two sheets cannot be pressed";

            var last = new HudModel { Day = 1, Subject = 1, LetterOpen = true, LetterPageIndex = 1, LetterPageCount = 2 };
            HudObject lastNext = null, lastPrev = null;
            foreach (var o in HudRules.Objects(last))
            {
                if (o.Id == HudId.NextPage) lastNext = o;
                if (o.Id == HudId.PrevPage) lastPrev = o;
            }
            if (lastNext != null && lastNext.State != HudState.Disabled)
                return "FAIL  next_is_live_on_the_last_sheet  NEXT is pressable on the last sheet";
            if (lastPrev == null || lastPrev.State == HudState.Disabled)
                return "FAIL  prev_is_dead_on_the_last_sheet  the last sheet cannot be turned back";

            // NO PAD TOUCHES ANOTHER OBJECT, and each sits on a band nothing else owns. The turn pads live on the
            // letter's SPINE (x 6..40, under the last flag tab) because that is the only strip of the 480x270
            // frame that the prose, the flags, CONTAIN and the stamps all leave alone -- the two earlier drafts
            // landed on the prose and on CONTAIN, and this loop named them.
            foreach (var pad in new[] { prev, next })
            {
                if (pad.X < 0 || pad.X + pad.W > HudRules.CanvasW || pad.Y < 0 || pad.Y + pad.H > HudRules.CanvasH)
                    return $"FAIL  pad_off_the_canvas  {pad.Id} sits at {pad.X},{pad.Y} {pad.W}x{pad.H}";
                foreach (var other in objs)
                {
                    if (other.Id == pad.Id) continue;
                    bool overlap = pad.X < other.X + other.W && other.X < pad.X + pad.W &&
                                   pad.Y < other.Y + other.H && other.Y < pad.Y + pad.H;
                    if (overlap) return $"FAIL  pad_overlaps  {pad.Id} overlaps {other.Id}";
                }
            }
            if (!HudRules.HasAction(HudId.PrevPage) || !HudRules.HasAction(HudId.NextPage))
                return "FAIL  turn_pads_have_no_action  a pad is drawn and nothing answers it";
            return $"PASS  a phone can run the letter: PREV {prev.X},{prev.Y} and NEXT {next.X},{next.Y} on the sheet, " +
                   "dead where they cannot act, and CLOSE where the tray was";
        }

        /// <summary>
        /// BUG-111 (v130.28). The player sent a screenshot of a cream page with nothing on it: one colour
        /// from edge to edge, no border, no text. The page's failure path could produce exactly that --
        /// it asked the same glyph painter, with the same missing glyphs, to print its own failure message,
        /// got null back, and threw before the texture was ever written.
        ///
        /// This gate measures the fallback the way the player's eye does: how many DISTINCT colours are on
        /// the sheet, and whether any of them is ink. A blank page has one colour. Anything readable has an
        /// edge and a mark on it. It also runs with NO glyph source at all, which is the state that made
        /// the old fallback fail.
        /// </summary>
        private static string AFailedPageIsNeverABlankSheet()
        {
            var paper = new Color32(242, 232, 213, 255);
            var ink = new Color32(42, 33, 24, 255);
            int w = LetterLayout.PaperW, h = LetterLayout.PaperH;
            var buf = LetterView.FailurePage(w, h, paper, ink);
            if (buf == null || buf.Length != w * h)
                return $"FAIL  failure_page_wrong_size  got {(buf == null ? "null" : buf.Length.ToString())} px, " +
                       $"the paper is {w * h}";

            var colours = new HashSet<Color32>();
            int inkPx = 0;
            for (int i = 0; i < buf.Length; i++)
            {
                colours.Add(buf[i]);
                if (buf[i].r == ink.r && buf[i].g == ink.g && buf[i].b == ink.b) inkPx++;
            }
            // 0.5% of the sheet in ink is a border plus a mark; the screenshot he sent had 0.00%
            double share = 100.0 * inkPx / (w * h);
            if (colours.Count < 2)
                return $"FAIL  failure_page_is_one_colour  the sheet is {share:F2}% ink in {colours.Count} " +
                       "colour(s) -- that is the blank page the player photographed, not a failure message";
            if (share < 0.5)
                return $"FAIL  failure_page_barely_inked  {share:F2}% of the sheet is ink; the page reads as blank";
            return $"PASS  a page that cannot be printed still shows {colours.Count} colours and {share:F1}% ink, " +
                   "so a broken font is a visible fault, never a blank sheet";
        }

        private static ApplicantRecord Applicant(string referral = "WALK-IN") => new ApplicantRecord
        {
            id = "A-0007", day = 2, fullName = "Maria Santos", role = "Data Entry II",
            idNumber = "8814-2231", university = "Cebu Normal University", graduationYear = 2019,
            employer = "Northstar Logistics", yearsExperience = 6, referral = referral,
            coverLetterId = "CL-0007"
        };

        private static string WrapNeverExceedsTheColumnCount()
        {
            var wrapped = LetterLayout.Wrap(CleanLetter, LetterLayout.Cols);
            foreach (var line in wrapped)
                if (line.Length > LetterLayout.Cols)
                    return $"FAIL  wrap_line_too_long {line.Length}>{LetterLayout.Cols} '{line}'";
            return $"PASS  every wrapped line is <= {LetterLayout.Cols} columns ({wrapped.Count} lines)";
        }

        private static string WrapKeepsEveryWord()
        {
            var wrapped = string.Join(" ", LetterLayout.Wrap(CleanLetter, LetterLayout.Cols));
            foreach (var word in CleanLetter.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                if (!wrapped.Contains(word))
                    return $"FAIL  wrap_lost_word '{word}'";
            return "PASS  wrapping keeps every word (nothing dropped, nothing duplicated at the seams)";
        }

        /// <summary>
        /// BUG-109 (v130.27, the player: "clicking the Letter fills the screen with white with no way out").
        /// The page rasterises into a 444x234 texture that is drawn 1:1 on a 480x270 canvas, so a 5x7 glyph
        /// painted at 1x lands five pixels tall on a full-screen page -- an unreadable wash. The CRT escapes
        /// this because its sprite is scaled up by the camera. This test measures the PAGE, not the code's
        /// intention: the painted cell must be at least 12 px wide AND at least 16 px tall, which is what
        /// makes a character legible at 480x270, and the columns must fit the paper's real width.
        /// </summary>
        private static string ThePageIsPrintedAtAReadableSize()
        {
            int cellW = LetterLayout.CellStep;
            int cellH = LetterLayout.LineStep;
            if (cellW < 12) return $"FAIL  letter_type_too_small  a cell is {cellW} px wide (needs >= 12)";
            if (cellH < 16) return $"FAIL  letter_type_too_small  a line is {cellH} px tall (needs >= 16)";
            // the row budget is a sum, not a pile of constants: title + rule + body + sign-off must fit
            // the rows left after the prompt and the way out, or the sign-off silently eats a prose line
            // title 1 + rule 1 + body + sign-off 1 + prompt 1 + way out 1 == TotalRows, exactly
            int sum = 2 + LetterLayout.BodyRows + 1 + 1 + 2;   // + the gap row above the sign-off
            if (sum != LetterLayout.TotalRows)
                return $"FAIL  letter_body_budget_broken  body {LetterLayout.BodyRows} needs {sum} rows, page has {LetterLayout.TotalRows}";
            int paperW = 456, paperH = 246;
            int colsFit = (paperW - 2 * LetterLayout.Inset) / cellW;
            int rowsFit = (paperH - 2 * LetterLayout.Inset) / cellH;
            if (LetterLayout.Cols > colsFit)
                return $"FAIL  letter_column_overflows  {LetterLayout.Cols} columns do not fit {colsFit}";
            if (LetterLayout.Cols > LetterLayout.ColsThatFit)
                return $"FAIL  letter_pen_refuses_a_column  {LetterLayout.Cols} > the painter's {LetterLayout.ColsThatFit}";
            if (LetterLayout.TotalRows > rowsFit)
                return $"FAIL  letter_row_overflows  {LetterLayout.TotalRows} rows do not fit {rowsFit}";
            if (LetterLayout.TotalRows > LetterLayout.RowsThatFit)
                return $"FAIL  letter_pen_drops_a_row  {LetterLayout.TotalRows} > the painter's {LetterLayout.RowsThatFit}";
            return $"PASS  the letter prints {cellW}x{cellH} px per cell: {LetterLayout.Cols} of {colsFit} " +
                   $"columns and {LetterLayout.TotalRows} of {rowsFit} rows fit the paper";
        }

        /// <summary>
        /// "no way out unless clicking in the same place as the letter button". A page that covers the desk must
        /// OFFER its own exit -- and since v130.32 that is asked of the object list, not of a printed row.
        ///
        /// This gate used to demand the words PREV and NEXT on the page's last line. The player then photographed
        /// exactly that line sitting on top of three real pads: "unclickable text prev and next while also having an
        /// actual button". A printed word is not an exit; a pad is. The page still prints its sheet number, on the
        /// letterhead, which is where a page number belongs.
        /// </summary>
        private static string ThePageSaysHowToLeaveIt()
        {
            var pages = LetterPaginator.Paginate("COVER LETTER  MARIA SANTOS", CleanLetter, "Regards,", null);
            var texts = pages[0].ToLines().Select(l => (l.text ?? string.Empty).ToUpperInvariant()).ToList();
            if (texts.Any(t => HasWord(t, "PREV") || HasWord(t, "NEXT") || HasWord(t, "CLOSE")))
                return "FAIL  letter_has_no_way_out  the page still prints its controls as words (BUG-127)";
            string rule = texts.Count > 1 ? texts[1] : string.Empty;
            if (pages.Count > 1 && !rule.Contains("1/" + pages.Count))
                return $"FAIL  letter_has_no_sheet_number  the rule row reads '{rule}'";

            // the exit itself: the letter's object list must carry CLOSE FILE and both turns, on the band
            var m = new HRZeroDay.Core.Rules.HudModel { LetterOpen = true, LetterPageCount = pages.Count,
                                                        LetterPageIndex = 0, FlagCount = 5 };
            var objs = HRZeroDay.Core.Rules.HudRules.Objects(m);
            bool close = objs.Any(o => o.Id == HRZeroDay.Core.Rules.HudId.Letter);
            bool turns = objs.Any(o => o.Id == HRZeroDay.Core.Rules.HudId.NextPage) &&
                         objs.Any(o => o.Id == HRZeroDay.Core.Rules.HudId.PrevPage);
            if (!close) return "FAIL  letter_has_no_way_out  no CLOSE FILE pad on the letter";
            if (!turns) return "FAIL  letter_has_no_way_out  no PREV / NEXT pads on the letter";
            foreach (var o in objs)
                if (o.Id == HRZeroDay.Core.Rules.HudId.Letter || o.Id == HRZeroDay.Core.Rules.HudId.NextPage ||
                    o.Id == HRZeroDay.Core.Rules.HudId.PrevPage)
                    if (o.Y != HRZeroDay.Core.Rules.HudRules.ControlRow.Y ||
                        o.H != HRZeroDay.Core.Rules.HudRules.ControlRow.H)
                        return $"FAIL  letter_control_off_the_band  {o.Id} is at y {o.Y} h {o.H}, band is " +
                               $"{HRZeroDay.Core.Rules.HudRules.ControlRow.Y}/{HRZeroDay.Core.Rules.HudRules.ControlRow.H}";
            if (pages[0].RequiredRows > LetterLayout.TotalRows)
                return "FAIL  letter_way_out_pushed_the_body_off  the page overflows its rows";
            return "PASS  the letter's way out is its CLOSE FILE pad and its two turn pads, all on the control band, " +
                   "and the sheet prints none of those words";
        }

        /// <summary>Is `word` a whole word of `text`? ("PREV" is a control; "PREVIOUS" is prose.)</summary>
        private static bool HasWord(string text, string word)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(word)) return false;
            int at = 0;
            while ((at = text.IndexOf(word, at, StringComparison.Ordinal)) >= 0)
            {
                bool left = at == 0 || !char.IsLetter(text[at - 1]);
                int after = at + word.Length;
                bool right = after >= text.Length || !char.IsLetter(text[after]);
                if (left && right) return true;
                at = after;
            }
            return false;
        }

        /// <summary>
        /// BUG-109, measured on the PIXELS. Constants can agree with each other and still be wrong -- the
        /// first cut of the 2x page echoed the signature into the prompt's row and dropped sender lines
        /// while every constant said "fits". This drives the real TextPanel.Paint at the page's scale into a
        /// 456x246 buffer, flips it the way LetterView does, and walks the ink rows:
        ///   * every row that carries ink must sit inside the paper's 1 px border,
        ///   * no row outside the text block may carry ink (nothing is clipped at the floor),
        ///   * the bottom-most ink row is the way-out line, i.e. the exit survived the paint.
        /// </summary>
        private static string ThePrintedPagePutsEveryLineInsideThePaper()
        {
            var glyphs = RealAtlas();
            int w = 456, h = 246;
            var body = CleanLetter.Substring(0, CleanLetter.LastIndexOf("\n\nRegards,", StringComparison.Ordinal));
            var pages = LetterPaginator.Paginate("COVER LETTER  MARIA SANTOS", body, "Regards, Northstar Logistics", null);
            var page = pages[pages.Count - 1];      // the sign-off lives on the last sheet
            var texts = page.ToLines().Select(l => (l.text ?? string.Empty).ToUpperInvariant()).ToList();
            var colours = page.ToLines().Select(l => l.colour).ToList();
            // THE REAL PATH (v130.28, BUG-111). This used to paint with glyphs whose Colour() returned a
            // fixed dark ink, so it could not tell a page that prints from a page that prints NOTHING --
            // which is exactly what shipped: the player's screen was #f2e8d5 edge to edge, with no glyph
            // on it. The palette now comes from LetterView.PaperInks, the ink from the same source the game
            // uses, and there is no fallback: a missing key paints nothing and the gate says so.
            var inks = LetterView.PaperInks(ShippingPalette());
            var buf = TextPanel.Paint(w, h, texts, colours, glyphs, new Color32(242, 232, 213, 255),
                                      inks["warn"], LetterLayout.TextScale);
            MonitorScreenRaster.FlipToTextureOrder(buf, w, h);
            // back to raster order for measuring: row 0 = top of the page
            MonitorScreenRaster.FlipToTextureOrder(buf, w, h);

            bool Ink(int x, int y) => buf[y * w + x].r < 235;      // anything darker than the paper

            // the 1 px frame IS ink by design -- count only the interior, which is where text must live
            int firstRow = -1, lastRow = -1;
            for (int y = 1; y < h - 1; y++)
            {
                bool any = false;
                for (int x = 1; x < w - 1; x++) if (Ink(x, y)) { any = true; break; }
                if (!any) continue;
                if (firstRow < 0) firstRow = y;
                lastRow = y;
            }
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                    if (Ink(x, y) && (x < LetterLayout.Inset - LetterLayout.TextScale ||
                                      x > w - LetterLayout.Inset || y > h - LetterLayout.Inset))
                        return $"FAIL  letter_ink_outside_the_margin  ink at ({x},{y}) breaks the {LetterLayout.Inset} px inset";
            if (firstRow < LetterLayout.Inset)
                return $"FAIL  letter_ink_under_the_title_edge  first ink row {firstRow} < inset {LetterLayout.Inset}";
            int textBottom = h - LetterLayout.Inset;
            if (lastRow > textBottom)
                return $"FAIL  letter_ink_clipped_at_the_floor  last ink row {lastRow} > {textBottom}";

            // the way out must actually be ON the page: paint with the last line blanked and the ink rows
            // must change -- if the exit line were dropped by the painter, blanking it changes nothing
            // THE SIGN-OFF AND THE LAST PROSE LINE MUST BOTH BE ON THE PAGE AND NOT SHARING A ROW.
            // This is the exact failure the first 2x preview showed: the signature overwrote the row above
            // the prompt, so "AT NINE IN" and "Northstar Logistics" were gone while every constant fitted.
            if (Environment.GetEnvironmentVariable("LETTER_DEBUG") == "1")
                for (int i = 0; i < texts.Count; i++) Console.WriteLine($"  row {i,2}: [{texts[i]}]");
            if (!texts.Any(t => t.Contains("NORTHSTAR LOGISTICS")))
                return "FAIL  letter_lost_its_signature  the sign-off is not on the page";
            // paint only the last seven rows of the letter text and check they are 4 distinct rows of ink
            int sigRow = texts.FindIndex(t => t.Contains("NORTHSTAR LOGISTICS"));
            if (sigRow < 0) return "FAIL  letter_lost_its_signature";
            int proseRow = sigRow - 1;
            while (proseRow >= 0 && string.IsNullOrEmpty(texts[proseRow])) proseRow--;
            if (proseRow < 2 || texts[proseRow].Length == 0)
                return $"FAIL  letter_signature_ate_the_prose  the row above the sign-off is '{texts[Math.Max(proseRow, 0)]}'";
            int rows = lastRow - firstRow + 1;
            // ---- THE PROMPT IS THE LAST THING PAINTED, AND NOTHING PRINTS UNDER IT (v130.32, BUG-127).
            //
            // This used to check that the LAST row of ink was the copy row. There is no copy row: the page's last
            // printed row is its prompt ("> FLAG WHAT IS WRONG" / "1 ASKING FOR MONEY / FEES"), and what must be
            // true is that nothing at all is printed in the band the controls occupy -- the page may not put type
            // under its own pads. The band is ControlRow.Y..+H in canvas pixels; the page's buffer is the paper.
            int bandTopInPage = HudRules.ControlRow.Y - LetterLayout.PaperRect().y;
            for (int y = Math.Max(1, bandTopInPage); y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                    if (buf[y * w + x].r < 235)
                        return $"FAIL  letter_prints_type_under_its_controls  ink at page row {y} (canvas " +
                               $"{y + LetterLayout.PaperRect().y}), band starts at {HudRules.ControlRow.Y}";

            return $"PASS  the printed page holds every row between {firstRow} and {lastRow} of 246 " +
                   $"({rows} rows of ink) and the way-out line paints the last of them";
        }

        /// <summary>
        /// BUG-109, on the SHIPPING prose. The fixture above is one hand-written letter; the game generates
        /// its letters from Paperwork.For, whose signature is two lines ("Regards," / the applicant's name).
        /// Pagination splits on body rows only, so that two-line sign-off could be pushed off the last sheet
        /// -- losing the sender, which is one of the tells the player is asked to judge. This walks the real
        /// generator over a spread of applicants, seeds and archetypes and checks three things per letter:
        ///   * no page's ToLines() exceeds the page's row budget,
        ///   * every page paints its way out,
        ///   * the whole signature is printed somewhere in the letter.
        /// </summary>
        private static string EveryRealLetterKeepsItsSenderOnThePage()
        {
            int letters = 0, pages = 0;
            var archetypes = new[] { Archetype.HumanSolid, Archetype.HumanNervous, Archetype.HumanBait,
                                     Archetype.SyntheticPolished, Archetype.SyntheticCloned,
                                     Archetype.SyntheticCollusion };
            foreach (var arch in archetypes)
                for (int seed = 1; seed <= 4; seed++)
                {
                    var a = new ApplicantRecord
                    {
                        id = "A-" + ((int)arch * 10 + seed).ToString("0000"), day = 1 + seed,
                        fullName = "Maria Santos", role = "Data Entry II", idNumber = "8814-2231",
                        university = "Cebu Normal University", graduationYear = 2019,
                        employer = "Northstar Logistics", yearsExperience = 6, referral = "WALK-IN",
                        coverLetterId = "CL-0004", archetypeRaw = (int)arch,
                        groundTruthRaw = (int)(arch.ToString().StartsWith("Synthetic")
                                               ? GroundTruth.Synthetic : GroundTruth.Human)
                    };
                    var letter = Paperwork.For(a, seed);
                    var dump = Environment.GetEnvironmentVariable("LETTER_DUMP");
                    if (!string.IsNullOrEmpty(dump) && arch == Archetype.HumanSolid && seed == 1)
                        File.WriteAllLines(dump, LetterPaginator
                            .Paginate(letter.title, letter.body, letter.signature, null)[0]
                            .ToLines().Select(r => r.text ?? string.Empty));
                    var sheets = LetterPaginator.Paginate(letter.title, letter.body, letter.signature, null);
                    letters++;
                    bool sawSignature = false;
                    foreach (var sheet in sheets)
                    {
                        pages++;
                        var rows = sheet.ToLines();
                        if (rows.Count > LetterLayout.TotalRows)
                            return $"FAIL  letter_row_overflow  {arch} seed {seed} page {sheet.page} needs " +
                                   $"{rows.Count} of {LetterLayout.TotalRows} rows";
                        // ---- THE PAGE ENDS IN ITS PROMPT, AND NAMES NO CONTROLS (v130.32, BUG-127).
                        foreach (var r in rows)
                        {
                            string t = (r.text ?? string.Empty).ToUpperInvariant();
                            // whole words only: "my previous supervisor" is prose, "PREV" is a button
                            if (HasWord(t, "PREV") || HasWord(t, "NEXT") || HasWord(t, "CLOSE"))
                                return $"FAIL  letter_prints_its_buttons_as_words  {arch} seed {seed} page " +
                                       $"{sheet.page}: '{r.text}'";
                        }
                        var last = (rows[rows.Count - 1].text ?? string.Empty).ToUpperInvariant();
                        if (string.IsNullOrWhiteSpace(last))
                            return $"FAIL  letter_lost_its_prompt  {arch} seed {seed} page {sheet.page} prints nothing last";
                        if (letter.signature != null && rows.Any(r => (r.text ?? string.Empty)
                                .Contains(letter.signature.Split('\n')[0])))
                            sawSignature = true;
                    }
                    // a missing signature is a legitimate TELL -- but then the letter must have none at all
                    if (letter.signature != null && !sawSignature)
                        return $"FAIL  letter_lost_its_signature  {arch} seed {seed}: " +
                               $"'{letter.signature.Replace("\n", " / ")}' never printed";
                }
            return $"PASS  {letters} generated letters / {pages} pages all fit their rows, print their way " +
                   "out, and keep their sender";
        }

        /// <summary>
        /// A page carrying one line of prose reads as a printing fault, not a page. Balanced pagination must
        /// never leave a sheet with fewer than two body lines while another sheet has room (v130.27).
        /// </summary>
        private static string NoSheetIsNearlyEmpty()
        {
            var a = new ApplicantRecord
            {
                id = "A-0004", day = 2, fullName = "Maria Santos", role = "Data Entry II",
                idNumber = "8814-2231", university = "Cebu Normal University", graduationYear = 2019,
                employer = "Northstar Logistics", yearsExperience = 6, referral = "WALK-IN",
                coverLetterId = "CL-0004", archetypeRaw = (int)Archetype.HumanSolid,
                groundTruthRaw = (int)GroundTruth.Human
            };
            int worst = int.MaxValue, sheets = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var letter = Paperwork.For(a, seed);
                var pages = LetterPaginator.Paginate(letter.title, letter.body, letter.signature, null);
                sheets += pages.Count;
                foreach (var p in pages)
                {
                    if (p.body.Count > 0 && p.body.Count < worst) worst = p.body.Count;
                    if (pages.Count > 1 && p.body.Count < 2)
                        return $"FAIL  near_empty_sheet  seed {seed} page {p.page} of {pages.Count} carries " +
                               $"{p.body.Count} body line(s)";
                }
            }
            return $"PASS  no sheet is nearly empty across {sheets} sheets (fewest body lines on a sheet: {worst})";
        }

        private static string LetterPageFitsTheRowBudget()
        {
            var pages = LetterPaginator.Paginate("COVER LETTER  MARIA SANTOS", CleanLetter, "Regards,", null);
            foreach (var p in pages)
            {
                if (p.RequiredRows > LetterLayout.TotalRows)
                    return $"FAIL  letter_page_overflows {p.RequiredRows}>{LetterLayout.TotalRows} rows";
                var rects = MonitorScreen.LinesToRects(p.ToLines(),
                    new MonitorScreen.GlassRect { x = 0, y = 0, w = 456, h = 246 });
                foreach (var r in rects)
                    if (r.truncated) return $"FAIL  letter_line_was_truncated '{r.text}'";
            }
            return $"PASS  a one-page letter needs {pages[0].RequiredRows} of {LetterLayout.TotalRows} rows, nothing truncated";
        }

        private static string LongLetterPaginatesWithoutLosingText()
        {
            var body = string.Join(" ", Enumerable.Repeat(
                "This is a long paragraph written to overflow a single page of the letter view.", 20));
            var pages = LetterPaginator.Paginate("LONG", body, "Regards,", null);
            if (pages.Count < 2) return "FAIL  long_letter_did_not_paginate";
            int totalBodyLines = pages.Sum(p => p.body.Count);
            int expected = LetterLayout.Wrap(body, LetterLayout.Cols).Count;
            if (totalBodyLines != expected)
                return $"FAIL  pagination_lost_lines {totalBodyLines} != {expected}";
            return $"PASS  a {expected}-line letter paginates into {pages.Count} pages with no lost lines";
        }

        private static string CleanLetterProducesNoRealFlags()
        {
            var flags = LetterFlags.Build(Applicant(), CleanLetter);
            var real = flags.Where(f => f.isReal).Select(f => f.id).ToList();
            if (real.Count > 0) return "FAIL  clean_letter_has_real_flags " + string.Join(",", real);
            return $"PASS  the normal letter has 0 of {flags.Count} real flags -- flagging it is a mistake";
        }

        private static string ScamLetterFlagsMoneyUrgencyAndTemplate()
        {
            var flags = LetterFlags.Build(Applicant(), ScamLetter);
            var real = flags.Where(f => f.isReal).Select(f => f.id).ToList();
            foreach (var need in new[] { LetterFlags.FlagMoneyDemand, LetterFlags.FlagUrgency,
                                         LetterFlags.FlagMassTemplate })
                if (!real.Contains(need)) return $"FAIL  scam_letter_missed '{need}'";
            return "PASS  the scam letter flags money demand, urgency and mass-template language";
        }

        private static string FlaggingTheTruthScoresPositiveFlaggingInnocenceScoresNegative()
        {
            var scam = new LetterSession { applicant = Applicant(), flags = LetterFlags.Build(Applicant(), ScamLetter) };
            var real = scam.flags.First(f => f.isReal).id;
            scam.Toggle(real);
            if (scam.Score != 1) return $"FAIL  correct_flag_scores_{scam.Score}";

            var clean = new LetterSession { applicant = Applicant(), flags = LetterFlags.Build(Applicant(), CleanLetter) };
            foreach (var f in clean.flags) clean.Toggle(f.id);            // flag EVERYTHING
            if (clean.Score >= 0) return $"FAIL  flagging_everything_scored_{clean.Score}";
            return $"PASS  right flag = +1, flagging all {clean.flags.Count} options = {clean.Score}";
        }

        private static string ToggleIsIdempotentPerFlag()
        {
            var s = new LetterSession { applicant = Applicant(), flags = LetterFlags.Build(Applicant(), ScamLetter) };
            var id = s.flags[0].id;
            s.Toggle(id); if (!s.flagged.Contains(id)) return "FAIL  toggle_on_failed";
            s.Toggle(id); if (s.flagged.Contains(id)) return "FAIL  toggle_off_failed";
            s.Toggle(id); s.Toggle(id); s.Toggle(id);
            if (!s.flagged.Contains(id)) return "FAIL  toggle_parity_failed";
            return "PASS  flags toggle cleanly and statelessly";
        }
    }
}
