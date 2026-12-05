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

        /// <summary>
        /// COMPOSE A PAGE: its own surface first, then every control the rules answered for it.
        ///
        /// `content` paints the page and returns its glyph count (the letter returns -1 when it has no session,
        /// which is a fault the caller handles by painting the desk instead -- see GameHudObjects).
        /// This function does not care what the page is. It only guarantees the second half happens, which is
        /// the whole point: the last three rounds each lost a page's controls to a `return` in a caller.
        /// </summary>
        public static int Compose(Color32[] buffer, int w, int h, HudModel m, IList<HudObject> objects,
                                  IDictionary<string, Color32> palette, IGlyphSource glyphs, int contentPixels,
                                  bool controlsPaintedWithClipboard = false)
        {
            if (buffer == null || m == null || objects == null) return contentPixels;
            // The clipboard controls are drawn by ObjectPlate into the paper before its pixel-accurate swing
            // transform, so its buttons remain part of the held object instead of floating over the room.
            if (controlsPaintedWithClipboard) return contentPixels;
            return contentPixels + ObjectPlate.DrawObjects(buffer, w, h, m, objects, palette, glyphs);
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
