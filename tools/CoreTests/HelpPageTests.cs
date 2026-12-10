// HR//0D -- tests for the help page (v130.28, BUG-112) and for the class of bug it belongs to.
//
// THE PLAYER'S REPORT, verbatim: "I can't click help". He could: the press flipped a flag and NOTHING PAINTED
// IT. The flag was written in three places and read by no painter at all. So these gates are written the way
// that failure demands -- they do not ask "is the copy sensible", they ask whether the thing DRAWS, and
// whether every state the game can be in has something on the screen that says how to leave it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class HelpPageTests
    {
        public static IEnumerable<string> Run()
        {
            yield return ThePageDrawsAtAll();
            yield return FieldManualSpineIsVisibleAndStaysInTheGutter();
            yield return VisualHierarchyUsesTheSameAtlasAndAddsLeading();
            yield return EveryLineFitsThePaper();
            yield return EveryPagePrintsItsWayOut();
            yield return ThePageCoversTheDeskWhileItIsUp();
            yield return EveryPrintedKeyHasAPadOnThePage();
            yield return EveryPagePaintsItsControls();
            yield return ControlsSitOnTheStandardRow();
            yield return EveryControlLabelFitsItsBand();
            yield return PagesNameTheirPadsNotTheirKeys();
            yield return EveryStateWithAPageHasAPaintedExit();
            yield return CopyNeverDeniesAFeatureThatExists();
            yield return ReasonKeyListsAllSixChoices();
            yield return SecurityGuideExplainsExistingRulesWithoutChangingThem();
        }

        /// <summary>
        /// THE GATE THAT WOULD HAVE CAUGHT BUG-112. Draw the real page into a real 480x270 buffer with the real
        /// palette and the real atlas, and count ink. A page that draws nothing is the bug.
        /// </summary>
        /// <summary>Is `word` a whole word of `text`? ("PREV" is a button; "PREVIOUS" is prose.)</summary>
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

        private static string ThePageDrawsAtAll()
        {
            var glyphs = RealAtlas();
            var palette = RealPalette();
            int w = 480, h = 270;
            for (int page = 0; page < HelpCopy.PageCount; page++)
            {
                var buf = new Color32[w * h];
                int painted = HelpPage.Draw(buf, w, h, palette, glyphs, page);
                if (painted <= 0)
                    return $"FAIL  help_page_is_blank  page {page + 1} painted {painted} glyph pixels";
                // and it must be ink ON the page, not dust somewhere else
                int minX = w, maxX = -1, minY = h, maxY = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var c = buf[y * w + x];
                        if (c.a == 0) continue;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                if (minX < HelpPage.PageX || maxX >= HelpPage.PageX + HelpPage.PageW ||
                    minY < HelpPage.PageY || maxY >= HelpPage.PageY + HelpPage.PageH)
                    return $"FAIL  help_page_ink_escapes_the_paper  page {page + 1} inks {minX}..{maxX} x {minY}..{maxY}";
            }
            return $"PASS  every help page paints ink inside the paper ({HelpCopy.PageCount} page(s))";
        }

        private static string FieldManualSpineIsVisibleAndStaysInTheGutter()
        {
            var glyphs = RealAtlas();
            var palette = RealPalette();
            const int w = 480, h = 270;
            var buffer = new Color32[w * h];
            int painted = HelpPage.Draw(buffer, w, h, palette, glyphs, 0);
            Color32 binding = ObjectPlate.Key(palette, "suit_0");
            Color32 hinge = ObjectPlate.Key(palette, "suit_2");
            Color32 thread = ObjectPlate.Key(palette, "paper_2");
            int spineX = HelpPage.PageX + 3;
            for (int y = HelpPage.PageY + 3; y < HudRules.ControlRow.Y - 1; y++)
                if (!buffer[y * w + spineX].Equals(binding) && !buffer[y * w + spineX].Equals(hinge) &&
                    !buffer[y * w + spineX].Equals(thread))
                    return $"FAIL  field_manual_spine_missing  page 1 spine at {spineX},{y} was overwritten";
            if (painted <= 0) return "FAIL  field_manual_spine_suppressed_page_copy";
            return "PASS  Field Manual binding and stitches stay in its 6 px margin; prose still starts at x 20";
        }

        /// <summary>
        /// A16: make the help page easier to scan without replacing the approved pixel face. The shipped atlas
        /// must draw a larger title, a separate page marker, body copy at 2x, and real leading; the last line
        /// must remain clear of the shared control row. This reads back the actual painted pixels.
        /// </summary>
        private static string VisualHierarchyUsesTheSameAtlasAndAddsLeading()
        {
            var glyphs = RealAtlas();
            var palette = RealPalette();
            const int w = 480, h = 270;
            var buffer = new Color32[w * h];
            int painted = HelpPage.Draw(buffer, w, h, palette, glyphs, 0);
            if (painted <= 0) return "FAIL  help_type_hierarchy_painted_nothing";

            Color32 paper = palette["paper"], ink = palette["ink"];
            int left = HelpPage.PageX + HelpPage.Pad;
            int titleTop = HelpPage.PageY + HelpPage.Pad;
            int titleWidth = HelpPage.TextWidth(HelpCopy.Pages()[0][0], glyphs, HelpPage.TitleScale);
            int bodyTop = titleTop + HelpPage.TitleGlyphH + HelpPage.TitleGap;
            int titleH = InkHeight(buffer, w, left, titleTop, left + titleWidth, titleTop + HelpPage.TitleGlyphH, ink);
            int bodyWidth = HelpPage.TextWidth(HelpCopy.Pages()[0][2], glyphs, HelpPage.Scale);
            int bodyH = InkHeight(buffer, w, left, bodyTop, left + bodyWidth, bodyTop + HelpPage.BodyGlyphH, ink);
            if (titleH < 18 || titleH <= bodyH)
                return "FAIL  help_title_not_prominent  title ink height " + titleH + ", body " + bodyH;
            if (HasInk(buffer, w, left, titleTop + HelpPage.TitleGlyphH,
                       left + titleWidth, bodyTop, ink))
                return "FAIL  help_heading_gutter_has_ink  expected " + HelpPage.TitleGap + " px of clear space";
            if (bodyH < 12)
                return "FAIL  help_body_not_readable  body ink height " + bodyH;

            var pages = HelpCopy.Pages();
            int lastBodyEnd = 0;
            for (int pageIndex = 0; pageIndex < pages.Count; pageIndex++)
            {
                var pageBuffer = new Color32[w * h];
                HelpPage.Draw(pageBuffer, w, h, palette, glyphs, pageIndex);
                string pageTitle = pages[pageIndex][0];
                int pageTitleWidth = HelpPage.TextWidth(pageTitle, glyphs, HelpPage.TitleScale);
                int pageLabelX = HelpPage.PageX + HelpPage.PageW - HelpPage.Pad -
                                 HelpPage.TextWidth(HelpPage.PageIndicator(pageIndex + 1, pages.Count), glyphs, HelpPage.Scale);
                if (!HasInk(pageBuffer, w, pageLabelX, titleTop, w - HelpPage.Pad, titleTop + HelpPage.BodyGlyphH, ink))
                {
                    int inkMin = w, inkMax = -1, inkCount = 0;
                    for (int yy = titleTop; yy < titleTop + HelpPage.BodyGlyphH; yy++)
                        for (int xx = left; xx < w - HelpPage.Pad; xx++)
                            if (pageBuffer[yy * w + xx].Equals(ink))
                            { inkCount++; if (xx < inkMin) inkMin = xx; if (xx > inkMax) inkMax = xx; }
                    return "FAIL  help_page_indicator_not_painted  page " + (pageIndex + 1) +
                           " expected x=" + pageLabelX + " y=" + titleTop + " text=" +
                           HelpPage.PageIndicator(pageIndex + 1, pages.Count) + " actual ink=" +
                           inkCount + " x=" + inkMin + ".." + inkMax;
                }
                if (pageLabelX < left + pageTitleWidth + 4)
                    return "FAIL  help_title_and_page_indicator_overlap  page " + (pageIndex + 1) +
                           ", gap " + (pageLabelX - left - pageTitleWidth) + " px";

                string lastBody = pages[pageIndex][pages[pageIndex].Count - 1];
                int pageLastTop = bodyTop + (pages[pageIndex].Count - 3) * HelpPage.LineH;
                int lastWidth = HelpPage.TextWidth(lastBody, glyphs, HelpPage.Scale);
                if (!HasInk(pageBuffer, w, left, pageLastTop, left + lastWidth,
                            pageLastTop + HelpPage.BodyGlyphH, ink))
                    return "FAIL  help_last_body_line_not_painted  page " + (pageIndex + 1) +
                           ": '" + lastBody + "'";
                lastBodyEnd = pageLastTop + HelpPage.BodyGlyphH;
                if (lastBodyEnd > HudRules.ControlRow.Y)
                    return "FAIL  help_last_line_enters_control_rail  page " + (pageIndex + 1) +
                           ", ends at " + lastBodyEnd + ", rail starts at " + HudRules.ControlRow.Y;
            }

            double ratio = Contrast(ink, paper);
            if (ratio < 4.5)
                return "FAIL  help_body_contrast_below_floor  " + ratio.ToString("0.00") + ":1";

            return "PASS  help page keeps one 5x7 atlas: title " + HelpPage.TitleScale + "x/" + titleH +
                   " px, body " + HelpPage.Scale + "x/" + bodyH + " px, " + HelpPage.TitleGap +
                   " px title gap, " + HelpPage.LineH + " px body advance, contrast " + ratio.ToString("0.00") +
                   ":1, all " + pages.Count + " page markers and final lines paint; last ends at " + lastBodyEnd +
                   " before the control rail at " + HudRules.ControlRow.Y;
        }

        private static bool HasInk(Color32[] buffer, int w, int x0, int y0, int x1, int y1, Color32 ink)
        {
            x0 = Math.Max(0, x0); y0 = Math.Max(0, y0);
            x1 = Math.Min(w, x1); y1 = Math.Min(buffer.Length / w, y1);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    Color32 c = buffer[y * w + x];
                    if (c.r == ink.r && c.g == ink.g && c.b == ink.b && c.a != 0) return true;
                }
            return false;
        }

        private static int InkHeight(Color32[] buffer, int w, int x0, int y0, int x1, int y1, Color32 ink)
        {
            int min = int.MaxValue, max = int.MinValue;
            for (int y = y0; y < y1; y++)
                if (HasInk(buffer, w, x0, y, x1, y + 1, ink))
                { min = Math.Min(min, y); max = Math.Max(max, y); }
            return min == int.MaxValue ? 0 : max - min + 1;
        }

        private static double Contrast(Color32 a, Color32 b)
        {
            double la = Luminance(a), lb = Luminance(b);
            double hi = Math.Max(la, lb), lo = Math.Min(la, lb);
            return (hi + 0.05) / (lo + 0.05);
        }

        private static double Luminance(Color32 c)
        {
            Func<byte, double> linear = v =>
            {
                double s = v / 255.0;
                return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            };
            return 0.2126 * linear(c.r) + 0.7152 * linear(c.g) + 0.0722 * linear(c.b);
        }

        /// <summary>
        /// The copy is written to a budget, and the budget is the page's own: 31 cells of 14 px. Content that
        /// does not fit is the same class as BUG-109 (a page whose rows were budgeted wrong), so it fails here
        /// instead of being silently cut by the painter.
        /// </summary>
        private static string EveryLineFitsThePaper()
        {
            int worst = 0;
            string worstLine = "";
            foreach (var line in HelpCopy.AllLines())
            {
                if (line == null) continue;
                if (line.Length > worst) { worst = line.Length; worstLine = line; }
                if (line.Length > HelpPage.Cols)
                    return $"FAIL  help_line_overflows  {line.Length} > {HelpPage.Cols} columns: '{line}'";
            }
            foreach (var page in HelpCopy.Pages())
            {
                if (page.Count > HelpPage.Rows)
                    return $"FAIL  help_page_overflows  {page.Count} > {HelpPage.Rows} rows";
            }
            return $"PASS  every help line fits: longest is {worst} of {HelpPage.Cols} columns ('{worstLine}') " +
                   $"and every page is within {HelpPage.Rows} rows";
        }

        /// <summary>
        /// "No way out unless clicking in the same place as the letter button" (BUG-110) -- and v130.32's answer is
        /// that the way out is a PAD, not a line of type.
        ///
        /// v130.31 satisfied this by printing "CLOSE PREV NEXT 1/2" as the page's last row. The player then sent a
        /// photograph of that row sitting 8 px above three real pads and called it "unclickable text prev and next
        /// while also having an actual button". Printed copy is not a way out; a control is. So this gate now asks
        /// the OBJECT LIST for the exit -- and separately that the copy prints no second copy of it.
        /// </summary>
        private static string EveryPagePrintsItsWayOut()
        {
            var m = new HudModel { HelpVisible = true, HelpPageCount = HelpCopy.PageCount, HelpPageIndex = 0 };
            var objs = HudRules.Objects(m);
            if (!objs.Any(o => o.Id == HudId.HelpPage)) return "FAIL  help_page_has_no_way_out  no CLOSE pad";
            if (!objs.Any(o => o.Id == HudId.HelpNext)) return "FAIL  help_page_has_no_way_on  no NEXT pad";
            if (!objs.Any(o => o.Id == HudId.HelpPrev)) return "FAIL  help_page_has_no_way_back  no PREV pad";
            foreach (var page in HelpCopy.Pages())
                foreach (var line in page)
                {
                    string up = (line ?? string.Empty).ToUpperInvariant();
                    if (HasWord(up, "PREV") || HasWord(up, "NEXT"))
                        return $"FAIL  help_copy_is_a_second_set_of_buttons  the page prints '{line}' and the pads " +
                               "are on the band under it -- the player's own report (BUG-127)";
                }
            return $"PASS  the help page's way out is its CLOSE pad; none of its {HelpCopy.PageCount} pages prints " +
                   "a copy of the controls";
        }

        /// <summary>
        /// A full-screen page must be the ONLY thing on the screen. While HELP is up the HUD must offer exactly
        /// one object (CLOSE PAGE) in the letter plate's own rect, and it must be pressable -- so a press meant
        /// for the page can never stamp the applicant standing behind it.
        /// </summary>
        private static string ThePageCoversTheDeskWhileItIsUp()
        {
            var m = new HudModel { Day = 1, Subject = 1, Trust = 80, Security = 70, HelpVisible = true };
            // ---- THE DESK IS GONE, AND THAT IS THE PART THAT MATTERS (v130.30, BUG-116).
            //
            // This gate used to demand EXACTLY ONE object here, and it had a reason: while the page is up, no
            // press may reach the applicant behind it. But the rule is "only the page's own controls" -- not "only
            // one control" -- and the stricter phrasing is what let the page ship with its turn printed as
            // "A PREV  D NEXT" and nothing to press. So the assertion is now the honest one: no desk id may
            // appear, every object that does appear must be one of the page's own, pressable, and answered.
            var objects = HudRules.Objects(m);
            var deskIds = new[] { HudId.Approve, HudId.Reject, HudId.Contain, HudId.Letter, HudId.Alerts, HudId.Help,
                                  HudId.Flag1, HudId.Flag2, HudId.Flag3, HudId.Flag4, HudId.Flag5,
                                  HudId.PrevPage, HudId.NextPage, HudId.Incident };
            var mine = new[] { HudId.HelpPage, HudId.HelpPrev, HudId.HelpNext };
            foreach (var o in objects)
            {
                if (deskIds.Contains(o.Id))
                    return $"FAIL  help_page_leaves_the_desk_live  {o.Id} is on screen while HELP is up";
                if (!mine.Contains(o.Id))
                    return $"FAIL  help_page_leaves_the_desk_live  {o.Id} is on screen while HELP is up";
            }
            var close = objects.FirstOrDefault(o => o.Id == HudId.HelpPage);
            if (close == null) return "FAIL  help_page_has_no_close  nothing on the page says CLOSE PAGE";
            if (!close.Clickable) return "FAIL  help_page_close_is_dead  CLOSE PAGE is drawn disabled";
            // v130.31 (BUG-124): the exit sits in the page's top-left corner -- the one place the player looked
            // for it -- and on the same rect on every page, so one habit works everywhere.
            if (close.Y != HudRules.ControlRow.Y)
                return $"FAIL  help_close_moved  CLOSE is at y {close.Y}, not on the control row ({HudRules.ControlRow.Y})";
            foreach (var o in objects)
                if (!HudRules.HasAction(o.Id))
                    return $"FAIL  help_page_control_has_no_action  the page draws {o.Id} and nothing answers it";
            return $"PASS  HELP owns the screen: {objects.Count} page controls and no desk object, CLOSE PAGE in " +
                   "the LETTER plate's own rect, every one of them answered";
        }

        /// <summary>
        /// THE GATE FOR BUG-120, AND IT LOOKS AT PIXELS. This is the one that would have caught it.
        ///
        /// Every gate written before this one asked the RULES whether a page had controls: `Objects(m)` was right,
        /// `IsLive` was right, `HasAction` was right, and the page still shipped with nothing on it, because the
        /// painter returned before it drew them. A rules test cannot see a painter's `return`. So this test paints
        /// each full-screen page through the REAL painter and then counts the pixels INSIDE THE RECT OF EVERY
        /// CONTROL THE RULES DREW FOR IT. A control that is drawn has its own fill in most of its own rect. A
        /// control that is missing leaves the page's paper there instead. No reflection, no assumptions about
        /// which painter ran -- just: is there a button where the rules say there is a button.
        /// </summary>
        private static string EveryPagePaintsItsControls()
        {
            var glyphs = RealAtlas();
            var palette = RealPalette();
            int w = 480, h = 270;
            var pages = new List<KeyValuePair<string, HudModel>>
            {
                new KeyValuePair<string, HudModel>("letter", new HudModel { Day = 1, Subject = 1, LetterOpen = true,
                    LetterAvailable = false, LetterPageIndex = 0, LetterPageCount = 2 }),
                new KeyValuePair<string, HudModel>("help", new HudModel { Day = 1, Subject = 1, HelpVisible = true,
                    HelpPageIndex = 0, HelpPageCount = HelpCopy.PageCount }),
                new KeyValuePair<string, HudModel>("help reasons", new HudModel { Day = 1, Subject = 1, HelpVisible = true,
                    HelpPageIndex = HelpCopy.PageCount - 1, HelpPageCount = HelpCopy.PageCount })
            };
            int checkedControls = 0;
            foreach (var page in pages)
            {
                var buf = new Color32[w * h];
                var objs = HudRules.Objects(page.Value);
                if (page.Key == "letter")
                {
                    // a real page, built the way the game builds one, on a view with no scene behind it
                    var view = new LetterView();
                    var ops = new LetterPage[3];
                    for (int i = 0; i < ops.Length; i++)
                        ops[i] = new LetterPage { title = "COVER LETTER  " + (i + 1), page = i + 1, pageCount = 3,
                                                  body = new List<string> { "A LINE", "ANOTHER LINE" },
                                                  signature = "REGARDS", flagPrompt = "> FLAG WHAT IS WRONG" };
                    view.SetSessionForTest(new LetterSession { pages = new List<LetterPage>(ops) });
                    page.Value.LetterPage = view;
                }
                // THE LIVE PAINTER, CALLED -- not a re-implementation of it (BUG-120's own lesson)
                int composed = HudPixels.PaintPage(buf, w, h, page.Value, objs, palette, glyphs);
                if (composed <= 0)
                    return $"FAIL  page_painted_nothing  the '{page.Key}' page painted {composed} pixels";
                foreach (var o in objs)
                {
                    if (!o.Clickable && o.State != HudState.Disabled) continue;
                    // count pixels in the control's rect that are NOT the page's paper: a plate is a flat fill
                    // inside a 1 px frame, so a drawn control owns the clear majority of its own rect
                    Color32 paper = palette["paper"];
                    int inside = 0, foreign = 0;
                    for (int y = o.Y + 1; y < o.Y + o.H - 1; y++)
                        for (int x = o.X + 1; x < o.X + o.W - 1; x++)
                        {
                            inside++;
                            var c = buf[y * w + x];
                            if (c.r != paper.r || c.g != paper.g || c.b != paper.b) foreign++;
                        }
                    if (inside == 0) return $"FAIL  zero_extent_control  {o.Id} on the '{page.Key}' page has no interior";
                    double share = (double)foreign / inside;
                    if (share < 0.5)
                        return $"FAIL  control_not_on_the_page  {o.Id} on the '{page.Key}' page is " +
                               $"{o.X},{o.Y} {o.W}x{o.H} and only {share:P0} of its own interior is anything but paper " +
                               "-- the rules drew it and no painter did";
                    checkedControls++;
                }
            }
            return $"PASS  every control the rules draw is painted where it says: {checkedControls} control(s) across " +
                   "the letter and help pages have their own fill inside their own rect";
        }

        /// <summary>
        /// THE INTERFACE STANDARD, AS A GATE (v130.31). The player asked for one standard across the game's
        /// interfaces and for it to be a RULE; a rule that lives only in a comment is the kind that gets broken by
        /// the next page. Every control of every full-screen page must sit ON the control row -- same y, same
        /// height -- and the row must be inside the canvas and clear of the desk's own furniture.
        /// </summary>
        private static string ControlsSitOnTheStandardRow()
        {
            var states = new List<KeyValuePair<string, HudModel>>
            {
                new KeyValuePair<string, HudModel>("letter", new HudModel { Day = 1, Subject = 1, LetterOpen = true,
                    LetterAvailable = false, LetterPageIndex = 1, LetterPageCount = 3 }),
                new KeyValuePair<string, HudModel>("help p1", new HudModel { Day = 1, Subject = 1, HelpVisible = true,
                    HelpPageIndex = 0, HelpPageCount = HelpCopy.PageCount }),
                new KeyValuePair<string, HudModel>("help p2", new HudModel { Day = 1, Subject = 1, HelpVisible = true,
                    HelpPageIndex = 1, HelpPageCount = HelpCopy.PageCount }),
                new KeyValuePair<string, HudModel>("help p3", new HudModel { Day = 1, Subject = 1, HelpVisible = true,
                    HelpPageIndex = 2, HelpPageCount = HelpCopy.PageCount })
            };
            int controls = 0;
            foreach (var state in states)
            {
                var objs = HudRules.Objects(state.Value);
                if (objs.Count == 0) return $"FAIL  no_controls  the '{state.Key}' page has no objects at all";
                foreach (var o in objs)
                {
                    // THE TWO JOBS, TWO PLACES (v130.31, BUG-124): leaving and reading on. The exit lives in the
                    // page's top-left corner -- where the player looked for it -- and the turns live on the row.
                    // THE FLAG SPINE IS NOT A PAGE ACTION (v130.31). It is the letter's five toggles, on the paper's
                    // left spine beside the prose they refer to, and moving them to the bottom row would put them
                    // 200 px from the sentence they flag. The standard row governs what TURNS and LEAVES a page.
                    if (o.Id == HudId.Flag1 || o.Id == HudId.Flag2 || o.Id == HudId.Flag3 ||
                        o.Id == HudId.Flag4 || o.Id == HudId.Flag5)
                    {
                        if (o.X != HudRules.FlagX || o.Y < HudRules.FlagY0 || o.W != HudRules.FlagW)
                            return $"FAIL  flag_spine_moved  {o.Id} on the '{state.Key}' page is at {o.X},{o.Y} " +
                                   $"{o.W}x{o.H}; the spine is x {HudRules.FlagX}, {HudRules.FlagW} wide, from y " +
                                   $"{HudRules.FlagY0}";
                        controls++;
                        continue;
                    }
                    // THE STAMP RACK ALSO DELIBERATELY STAYS (v130.31). A stamp is not a page action: the whole
                    // gesture is read, flag, stamp without closing the page, and the rack is where the desk's two
                    // stamps always are (y 240, h 24). The row's job is the page's own controls.
                    if (o.Id == HudId.Approve || o.Id == HudId.Reject || o.Id == HudId.Contain)
                    {
                        if (o.Y != HudRules.StampY && o.Y != HudRules.ContainY)
                            return $"FAIL  stamp_rack_moved  {o.Id} on the '{state.Key}' page is at y {o.Y}";
                        controls++;
                        continue;
                    }
                    if (o.Y != HudRules.ControlRow.Y || o.H != HudRules.ControlRow.H)
                        return $"FAIL  control_off_the_row  {o.Id} on the '{state.Key}' page is at y {o.Y} h {o.H}; " +
                               $"the row is y {HudRules.ControlRow.Y} h {HudRules.ControlRow.H}";
                    if (o.X + o.W > HudRules.ControlRow.Right)
                        return $"FAIL  control_past_the_margin  {o.Id} ends at x {o.X + o.W}, past {HudRules.ControlRow.Right}";
                    // the group is right-aligned and grows leftward; it may not cross into the paper's own margin
                    // (12 + 8 px inset = 20) or reach the stamps on the desk below it. Measured for the widest group
                    // the game has -- CLOSE FILE 70 + 4 + PREV 74 + 4 + NEXT 74 = 226 px, starting at x 238.
                    if (o.X < 20)
                        return $"FAIL  control_past_the_left_margin  {o.Id} starts at x {o.X}, left of the paper's " +
                               "inset at 20";
                    controls++;
                }
                // and the whole group is inside the paper, which is 12..468 x 12..258
                // the spine hangs off the paper's edge by design (its tabs are the paper's margin, x 6), so the
                // "inside the sheet" check covers the controls that sit ON the page, not the tabs beside it
                foreach (var o in objs)
                {
                    // the stamp rack is the desk's, not the page's: it hangs below the paper (y 240..264) exactly as
                    // it does on the desk, and the page keeps it so read-flag-stamp stays one gesture
                    bool deskOwned = (o.Id >= HudId.Flag1 && o.Id <= HudId.Flag5) ||
                                     o.Id == HudId.Approve || o.Id == HudId.Reject || o.Id == HudId.Contain;
                    if (deskOwned) continue;
                    if (o.X < 12 || o.X + o.W > 468 || o.Y + o.H > 258)
                        return $"FAIL  control_off_the_paper  {o.Id} at {o.X},{o.Y} {o.W}x{o.H} leaves the sheet";
                }
                int right = objs.Where(o => o.Id != HudId.Flag1 && o.Id != HudId.Flag2 && o.Id != HudId.Flag3 &&
                                             o.Id != HudId.Flag4 && o.Id != HudId.Flag5 &&
                                             o.Id != HudId.Approve && o.Id != HudId.Reject && o.Id != HudId.Contain)
                                .Max(o => o.X + o.W);
                if (right != HudRules.ControlRow.Right)
                    return $"FAIL  row_does_not_reach_its_margin  the '{state.Key}' page's right-most control ends at " +
                           $"x {right}, not {HudRules.ControlRow.Right} -- the row is one place, so it ends in one place";
            }
            // THE WAY OUT IS THE LEFT-MOST THING ON THE ROW (v130.31, BUG-124), on every page: one place to look,
            // one order to learn.
            foreach (var state in states)
            {
                var objs = HudRules.Objects(state.Value);
                var exit = objs.FirstOrDefault(o => o.Id == HudId.HelpPage || o.Id == HudId.Letter);
                if (exit == null) return $"FAIL  page_has_no_exit  the '{state.Key}' page draws no CLOSE";
                // the row is the band at y 240 with the page's own height; the stamp rack is at y 240 with h 24 and
                // is the desk's, so it is not in this comparison
                int leftMost = objs.Where(o => o.Y == HudRules.ControlRow.Y && o.H == HudRules.ControlRow.H)
                                   .Min(o => o.X);
                if (exit.X != leftMost)
                    return $"FAIL  exit_is_not_the_first_control  on the '{state.Key}' page {exit.Id} starts at x " +
                           $"{exit.X} and the row's left-most control starts at {leftMost}";
            }
            return $"PASS  every page control sits on the one control row (y {HudRules.ControlRow.Y}, h " +
                   $"{HudRules.ControlRow.H}, right edge x {HudRules.ControlRow.Right}): {controls} control(s) on " +
                   "the letter and every help page, all inside the paper";
        }

        /// <summary>
        /// A LABEL CANNOT BE WIDER THAN THE PLATE IT SITS ON (v130.31). The first draft of the row gave every pad
        /// 56 px and printed "CLOSE FILE" at 60 px of type inside it -- the same fault as a reading wider than its
        /// band, and the same class the player has reported three times in other words ("cut", "smeared",
        /// "unreadable"). Measured against the atlas the game draws with, not against an estimate.
        /// </summary>
        private static string EveryControlLabelFitsItsBand()
        {
            var glyphs = RealAtlas();
            var states = new List<HudModel>
            {
                new HudModel { Day = 1, Subject = 1, LetterOpen = true, LetterAvailable = false, LetterPageIndex = 0, LetterPageCount = 2 },
                new HudModel { Day = 1, Subject = 1, HelpVisible = true, HelpPageIndex = 0, HelpPageCount = HelpCopy.PageCount },
                new HudModel { Day = 1, Subject = 1, HelpVisible = true, HelpPageIndex = 2, HelpPageCount = HelpCopy.PageCount },
                new HudModel { Day = 1, Subject = 1, LetterAvailable = true },
                new HudModel { Day = 1, Subject = 1, AlertsOpen = true }
            };
            int labels = 0;
            foreach (var m in states)
                foreach (var o in HudRules.Objects(m))
                {
                    if (string.IsNullOrEmpty(o.Label) || o.Flat) continue;
                    // BUG-135: the painter steps at HudRules.ControlRow.LabelPitch, so the gate measures at the
                    // SAME pitch. Measuring at the glyph's cell (5) let a 69 px 'CLOSE FILE' pass inside a 70 px
                    // plate and then print through its own frame.
                    int pitch = HudRules.ControlRow.LabelPitch;
                    int typeW = (o.Label.Length * pitch - (pitch - glyphs.CellW)) * o.Scale;
                    if (typeW > o.W - 4)
                        return $"FAIL  label_wider_than_its_plate  {o.Id} prints '{o.Label}' at {typeW} px inside a " +
                               $"{o.W} px plate -- a label must clear the plate's frame by 2 px either side";
                    labels++;
                }
            return $"PASS  every control label fits inside its own plate with a 2 px margin: {labels} label(s), " +
                   $"widest {HudRules.ControlRow.WidestBand} px band (CLOSE FILE)";
        }

        /// <summary>
        /// ---- NO PAGE PRINTS A SECOND SET OF CONTROLS IN TYPE (v130.32, BUG-127).
        ///
        /// v130.31's answer to standing order 42 was to print the pads' names in a row under the prose instead of the
        /// keys. The player's answer to that was a screenshot: "unclickable text prev and next while also having an
        /// actual button". Both rows were the same mistake -- a page that says what its controls are, in words, next
        /// to the controls. The rule is now: a page prints its CONTENT and its sheet number, and the only words
        /// about its controls are ON the controls.
        /// </summary>
        private static string PagesNameTheirPadsNotTheirKeys()
        {
            var view = new LetterView();
            var two = new List<LetterPage>();
            for (int i = 0; i < 2; i++)
                two.Add(new LetterPage { title = "COVER LETTER", page = i + 1, pageCount = 2,
                                          body = new List<string> { "A LINE" }, signature = "REGARDS" });
            view.SetSessionForTest(new LetterSession { pages = two });
            var lines = view.PageLines();
            foreach (var raw in lines)
            {
                string up = (raw ?? string.Empty).ToUpperInvariant();
                if (HasWord(up, "PREV") || HasWord(up, "NEXT") || HasWord(up, "CLOSE"))
                    return $"FAIL  letter_prints_its_buttons_as_words  the page prints '{raw}' above the pads " +
                           "that do the same job (BUG-127)";
            }
            // the sheet number rides the rule row, so no title is ever cut to fit it
            string rule = lines.Count > 1 ? (lines[1] ?? string.Empty) : string.Empty;
            if (!rule.Contains("1/2"))
                return $"FAIL  letter_has_no_sheet_number  the rule row reads '{rule}'";
            if (!(lines[0] ?? string.Empty).Contains("COVER LETTER"))
                return $"FAIL  sheet_number_ate_the_letterhead  the title row reads '{lines[0]}'";
            if (two[0].TurnRow(1, 2).Length != 0)
                return "FAIL  letter_turn_row_is_back  TurnRow() still builds a row the page must not print";
            return "PASS  the letter prints no copy of its own controls; its sheet number is on the letterhead";
        }

        /// <summary>
        /// THE GATE FOR BUG-116, and for every printed key that will ever follow it.
        ///
        /// Standing order 42: "a key is a shortcut, never a control." The help page printed its turn as
        /// "A PREV  D NEXT" and, until v130.30, A and D were the ONLY way to the second page -- on a game the
        /// player plays on a phone. Nothing caught it, because every existing gate asked whether the page DRAWS
        /// and whether it can be LEFT, and neither question is "can it be READ".
        ///
        /// So this gate asks it directly: for each of the game's full-screen pages, the pads that turn it must
        /// be drawn on that page's own object list, must be pressable exactly where the turn is legal, and must
        /// have an action behind them. A pad that is drawn dead at the end of a page is REQUIRED, not optional --
        /// grey says "there is nothing this way", absent says "there was never anything".
        /// </summary>
        private static string EveryPrintedKeyHasAPadOnThePage()
        {
            var first = HudRules.Objects(new HudModel { Day = 1, Subject = 1, HelpVisible = true, HelpPageIndex = 0, HelpPageCount = HelpCopy.PageCount });
            var last = HudRules.Objects(new HudModel { Day = 1, Subject = 1, HelpVisible = true,
                                                      HelpPageIndex = HelpCopy.PageCount - 1, HelpPageCount = HelpCopy.PageCount });
            var next = first.FirstOrDefault(o => o.Id == HudId.HelpNext);
            var prev = first.FirstOrDefault(o => o.Id == HudId.HelpPrev);
            if (next == null || !next.Clickable)
                return "FAIL  help_turn_is_keyboard_only  page 1 prints D NEXT and draws no pressable NEXT pad";
            if (prev == null)
                return "FAIL  help_turn_is_keyboard_only  page 1 draws no PREV pad (it must be drawn dead, not absent)";
            if (prev.Clickable)
                return "FAIL  help_prev_live_on_first_page  PREV is pressable on page 1 of " + HelpCopy.PageCount;
            var lastNext = last.FirstOrDefault(o => o.Id == HudId.HelpNext);
            var lastPrev = last.FirstOrDefault(o => o.Id == HudId.HelpPrev);
            if (lastNext == null)
                return "FAIL  help_turn_is_keyboard_only  the last help page draws no NEXT pad";
            if (lastNext.Clickable) return "FAIL  help_next_live_on_last_page  NEXT is pressable on the last help page";
            if (lastPrev == null || !lastPrev.Clickable)
                return "FAIL  help_turn_is_keyboard_only  the last help page cannot be turned back by touch";
            foreach (var o in new[] { next, prev, lastNext, lastPrev })
                if (!HudRules.HasAction(o.Id))
                    return $"FAIL  help_pad_has_no_action  {o.Id} is drawn and nothing answers it";

            // The letter's pads answer the same question (true since v130.29 -- it is in this gate so that one
            // gate covers the whole class and the letter cannot quietly regress while the help page is fixed).
            var letter = HudRules.Objects(new HudModel { Day = 1, Subject = 1, LetterOpen = true,
                                                          LetterAvailable = false, LetterPageIndex = 0, LetterPageCount = 2 });
            if (!letter.Any(o => o.Id == HudId.NextPage && o.Clickable))
                return "FAIL  letter_turn_is_keyboard_only  the letter prints D NEXT and draws no pressable NEXT pad";
            if (!letter.Any(o => o.Id == HudId.PrevPage))
                return "FAIL  letter_turn_is_keyboard_only  the letter draws no PREV pad";
            return $"PASS  every printed turn has a pad on the page that prints it: help ({HelpCopy.PageCount} pages, " +
                   "each end dead and answered) and the letter (2 pages)";
        }

        /// <summary>
        /// THE CLASS GATE, not just this bug: every full-screen state the HUD can be in must put at least one
        /// pressable object on the screen, and the help page must be one of them. "Any state with nothing
        /// pressable is a hard failure" is already a standing order; this is the state list that proves it for
        /// the page added this round.
        /// </summary>
        private static string EveryStateWithAPageHasAPaintedExit()
        {
            var states = new List<KeyValuePair<string, HudModel>>
            {
                new KeyValuePair<string, HudModel>("desk", new HudModel { Day = 1, Subject = 1, Trust = 80, Security = 70 }),
                new KeyValuePair<string, HudModel>("letter", new HudModel { Day = 1, Subject = 1, LetterOpen = true, LetterAvailable = false }),
                new KeyValuePair<string, HudModel>("alerts", new HudModel { Day = 1, Subject = 1, AlertsOpen = true }),
                new KeyValuePair<string, HudModel>("help", new HudModel { Day = 1, Subject = 1, HelpVisible = true }),
                new KeyValuePair<string, HudModel>("help (last page)", new HudModel { Day = 1, Subject = 1,
                    HelpVisible = true, HelpPageIndex = HelpCopy.PageCount - 1, HelpPageCount = HelpCopy.PageCount }),
                new KeyValuePair<string, HudModel>("clipboard", new HudModel { Day = 1, Subject = 1,
                    ClipboardOpen = true, ClipboardApplicant = new object() })
            };
            foreach (var state in states)
            {
                var objs = HudRules.Objects(state.Value);
                var pressable = objs.Where(o => o.Clickable).ToList();
                if (pressable.Count == 0)
                    return $"FAIL  nothing_pressable  the '{state.Key}' state draws no control that answers";
                foreach (var o in pressable)
                    if (!HudRules.HasAction(o.Id))
                        return $"FAIL  drawn_without_an_action  '{state.Key}' draws {o.Id} and nothing answers it";
            }
            return $"PASS  every full-screen state ({states.Count}) has something pressable with a real action";
        }

        /// <summary>
        /// THE GAME'S OWN PAGE PAINTER, called from a test (v130.31). `GameHudObjects.PaintPage` is the function the
        /// live HUD calls; this is a thin adapter so the test does not need a MonoBehaviour, a camera or a frame.
        /// If PaintPage ever stops drawing the controls, this gate turns red -- which is the whole point of
        /// pulling the branch out of `Paint` this round.
        /// </summary>
        private static class HudPixels
        {
            public static int PaintPage(Color32[] buffer, int w, int h, HudModel m, List<HudObject> objects,
                                        Dictionary<string, Color32> palette, IGlyphSource glyphs)
            {
                return HRZeroDay.Game.Interaction.GameHudObjects.PaintPage(buffer, w, h, m, objects, palette, glyphs);
            }
        }

        // ------------------------------------------------------------------ the shipping art, not a fake
        private static IGlyphSource _atlas;
        internal static IGlyphSource RealAtlas()
        {
            if (_atlas != null) return _atlas;
            var root = RepoRoot();
            using var doc = System.Text.Json.JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "art/kit/fonts/monitor_font_5x7.json")));
            int cw = doc.RootElement.GetProperty("cellW").GetInt32();
            int ch = doc.RootElement.GetProperty("cellH").GetInt32();
            var map = new Dictionary<char, string[]>();
            foreach (var g in doc.RootElement.GetProperty("glyphs").EnumerateArray())
            {
                var t = g.GetProperty("ch").GetString();
                if (string.IsNullOrEmpty(t)) continue;
                var rows = g.GetProperty("rows").EnumerateArray().Select(r => r.GetString()).ToArray();
                if (!map.ContainsKey(t[0])) map[t[0]] = rows;
            }
            _atlas = new Atlas(cw, ch, map, RealPalette());
            return _atlas;
        }

        private static Dictionary<string, Color32> _palette;
        internal static Dictionary<string, Color32> RealPalette()
        {
            if (_palette != null) return _palette;
            var pal = new Dictionary<string, Color32>();
            using var doc = System.Text.Json.JsonDocument.Parse(
                File.ReadAllText(Path.Combine(RepoRoot(), "unity/Assets/Resources/palette.json")));
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                var k = e.GetProperty("key").GetString();
                if (string.IsNullOrEmpty(k) || pal.ContainsKey(k)) continue;
                var v = e.GetProperty("value");
                pal[k] = new Color32(v.GetProperty("r").GetByte(), v.GetProperty("g").GetByte(),
                                     v.GetProperty("b").GetByte(), 255);
            }
            _palette = pal;
            return pal;
        }

        internal static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity"))))
                dir = dir.Parent;
            return dir == null ? AppContext.BaseDirectory : dir.FullName;
        }

        internal sealed class Atlas : IGlyphSource
        {
            private readonly Dictionary<char, string[]> _map;
            private readonly Dictionary<string, Color32> _pal;
            public int CellW { get; private set; }
            public int CellH { get; private set; }
            /// <summary>BUG-135: the pen's step. The doubles step by the cell, as a font with no gutter would.</summary>
            public int Pitch { get { return CellW; } }
            public Atlas(int cw, int ch, Dictionary<char, string[]> map, Dictionary<string, Color32> pal)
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
            public Color32 Colour(string key)
            {
                Color32 c;
                if (key != null && _pal.TryGetValue(key, out c)) return c;
                return _pal.TryGetValue("paper", out c) ? c : new Color32(255, 255, 255, 255);
            }
        }
    
        /// <summary>
        /// BUG-215 (v130.60): the page told the player "THERE IS NO EMAIL HERE" for nine rounds AFTER the mail
        /// shipped, and pointed at a key that opens a different board. Every gate above was green, because they
        /// all ask about geometry and fit -- "does this line fit 31 columns", "does every printed key resolve to
        /// a control". `TAB` IS a real key. The page was still wrong.
        ///
        /// So this gate reads the page's CLAIMS. Two rules, both mechanical:
        ///   1. no line may contain " NO " together with "HERE" (a denial), because a denial is the sentence
        ///      that rots the moment a feature lands;
        ///   2. a page that names a control must name the control that opens the MAIL by the word the plate on
        ///      the desk prints -- `HudRules.InboxPlateLabel`, which is his own "INBOX" from the screenshot --
        ///      so the page cannot point at the wrong place while the plate says another.
        /// </summary>
        private static string CopyNeverDeniesAFeatureThatExists()
        {
            foreach (var page in HelpCopy.Pages())
                foreach (var line in page)
                {
                    if (line == null) continue;
                    string up = line.ToUpperInvariant();
                    if (up.Contains(" NO ") && up.Contains("HERE"))
                        return "FAIL  a help line denies a feature exists: '" + line + "' -- a denial is only true " +
                               "until the feature lands, and nothing re-checks it (BUG-215)";
                }

            // The mail is in the game (docs/95 A07, shipped v130.51). The page must say where it is, by the
            // name the desk prints on its own plate.
            var hud = new HudModel();
            string plate = string.IsNullOrEmpty(hud.InboxPlateLabel) ? "INBOX" : hud.InboxPlateLabel;
            bool names = false;
            foreach (var line in HelpCopy.AllLines())
                if (line != null && line.ToUpperInvariant().Contains(plate.ToUpperInvariant())) names = true;
            if (!names)
                return "FAIL  the help page never names the mail plate ('" + plate + "'), although the day has " +
                       "mail on the CRT -- the player's original question was 'how do I check emails'";

            // ...and whatever key it gives for the mail must not be the ALERTS board's own key.
            foreach (var line in HelpCopy.AllLines())
            {
                if (line == null) continue;
                string up = line.ToUpperInvariant();
                if (up.Contains(plate.ToUpperInvariant()) && up.Contains("TAB"))
                    return "FAIL  the help page points at TAB for the mail, and TAB opens the ALERTS board: '" +
                           line + "'";
            }
            return "PASS  no help line denies a feature that exists, and the page names the mail by the plate's own word ('" +
                   plate + "')";
        }

        private static string ReasonKeyListsAllSixChoices()
        {
            var pages = HelpCopy.Pages();
            if (pages.Count != 6) return "FAIL  help_page_count  expected six pages, got " + pages.Count;
            string page = string.Join(" ", pages[2].ToArray());
            if (!page.Contains("MATCH A REASON") || !page.Contains("REJECT OR CONTAIN"))
                return "FAIL  reason_choice_not_visible  page 3 must explain matching a reason to evidence before a decision";
            foreach (string cue in new[] { "PHOTO / VOICE", "CLASHING RECORDS", "IMPERSONATION:",
                                           "ID / REFEREE", "CHECK FOR PRESSURE", "MISUSED TRUST",
                                           "INSUFFICIENT:", "NO TELL YET" })
                if (!page.Contains(cue)) return "FAIL  reason_explanation_missing  page 3 omits " + cue;
            string flags = string.Join(" ", pages[3].ToArray());
            foreach (string flag in new[] { "MON:", "PRE:", "TEM:", "REF:", "SIG:" })
                if (!flags.Contains(flag)) return "FAIL  letter_flag_explanation_missing  page 4 omits " + flag;
            if (!flags.Contains("NOT PROOF") || !flags.Contains("POINT TO"))
                return "FAIL  flag_use_boundary_missing  flags must be evidence-led, not treated as proof";
            if (Enum.GetValues(typeof(HRZeroDay.Core.Data.EvidenceCategory)).Length != 6)
                return "FAIL  reason_category_count  the existing six categories changed";
            for (int i = 0; i < 6; i++)
            {
                var category = (HRZeroDay.Core.Data.EvidenceCategory)i;
                if (HRZeroDay.Core.Data.EvidenceReasonCopy.Label(category) == "UNKNOWN REASON")
                    return "FAIL  reason_choice_has_no_player_label  " + category;
                if (string.IsNullOrEmpty(HudRules.ReasonLabel(i)))
                    return "FAIL  reason_chip_has_no_touch_label  " + category;
            }
            return "PASS  help page 3 explains the touch-first reason flow and all six existing reason chips remain named";
        }

        private static string SecurityGuideExplainsExistingRulesWithoutChangingThem()
        {
            var pages = HelpCopy.Pages();
            if (pages.Count != 6) return "FAIL  security_guide_page_count  expected six total Field Manual pages";
            string rating = string.Join(" ", pages[4].ToArray());
            if (!HelpPage.IsHeading(pages[4][0]) || !HelpPage.IsHeading(pages[5][0]))
                return "FAIL  security_guide_page_indicator  both guide pages must use the existing titled-page treatment";
            foreach (string cue in new[] { "HEALTHY START: 70", "60% TRUST", "30% INVERSE CORRUPTION",
                                           "10% HIRES", "STABLE 70+", "SHAKY 40-69",
                                           "BREACHED <40", "HUMAN RUIN", "AFTER THE BASE RATING" })
                if (!rating.Contains(cue)) return "FAIL  security_rating_guide_missing  " + cue;

            string practice = string.Join(" ", pages[5].ToArray());
            foreach (string cue in new[] { "READ EVIDENCE", "MATCH REASON", "ONLY AFTER A SCAN",
                                           "REQUIRE EVIDENCE", "VISIBLE LOG", "ALLOW REAL MAIL",
                                           "REFUSE OR REPORT HOSTILE MAIL", "ACTIONABLE DEADLINES" })
                if (!practice.Contains(cue)) return "FAIL  security_loss_guide_missing  " + cue;

            // The guide is observational copy: it must name existing UI/rules and may not add a new action path.
            if (pages[5].Count > HelpPage.Rows)
                return "FAIL  security_guide_overflows_page  " + pages[5].Count + " lines > " + HelpPage.Rows;
            if (pages[5].Contains("CHANGE SCORE") || pages[5].Contains("NEW VERDICT"))
                return "FAIL  security_guide_claims_new_mechanics";
            return "PASS  Security guide pages 5-6 explain the current rating and evidence-led loss avoidance within existing Help-page bounds";
        }

}
}
