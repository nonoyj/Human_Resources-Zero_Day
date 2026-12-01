// HR//0D -- THE INBOX PAGE (v130.50, docs/95 row A07)
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS
//     The player asked for this twice before it existed. First in an earlier round, in his own words:
//
//         "The email events where the player receives different emails through out the day in which they
//          have to check and identify emails from AI and from an actual human, what to click and what not to
//          click like suspicious links, what to approve and what not to approve."
//
//     and then again on 2026-11-30, when he read the handover and found it had never been recorded (BUG-177).
//     The 15 templates have been in the repo since 2026-11-26. Nothing had ever drawn one.
//
// WHAT A PAGE CAN HOLD, AND WHY THE COPY IS WRAPPED RATHER THAN CUT
//     The letter's page is 31 columns by 10 rows at 2x (14 x 20 px cells). The longest email body is 279
//     characters -- nine lines of 31 -- plus a sender, a subject and the verdict line, so the whole item fits
//     one sheet with three or four rows to spare. The wrap is `TextWrap`, the same one the letter, the night
//     card and the walk use: a second wrapper is a second set of rules about where a word may break, and this
//     project has paid for that twice (BUG-134 counting letters, BUG-135 counting cells).
//
// WHERE IT SITS, AND WHY IT IS THE LETTER'S SHEET
//     Every full-screen page in this game is the same object: the paper at 12,12 sized 456x246, its copy in one
//     column, its controls on `HudRules.ControlRow` at y 232. The inbox is the fourth of those (after the
//     letter, the help page and the night card) and it does not get its own idiom -- the player asked for one
//     standard, and a new screen that invents its own margins is the thing he would report.
//
// WHAT IT DOES NOT DO
//     It does not decide anything. Which email is showing, whether it is hostile, what the answer costs -- all
//     of that is `InboxRules` in Core, where a gate can reach it without a texture. This file draws the sheet
//     and returns how many glyph pixels it wrote, so a gate can prove it is not blank.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    public static class InboxPage
    {
        // ---- THE LETTER'S SHEET, THE LETTER'S TYPE. Copying the numbers is deliberate: a page that computes
        // its own margin is a page that drifts from the other three the next time one of them moves.
        public const int PageX = 12, PageY = 12, PageW = 456, PageH = 246;
        public const int Pad = 8;
        public const int Scale = 2;
        public const int CellW = (MonitorScreen.GlyphW + MonitorScreen.LetterGap) * Scale;   // 14
        public const int LineH = (MonitorScreen.GlyphH + MonitorScreen.LineGap) * Scale;     // 20
        /// <summary>One glyph cell at this scale, both ways: 14. The last printed row ends at y 219, and the
        /// control row starts at 232 -- twelve pixels of paper between the copy and the controls.</summary>
        public const int CellH = MonitorScreen.GlyphH * Scale;
        /// <summary>Characters across the page at this scale -- the letter's own budget.</summary>
        public const int Cols = 31;
        /// <summary>
        /// Rows the page prints. TEN, like the help page and the letter (v130.32, BUG-127): row 11 would end at
        /// y 240, inside the control band, and a page may not print type under its own controls.
        /// </summary>
        public const int Rows = 10;

        /// <summary>
        /// The page's lines. NOT computed here: `InboxRules.PageLines` is the one place the page's copy and its
        /// row budget live, because a painter that decides for itself what fits is the bug this project has
        /// already shipped twice on the letter. This method exists so the name "the page's lines" reads the same
        /// on every surface in the game; it forwards.
        /// </summary>
        public static List<string> Lines(InboxDay day)
        {
            return InboxRules.PageLines(day);
        }

        /// <summary>Paints the open email's sheet. Returns the glyph pixel count so a gate can prove it is not
        /// blank -- the exact failure BUG-111 shipped (a paint that wrote nothing and said nothing).</summary>
        public static int Draw(Color32[] buffer, int w, int h, InboxDay day,
                               IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || palette == null || glyphs == null) return 0;

            Color32 frame = ObjectPlate.Key(palette, "line");
            Color32 paper = ObjectPlate.Key(palette, "paper");
            Color32 ink = ObjectPlate.Key(palette, "ink");
            Color32 dim = ObjectPlate.Key(palette, "paperdim");
            Color32 loud = ObjectPlate.Key(palette, "stamp");

            int painted = 0;
            // the sheet: the desk disappears under it, which is what "a page" means
            for (int y = PageY; y < PageY + PageH; y++)
                for (int x = PageX; x < PageX + PageW; x++)
                    if (ObjectPlate.Plot(buffer, w, h, x, y,
                                         (x == PageX || y == PageY || x == PageX + PageW - 1 ||
                                          y == PageY + PageH - 1) ? frame : paper)) painted++;

            var lines = Lines(day);
            int left = PageX + Pad;
            int top = PageY + Pad;
            for (int i = 0; i < lines.Count && i < Rows; i++)
            {
                string line = lines[i] ?? string.Empty;
                Color32 c = ink;
                if (i == 0) c = dim;                                     // the heading
                else if (line.StartsWith("ADDR")) c = loud;              // the address is where the tell lives
                painted += Text(buffer, w, h, left, top, line, glyphs, c, Scale);
                top += LineH;
            }
            return painted;
        }

        /// <summary>One line at `scale`, cut to the paper. The same painter shape as every other surface.</summary>
        private static int Text(Color32[] buffer, int w, int h, int x, int top, string text,
                                IGlyphSource glyphs, Color32 ink, int scale)
        {
            if (string.IsNullOrEmpty(text) || glyphs == null) return 0;
            int painted = 0;
            int limit = System.Math.Min(text.Length, Cols);
            for (int c = 0; c < limit; c++)
            {
                for (int gy = 0; gy < glyphs.CellH; gy++)
                {
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                    {
                        if (!glyphs.InkAt(text[c], gx, gy)) continue;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                                // BUG-135: the pen steps by the glyph PLUS the font's letter gap.
                                if (ObjectPlate.Plot(buffer, w, h, x + (c * glyphs.Pitch + gx) * scale + sx,
                                                     top + gy * scale + sy, ink)) painted++;
                    }
                }
            }
            return painted;
        }

    }
}
