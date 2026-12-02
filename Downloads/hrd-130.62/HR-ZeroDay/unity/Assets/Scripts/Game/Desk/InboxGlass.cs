// HR//0D -- THE MAIL ON THE GLASS (v130.51, docs/95 row A07)
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS, IN THE PLAYER'S OWN WORDS
//
//     "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant details"
//     "why does the page close when looking at another email, maybe the page itself should transition not
//      overlap each other"
//
// Both of those are the same observation, and both are right. The first version of the inbox was a sheet in
// front of the desk -- a second paper metaphor, and the only page in the game that is not about paper. Mail is
// on the screen. So the mail takes the GLASS: the same 175x116 tube the applicant's card is printed on, switched
// between two things to read, with the desk still a desk underneath.
//
// WHAT IT PAINTS, TOP TO BOTTOM
//     row 0        INBOX 2/3 1/2      which email, and which sheet of it when the mail runs long
//     rows 1..     FROM / ADDR / SUBJ and the body, wrapped to the glass's 25 columns
//     bottom rows  the answer block: PRESS <verdict>, or the receipt naming the tell
//
// WHAT IT DOES NOT DO
//     It does not decide anything. Which email, which sheet, what it says, and how much fits are all
//     `InboxRules.GlassLines` in Core, where the gates can read them without a texture. This file writes pixels
//     and returns how many it wrote, so a gate can prove it is not blank.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    public static class InboxGlass
    {
        /// <summary>
        /// Paints the day's current email onto `buffer`, which is the CRT glass at (w,h) -- 175x116 in the shipped
        /// layout. Rows are written TOP-DOWN (row 0 is the top), the same order `MonitorScreenRaster` uses before
        /// it flips to texture order, so the caller uses one convention for both cards.
        ///
        /// `bg` is the tube's own dead colour: the glass is repainted from it every frame, so the applicant's card
        /// cannot show through the mail.
        /// </summary>
        public static int Draw(Color32[] buffer, int w, int h, InboxDay day,
                               IDictionary<string, Color32> palette, IGlyphSource glyphs, Color32 bg)
        {
            if (buffer == null || palette == null || glyphs == null) return 0;

            Color32 ink = ObjectPlate.Key(palette, "text");
            Color32 dim = ObjectPlate.Key(palette, "textdim");
            Color32 loud = ObjectPlate.Key(palette, "signal");

            // the tube, cold: one flat fill, because a CRT is not a sheet and does not get a paper texture
            for (int i = 0; i < buffer.Length; i++) buffer[i] = bg;

            int cols = Columns(w, glyphs);
            int rows = Rows(h, glyphs);
            int firstRow = InboxRules.GlassFirstRow;
            var lines = InboxRules.MailLines(day, cols, rows);

            int painted = 0;
            for (int r = 0; r < lines.Count; r++)
            {
                int row = firstRow + r;
                if (row >= rows) break;
                string text = lines[r].Text ?? string.Empty;
                // THE RANK PICKS THE INK. The ladder lives in InboxRules (RankHeading..RankAnswer) so the painter
                // and the layout cannot disagree about which line is which -- the old version decided by matching
                // the START of the string ("PRESS ", "ADDR"), which meant a one-word edit to a label silently
                // demoted the row to body ink. Ranks are assigned where the row is built, and there is no
                // string matching left in this file.
                painted += Row(buffer, w, h, row, text, cols, glyphs, InkFor(lines[r].Rank, ink, dim, loud));
            }
            return painted;
        }

        /// <summary>
        /// ONE LADDER, THREE INKS. The tube has exactly three ranks of type -- its dim, its text, its signal -- the
        /// same three the applicant's card uses, so this screen invents no fourth. Higher rank = louder, and the
        /// two ends are fixed: a heading is the quietest thing on the glass and the answer block is the loudest,
        /// because the answer block is the only row the player must ACT on.
        /// </summary>
        public static Color32 InkFor(int rank, Color32 ink, Color32 dim, Color32 loud)
        {
            if (rank <= InboxRules.RankHeading) return dim;      // the heading
            if (rank == InboxRules.RankRule) return dim;         // the rules: structure, not copy
            if (rank == InboxRules.RankLabel) return dim;        // FROM / ADDR / SUBJ
            if (rank == InboxRules.RankAnswer) return loud;      // PRESS ... / ANSWER ...
            if (rank == InboxRules.RankAddress) return loud;     // the address is where the tell lives
            return ink;                                          // names, subjects, the body
        }

        /// <summary>
        /// The pen's step for a glyph source: the cell plus the font's own gutter.
        ///
        /// NOT `glyphs.Pitch`. A test double may legitimately report a gutter-less pitch (HelpPageTests.Atlas does,
        /// so that BUG-135 -- type welded together -- is reproducible), and a measurement that trusts it says this
        /// 175 px glass holds 35 columns when the shipped font fits 25. The number that matters is the FONT's
        /// geometry, and it is the same one `Row` draws with, so measurement and drawing cannot disagree again.
        /// </summary>
        private static int PitchOf(IGlyphSource glyphs)
        {
            if (glyphs == null) return InboxRules.GlyphPitch;
            int pitch = glyphs.CellW + MonitorScreen.LetterGap;
            if (pitch <= 0) pitch = glyphs.Pitch > 0 ? glyphs.Pitch : InboxRules.GlyphPitch;
            return pitch;
        }

        /// <summary>How many columns of type this glass holds at the shipped font's pitch.</summary>
        public static int Columns(int w, IGlyphSource glyphs)
        {
            if (glyphs == null) return InboxRules.GlassCols;
            int pitch = PitchOf(glyphs);
            if (pitch <= 0) return InboxRules.GlassCols;
            return w / pitch;
        }

        /// <summary>How many rows of type this glass holds at this glyph source's own pitch.</summary>
        public static int Rows(int h, IGlyphSource glyphs)
        {
            if (glyphs == null) return InboxRules.GlassRows;
            int pitch = (glyphs.CellH <= 0 ? 7 : glyphs.CellH) + MonitorScreen.LineGap;
            if (pitch <= 0) return InboxRules.GlassRows;
            return h / pitch;
        }

        /// <summary>
        /// One row of type, row 0 at the TOP of the glass. The pen steps by the glyph's PITCH, not its width --
        /// BUG-135, which welded the letters of a word together on two other surfaces before this one existed.
        /// </summary>
        private static int Row(Color32[] buffer, int w, int h, int row, string text, int cols,
                               IGlyphSource glyphs, Color32 ink)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int pitch = PitchOf(glyphs);
            int top = row * (glyphs.CellH + MonitorScreen.LineGap);
            int painted = 0;
            int limit = text.Length < cols ? text.Length : cols;
            for (int c = 0; c < limit; c++)
            {
                int left = c * pitch;
                for (int gy = 0; gy < glyphs.CellH; gy++)
                {
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                    {
                        if (!glyphs.InkAt(text[c], gx, gy)) continue;
                        int x = left + gx;
                        int y = top + gy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        buffer[y * w + x] = ink;
                        painted++;
                    }
                }
            }
            return painted;
        }
    }
}
