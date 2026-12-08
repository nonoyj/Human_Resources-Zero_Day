// HR//0D -- THE PAGE SURFACE (v130.31, BUG-120)
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS
//     The player, 2026-12-03, with two screenshots: "The letter tab is the one that has a next and prev button
//     and a close file button on the top left not the help tab" and "the next button can't be tapped".
//
//     He was describing the same fault twice, from two sides. The help page HAD three controls -- HudRules drew
//     CLOSE PAGE, NEXT and PREV from v130.30, and the gates asserted all three were drawn, pressable and
//     answered -- and NOTHING PAINTED THEM, because `GameHudObjects.Paint` returned as soon as it had painted
//     the page. So a screenshot of the help page showed type and no controls, and the letter -- which does draw
//     its controls, one version earlier and by hand -- looked like the one page that worked. It was not the
//     better page; it was the page whose painter had been taught the lesson.
//
//     That is BUG-111's class for the third time (a flag with no painter, a page with no painter, controls with
//     no painter). Three times is not an oversight, it is a structure: every full-screen page was a branch in
//     one long method, and each branch had to remember, by hand, to draw its own controls last. A branch that
//     forgets is invisible to every gate that only asks "are the rules right?" -- because the rules were right.
//
// THE RULE THIS FILE MAKES STRUCTURAL, BEFORE IT IS A GATE
//     A full-screen page is CONTENT. Its controls are OBJECTS. A page is composed, never painted alone:
//
//         content  (the page's own surface: paper, card, panel)
//         then     ObjectPlate.DrawObjects  (the controls the rules answered for that page)
//
//     There is exactly one place in the game that composes the two, below, and every full-screen painter goes
//     through it. A new page cannot forget its controls, because it does not own the loop that draws them.
//
// AND THE STANDARDISATION THAT GOES WITH IT (the player asked for this in the same message)
//     One control idiom for the whole game: a 1 px frame, a flat fill, a centred label, and one row reserved
//     under the content for the controls -- the same row on every page. That is `HudRules.ControlRow` (Core), and
//     every full-screen page puts its pads there, so "where are the buttons on this page" has exactly one
//     answer in the game. The letter's pads were moved onto it in this version, and so was CLOSE FILE.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    /// <summary>
    /// The one compositor for a full-screen page, and the one band its controls live in.
    /// Pure drawing: it takes the buffer, the model and the object list, and returns how many pixels it wrote.
    /// </summary>
    public static class PageSurface
    {
        // ---- THE CONTROL ROW LIVES IN CORE (`HudRules.ControlRow`), NOT HERE.
        //
        // The first draft of this file held the row's own numbers, and the compile refused it: `HudRules` builds
        // the object rects and Core must not reference the Game assembly. That is the same wall as v130.30's
        // `HelpPageCount`, and the same answer -- the number the rules place things with belongs to the rules.
        // What stays here is the part that draws: the compositor and the hint row.

        // One shared evidence-dock frame for Staff, Letter and Help. Its content is a nearest-neighbour
        // reduction of each page's existing painter, not a second renderer; the room remains visible around it.
        // The page-owned control rail stays at HudRules.ControlRow and is painted AFTER this frame.
        public const int DockX = 40, DockY = 12, DockW = 400, DockH = 208;
        public const int DockInset = 5;

        /// <summary>
        /// COMPOSE A PAGE: one compact in-world evidence dock, then every control the rules answered for it.
        /// Staff, Letter and Help share this same frame and content transform; clipboard keeps its articulated
        /// board painter. Existing page surfaces are reduced with nearest-neighbour sampling, so their font,
        /// page ownership, and content logic stay single-source. The control row remains at full touch size.
        /// </summary>
        public static int Compose(Color32[] buffer, int w, int h, HudModel m, IList<HudObject> objects,
                                  IDictionary<string, Color32> palette, IGlyphSource glyphs, int contentPixels,
                                  bool controlsPaintedWithClipboard = false)
        {
            if (buffer == null || m == null || objects == null) return contentPixels;
            // The clipboard controls are drawn by ObjectPlate into the paper before its pixel-accurate swing
            // transform, so its buttons remain part of the held object instead of floating over the room.
            if (controlsPaintedWithClipboard) return contentPixels;
            int dockPixels = 0;
            if (m.StaffOpen || m.LetterOpen || m.HelpVisible)
                dockPixels = CompactPage(buffer, w, h, palette);
            return contentPixels + dockPixels + ObjectPlate.DrawObjects(buffer, w, h, m, objects, palette, glyphs);
        }

        /// <summary>Shared compact shell + nearest-neighbour content transform. Public for the raster gate.</summary>
        public static int CompactPage(Color32[] buffer, int w, int h, IDictionary<string, Color32> palette)
        {
            if (buffer == null || palette == null || w <= 0 || h <= 0 || buffer.Length < w * h) return 0;
            var source = new Color32[w * h];
            System.Array.Copy(buffer, source, source.Length);
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < source.Length; i++) buffer[i] = clear;

            Color32 bezel = ObjectPlate.Key(palette, "steel_0");
            Color32 body = ObjectPlate.Key(palette, "steel_1");
            Color32 edge = ObjectPlate.Key(palette, "teal_2");
            Color32 warm = ObjectPlate.Key(palette, "amber_2");
            int x0 = System.Math.Max(0, DockX), y0 = System.Math.Max(0, DockY);
            int x1 = System.Math.Min(w, DockX + DockW), y1 = System.Math.Min(h, DockY + DockH);
            int painted = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    bool outer = x == DockX || x == DockX + DockW - 1 || y == DockY || y == DockY + DockH - 1;
                    bool topSignal = y == DockY + 1 && x >= DockX + 12 && x < DockX + DockW - 12;
                    bool warmIndex = x == DockX + 8 && y >= DockY + 12 && y < DockY + 30;
                    Color32 shell = outer ? bezel : (topSignal ? edge : (warmIndex ? warm : body));
                    buffer[y * w + x] = shell;
                    painted++;
                }

            int ix0 = DockX + DockInset, iy0 = DockY + DockInset;
            int iw = DockW - DockInset * 2, ih = DockH - DockInset * 2;
            for (int dy = 0; dy < ih; dy++)
                for (int dx = 0; dx < iw; dx++)
                {
                    int tx = ix0 + dx, ty = iy0 + dy;
                    if (tx < 0 || ty < 0 || tx >= w || ty >= h) continue;
                    int sx = System.Math.Min(w - 1, dx * w / iw);
                    int sy = System.Math.Min(h - 1, dy * h / ih);
                    Color32 pixel = source[sy * w + sx];
                    if (pixel.a == 0) continue;
                    buffer[ty * w + tx] = pixel;
                    painted++;
                }
            return painted;
        }

        /// <summary>
        /// THE HINT ROW: what a page prints in its own words, under its copy.
        ///
        /// Built from the objects that are actually on the page, never from a hand-written string. That is the
        /// rule the help page's copy has been carrying since v130.28 -- "a help page that is a second copy of
        /// the controls is a help page that goes wrong the first time a key changes" -- applied one step
        /// further: the row NAMES THE PADS, because the pads are the controls a thumb can reach. The keys are
        /// printed after them, in the same muted ink, as the shortcut they are (standing order 42: a key is a
        /// shortcut, never a control).
        ///
        /// A page with no pads gets no key line: an empty row of type is worse than no row.
        /// </summary>
        public static string HintRow(IList<HudObject> objects, int page, int pageCount)
        {
            if (objects == null) return string.Empty;
            var words = new List<string>();
            for (int i = 0; i < objects.Count; i++)
            {
                var o = objects[i];
                if (o == null || !o.Clickable) continue;
                // the page's own exits and turns, in the order they are laid out left to right
                if (o.Id == HudId.HelpPrev || o.Id == HudId.PrevPage) words.Add("PREV");
                else if (o.Id == HudId.HelpNext || o.Id == HudId.NextPage) words.Add("NEXT");
                else if (o.Id == HudId.HelpPage || o.Id == HudId.Letter) words.Add("CLOSE");
            }
            if (words.Count == 0) return string.Empty;
            string row = string.Join("  ", words.ToArray());
            if (pageCount > 1) row += "   " + page + "/" + pageCount;
            return row;
        }
    }
}
