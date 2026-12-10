// HR//0D -- THE HELP PAGE (v130.28, BUG-112)
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS
//     The player, 2026-11-29: "I can't click help".
//
//     He could. The press landed, `DeskBootstrap.ToggleHelp()` flipped `_helpVisible`, and
//     `GameHudObjects` copied that flag into the HUD model on every paint. The flag was correct from the
//     keyboard (H), from the HELP plaque and from the title bar. What was missing is the page: NOTHING IN THE
//     PROJECT PAINTED `HelpVisible`. There was no second file, no second branch, no TODO -- the word appears in
//     exactly two places, both of them the flag being read or written, and not once in a painter. So the press
//     arrived and the screen did not change, which from the chair is indistinguishable from a dead control.
//     (Same shape as BUG-111, one screen over: a state with no painter.)
//
//     And he asked for the right thing without knowing the fault: he asked how to check emails and believed the
//     feature was unbuilt. In v130.28 that was TRUE -- there was no mail, and the page said so ("THERE IS NO
//     EMAIL HERE"). v130.51 SHIPPED the inbox (`Core/Rules/InboxRules.cs`, the mail printed on the CRT by
//     `InboxGlass`, opened by the INBOX plate at the top right) and nothing re-read this page, so for nine
//     rounds it went on denying a feature the player was using (BUG-215, found by the v130.60 run-through). A
//     line that says a feature does not exist is only true until the feature lands, and nothing in the suite
//     re-checks a claim. It does now: `help_copy_never_denies_a_feature_that_exists`.
//
// WHY IT IS BUILT FROM THE ROUTER'S OWN DATA
//     A help page that is a second copy of the controls is a help page that goes wrong the first time a key
//     changes. Every line below is generated from `HelpCopy` -- which reads the same constants the pads use --
//     and a gate asserts each line's first token is a control that `HudRules` or `GameInputRouter` really
//     answers. The page cannot promise a key the game does not honour, and a dead key cannot hide here.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    /// <summary>
    /// The in-game Field Manual: controls, existing investigation vocabulary, and the read-only Security guide.
    /// Pure data, so the gate can read every line without a scene and without an atlas.
    /// </summary>
    public static class HelpCopy
    {
        public const string Title = "THE DESK, AND WHAT PRESSES IT";

        /// <summary>
        /// THE PAGES, in a discovery order: desk controls, existing investigation reasons and letter flags, then
        /// a two-page read-only Security guide. A and D turn them, exactly as they turn the letter's sheets, and
        /// every page carries the same keys line so the way out never depends on which page you are on.
        ///
        /// ORDER IS THE PLAYER'S ORDER, not the keyboard's. The things he could not find come first -- the
        /// letter, the alerts board (his "emails"), this page -- and the verdicts come last, where a reader who
        /// already knows them can stop reading.
        /// </summary>
        public static List<List<string>> Pages()
        {
            return new List<List<string>>
            {
                new List<string>
                {
                    "FINDING THINGS",
                    "",
                    "TAP LETTER TO OPEN, READ, FLAG.",
                    "TAP ID PLATE: APPLICATION + ID.",
                    "TAP PHOTO TO CHECK FACE / ID.",
                    "INBOX TOP RIGHT: TODAY'S MAIL.",
                    "ALLOW, REFUSE OR REPORT.",
                    "ALERTS BUTTON: SECURITY BOARD.",
                    "CLOSE PAGE BUTTON LEAVES."
                },
                new List<string>
                {
                    "THE DESK",
                    "",
                    "TAP APPROVE / REJECT / CONTAIN.",
                    "CONTAIN NEEDS A SCAN FIRST.",
                    "TAP MONITOR AND LAMP TOGGLE.",
                    "TAP A LETTER FLAG TO MARK IT.",
                    "",
                    "A TAP IS DOWN AND UP IN ONE",
                    "PLACE. A HOLD NEVER STAMPS."
                },
                new List<string>
                {
                    "THE REASON KEY",
                    "",
                    "MEDIA: TEST PHOTO / VOICE TELLS",
                    "DOCS: FIND CLASHING RECORDS",
                    "IMPERSONATION: ID / REFEREE",
                    "COERCION: CHECK FOR PRESSURE",
                    "SOCIAL: MISUSED TRUST / POWER",
                    "INSUFFICIENT: NO TELL YET",
                    "MATCH A REASON TO EVIDENCE.",
                    "THEN REJECT OR CONTAIN."
                },
                new List<string>
                {
                    "LETTER FLAG KEY",
                    "",
                    "MON: MONEY / FEES REQUESTED",
                    "PRE: URGENCY / DEADLINE PUSH",
                    "TEM: GENERIC / COPIED LETTER",
                    "REF: NO REFERRAL ON RECORD",
                    "SIG: NO SIGN-OFF / CONTACT",
                    "FLAG A SIGN YOU CAN POINT TO.",
                    "FLAGS HELP REVIEW; NOT PROOF.",
                    "USE REASON + EVIDENCE TOGETHER."
                },
                new List<string>
                {
                    "SECURITY SCORE",
                    "",
                    "HEALTHY START: 70.",
                    "60% TRUST;",
                    "30% INVERSE CORRUPTION;",
                    "10% HIRES. STABLE 70+;",
                    "SHAKY 40-69; BREACHED <40.",
                    "HUMAN RUIN IS DEDUCTED",
                    "AFTER THE BASE RATING."
                },
                new List<string>
                {
                    "PROTECT SECURITY",
                    "",
                    "READ EVIDENCE BEFORE A VERDICT.",
                    "MATCH REASON TO THE TELL.",
                    "CONTAIN ONLY AFTER A SCAN;",
                    "REQUIRE EVIDENCE; NEVER GUESS.",
                    "INCIDENTS: USE THE VISIBLE LOG.",
                    "ALLOW REAL MAIL; REFUSE OR",
                    "REPORT HOSTILE MAIL.",
                    "CHECK ACTIONABLE DEADLINES."
                }
            };
        }

        /// <summary>Every line of every page, for the gates that check the whole copy at once.</summary>
        public static List<string> AllLines()
        {
            var all = new List<string>();
            foreach (var page in Pages()) all.AddRange(page);
            return all;
        }

        /// <summary>How many pages the copy is; the keys line prints it, so it can never be a lie.</summary>
        public static int PageCount { get { return Pages().Count; } }
    }

    /// <summary>
    /// The painter. One framed paper over the desk, the same idiom as the letter and the night card: a frame,
    /// a flat page under the ink, and the game's own 5x7 face at a readable scale.
    ///
    /// WHERE IT SITS: it must not cover the stamp pads or the letter plate, because a help page you cannot
    /// leave without hunting for a key is the trap BUG-109 was reported for. It occupies the desk's right-hand
    /// column (x 268..470, y 16..248), leaving all three pads and the top-left plate visible, and it prints its
    /// own exit on its last row.
    /// </summary>
    public static class HelpPage
    {
        // ---- THE PAGE IS THE LETTER'S SIZE AND THE LETTER'S TYPE (v130.28).
        //
        // The first draft put it in the desk's right column: a 202 px panel, which holds FOURTEEN characters at
        // the letter's 2x -- the copy is written to 44 columns, so it would have been cut to a third, or printed
        // at 1x as 5 px type. Both are the failure the player reported on the letter (BUG-109): small type is
        // not "compact", it is unreadable. So this is a PAGE, 456x246 in the middle of the screen, printed at
        // 2x: 31 columns, 11 rows, 14 px cells. It covers the desk while it is up, exactly as the letter does,
        // and like the letter it prints its own way out on its last row.
        public const int PageX = 12, PageY = 12, PageW = 456, PageH = 246;
        public const int Pad = 8;
        /// <summary>Body text stays at the letter's established 2x pixel scale (BUG-109).</summary>
        public const int Scale = 2;
        /// <summary>Headings use the same atlas at 3x; this is scale, not a new typeface.</summary>
        public const int TitleScale = 3;
        public const int TitleGap = 8;
        public const int BodyGlyphH = MonitorScreen.GlyphH * Scale;       // 14 px
        public const int TitleGlyphH = MonitorScreen.GlyphH * TitleScale; // 21 px
        public const int CellW = (MonitorScreen.GlyphW + MonitorScreen.LetterGap) * Scale;   // 14
        /// <summary>2x body line advance: 14 px glyph + 8 px leading, increased from 6 px.</summary>
        public const int LineH = BodyGlyphH + 8;                           // 22
        /// <summary>Characters across the page at body scale (31, the letter's own budget).</summary>
        public const int Cols = 31;
        /// <summary>
        /// Full lines the page prints (10, not 11 -- v130.32, BUG-127).
        ///
        /// Row 11 ends at y 240, which is INSIDE the control band (232..258) now that the band is thumb-sized.
        /// A page may not print type under its own controls, so the budget is one row shorter and the page
        /// counter -- the only thing the old last line carried that is not on a pad -- went up to the heading.
        /// </summary>
        public const int Rows = 10;

        /// <summary>
        /// Paints the page into a canvas-sized buffer. Returns the number of glyph pixels drawn, so a gate can
        /// prove the page is not blank -- the exact failure that shipped in BUG-111.
        /// </summary>
        public static int Draw(Color32[] buffer, int w, int h, IDictionary<string, Color32> palette,
                               IGlyphSource glyphs)
        {
            return Draw(buffer, w, h, palette, glyphs, 0);
        }

        /// <summary>The page at `index`, clamped to the pages that exist -- a page turn past the end is the
        /// last page again, never a blank screen.</summary>
        public static int Draw(Color32[] buffer, int w, int h, IDictionary<string, Color32> palette,
                               IGlyphSource glyphs, int index)
        {
            var pages = HelpCopy.Pages();
            if (pages.Count == 0) return 0;
            if (index < 0) index = 0;
            if (index >= pages.Count) index = pages.Count - 1;
            // ---- THE SHEET NUMBER IS PART OF THE HEADING (v130.32, BUG-127).
            //
            // It used to be the last line of the copy, printed next to the words PREV and NEXT, where it read as
            // a third control -- and it was drawn 20 px ABOVE the pads that do the job. A sheet number belongs
            // on the sheet's first line, and the same rule as the letter's letterhead puts it there.
            var lines = new List<string>(pages[index]);
            return DrawPage(buffer, w, h, palette, glyphs, lines, index + 1, pages.Count);
        }

        public static int Draw(Color32[] buffer, int w, int h, IDictionary<string, Color32> palette,
                               IGlyphSource glyphs, IList<string> lines)
        {
            return DrawPage(buffer, w, h, palette, glyphs, lines, 0, 0);
        }

        private static int DrawPage(Color32[] buffer, int w, int h, IDictionary<string, Color32> palette,
                                    IGlyphSource glyphs, IList<string> lines, int page, int pageCount)
        {
            if (buffer == null || palette == null || glyphs == null || lines == null) return 0;
            int painted = 0;

            Color32 frame = ObjectPlate.Key(palette, "line");
            Color32 paper = ObjectPlate.Key(palette, "paper");
            Color32 ink = ObjectPlate.Key(palette, "ink");

            // the paper: the desk disappears under it, which is what "a page" means
            for (int y = PageY; y < PageY + PageH; y++)
                for (int x = PageX; x < PageX + PageW; x++)
                    if (ObjectPlate.Plot(buffer, w, h, x, y, (x == PageX || y == PageY ||
                                                              x == PageX + PageW - 1 || y == PageY + PageH - 1)
                                                             ? frame : paper)) painted++;

            // The Help tab is a bound Field Manual, not a second loose letter. Paint a narrow cloth spine and
            // restrained stitch points in the left page margin. The strip ends at x=19 while body copy begins
            // at x=20, so no title/prose/control is covered and the content stays byte-for-byte unchanged.
            Color32 binding = ObjectPlate.Key(palette, "suit_0");
            Color32 hinge = ObjectPlate.Key(palette, "suit_2");
            Color32 foldLine = ObjectPlate.Key(palette, "paper_2");
            Color32 thread = ObjectPlate.Key(palette, "paper_2");
            for (int y = PageY + 2; y < HudRules.ControlRow.Y; y++)
            {
                if (ObjectPlate.Plot(buffer, w, h, PageX + 2, y, binding)) painted++;
                if (ObjectPlate.Plot(buffer, w, h, PageX + 3, y, binding)) painted++;
                if (ObjectPlate.Plot(buffer, w, h, PageX + 4, y, hinge)) painted++;
                if (ObjectPlate.Plot(buffer, w, h, PageX + 5, y, binding)) painted++;
                if (ObjectPlate.Plot(buffer, w, h, PageX + 6, y, binding)) painted++;
                if (ObjectPlate.Plot(buffer, w, h, PageX + 7, y, foldLine)) painted++;
            }
            for (int stitch = PageY + 22; stitch < HudRules.ControlRow.Y - 8; stitch += 34)
            {
                if (ObjectPlate.Plot(buffer, w, h, PageX + 3, stitch, thread)) painted++;
                if (ObjectPlate.Plot(buffer, w, h, PageX + 4, stitch, thread)) painted++;
                if (ObjectPlate.Plot(buffer, w, h, PageX + 5, stitch, thread)) painted++;
            }

            int left = PageX + Pad;
            int top = PageY + Pad;
            int firstBodyLine = 0;
            if (lines.Count > 0 && IsHeading(lines[0]))
            {
                // A first-time reader gets one unmistakable landing point: a 3x title, the same atlas and
                // integer pixel blocks as the body. The page number is a separate, explicit label, not packed
                // into the title's tracking where it can look like stray text.
                string title = lines[0] ?? string.Empty;
                painted += Text(buffer, w, h, left, top, title, glyphs, ink, TitleScale);
                string indicator = PageIndicator(page, pageCount);
                if (!string.IsNullOrEmpty(indicator))
                {
                    int indicatorW = TextWidth(indicator, glyphs, Scale);
                    int right = PageX + PageW - Pad;
                    painted += Text(buffer, w, h, right - indicatorW, top +
                                     (TitleGlyphH - BodyGlyphH) / 2, indicator, glyphs, ink, Scale);
                }
                top += TitleGlyphH + TitleGap;
                firstBodyLine = lines.Count > 1 && string.IsNullOrEmpty(lines[1]) ? 2 : 1;
            }

            // Body copy stays at 2x. 8 px of leading separates 14 px glyphs; the authored blank under each
            // title is represented by the explicit title gap above. Page 3's final line is gated above the rail.
            int bodyLines = 0;
            for (int i = firstBodyLine; i < lines.Count && bodyLines < Rows - 1; i++, bodyLines++)
            {
                string line = lines[i] ?? string.Empty;
                painted += Text(buffer, w, h, left, top, line, glyphs, ink, Scale);
                top += LineH;
            }
            return painted;
        }

        public static string PageIndicator(int page, int pageCount)
        {
            return page > 0 && pageCount > 1 ? "PAGE " + page + "/" + pageCount : string.Empty;
        }

        /// <summary>Width of a scaled atlas line using that atlas's actual pitch, not a copied cell-width guess.</summary>
        public static int TextWidth(string text, IGlyphSource glyphs, int scale)
        {
            if (string.IsNullOrEmpty(text) || glyphs == null || scale < 1) return 0;
            return (text.Length * glyphs.Pitch - (glyphs.Pitch - glyphs.CellW)) * scale;
        }

        /// <summary>
        /// A heading with the sheet number at its right edge, on the heading's own 31-cell line. The title is
        /// shortened if it must be -- no page ever prints a number on top of its own words.
        /// </summary>
        public static string Headline(string title, int page, int pageCount)
        {
            string t = title ?? string.Empty;
            if (pageCount <= 1) return t;
            string number = page.ToString() + "/" + pageCount.ToString();
            int room = Cols - number.Length - 2;
            if (room < 0) room = 0;
            if (t.Length > room) t = t.Substring(0, room);
            int pad = Cols - t.Length - number.Length;
            if (pad < 1) pad = 1;
            return t + new string(' ', pad) + number;
        }

        /// <summary>A block title, so the page has four places for the eye to land. Explicit, because a guess
        /// that "short and upper case" is a heading is a guess that breaks the next time a line is added.</summary>
        public static bool IsHeading(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            switch (line)
            {
                case "FINDING THINGS":
                case "THE DESK":
                case "THE REASON KEY":
                case "LETTER FLAG KEY":
                case "SECURITY SCORE":
                case "PROTECT SECURITY":
                case "APPLICANT INTERVIEW":
                case "READING THE PERSON":
                case "LEAVING":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>One line of the page, at `scale`, cut to the paper. The same painter shape as every other
        /// surface in this game -- nearest neighbour, never a resample.</summary>
        private static int Text(Color32[] buffer, int w, int h, int x, int top, string text,
                                IGlyphSource glyphs, Color32 ink, int scale)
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
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                                // BUG-135: the pen steps by the glyph PLUS the font's letter gap. Without it a
                                // 2x page printed every letter against the next one, and the eye merged them.
                                if (ObjectPlate.Plot(buffer, w, h, x + (c * glyphs.Pitch + gx) * scale + sx,
                                                     top + gy * scale + sy, ink)) painted++;
                    }
                }
            }
            return painted;
        }
    }
}
