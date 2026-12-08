// HR//0D -- THE ALERTS PANEL ON SCREEN (v130.25)
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS
//     The player, twice now, has pointed at the top-right corner: "For the alert tab btw can you put a hover
//     animation if its being long pressed or hovered". The hover and the long press are fixed in the object
//     layer (PointerRules, HudRules.StateOf, ObjectPlate's inset held plate) -- but looking closely at what the
//     ALERTS plaque DOES when it is pressed turned up something worse than a missing animation.
//
//     `HudRules.Objects` stopped drawing the desk while the panel is open and put a single CLOSE plaque in the
//     ALERTS plaque's own rect. Nothing painted the panel. `DeskBootstrap.SecurityPanelModel()` builds the whole
//     thing -- the rating, the three parts that add up to it, the bar, the day's alerts -- and NOTHING drew it:
//     the method has no caller anywhere in the project. So pressing ALERTS on this build replaced the desk with
//     one grey CLOSE button and an otherwise empty corner. That is, precisely, "it greys out all the choices".
//
//     This is the painter. It draws the model the rules already built, in the card's own idiom (a framed panel
//     with a measured page under the ink), and it does not decide a single number: every string on it comes
//     from `SecurityPanelModel.Lines()`.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    public static class AlertsPanel
    {
        /// <summary>
        /// The panel's rect. It sits over the top-right corner of the room -- where the plaque that opens it
        /// lives -- and stops clear of the applicant: x 260..470, y 12..214 is right of the play band's centre
        /// (the person stands at x 120..380, y 40..230, and the desk's own monitor frame is at x 120).
        /// </summary>
        // the rect comes FROM the rules: one copy, so the frame and the CLOSE control inside it agree
        public const int X = HudRules.PanelX, Y = HudRules.PanelY, W = HudRules.PanelW, H = HudRules.PanelH;
        public const int PadX = 6, PadY = 8;

        /// <summary>The CLOSE plaque's rect, as the object layer draws it (see HudRules.PanelCloseX).</summary>
        public static int CloseX { get { return HudRules.PanelCloseX; } }
        public static int CloseY { get { return HudRules.PanelCloseY; } }
        public static int CloseW { get { return HudRules.PlaqueW; } }
        public static int CloseH { get { return HudRules.PlaqueH; } }

        /// <summary>
        /// Draws the panel. Returns the ink pixel count, so a gate (and the offline dump) can prove it is not
        /// blank -- an alert panel you cannot read is the same bug as an alarm you cannot read.
        /// </summary>
        public static int Draw(Color32[] buffer, int w, int h, SecurityPanelModel model,
                               IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || model == null || palette == null || glyphs == null) return 0;
            int painted = 0;

            Color32 frame = ObjectPlate.Key(palette, "amber_3");
            Color32 frameDark = ObjectPlate.Key(palette, "amber_1");
            Color32 page = ObjectPlate.Key(palette, "panel2");
            Color32 ink = ObjectPlate.Key(palette, "paper");
            Color32 dim = ObjectPlate.Key(palette, "textdim");
            Color32 loud = ObjectPlate.Key(palette, "warn");
            Color32 rule = ObjectPlate.Key(palette, "line");

            // ---- the frame, two steps of the board's own warm ramp: the corner the plaque lives in
            for (int y = Y; y < Y + H; y++)
            {
                for (int x = X; x < X + W; x++)
                {
                    int dx = x - X, dy = y - Y, dw = W - 1 - dx, dh = H - 1 - dy;
                    if (dx > 1 && dy > 1 && dw > 1 && dh > 1) continue;
                    bool lit = dy == 0 || dx == 0;
                    if (ObjectPlate.Plot(buffer, w, h, x, y, lit ? frame : frameDark)) painted++;
                }
            }
            // ---- the page: one flat surface, so the ink is measured against a surface and not against the room
            for (int y = Y + 2; y < Y + H - 2; y++)
                for (int x = X + 2; x < X + W - 2; x++)
                    if (ObjectPlate.Plot(buffer, w, h, x, y, page)) painted++;

            int left = X + PadX + 2;
            int top = Y + PadY + 2;

            // ---- the headline at 2x: the one number the whole panel exists for, and IT MUST FIT THE PANEL.
            //
            // BUG-245 (v130.71). He sent the screenshot: "SECURITY 47 SHAK" running past the right edge with the
            // panel's own amber frame cutting through the Y. The panel is 214 px and `SECURITY 12 BREACHED` at 2x
            // is 280 px, so the longest headline this panel can actually print is
            // (214 - 2 x 8 px of pad) / 10 px = 19 cells. `Headline` was never measured against that: it is
            // `SecurityRules.HudLine`, the HUD's own 19-cell line, and the two were tuned to different widths.
            //
            // THE FIX IS NOT A SMALLER TYPE. It is the sentence the player needs: the RATING and its BAND, with
            // the word the band stands for spelled out under it at 1x where there is room for it. So the big line
            // is `SECURITY 47` (11 cells = 110 px of the 198 available) and `SHAKY` is printed below in the band
            // colour -- the same three words the band rule already owns, not a new vocabulary.
            string big = HeadlineValue(model);
            string band = HeadlineBandWord(model);
            int headInk = Text(buffer, w, h, left, top, big, glyphs, loud, 2);
            painted += headInk;
            if (headInk == 0)
                Debug.LogError("AlertsPanel: the headline '" + big + "' painted no pixels -- the panel's one number is blank");
            top += 20;
            if (band.Length > 0)
            {
                painted += Text(buffer, w, h, left, top, band, glyphs, loud, 1);
                top += 10;
            }

            // ---- the bar, drawn as cells (the model's own fill count, never recomputed here)
            int cellW = 6, cellH = 7;
            for (int i = 0; i < SecurityPanelModel.BarCells; i++)
            {
                bool filled = i < model.BarFilled;
                Color32 c = filled ? (model.Rating >= 65 ? ObjectPlate.Key(palette, "cyan_2")
                                                         : (model.Rating >= 35 ? ObjectPlate.Key(palette, "warn")
                                                                               : ObjectPlate.Key(palette, "danger")))
                                   : ObjectPlate.Key(palette, "steel_2");
                int bx = left + i * (cellW + 1), by = top;
                for (int yy = 0; yy < cellH; yy++)
                    for (int xx = 0; xx < cellW; xx++)
                        if (ObjectPlate.Plot(buffer, w, h, bx + xx, by + yy, c)) painted++;
            }
            top += cellH + 6;

            // ---- the four accounting rows (three base parts + HumanRuin), then alerts: the model's own lines,
            // from the top, skipping the headline and bar text drawn above as pixels rather than characters.
            var lines = model.Lines();
            for (int i = 2; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line)) continue;
                // THE RULE IS A LINE, NOT HYPHENS: the model prints one as dashes so a headless test can see it;
                // on screen it is a hairline that spans the page.
                if (line.Length > 3 && line[0] == '-' && line[line.Length - 1] == '-')
                {
                    for (int x = left; x < X + W - PadX - 2; x++)
                        if (ObjectPlate.Plot(buffer, w, h, x, top + 3, rule)) painted++;
                    top += 6;
                    continue;
                }
                Color32 c = i <= 4 ? dim : ink;   // the parts are facts; the alerts are what happened
                painted += Text(buffer, w, h, left, top, Fit(line, Cells), glyphs, c, 1);
                top += 10;
            }
            return painted;
        }

        /// <summary>
        /// How many characters a line of the panel holds -- at the PITCH, not the cell (v130.71, BUG-245).
        ///
        /// This said `(W - PadX*2 - 4) / 5`, i.e. five pixels per character. A 5x7 glyph is 5 px of ink and then
        /// 2 px of gap, so a character ADVANCES 7 px: the panel holds 28 characters, not 38, and every "the line
        /// fits" arithmetic in this file was over-counting by 36%. The 2 px pad either side is subtracted first
        /// because that is where the frame's own inner edge is.
        /// </summary>
        public static int Cells { get { return (W - (PadX + 2) * 2) / 7; } }

        /// <summary>The panel's inner width in pixels, which is what a 2x line has to fit inside.</summary>
        public static int InnerW { get { return W - (PadX + 2) * 2; } }

        /// <summary>
        /// THE HEADLINE'S TWO HALVES (v130.71, BUG-245): the number at 2x, the band word at 1x underneath.
        ///
        /// Derived from `model.Headline`, which is the one string the rules own, so this cannot invent a rating
        /// the model does not have. `SECURITY 47 SHAKY` splits into `SECURITY 47` and `SHAKY`; an unknown shape is
        /// printed whole at 1x rather than silently dropped, because a blank alarm panel is worse than a small one.
        /// </summary>
        public static string HeadlineValue(SecurityPanelModel model)
        {
            return SplitHeadline(model, true);
        }

        public static string HeadlineBandWord(SecurityPanelModel model)
        {
            return SplitHeadline(model, false);
        }

        private static string SplitHeadline(SecurityPanelModel model, bool wantValue)
        {
            if (model == null) return string.Empty;
            string h = model.Headline ?? string.Empty;
            // the shape is `<two words> <number> <band word>`: "SECURITY 47 SHAKY"
            var parts = h.Split(' ');
            if (parts.Length >= 3)
            {
                string band = parts[parts.Length - 1];
                string value = h.Substring(0, h.Length - band.Length - 1);
                return wantValue ? value : band;
            }
            return wantValue ? h : string.Empty;
        }

        /// <summary>Cut to the page, marking the cut -- the one wrapper every surface in this game uses.</summary>
        public static string Fit(string line, int cells)
        {
            if (string.IsNullOrEmpty(line) || cells < 1 || line.Length <= cells) return line;
            return line.Substring(0, cells - 1) + "~";
        }

        /// <summary>The card's text painter, at the panel's own scale (1 or 2). One implementation, so the panel
        /// and the night cannot disagree about where a glyph goes.</summary>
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
                                if (ObjectPlate.Plot(buffer, w, h, x + (c * glyphs.Pitch + gx) * scale + sx,
                                                     top + gy * scale + sy, ink)) painted++;
                    }
                }
            }
            return painted;
        }
    }
}
