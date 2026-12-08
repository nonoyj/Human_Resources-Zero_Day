// HR//0D -- one renderer for every clickable object on screen: HUD plates, plaques, flag tabs, stamps.
// Assembly: HRZeroDay.Game
//
// WHY ONE (v126)
//     The menu draws its rows in MenuView, the HUD drew nothing but prose in GameHud, and the ALERTS
//     popup drew its own box in DeskEvidenceOverlay. Three hand-written boxes is three chances to get the
//     state colours wrong -- and the menu already did: a selected row was painted void-on-void for two
//     rounds and read as static. So a plate is a RECT plus a STATE, drawn by this file, with the fill, ink
//     and edge coming from HudRules (Core) where the tests can see them.
//
// WHAT A PLATE LOOKS LIKE (16-bit, palette-gated)
//     A sunk 1 px border, a fill from the palette, a single bright edge on the top and left of a lit plate
//     (a bevel, the way a 16-bit button caught the room's light), and the label in the game's own 5x7 font
//     at 1x, centred. No rounded corners, no gradients, no drop shadow: this is a desk in a dark office, and
//     the cheapest way to make a plate look glued on is to round it.
//
//     The glyphs come from the same atlas as the CRT and the menu, so a label on a stamp pad and the text
//     on the monitor are the same typeface -- which is the point of the player's request P (the in-game look
//     must be the menu's look). A plate is drawn at integer canvas pixels, so it never blurs.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    public static class ObjectPlate
    {
        /// <summary>
        /// Draws one object into an RGBA canvas buffer (row 0 = top), lifted, using the palette keys that
        /// HudRules returned for its state. `glyphs` paints the label. Returns the number of ink pixels so a
        /// caller (or a test) can prove the plate is not empty -- an invisible button is a bug, not a style.
        /// </summary>
        public static int Draw(Color32[] buffer, int w, int h, HudObject o, IDictionary<string, Color32> palette,
                               IGlyphSource glyphs, bool flagged = false, bool held = false, float pressProgress = -1f)
        {
            if (buffer == null || o == null || palette == null) return 0;

            // Verdict controls are actual handled rubber stamps on the rack, not rectangular pads with a stamp icon.
            // The word and tick/cross remain redundant semantic cues; color is never the only difference.
            if (o.Id == HudId.Approve || o.Id == HudId.Reject)
            {
                float amount = pressProgress < 0f ? (held ? 1f : 0f) : Mathf.Clamp01(pressProgress);
                return DrawVerdictStamp(buffer, w, h, o, palette, glyphs, held, amount);
            }

            // These four desk openables are their own physical targets, not icon-decorated button plates.
            // The visible object and hit rect share the same bounds in HudRules; this painter supplies material,
            // state, label, and quiet handling wear without changing the action or its routing.
            if (IsDeskOpenable(o))
            {
                float amount = pressProgress < 0f ? (held ? 1f : 0f) : Mathf.Clamp01(pressProgress);
                return DrawDeskOpenable(buffer, w, h, o, palette, glyphs, held, amount);
            }

            // The physical clipboard already supplies its own shape and label. Never turn its hit region into a
            // generic HUD button: on hover/press, lift only a small set of bright corner marks around that prop.
            if (o.Id == HudId.Clipboard)
            {
                float amount = pressProgress < 0f ? (held ? 1f : 0f) : Mathf.Clamp01(pressProgress);
                return DrawClipboardCue(buffer, w, h, o, palette, amount);
            }

            // Page-owned controls are not generic plates with tiny glyphs. Each page gives the same action a
            // material-appropriate physical control: paper/file tabs, a bound-book page edge, or CRT bezel keys.
            // The label and hit rectangle stay exactly as HudRules authored them.
            if (IsPageControl(o))
            {
                float amount = pressProgress < 0f ? (held ? 1f : 0f) : Mathf.Clamp01(pressProgress);
                return DrawPageControl(buffer, w, h, o, palette, glyphs, held, amount);
            }

            // The personnel page gets file hardware for navigation and a visibly destructive handled stamp
            // for FIRE. Labels, target rectangles and the shared 120 ms press response remain rule-owned.
            if (IsStaffControl(o))
            {
                float amount = pressProgress < 0f ? (held ? 1f : 0f) : Mathf.Clamp01(pressProgress);
                return DrawStaffControl(buffer, w, h, o, palette, glyphs, held, amount);
            }

            string fillKey = IsFlag(o.Id) ? HudRules.FlagFillKey(flagged, o.State) : HudRules.FillKey(o.Id, o.State);
            string inkKey = IsFlag(o.Id) ? HudRules.FlagInkKey(flagged, o.State) : HudRules.InkKey(o.Id, o.State);
            string edgeKey = HudRules.EdgeKey(o.Id, o.State);

            Color32 fill = Key(palette, fillKey);
            Color32 ink = Key(palette, inkKey);
            Color32 edge = Key(palette, edgeKey);
            // v130.25 (UI pass): a dead pad's own border is `steel_2` now, so a disabled control is a visible
            // object with dim words in it rather than a black hole with a black word in it.
            Color32 sunk = Key(palette, o.State == HudState.Disabled ? "steel_2" : "void");

            int painted = 0;

            // ---- A FLAT CONTROL IS ITS OWN WORDS (v130.23). No fill, no border, no bevel: the manual's
            // action stays part of the card's rail, not a fourth answer row. A small physical-object glyph is
            // still allowed beside this ACTION; passive prose never enters this path and remains untouched.
            if (o.Flat)
            {
                string flatCue = SemanticCueFor(o.Id, o.Label);
                int flatIconWidth = CanFitSemanticCue(o, flatCue) ? IconWidth(o) : 0;
                int flatIconScale = flatIconWidth > 0 ? IconScale(o, flatIconWidth) : 1;
                int flatPixelWidth = flatIconWidth * flatIconScale;
                // Any pointer-down gets an immediate one-pixel seat, before a hold threshold is reached.
                // The cue is perceptible on touch as well as mouse and changes no target geometry.
                int flatShift = (held || pressProgress >= 0f) ? 1 : (o.State == HudState.Hover ? -1 : 0);
                int flatInk = DrawLabel(buffer, w, h, o, ink, glyphs, false, 0,
                                        flatIconWidth > 0 ? flatPixelWidth + 3 : 0, flatShift);
                if (flatIconWidth > 0)
                    flatInk += DrawObjectIcon(buffer, w, h, o, flatCue, ink, edge, sunk, flatIconWidth, flatIconScale, flatShift);
                return flatInk;
            }

            // ---- a HELD plate is drawn pressed IN (v130.25, BUG-105): see HudRules.DrawnHeld. One extra pixel of
            // border all round, so hover (flush, lighter) and hold (inset, darkest-lit) are two different shapes
            // rather than two nearby shades of cyan.
            bool pointerDown = pressProgress >= 0f;
            // A short down-state shifts the word/object immediately; the 120 ms travel then seats the rim
            // one additional pixel at its midpoint. `held` keeps the same seated shape for long-press actions.
            bool seated = held || (pointerDown && pressProgress >= 0.5f);
            int inset = seated ? 2 : 1;

            // ---- the body: fill inside a 1 px sunk border
            for (int y = o.Y + inset; y < o.Y + o.H - inset; y++)
            {
                for (int x = o.X + inset; x < o.X + o.W - inset; x++)
                {
                    int i = y * w + x;
                    if (i < 0 || i >= buffer.Length) continue;
                    buffer[i] = fill;
                    painted++;
                }
            }

            // ---- the border: sunk all round, with a lit bevel on the top and left of a live plate
            for (int x = o.X; x < o.X + o.W; x++)
            {
                Plot(buffer, w, h, x, o.Y, sunk);
                Plot(buffer, w, h, x, o.Y + o.H - 1, sunk);
            }
            for (int y = o.Y; y < o.Y + o.H; y++)
            {
                Plot(buffer, w, h, o.X, y, sunk);
                Plot(buffer, w, h, o.X + o.W - 1, y, sunk);
            }
            if (o.State != HudState.Disabled)
            {
                for (int x = o.X + 1; x < o.X + o.W - 1; x++) Plot(buffer, w, h, x, o.Y + 1, edge);
                for (int y = o.Y + 1; y < o.Y + o.H - 1; y++) Plot(buffer, w, h, o.X + 1, y, edge);
                // Focus is a complete shape cue, not only a glow on the top and left. Keep the existing lit
                // bevel, then close its right and bottom edges so it survives busy paper and dark room art.
                if (o.State == HudState.Hover)
                {
                    for (int x = o.X + 1; x < o.X + o.W - 1; x++) Plot(buffer, w, h, x, o.Y + o.H - 2, edge);
                    for (int y = o.Y + 1; y < o.Y + o.H - 1; y++) Plot(buffer, w, h, o.X + o.W - 2, y, edge);
                }
            }

            // The action is painted as a tiny diegetic prop, not a key legend or generic icon badge: paper,
            // bell, book, mail slot, stamp, shield, page-turner, etc. Its named verb remains full-size and
            // authoritative; the prop occupies measured left-side padding only when both can fit together.
            string cue = SemanticCueFor(o.Id, o.Label);
            int iconWidth = CanFitSemanticCue(o, cue) ? IconWidth(o) : 0;
            int iconPixelWidth = iconWidth * IconScale(o, iconWidth);
            int iconReserve = iconWidth > 0 ? RequiredLabelInset(o, iconPixelWidth) : 0;
            int visualShift = (held || pointerDown) ? 1 : (o.State == HudState.Hover ? -1 : 0);
            painted += DrawLabel(buffer, w, h, o, ink, glyphs, true, 0, iconReserve, visualShift);
            if (iconWidth > 0) painted += DrawObjectIcon(buffer, w, h, o, cue, ink, edge, sunk,
                                                          iconWidth, IconScale(o, iconWidth), visualShift);
            // ---- a flag tab shows its own state as a tick, not as a colour only (rule 2: shape first)
            if (IsFlag(o.Id) && flagged)
            {
                int tx = o.X + o.W - 5, ty = o.Y + 3;
                for (int i = 0; i < 3; i++) Plot(buffer, w, h, tx + i, ty + i, ink);
                for (int i = 0; i < 2; i++) Plot(buffer, w, h, tx - 1 - i, ty + 3 + i, ink);
            }
            // A selected reason gets a tiny stamped check at the lower-right, so persistent selection is not
            // communicated by color alone. It sits below the 5x7 label and does not change the hit rectangle.
            if (HudRules.ReasonIndex(o.Id) >= 0 && o.State == HudState.Armed)
            {
                int tx = o.X + o.W - 7, ty = o.Y + o.H - 6;
                Plot(buffer, w, h, tx, ty + 1, ink);
                Plot(buffer, w, h, tx + 1, ty + 2, ink);
                Plot(buffer, w, h, tx + 2, ty + 1, ink);
                Plot(buffer, w, h, tx + 3, ty, ink);
            }
            return painted;
        }

        private static int DrawVerdictStamp(Color32[] b, int w, int h, HudObject o,
                                            IDictionary<string, Color32> palette, IGlyphSource glyphs,
                                            bool held, float pressProgress)
        {
            bool approve = o.Id == HudId.Approve;
            bool disabled = o.State == HudState.Disabled;
            bool hover = o.State == HudState.Hover;
            int depth = Mathf.RoundToInt(Mathf.Clamp01(pressProgress) * 2f);
            int lift = hover && depth == 0 ? -1 : 0;
            int x = o.X + 1;
            int y = o.Y + 1 + lift + depth;
            int rw = o.W - 2;
            int baseH = o.H - 12 - depth;
            Color32 face = Key(palette, HudRules.FillKey(o.Id, o.State));
            Color32 ink = Key(palette, HudRules.InkKey(o.Id, o.State));
            Color32 edge = Key(palette, HudRules.EdgeKey(o.Id, o.State));
            Color32 wood = Key(palette, disabled ? "steel_1" : "wood_2");
            Color32 woodLight = Key(palette, disabled ? "steel_2" : "wood_4");
            Color32 woodDark = Key(palette, disabled ? "steel_0" : "wood_0");
            int n = 0;

            // The die-cut shadow is its own narrow contact line, always inside the authored hit rectangle.
            n += FillRect(b, w, h, x + 5, o.Y + o.H - 2, rw - 10, 1, woodDark);

            // Rubber face / platen. A pressed stamp seats downward and loses its raised top bevel while the
            // hit rectangle stays fixed; hover raises the handle by one raster pixel.
            n += FillRect(b, w, h, x + 3, y + 10, rw - 6, baseH, woodDark);
            n += FillRect(b, w, h, x + 3, y + 9, rw - 6, baseH, face);
            if (!held && !disabled)
                n += FillRect(b, w, h, x + 5, y + 9, rw - 10, 1, edge);
            n += FillRect(b, w, h, x + 5, y + 10, rw - 10, 1, woodLight);

            // Classic office-stamp silhouette: a broad die head, narrow neck, and turned wooden knob.
            int cx = o.X + o.W / 2;
            n += FillRect(b, w, h, cx - 7, y + 1, 14, 4, woodDark);
            n += FillRect(b, w, h, cx - 6, y + 1, 12, 3, wood);
            n += FillRect(b, w, h, cx - 5, y + 1, 8, 1, woodLight);
            n += FillRect(b, w, h, cx - 3, y + 4, 6, 6, woodDark);
            n += FillRect(b, w, h, cx - 2, y + 4, 4, 5, wood);
            n += FillRect(b, w, h, cx - 1, y + 4, 2, 1, woodLight);

            // The action word stays on the stamp's face. A compact check/cross repeats the meaning in shape,
            // so a warm/cool color shift is never asked to explain APPROVE versus REJECT by itself.
            var label = new HudObject
            {
                Id = o.Id, X = x + 2, Y = y + 12, W = rw - 4, H = 8,
                Label = o.Label, State = o.State, LabelScale = o.LabelScale
            };
            n += DrawLabel(b, w, h, label, ink, glyphs, true);
            int markX = x + 7, markY = y + 14;
            if (approve)
            {
                Plot(b, w, h, markX, markY + 2, ink);
                Plot(b, w, h, markX + 1, markY + 3, ink);
                Plot(b, w, h, markX + 2, markY + 2, ink);
                Plot(b, w, h, markX + 3, markY + 1, ink);
                Plot(b, w, h, markX + 4, markY, ink);
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    Plot(b, w, h, markX + i, markY + i / 2, ink);
                    Plot(b, w, h, markX + i, markY + 2 - i / 2, ink);
                }
            }
            if (hover && !disabled)
                n += FrameRect(b, w, h, o.X + 1, o.Y + 1, o.W - 2, o.H - 2, edge);
            return n;
        }

        private static bool IsStaffControl(HudObject o)
        {
            return o != null && (o.Id == HudId.StaffClose || o.Id == HudId.StaffFire ||
                                 o.Id == HudId.StaffPrev || o.Id == HudId.StaffNext);
        }

        private static int DrawStaffControl(Color32[] b, int w, int h, HudObject o,
                                            IDictionary<string, Color32> palette, IGlyphSource glyphs,
                                            bool held, float pressProgress)
        {
            bool fire = o.Id == HudId.StaffFire;
            bool disabled = o.State == HudState.Disabled;
            bool hover = o.State == HudState.Hover;
            int depth = Mathf.RoundToInt(Mathf.Clamp01(pressProgress) * 2f);
            int lift = hover && depth == 0 ? -1 : 0;
            int x = o.X + 1;
            int y = o.Y + 1 + lift + depth;
            int rw = o.W - 2;
            int rh = o.H - 3 - depth;
            Color32 face, light, shade, ink, edge, shadow;

            if (fire)
            {
                face = Key(palette, disabled ? "steel_1" : (depth > 0 ? "orange" : (hover ? "red_2" : "red_1")));
                light = Key(palette, disabled ? "steel_2" : "red_2");
                shade = Key(palette, disabled ? "steel_0" : "red_0");
                ink = Key(palette, disabled ? "muted" : (depth > 0 || hover ? "void" : "white"));
                edge = Key(palette, disabled ? "steel_2" : "red_2");
                shadow = Key(palette, "void");
            }
            else
            {
                face = Key(palette, disabled ? "steel_1" : (o.Id == HudId.StaffClose ? "paper_2" : "paper_3"));
                light = Key(palette, disabled ? "steel_2" : "paperdim");
                shade = Key(palette, disabled ? "steel_0" : "paper_1");
                ink = Key(palette, disabled ? "muted" : "void");
                edge = Key(palette, disabled ? "steel_2" : (held || depth > 0 ? "brass" : "wood_3"));
                shadow = Key(palette, "void");
            }

            int n = 0;
            n += FillRect(b, w, h, x + 4, o.Y + o.H - 2, rw - 8, 1, shadow);
            if (fire)
            {
                // A small handled rubber stamp, with a red die face. The warning is carried by both shape and
                // the explicit FIRE -4 label, never by red alone. Disabled state remains legible but visibly sunk.
                int cx = x + rw / 2;
                n += FillRect(b, w, h, cx - 7, y + 2, 14, 4, shade);
                n += FillRect(b, w, h, cx - 6, y + 2, 12, 3, face);
                n += FillRect(b, w, h, cx - 2, y + 5, 4, 5, shade);
                n += FillRect(b, w, h, x + 3, y + 9, rw - 6, rh - 9, shadow);
                n += FillRect(b, w, h, x + 3, y + 8, rw - 6, rh - 9, face);
                n += FillRect(b, w, h, x + 5, y + 8, rw - 10, 1, light);
                var label = new HudObject { Id = o.Id, X = x + 2, Y = y + 10, W = rw - 4, H = rh - 10,
                                            Label = o.Label, State = o.State, LabelScale = o.LabelScale };
                n += DrawLabel(b, w, h, label, ink, glyphs, true, 0, 0, held || depth > 0 ? 1 : 0);
            }
            else
            {
                // Close is a pocket-file tab; PREV/NEXT are stacked index cards with a directional notch.
                bool close = o.Id == HudId.StaffClose;
                n += FillSlantedRect(b, w, h, x + 3, y + 7, rw - 6, rh - 9, shadow, 1);
                n += FillSlantedRect(b, w, h, x + 2, y + 6, rw - 6, rh - 9, shade, 1);
                n += FillSlantedRect(b, w, h, x + 2, y + 5, rw - 7, rh - 9, face, 1);
                if (close)
                {
                    n += FillRect(b, w, h, x + 7, y + 2, 20, 4, shade);
                    n += FillRect(b, w, h, x + 8, y + 2, 17, 1, light);
                    n += FillRect(b, w, h, x + 5, y + 6, 2, 2, edge);
                }
                else
                {
                    int ax = o.Id == HudId.StaffPrev ? x + 5 : x + rw - 8;
                    int dir = o.Id == HudId.StaffPrev ? -1 : 1;
                    for (int k = 0; k < 4; k++)
                    {
                        int px = ax + (dir > 0 ? k / 2 : -(k / 2));
                        int py = y + 9 + k - (k > 1 ? (k - 1) * 2 : 0);
                        Plot(b, w, h, px, py, edge);
                    }
                }
                var label = new HudObject { Id = o.Id, X = x + 1, Y = y + 7, W = rw - 2, H = rh - 8,
                                            Label = o.Label, State = o.State, LabelScale = o.LabelScale };
                n += DrawLabel(b, w, h, label, ink, glyphs, true, 0, 0, held || depth > 0 ? 1 : 0);
            }
            if (hover && !disabled) n += FrameRect(b, w, h, o.X + 1, o.Y + 1, o.W - 2, o.H - 2, edge);
            return n;
        }

        private static bool IsPageControl(HudObject o)
        {
            if (o == null) return false;
            switch (o.Id)
            {
                case HudId.Letter: return o.Label == "CLOSE FILE";
                case HudId.Alerts:
                    return o.Label == "CLOSE" && o.X == HudRules.PanelCloseX && o.Y == HudRules.PanelCloseY &&
                           o.W == HudRules.PlaqueW && o.H == HudRules.PlaqueH;
                case HudId.PrevPage: case HudId.NextPage:
                case HudId.HelpPage: case HudId.HelpPrev: case HudId.HelpNext:
                case HudId.InboxClose: case HudId.InboxPrev: case HudId.InboxNext:
                    return true;
                default: return false;
            }
        }

        private static int DrawPageControl(Color32[] b, int w, int h, HudObject o,
                                           IDictionary<string, Color32> palette, IGlyphSource glyphs, bool held,
                                           float pressProgress)
        {
            bool letter = o.Id == HudId.Letter || o.Id == HudId.PrevPage || o.Id == HudId.NextPage;
            bool manual = o.Id == HudId.HelpPage || o.Id == HudId.HelpPrev || o.Id == HudId.HelpNext;
            bool inbox = o.Id == HudId.InboxClose || o.Id == HudId.InboxPrev || o.Id == HudId.InboxNext;
            bool panelClose = o.Id == HudId.Alerts && o.Label == "CLOSE" &&
                              o.X == HudRules.PanelCloseX && o.Y == HudRules.PanelCloseY;
            if (!letter && !manual && !inbox && !panelClose) return 0;

            bool close = o.Label == "CLOSE" || o.Label == "CLOSE FILE";
            bool previous = o.Label == "PREV";
            bool disabled = o.State == HudState.Disabled;
            bool hover = o.State == HudState.Hover;
            // Timed press travel: a held finger compresses this page-owned prop over 120 ms, then it
            // remains seated for as long as the pointer stays down. A file leaf, book leaf, or CRT rocker
            // sinks no more than two raster pixels. The HudRules hit rectangle never moves or shrinks.
            int pressDepth = Mathf.RoundToInt(Mathf.Clamp01(pressProgress) * 2f);
            int x = o.X + 1;
            int y = o.Y + (hover ? 0 : 1) + pressDepth;
            int rw = o.W - 2;
            int rh = o.H - 1 - pressDepth;
            Color32 face, faceLight, faceShade, ink, edge, dark;
            if (letter)
            {
                face = Key(palette, disabled ? "steel_1" : "paper_3");
                faceLight = Key(palette, disabled ? "steel_2" : "paperdim");
                faceShade = Key(palette, disabled ? "steel_0" : "brass");
                ink = Key(palette, disabled ? "steel_3" : "void");
                edge = Key(palette, disabled ? "steel_2" : (held ? "warn" : "wood_3"));
                dark = Key(palette, "void");
            }
            else if (manual)
            {
                face = Key(palette, disabled ? "steel_1" : "amber_2");
                faceLight = Key(palette, disabled ? "steel_2" : "paperdim");
                faceShade = Key(palette, disabled ? "steel_0" : "wood_3");
                ink = Key(palette, disabled ? "steel_3" : "paper");
                edge = Key(palette, disabled ? "steel_2" : (held ? "signal" : "wood_3"));
                dark = Key(palette, "void");
            }
            else
            {
                face = Key(palette, disabled ? "steel_0" : "steel_2");
                faceLight = Key(palette, disabled ? "steel_1" : "steel_3");
                faceShade = Key(palette, disabled ? "steel_2" : "void");
                ink = Key(palette, disabled ? "steel_3" : "white");
                edge = Key(palette, disabled ? "steel_2" : (held ? "signal" : "cyan_2"));
                dark = Key(palette, "void");
            }

            int n = 0;
            if (letter && close)
            {
                // CLOSE FILE is a pocket folder tab, not a latch icon inside a plate. The cut tab and stepped
                // jacket edge are the silhouette; CLOSE FILE is printed on the file itself.
                n += FillSlantedRect(b, w, h, x + 5, y + 8, rw - 11, rh - 12, dark, 1);
                n += FillSlantedRect(b, w, h, x + 4, y + 7, rw - 11, rh - 12, faceShade, 1);
                n += FillSlantedRect(b, w, h, x + 4, y + 6, rw - 12, rh - 12, face, 1);
                n += FillRect(b, w, h, x + 8, y + 2, 22, 5, faceShade);
                n += FillRect(b, w, h, x + 9, y + 2, 19, 1, faceLight);
                n += FillRect(b, w, h, x + 7, y + 7, 2, 2, edge); // jacket's metal catch
                n += FillRect(b, w, h, x + 10, y + rh - 4, rw - 19, 1, faceShade);
            }
            else if (letter)
            {
                // LETTER TURNS are loose leaves. Three staggered sheets and a deep folded corner identify the
                // object before the word; the page edge curls left for PREV and right for NEXT.
                n += FillSlantedRect(b, w, h, x + 11, y + 7, rw - 23, rh - 12, dark, 1);
                n += FillSlantedRect(b, w, h, x + 9, y + 5, rw - 22, rh - 12, faceShade, 1);
                n += FillSlantedRect(b, w, h, x + 7, y + 4, rw - 21, rh - 11, faceLight, 1);
                n += FillSlantedRect(b, w, h, x + 6, y + 3, rw - 21, rh - 11, face, 1);
                int foldX = previous ? x + 6 : x + rw - 15;
                for (int i = 0; i < 8; i++)
                {
                    int fx = previous ? foldX + i : foldX + 7 - i;
                    for (int yy = 0; yy <= i / 2; yy++) Plot(b, w, h, fx, y + 3 + yy, faceLight);
                }
                n += FillRect(b, w, h, x + 15, y + rh - 5, rw - 31, 1, faceShade); // paper grain rule
                n += FillRect(b, w, h, x + 17, y + rh - 3, rw - 35, 1, edge); // stacked page edges
            }
            else if (manual)
            {
                // FIELD MANUAL is a bound volume: stitched leather cover, visible page block and a leaf that
                // lifts at the requested edge. CLOSE exposes the cover clasp. No enclosing shared plate.
                n += FillRect(b, w, h, x + 3, y + 4, rw - 6, rh - 8, dark);
                n += FillRect(b, w, h, x + 2, y + 3, rw - 6, rh - 8, faceShade);
                n += FillRect(b, w, h, x + 2, y + 2, rw - 7, rh - 8, face);
                n += FillRect(b, w, h, x + 8, y + 3, 3, rh - 10, dark); // bound spine
                for (int sy = y + 7; sy < y + rh - 5; sy += 3) Plot(b, w, h, x + 14, sy, faceLight);
                n += FillRect(b, w, h, x + rw - 10, y + 6, 2, rh - 11, faceLight); // page block
                if (close)
                {
                    n += FillRect(b, w, h, x + rw - 16, y + 7, 4, rh - 13, edge);
                    n += FillRect(b, w, h, x + rw - 15, y + 8, 2, rh - 15, faceLight);
                }
                else
                {
                    int leafX = previous ? x + 3 : x + rw - 8;
                    n += FillRect(b, w, h, leafX, y + 6, 4, rh - 11, faceLight);
                    n += FillRect(b, w, h, previous ? leafX + 1 : leafX + 2, y + 7, 2, rh - 13, edge);
                }
            }
            else if (inbox)
            {
                // INBOX controls are captive CRT hardware: two screw heads, a recessed slot and a spring rocker.
                // The rocker itself compresses one pixel under a hold; directional arrows sit at its ends.
                n += FillRect(b, w, h, x + 8, y + 5, rw - 16, rh - 9, dark);
                n += FillRect(b, w, h, x + 7, y + 4, rw - 16, rh - 9, faceShade);
                n += FillRect(b, w, h, x + 7, y + 3, rw - 16, rh - 9, face);
                n += FillRect(b, w, h, x + 9, y + 5, rw - 20, 1, faceLight);
                Plot(b, w, h, x + 4, y + 6, faceLight);
                Plot(b, w, h, x + rw - 5, y + 6, faceLight);
                if (close)
                {
                    n += FillRect(b, w, h, x + 3, y + 6, 3, rh - 11, edge); // monitor eject lever
                    n += FillRect(b, w, h, x + 2, y + 6, 5, 1, faceLight);
                }
                else
                {
                    int cx = previous ? x + 5 : x + rw - 9;
                    for (int i = 0; i < 5; i++)
                        Plot(b, w, h, previous ? cx + i : cx - i, y + 7 + i / 2, edge);
                }
            }
            else
            {
                // SECURITY CLOSE is a sliding latch fixed to the popup's lower rail, not a detached button.
                n += FillRect(b, w, h, x + 2, y + 2, rw - 10, 1, faceShade);
                n += FillRect(b, w, h, x + 2, y + rh - 3, rw - 10, 1, dark);
                n += FillRect(b, w, h, x + rw - 8, y + 2, 4, rh - 5, edge);
                n += FillRect(b, w, h, x + rw - 7, y + 3, 2, rh - 7, faceLight);
                n += FillRect(b, w, h, x + rw - 11, y + 4, 3, rh - 8, faceShade);
            }

            int labelShift = held ? 1 : (hover ? -1 : 0);
            int motifWidth = close ? 0 : 13;
            n += DrawLabel(b, w, h, o, ink, glyphs, true, 0, motifWidth, labelShift);
            if (motifWidth > 0 && letter)
            {
                // A loose leaf with its folded corner and three ruled lines sits beside PREV/NEXT. That small
                // pictogram survives the 480x270 scale better than relying on a material tint alone.
                int ix = x + 4, iy = y + 6;
                n += FillRect(b, w, h, ix + 2, iy + 1, 8, 12, dark);
                n += FillRect(b, w, h, ix + 1, iy, 8, 12, faceShade);
                n += FillRect(b, w, h, ix, iy, 7, 11, faceLight);
                n += FillRect(b, w, h, ix + 1, iy + 1, 5, 1, faceShade);
                n += FillRect(b, w, h, ix + 1, iy + 4, 4, 1, faceShade);
                n += FillRect(b, w, h, ix + 1, iy + 7, 4, 1, faceShade);
                if (Plot(b, w, h, ix + 6, iy, edge)) n++;
            }
            else if (motifWidth > 0 && manual)
            {
                // Miniature hand-stitched bound manual: amber cover, dark hinge, ivory page block, warm stitch.
                int ix = x + 4, iy = y + 5;
                n += FillRect(b, w, h, ix + 2, iy + 1, 9, 14, dark);
                n += FillRect(b, w, h, ix, iy, 9, 14, face);
                n += FillRect(b, w, h, ix + 1, iy + 1, 2, 12, faceShade);
                n += FillRect(b, w, h, ix + 6, iy + 2, 2, 10, faceLight);
                for (int sy = 2; sy < 13; sy += 3) if (Plot(b, w, h, ix + 2, iy + sy, edge)) n++;
            }
            else if (motifWidth > 0 && inbox)
            {
                // A miniature CRT bezel and its two arrow pixels distinguish monitor hardware from a page tab.
                int ix = x + 3, iy = y + 7;
                n += FillRect(b, w, h, ix, iy, 11, 11, dark);
                n += FillRect(b, w, h, ix + 1, iy + 1, 9, 8, face);
                n += FillRect(b, w, h, ix + 2, iy + 2, 7, 1, faceLight);
                if (previous)
                {
                    if (Plot(b, w, h, ix + 4, iy + 4, edge)) n++;
                    if (Plot(b, w, h, ix + 3, iy + 5, edge)) n++;
                    if (Plot(b, w, h, ix + 4, iy + 6, edge)) n++;
                }
                else
                {
                    if (Plot(b, w, h, ix + 7, iy + 4, edge)) n++;
                    if (Plot(b, w, h, ix + 8, iy + 5, edge)) n++;
                    if (Plot(b, w, h, ix + 7, iy + 6, edge)) n++;
                }
                n += FillRect(b, w, h, ix + 3, iy + 10, 1, 1, faceLight);
                n += FillRect(b, w, h, ix + 8, iy + 10, 1, 1, faceLight);
            }
            return n;
        }

        private static bool HasDeskOpenables(IList<HudObject> objects)
        {
            if (objects == null) return false;
            bool letter = false, inbox = false, alerts = false, help = false;
            foreach (var o in objects)
            {
                if (!IsDeskOpenable(o)) continue;
                if (o.Id == HudId.Letter) letter = true;
                else if (o.Id == HudId.Inbox) inbox = true;
                else if (o.Id == HudId.Alerts) alerts = true;
                else if (o.Id == HudId.Help) help = true;
            }
            return letter && inbox && alerts && help;
        }

        private static int DrawOpenableRail(Color32[] b, int w, int h, IDictionary<string, Color32> palette)
        {
            int x = HudRules.ControlRailX, y = HudRules.ControlRailY;
            int rw = HudRules.ControlRailW, rh = HudRules.ControlRailH;
            if (x < 0 || y < 0 || x + rw > w || y + rh > h) return 0;
            int n = 0;
            Color32 rim = Key(palette, "wood_1");
            Color32 face = Key(palette, "wood_2");
            Color32 dark = Key(palette, "wood_0");
            Color32 lit = Key(palette, "wood_3");
            Color32 fastener = Key(palette, "steel_1");
            n += FillRect(b, w, h, x, y, rw, rh, rim);
            n += FillRect(b, w, h, x + 1, y + 1, rw - 2, rh - 2, face);
            n += FillRect(b, w, h, x + 2, y + 2, rw - 4, 1, lit);
            n += FillRect(b, w, h, x + 2, y + rh - 3, rw - 4, 1, dark);
            // Three recessed seams align with the gaps between the physical objects.
            for (int i = 1; i < 4; i++)
            {
                int sx = HudRules.LetterX + i * (HudRules.OpenableW + HudRules.OpenableGap) - HudRules.OpenableGap;
                n += FillRect(b, w, h, sx, y + 2, HudRules.OpenableGap, rh - 4, dark);
            }
            // Captive end screws keep the fascia attached to the desk apron, not floating under the slab.
            foreach (int sx in new[] { x + 2, x + rw - 3 })
                foreach (int sy in new[] { y + 5, y + rh - 6 })
                {
                    n += FillRect(b, w, h, sx, sy, 2, 1, fastener);
                    n += FillRect(b, w, h, sx + 1, sy, 1, 1, dark);
                }
            return n;
        }

        private static bool IsDeskOpenable(HudObject o)
        {
            if (o == null) return false;
            // HudId.Letter is also reused by the letter page's CLOSE FILE action. Select the physical-object
            // treatment by the four approved desk bounds, not by id alone, so a page control keeps its original
            // plate painter and ownership while the desk folder remains one coherent tappable object.
            return (o.Id == HudId.Letter && o.X == HudRules.LetterX && o.Y == HudRules.LetterY &&
                    o.W == HudRules.LetterW && o.H == HudRules.LetterH) ||
                   (o.Id == HudId.Inbox && o.X == HudRules.InboxX && o.Y == HudRules.InboxY &&
                    o.W == HudRules.InboxW && o.H == HudRules.InboxH) ||
                   (o.Id == HudId.Alerts && o.X == HudRules.AlertsX && o.Y == HudRules.AlertsY &&
                    o.W == HudRules.AlertsW && o.H == HudRules.AlertsH) ||
                   (o.Id == HudId.Help && o.X == HudRules.HelpX && o.Y == HudRules.HelpY &&
                    o.W == HudRules.HelpW && o.H == HudRules.HelpH);
        }

        /// <summary>
        /// Paint the four openable controls as recognizable desk objects. Each silhouette is the target itself:
        /// paper folder, wire inbox, status console, and bound field manual. Localized scuffs and softened edges
        /// suggest handling; they are restrained, material-specific, and never reduce label contrast.
        /// </summary>
        private static int DrawDeskOpenable(Color32[] b, int w, int h, HudObject o,
                                            IDictionary<string, Color32> palette, IGlyphSource glyphs,
                                            bool held, float pressProgress)
        {
            // A press settles the object one canvas pixel into the desk. The entire shifted silhouette stays
            // inside its own target; hover only changes the object's own rim, so no painted affordance escapes
            // the matching hit rectangle or borrows a neighbor's pixels.
            int pressDepth = Mathf.RoundToInt(Mathf.Clamp01(pressProgress) * 2f);
            int x = o.X, y = o.Y + pressDepth, rw = o.W, rh = o.H - pressDepth;
            bool disabled = o.State == HudState.Disabled;
            bool active = o.State != HudState.Idle && !disabled;
            Color32 wood = Key(palette, disabled ? "steel_1" : "wood_2");
            Color32 woodLight = Key(palette, disabled ? "steel_2" : "wood_3");
            Color32 woodDark = Key(palette, "wood_0");
            Color32 paper = Key(palette, disabled ? "steel_0" : "paper");
            Color32 paperLight = Key(palette, disabled ? "steel_1" : "paper_3");
            Color32 paperShade = Key(palette, disabled ? "steel_2" : "paper_2");
            Color32 metal = Key(palette, disabled ? "steel_1" : "steel_2");
            Color32 metalLight = Key(palette, disabled ? "steel_2" : "steel_3");
            Color32 ink = Key(palette, disabled ? "steel_3" :
                (o.Id == HudId.Inbox || o.Id == HudId.Alerts ? "white" :
                 (o.Id == HudId.Help ? "paper" : "void")));
            Color32 lit = Key(palette, held ? "signal" : (active ? "cyan_2" : "steel_3"));
            int n = 0;

            // The contact shadow hugs the near (bottom) edge in this top-left-origin canvas. It is deliberately
            // inside the approved prop bounds; the painter never borrows a neighboring object's pixels.
            n += FillRect(b, w, h, x + 3, y + rh - 2, rw - 6, 1, woodDark);
            if (o.Id == HudId.Letter)
            {
                // ARCHIVE JACKET. A staggered sheet block, folded manila body, and a real top-tab silhouette.
                // The existing action word lives on that tab, where a file's contents are normally indexed.
                n += FillSlantedRect(b, w, h, x + 8, y + 11, rw - 15, rh - 14, paperShade, 2);
                n += FillSlantedRect(b, w, h, x + 5, y + 9, rw - 11, rh - 12, paperLight, 1);
                n += FillSlantedRect(b, w, h, x + 3, y + 9, rw - 7, rh - 12, paper, 1);
                n += FillRect(b, w, h, x + 6, y + 2, 44, 10, woodDark); // tab's shadow / cut profile
                n += FillRect(b, w, h, x + 6, y + 1, 43, 9, paperShade);
                n += FillRect(b, w, h, x + 7, y + 2, 41, 7, paper);
                n += FillRect(b, w, h, x + 6, y + 10, rw - 12, 1, woodLight); // scored fold
                n += FillRect(b, w, h, x + 11, y + 13, 1, rh - 18, paperShade); // folded spine crease
                n += FillRect(b, w, h, x + 15, y + rh - 5, 22, 1, woodLight); // rubbed lower edge
                n += FillRect(b, w, h, x + rw - 10, y + rh - 7, 2, 2, paperShade); // dog-eared corner
                // A real sheet peeks from the jacket's open mouth; its short rule marks are paper, not extra copy.
                n += FillRect(b, w, h, x + rw - 34, y + 12, 25, 15, paperShade);
                n += FillRect(b, w, h, x + rw - 35, y + 11, 25, 15, paperLight);
                n += FillRect(b, w, h, x + rw - 31, y + 14, 15, 1, paperShade);
                n += FillRect(b, w, h, x + rw - 31, y + 17, 18, 1, paperShade);
                n += FillRect(b, w, h, x + rw - 31, y + 20, 12, 1, paperShade);
                n += DrawRegionLabel(b, w, h, o, glyphs, x + 8, y + 2, 39, 7, ink, held);
                if (active) n += FrameRect(b, w, h, x + 2, y + 4, rw - 4, rh - 7, lit);
            }
            else if (o.Id == HudId.Inbox)
            {
                // WIRE LETTER TRAY. The lifted rear rail, open side mesh, paper stack, and front nameplate
                // reproduce the shallow wire-basket construction seen in mid-century desk trays.
                n += FillRect(b, w, h, x + 7, y + 10, rw - 14, rh - 14, woodDark);
                n += FillRect(b, w, h, x + 12, y + 13, rw - 24, 12, paperShade);
                n += FillRect(b, w, h, x + 14, y + 11, rw - 28, 12, paper);
                // Slightly fanned sheet edges make the tray look used, while all paper stays inside the wire rim.
                n += FillRect(b, w, h, x + 17, y + 10, rw - 35, 1, paperLight);
                n += FillRect(b, w, h, x + 19, y + 12, rw - 39, 1, paperShade);
                n += FillRect(b, w, h, x + 17, y + 15, rw - 35, 1, paperShade); // sheet edge
                n += FillRect(b, w, h, x + 7, y + 8, rw - 14, 2, metalLight); // rear wire rail
                n += FillRect(b, w, h, x + 5, y + 6, 2, rh - 13, metal);
                n += FillRect(b, w, h, x + rw - 7, y + 6, 2, rh - 13, metal);
                n += FillRect(b, w, h, x + 6, y + 6, 1, rh - 14, metalLight);
                n += FillRect(b, w, h, x + rw - 7, y + 6, 1, rh - 14, metalLight);
                for (int xx = x + 10; xx < x + rw - 8; xx += 8)
                    n += FillRect(b, w, h, xx, y + 8, 1, 4, woodDark); // open mesh above the paper
                n += FillRect(b, w, h, x + 5, y + 2, rw - 10, 6, metal);
                n += FillRect(b, w, h, x + 8, y + 2, rw - 16, 1, metalLight); // folded front lip
                n += FillRect(b, w, h, x + 9, y + 1, rw - 18, 7, metal);
                n += DrawRegionLabel(b, w, h, o, glyphs, x + 10, y + 1, rw - 20, 7, ink, held);
                if (active) n += FrameRect(b, w, h, x + 4, y + 3, rw - 8, rh - 5, lit);
            }
            else if (o.Id == HudId.Alerts)
            {
                // ENAMEL STATUS CONSOLE. One framed face, a screwed-on legend, and three matching neutral
                // indicator lenses. No lamp is color-coded: this prop adds no alert meaning or state.
                n += FillRect(b, w, h, x + 3, y + 4, rw - 6, rh - 7, woodDark);
                n += FillRect(b, w, h, x + 4, y + 5, rw - 8, rh - 9, metal);
                n += FillRect(b, w, h, x + 6, y + 7, rw - 12, rh - 13, metalLight);
                n += FillRect(b, w, h, x + 7, y + 2, rw - 14, 9, woodDark); // inset legend plate
                n += FillRect(b, w, h, x + 8, y + 2, rw - 16, 7, metal);
                n += FillRect(b, w, h, x + 9, y + 3, rw - 18, 1, metalLight);
                n += DrawRegionLabel(b, w, h, o, glyphs, x + 8, y + 3, rw - 16, 7, ink, held);
                for (int lamp = 0; lamp < 3; lamp++)
                {
                    int lx = x + 11 + lamp * 18;
                    n += FillRect(b, w, h, lx, y + 18, 9, 7, woodDark); // recessed bezel
                    n += FillRect(b, w, h, lx + 1, y + 19, 7, 5, metal);
                    n += FillRect(b, w, h, lx + 2, y + 20, 5, 2, disabled ? metalLight : paperLight);
                    n += FillRect(b, w, h, lx + 2, y + 20, 3, 1, disabled ? metalLight : paper);
                }
                // A short speaker grille on the spare right side makes the housing read as equipment, not a tile.
                for (int row = 0; row < 3; row++)
                    n += FillRect(b, w, h, x + rw - 17, y + 18 + row * 3, 9, 1, woodDark);
                n += FillRect(b, w, h, x + rw - 17, y + 17, 9, 1, metalLight);
                // Small captive screws and a worn lower edge make this read as an instrument, not a tile.
                n += FillRect(b, w, h, x + 5, y + 6, 1, 1, metalLight);
                n += FillRect(b, w, h, x + rw - 6, y + 6, 1, 1, metalLight);
                n += FillRect(b, w, h, x + 5, y + rh - 5, 2, 1, woodLight);
                if (active) n += FrameRect(b, w, h, x + 2, y + 3, rw - 4, rh - 5, lit);
            }
            else // Help
            {
                // POCKET FIELD MANUAL. A navy cloth board, pale text block, bound spine, double rule and
                // softened corners distinguish it from loose paper; the original HELP label is stamped on-cover.
                n += FillRect(b, w, h, x + 8, y + 4, rw - 14, rh - 8, paperShade); // page block shadow
                n += FillRect(b, w, h, x + 9, y + 3, rw - 14, rh - 8, paper);
                n += FillSlantedRect(b, w, h, x + 4, y + 3, rw - 10, rh - 6, woodDark, -1); // board thickness
                n += FillSlantedRect(b, w, h, x + 3, y + 2, rw - 12, rh - 6,
                                     Key(palette, disabled ? "steel_1" : "suit_1"), -2);
                n += FillRect(b, w, h, x + 5, y + 4, 5, rh - 10, Key(palette, disabled ? "steel_2" : "suit_2")); // cloth spine
                n += FillRect(b, w, h, x + 6, y + 5, 1, rh - 12, paperShade); // hinge highlight
                n += FillRect(b, w, h, x + 13, y + 6, rw - 29, 1, Key(palette, disabled ? "steel_3" : "suit_2"));
                n += FillRect(b, w, h, x + 13, y + rh - 8, rw - 29, 1, Key(palette, disabled ? "steel_3" : "suit_2"));
                n += FillRect(b, w, h, x + rw - 11, y + 4, 2, 2, woodLight); // handled corner
                // Short sewn stitches and a tucked bookmark are physical affordance cues, not extra controls.
                for (int stitch = 0; stitch < 3; stitch++)
                    n += FillRect(b, w, h, x + 7, y + 9 + stitch * 7, 2, 1, paperShade);
                n += FillRect(b, w, h, x + rw - 8, y + rh - 15, 3, 10, Key(palette, disabled ? "steel_2" : "suit_2"));
                n += FillRect(b, w, h, x + rw - 8, y + rh - 5, 1, 1, woodLight); // bookmark's cloth tip
                n += DrawRegionLabel(b, w, h, o, glyphs, x + 13, y + 13, rw - 29, 7, ink, held);
                if (active) n += FrameRect(b, w, h, x + 2, y + 2, rw - 4, rh - 4, lit);
            }
            return n;
        }

        private static int DrawRegionLabel(Color32[] b, int w, int h, HudObject source, IGlyphSource glyphs,
                                           int x, int y, int rw, int rh, Color32 ink, bool held)
        {
            var label = new HudObject
            {
                Id = source.Id, X = x, Y = y, W = rw, H = rh, Label = source.Label,
                State = source.State, LabelScale = source.LabelScale
            };
            return DrawLabel(b, w, h, label, ink, glyphs, true, 0, 0, held ? 1 : 0);
        }

        /// <summary>One-to-three-pixel skew keeps thin office objects from reading as a row of flat UI bars.</summary>
        private static int FillSlantedRect(Color32[] b, int w, int h, int x, int y, int rw, int rh,
                                           Color32 c, int slant)
        {
            if (rw <= 0 || rh <= 0) return 0;
            int amount = System.Math.Abs(slant);
            if (amount == 0 || rh == 1) return FillRect(b, w, h, x, y, rw, rh, c);
            int n = 0;
            for (int row = 0; row < rh; row++)
            {
                int inset = amount * row / (rh - 1);
                int left = slant > 0 ? x + inset : x;
                int width = rw - inset;
                n += FillRect(b, w, h, left, y + row, width, 1, c);
            }
            return n;
        }

        private static int FillRect(Color32[] b, int w, int h, int x, int y, int rw, int rh, Color32 c)
        {
            if (rw <= 0 || rh <= 0) return 0;
            int n = 0;
            for (int yy = y; yy < y + rh; yy++)
                for (int xx = x; xx < x + rw; xx++) if (Plot(b, w, h, xx, yy, c)) n++;
            return n;
        }

        private static int FrameRect(Color32[] b, int w, int h, int x, int y, int rw, int rh, Color32 c)
        {
            if (rw <= 0 || rh <= 0) return 0;
            int n = 0;
            n += FillRect(b, w, h, x, y, rw, 1, c);
            n += FillRect(b, w, h, x, y + rh - 1, rw, 1, c);
            n += FillRect(b, w, h, x, y, 1, rh, c);
            n += FillRect(b, w, h, x + rw - 1, y, 1, rh, c);
            return n;
        }

        private static int DrawStampImpression(Color32[] b, int w, int h, HudModel m,
                                               IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            bool approved = m.StampImpressionApproved;
            int x = approved ? HudRules.ApproveX : HudRules.RejectX;
            int y = HudRules.StampY;
            Color32 ink = Key(palette, approved ? "signal" : "red_2");
            Color32 shadow = Key(palette, approved ? "glow_teal" : "glow_red");
            int n = FrameRect(b, w, h, x + 4, y + 4, HudRules.StampW - 8, 16, ink);
            n += FrameRect(b, w, h, x + 5, y + 5, HudRules.StampW - 10, 14, shadow);
            var mark = new HudObject
            {
                Id = approved ? HudId.Approve : HudId.Reject,
                X = x + 2, Y = y + 8, W = HudRules.StampW - 4, H = 8,
                Label = approved ? "APPROVED" : "REJECTED", State = HudState.Idle, LabelScale = 1
            };
            n += DrawLabel(b, w, h, mark, ink, glyphs, true);
            return n;
        }

        private static int DrawClipboardCue(Color32[] b, int w, int h, HudObject o,
                                            IDictionary<string, Color32> palette, float pressProgress)
        {
            if (o.State == HudState.Disabled || o.State == HudState.Idle) return 0;
            int pressedLift = Mathf.RoundToInt(Mathf.Clamp01(pressProgress) * 2f);
            Color32 cue = Key(palette, pressedLift > 0 || o.State == HudState.Armed ? "signal" : "cyan_2");
            int lift = (o.State == HudState.Armed ? 2 : 1) + pressedLift;
            int x0 = o.X - 3, x1 = o.X + o.W + 2;
            int y0 = o.Y - lift, y1 = o.Y + o.H - 1 - lift;
            int arm = o.State == HudState.Armed ? 8 : 6;
            for (int i = 0; i < arm; i++)
            {
                Plot(b, w, h, x0 + i, y0, cue); Plot(b, w, h, x0, y0 + i, cue);
                Plot(b, w, h, x1 - i, y0, cue); Plot(b, w, h, x1, y0 + i, cue);
                Plot(b, w, h, x0 + i, y1, cue); Plot(b, w, h, x0, y1 - i, cue);
                Plot(b, w, h, x1 - i, y1, cue); Plot(b, w, h, x1, y1 - i, cue);
            }
            return arm * 8;
        }

        /// <summary>Maps each actionable object to a diegetic prop silhouette, never to a keyboard legend.</summary>
        public static string SemanticCueFor(HudId id, string label = null)
        {
            // Physical desk objects change role while a page owns the screen; the visible live label takes priority.
            if (label == "CLOSE" || label == "CLOSE FILE" || label == "CLOSE PAGE") return "LATCH";
            switch (id)
            {
                case HudId.Letter: return "PAPER";
                case HudId.Inbox: return "MAIL";
                case HudId.Alerts: case HudId.Incident: case HudId.InboxReport: return "BELL";
                case HudId.Help: case HudId.Hint: return "BOOK";
                case HudId.Flag1: case HudId.Flag2: case HudId.Flag3: case HudId.Flag4: case HudId.Flag5: return "FLAG";
                case HudId.Approve: case HudId.InboxAllow: return "STAMPYES";
                case HudId.Reject: case HudId.InboxRefuse: return "STAMPNO";
                case HudId.Contain: return "SHIELD";
                case HudId.Continue: return "LEVER";
                case HudId.HelpPage: case HudId.InboxClose: case HudId.ClipboardClose: return "LATCH";
                case HudId.PrevPage: case HudId.HelpPrev: case HudId.InboxPrev: return "TURNLEFT";
                case HudId.NextPage: case HudId.HelpNext: case HudId.InboxNext: return "TURNRIGHT";
                case HudId.ClipboardLower: return "LOWER";
                case HudId.ClipboardFace: return "PHOTO";
                default: return null;
            }
        }

        private static int IconWidth(HudObject o)
        {
            if (o == null) return 0;
            int scale = o.Scale < 1 ? 1 : o.Scale;
            int labelSpan = string.IsNullOrEmpty(o.Label) ? 0 :
                (o.Label.Length * HudRules.ControlRow.LabelPitch -
                 (HudRules.ControlRow.LabelPitch - MonitorScreen.GlyphW)) * scale;
            int available = o.W - labelSpan - 5; // icon, 1 px gap, and 4 px outer text margin
            int preferred = o.W >= 58 && available >= 7 ? 7 : (o.H <= 12 || o.W < 58 ? 5 : 7);
            if (available >= preferred) return preferred;
            if (available >= 5) return 5;
            if (available >= 4) return 4;
            return 0;
        }

        /// <summary>Does the named object and its own label fit inside the existing authored rectangle?</summary>
        public static bool CanFitSemanticCue(HudObject o, string cue)
        {
            if (o == null || string.IsNullOrEmpty(cue) || o.W < 12 || o.H < 11) return false;
            int scale = o.Scale < 1 ? 1 : o.Scale;
            int labelSpan = string.IsNullOrEmpty(o.Label) ? 0 : o.Label.Length * HudRules.ControlRow.LabelPitch -
                            (HudRules.ControlRow.LabelPitch - MonitorScreen.GlyphW);
            int iconWidth = IconWidth(o);
            if (iconWidth <= 0) return false;
            int iconScale = IconScale(o, iconWidth);
            int iconHeight = iconWidth >= 7 ? 7 : (o.H <= 12 ? 5 : 7);
            if (o.Flat) iconHeight = 5;
            return labelSpan * scale + iconWidth * iconScale + 1 + 4 <= o.W &&
                   iconHeight * iconScale + 2 <= o.H;
        }

        private static int IconScale(HudObject o, int iconWidth)
        {
            if (o == null || iconWidth < 7 || o.H < 16) return 1;
            int labelSpan = string.IsNullOrEmpty(o.Label) ? 0 :
                (o.Label.Length * HudRules.ControlRow.LabelPitch -
                 (HudRules.ControlRow.LabelPitch - MonitorScreen.GlyphW)) * o.Scale;
            return labelSpan + iconWidth * 2 + 5 <= o.W && 7 * 2 + 2 <= o.H ? 2 : 1;
        }

        private static int RequiredLabelInset(HudObject o, int iconWidth)
        {
            if (o == null || iconWidth <= 0 || string.IsNullOrEmpty(o.Label)) return 0;
            int span = (o.Label.Length * HudRules.ControlRow.LabelPitch -
                        (HudRules.ControlRow.LabelPitch - MonitorScreen.GlyphW)) * o.Scale;
            int centredLeft = o.X + 2 + (o.W - 4 - span) / 2;
            int iconRight = o.X + 2 + iconWidth;
            // Keep the text at its natural centre when there is room; only the very compact plaques shift it.
            return centredLeft <= iconRight + 1 ? iconWidth + 1 : 0;
        }

        /// <summary>
        /// Paints a 4-7 px pixel-art object inside the control's existing bounds. '+' marks the lit face of the
        /// prop, '#' its body. The one-pixel contact shadow and state-dependent lift/depress keep the idle object
        /// tactile on touch screens, where hover is unavailable.
        /// </summary>
        private static int DrawObjectIcon(Color32[] buffer, int w, int h, HudObject o, string kind,
                                          Color32 ink, Color32 edge, Color32 shadow, int iconWidth, int iconScale, int shift)
        {
            string[] rows = IconRows(kind, iconWidth);
            if (rows == null || rows.Length == 0) return 0;
            int x0 = o.X + 2;
            int y0 = o.Y + (o.H - rows.Length * iconScale) / 2 + shift;
            int painted = 0;
            // A contact edge makes the sign read as a raised piece of desk hardware rather than printed UI copy.
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] != '.')
                        for (int sy = 0; sy < iconScale; sy++)
                            for (int sx = 0; sx < iconScale; sx++)
                                Plot(buffer, w, h, x0 + x * iconScale + sx + 1,
                                     y0 + y * iconScale + sy + 1, shadow);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char px = rows[y][x];
                    if (px == '.') continue;
                    for (int sy = 0; sy < iconScale; sy++)
                        for (int sx = 0; sx < iconScale; sx++)
                            Plot(buffer, w, h, x0 + x * iconScale + sx, y0 + y * iconScale + sy,
                                 px == '+' ? edge : ink);
                    painted += iconScale * iconScale;
                }
            return painted;
        }

        private static string[] IconRows(string kind, int width)
        {
            // Seven-pixel versions are intentionally silhouette-first. Narrow 12 px plaques use 4/5 px variants.
            if (kind == "PAPER" || kind == "FILE" || kind == "PHOTO" || kind == "MAIL")
            {
                if (width >= 7)
                {
                    if (kind == "MAIL") return new[] { "#######", "#.....#", "#....+#", "#..##.#", "#.#..##", "#######", ".+...+." };
                    if (kind == "PHOTO") return new[] { ".####..", "#....#.", "#.#..#.", "#....#.", "#.##.#.", "#....#.", ".####+." };
                    return new[] { "#####+.", "#.....#", "#.###.#", "#.#.#.#", "#.###.#", "#.....#", "#######" };
                }
                return new[] { "####+", "#...#", "#.#.#", "#...#", "#####" };
            }
            if (kind == "BELL")
            {
                if (width >= 7) return new[] { "...+...", "..###..", ".#####.", ".#####.", "#######", "..###..", "...#..." };
                return new[] { ".+.", "###", "###", "###", ".#." };
            }
            if (kind == "BOOK")
            {
                if (width >= 7) return new[] { "#....+#", "##...##", "#.#.#.#", "#..#..#", "#.....#", "#######", "......." };
                if (width == 4) return new[] { "#.+#", "####", "#..#", "####", "...." };
                return new[] { "#...#", "##.##", "#.#.#", "#...#", "#####" };
            }
            if (kind == "FLAG") return width >= 7
                ? new[] { "#......", "##+++..", "#.#..#.", "##+++..", "#......", "#......", "#......" }
                : new[] { "#....", "##+..", "#.#.#", "##+..", "#...." };
            if (kind == "STAMPYES" || kind == "STAMPNO")
            {
                if (width >= 7) return kind == "STAMPYES"
                    ? new[] { "..###..", "..###..", ".#####.", "#######", "#..+#.#", "##+##.#", "#######" }
                    : new[] { "..###..", "..###..", ".#####.", "#######", "#.+.#.#", "#..+..#", "#######" };
                return kind == "STAMPYES"
                    ? new[] { "..#..", "..#..", ".###.", "#####", "#...#", "##+..", "#####" }
                    : new[] { "..#..", "..#..", ".###.", "#####", "#...#", "#.#.#", "#####" };
            }
            if (kind == "SHIELD") return width >= 7
                ? new[] { ".#####.", "##...##", "#.....#", "#..+..#", ".#...#.", "..#.#..", "...#..." }
                : new[] { ".###.", "#...#", "#.+.#", ".#.#.", "..#.." };
            if (kind == "LEVER") return width >= 7
                ? new[] { "....#..", "...##..", "..###..", "#######", "..###..", "...##..", "....#.." }
                : new[] { "..#..", ".##..", "#####", ".##..", "..#.." };
            if (kind == "LATCH") return width >= 7
                ? new[] { "#######", "#.....#", "#..+..#", "#.....#", "#..#..#", "#..#..#", "#######" }
                : new[] { "#####", "#...#", "#.+.#", "#.#.#", "#####" };
            if (kind == "TURNLEFT" || kind == "TURNRIGHT")
            {
                bool left = kind == "TURNLEFT";
                if (width >= 7) return left
                    ? new[] { "..#....", ".##....", "#######", ".##....", "..#...." }
                    : new[] { "....#..", "....##.", "#######", "....##.", "....#.." };
                return left
                    ? new[] { ".#...", "##...", "#####", "##...", ".#..." }
                    : new[] { "...#.", "...##", "#####", "...##", "...#." };
            }
            if (kind == "LOWER") return width >= 7
                ? new[] { "#.....#", "#.....#", "##...##", ".#.+.#.", "..###..", "...#...", "......." }
                : new[] { "#...#", "##.##", ".#.#.", "..#..", "....." };
            return null;
        }

        /// <summary>
        /// ONE OBJECT'S WORDS (v130.23, BUG-102). Centred when the object is a plate; left-aligned when it is
        /// flat type. The scale comes from the object, so the words and the rect they are centred in can never
        /// disagree -- which is what the doubled, smeared answer rows were.
        /// </summary>
        private static int DrawLabel(Color32[] buffer, int w, int h, HudObject o, Color32 ink,
                                     IGlyphSource glyphs, bool centre, int reserveRight = 0,
                                     int reserveLeft = 0, int yShift = 0)
        {
            if (o == null || glyphs == null || string.IsNullOrEmpty(o.Label)) return 0;
            int s = o.Scale;
            // BUG-135: the STEP (pitch) and the GLYPH (cell) are two numbers and this loop needs both. Using the
            // pitch for the glyph's own width painted the gutter columns too -- a phantom stroke one pixel right
            // of every letter.
            //
            // ---- AND A PLATE'S LABEL STEPS AT THE RULES' OWN 6 px, not at the prose pitch. `HudRules.ControlRow`
            // sizes every band from `BandFor()`: 6 px per character plus 5 px each side, which is where CLOSE
            // FILE's 70 px comes from. A painter that steps at 7 prints 69 px of type in a 70 px plate -- the L of
            // FILE matches the L of CLOSE and the label has no air. 6 is the number the band was measured for.
            int pitch = HudRules.ControlRow.LabelPitch, cellW = MonitorScreen.GlyphW, ch = glyphs.CellH;
            int cols = o.Label.Length;
            int span = cols * pitch - (pitch - cellW);
            int labelWidth = span * s;
            int labelAreaWidth = o.W - reserveRight - reserveLeft - 4;
            int startX = centre ? o.X + 2 + reserveLeft + (labelAreaWidth - labelWidth) / 2 : o.X + reserveLeft;
            int startY = o.Y + (o.H - ch * s) / 2 + yShift;
            int painted = 0;
            for (int c = 0; c < cols; c++)
            {
                char g = o.Label[c];
                for (int gy = 0; gy < ch; gy++)
                {
                    for (int gx = 0; gx < cellW; gx++)
                    {
                        if (!glyphs.InkAt(g, gx, gy)) continue;
                        // one glyph pixel becomes a scale x scale block: the 5x7 face never interpolates
                        for (int sy = 0; sy < s; sy++)
                            for (int sx = 0; sx < s; sx++)
                            {
                                Plot(buffer, w, h, startX + (c * pitch + gx) * s + sx, startY + gy * s + sy, ink);
                                painted++;
                            }
                    }
                }
            }
            return painted;
        }

        /// <summary>
        /// A palette key -> its colour, with the failure made visible. A missing key paints magenta so a
        /// screenshot shows the mistake instead of a plate quietly becoming the room's own colour (which is
        /// how the void-on-void selected row survived two rounds).
        /// </summary>
        public static Color32 Key(IDictionary<string, Color32> palette, string key)
        {
            Color32 c;
            if (palette != null && key != null && palette.TryGetValue(key, out c)) return c;
            Debug.LogWarning("[HR//0D] palette key '" + key + "' is missing -- painting magenta so it shows");
            return new Color32(255, 0, 255, 255);
        }

        public static bool IsFlag(HudId id)
        {
            return (int)id >= (int)HudId.Flag1 && (int)id <= (int)HudId.Flag5;
        }

        /// <summary>
        /// ONE PIXEL, CLIPPED (v130.25). Public so the other painters that live in this namespace (the ALERTS
        /// panel, the night's card) write pixels through the SAME clamp instead of each keeping a copy of it --
        /// a plot with no bounds check is an exception inside a 60 fps loop, and a plot with somebody else's
        /// bounds check is a pixel in the wrong place.
        /// </summary>
        public static bool Plot(Color32[] buffer, int w, int h, int x, int y, Color32 c)
        {
            if (buffer == null || x < 0 || y < 0 || x >= w || y >= h) return false;
            buffer[y * w + x] = c;
            return true;
        }

        /// <summary>
        /// The shift plate and the security board are READINGS, not buttons: painted straight onto the
        /// canvas with the room's ink, no plate, no border. They are the two things a player glances at, and
        /// a glance should not have to step past a button's chrome to read it.
        /// </summary>
        public static int DrawReading(Color32[] buffer, int w, int h, int x, int top, string text,
                                      IDictionary<string, Color32> palette, IGlyphSource glyphs, string inkKey, string shadowKey)
        {
            if (buffer == null || palette == null || glyphs == null || string.IsNullOrEmpty(text)) return 0;
            Color32 ink = Key(palette, inkKey);
            Color32 shadow = Key(palette, shadowKey);
            // v130.4, BUG-040 -- "Texts are hardly visible."
            //   The shadow used to be drawn ONLY under the ink, so it was a 1 px ring around a glyph drawn on
            //   top of the dark 3D room, in a 5x7 font at 16 PPU. A shadow that appears nowhere except next to
            //   its own ink does not separate that ink from the background; it draws a slightly darker outline
            //   inside the same dark background. The shadow is now painted for the WHOLE CELL -- every pixel of
            //   every character box -- before any ink, so each glyph sits on a dark tile that is 2-3 x its own
            //   ink area. That is what makes a light 5x7 font legible over a photographic-ish room.
            Color32 cellShadow = shadow;
            if (cellShadow.r == ink.r && cellShadow.g == ink.g && cellShadow.b == ink.b)
                cellShadow = new Color32(0, 0, 0, 255);        // a caller that passed the ink twice still reads
            for (int c = 0; c < text.Length; c++)
            {
                // BUG-135: the shadow tile is the font's PITCH wide, not the glyph's cell. A tile that is 5 px
                // on a 7 px pen leaves the gutter between two glyphs unshadowed, so `CLOSE` reads `CLQSE`
                // (the L's foot and the O merge into a Q) on every plate in the game.
                int cx0 = x + c * glyphs.Pitch;
                for (int gy = 0; gy < glyphs.CellH; gy++)
                {
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                    {
                        // the tile: one pixel of bleed on every side, so a glyph's edge pixel still has a dark
                        // neighbour to sit against at game scale
                        Plot(buffer, w, h, cx0 + gx, top + gy, cellShadow);
                        if (gx == 0) Plot(buffer, w, h, cx0 - 1, top + gy, cellShadow);
                        if (gy == 0) Plot(buffer, w, h, cx0 + gx, top - 1, cellShadow);
                        if (gx == 0 && gy == 0) Plot(buffer, w, h, cx0 - 1, top - 1, cellShadow);
                        // the gutter belongs to the tile as well, or the dark tile has a 2 px hole in it
                        for (int k = glyphs.CellW; k < glyphs.Pitch; k++)
                            Plot(buffer, w, h, cx0 + k, top + gy, cellShadow);
                    }
                }
            }
            int painted = 0;
            for (int c = 0; c < text.Length; c++)
            {
                for (int gy = 0; gy < glyphs.CellH; gy++)
                {
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                    {
                        if (!glyphs.InkAt(text[c], gx, gy)) continue;
                        int px = x + c * glyphs.Pitch + gx;
                        int py = top + gy;
                        Plot(buffer, w, h, px, py, ink);
                        painted++;
                    }
                }
            }
            return painted;
        }

        /// <summary>
        /// One pip of the security board, as a solid block: 4x7 px, filled or hollow. This is the "shape
        /// before number" rule made of pixels -- the glyph atlas has no block character, so five blocks are
        /// DRAWN. A filled pip is a solid rectangle; an empty one is its 1 px outline, which reads as "a
        /// slot" rather than as a gap.
        /// </summary>
        public static void DrawPip(Color32[] buffer, int w, int h, int x, int y, int pw, int ph,
                                   bool filled, Color32 colour)
        {
            if (filled)
            {
                for (int iy = 0; iy < ph; iy++)
                    for (int ix = 0; ix < pw; ix++)
                        Plot(buffer, w, h, x + ix, y + iy, colour);
                return;
            }
            for (int iy = 0; iy < ph; iy++)
            {
                Plot(buffer, w, h, x, y + iy, colour);
                Plot(buffer, w, h, x + pw - 1, y + iy, colour);
            }
            for (int ix = 0; ix < pw; ix++)
            {
                Plot(buffer, w, h, x + ix, y, colour);
                Plot(buffer, w, h, x + ix, y + ph - 1, colour);
            }
        }

        /// <summary>
        /// THE WHOLE HUD LAYER, in one call, shared by the live view and the offline dump. If these two ever
        /// drew the HUD with separate code, the dump would stop being evidence -- and the dump is the only
        /// thing between a change and the player's next screenshot. Returns the ink-pixel count.
        /// </summary>
        /// <summary>
        /// THE OBJECT PLATES, and nothing else (v130.29). Split out of DrawHud because the letter is a
        /// full-screen page painted into this same buffer, and its own pads have to be drawn AFTER it -- a
        /// controls-first, content-second order is how a page ends up sitting on top of its own buttons.
        /// </summary>
        public static int DrawObjects(Color32[] buffer, int w, int h, HudModel m, IList<HudObject> objects,
                                      IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || m == null || objects == null) return 0;
            int painted = 0;
            for (int i = 0; i < objects.Count; i++)
            {
                var o = objects[i];
                bool flagged = false;
                if (IsFlag(o.Id))
                {
                    int idx = HudRules.IndexOf(o.Id);
                    flagged = idx >= 0 && idx < 5 && m.Flagged[idx];
                }
                bool held = HudRules.DrawnHeld(o.Id, o.State, m);
                float pressProgress = -1f;
                // Give every actionable HUD object the same brief tactile down-state. Previously only
                // openables/page controls/verdict stamps received timed travel; CONTAIN, incident answers,
                // and Continue stayed in their hover pose until release. The state remains visual-only.
                if (o.State != HudState.Disabled && m.Pressed.HasValue && m.Pressed.Value == o.Id)
                    pressProgress = Mathf.Clamp01(m.HeldSeconds / 0.12f);
                painted += Draw(buffer, w, h, o, palette, glyphs, flagged, held, pressProgress);
            }
            return painted;
        }

        public static int DrawHud(Color32[] buffer, int w, int h, HudModel m, IList<HudObject> objects,
                                  IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || m == null || objects == null) return 0;
            int painted = 0;

            // ---- THE ALERTS PANEL (v130.25). It used to be a CLOSE plaque and an empty corner: the model that
            // builds the whole panel had a builder and NO painter and no caller, so the thing the player pressed
            // ALERTS to read was never on the screen. It is drawn FIRST here -- under the desk objects, so its
            // own CLOSE plaque (which is an object) lands on top of it -- and inside this one painter, so the
            // offline dump shows exactly the pixels Unity paints.
            if (m.AlertsOpen && m.SecurityPanel != null)
                painted += AlertsPanel.Draw(buffer, w, h, m.SecurityPanel, palette, glyphs);

            // A narrow recessed fascia makes the relocated openables read as one intentional apron-mounted
            // bank, rather than four props floating in the dark below the tabletop. It is a new HUD backing, not
            // a repaint of the baked cup/forms/keyboard/mouse art; it is only present while the desk owns focus.
            if (!m.LetterOpen && !m.HelpVisible && !m.AlertsOpen && !m.InboxOpen && !m.ClipboardOpen &&
                !m.IncidentOpen && !m.ShowingWalk && !m.ShowingEnding && !m.ShowingSummary &&
                !m.ShowingDebrief && HasDeskOpenables(objects))
                painted += DrawOpenableRail(buffer, w, h, palette);

            painted += DrawObjects(buffer, w, h, m, objects, palette, glyphs);
            if (m.StampImpressionVisible && !m.ShowingSummary && !m.ShowingEnding &&
                !m.ShowingWalk && !m.IncidentOpen && !m.LetterOpen && !m.HelpVisible && !m.AlertsOpen &&
                !m.InboxOpen && !m.ClipboardOpen)
                painted += DrawStampImpression(buffer, w, h, m, palette, glyphs);

            // ---- THE TRAY: SAID ONCE (v130.25, UI pass). The desk drew its readings twice -- `HIRED 1/3` in
            // the top-left column and again on the security board, the same number in two places at two
            // contrast levels, which reads as two different facts. The board keeps the number that ends a run
            // (it is stamped there, and a run's end belongs next to the alarm it causes); the column keeps the
            // day, the subject and the person. Said once, so a reading that disagrees with itself cannot happen.
            // ---- the two READINGS: painted text, no plate, because they are not buttons
            // v130.19: the night is a full-screen moment too. The card paints the run's own line on its page
            // (IncidentCard draws TRUST/LOST/HIRED where the shift plate used to be), so the two readings that
            // used to sit on the room are not drawn under it -- and, more to the point, they were being drawn
            // through the card.
            bool readings = !m.ShowingWalk && !m.ShowingEnding && !m.ShowingSummary && !m.ShowingDebrief
                            && !m.LetterOpen && !m.AlertsOpen && !m.IncidentOpen;
            if (readings)
            {
                // ---- THE GREETING (v130.19, BUG-098). One chip, its own fill, its own wrapped copy. The old
                // pair of DrawReading calls printed the name and role across the top of the room with a per-cell
                // shadow and no edge at all, which is how a long name ended up on top of the LETTER tab.
                // v130.25 (BUG-104): THE CHIP IS GONE. Its DRAW call went with it this time -- last round left
                // the call in place under a comment that said it was retired, and the render showed a 112 x 20
                // panel still painting behind the two readings, its top edge at y 4 cutting the day line. The
                // band below is now the only thing behind this column's type.
                painted += DrawReadBand(buffer, w, h, palette, glyphs,
                                        HudRules.DayHireLine(m), HudRules.PersonLine(m));
                // ---- THE TWO READINGS (v130.25, BUG-104). There are exactly two rows above the LETTER plate
                // and there were three lines fighting for them: the day, the hire count and the person, each
                // printed on its own row, the third landing INSIDE the plate's top edge (the player's
                // screenshot has "HIRED 2/3" cut through by it). The column is a budget, not a suggestion:
                // row 1 carries the day, the subject and the limit; row 2 carries the person and the trust.
                // v130.25 (UI pass): the day line was `paper_2` -- luma 0.32 on a 0.02 bed, a 0.30 gap, and at
                // 16 pixels tall that is a reading the player has to lean in for. `textdim` is 0.76 on the same
                // bed: the loudest thing in the column, which is what the day the run is on should be.
                painted += DrawReading(buffer, w, h, HudRules.ReadX, HudRules.ReadY1,
                                       HudRules.DayHireLine(m), palette, glyphs, "textdim", "void");
                painted += DrawReading(buffer, w, h, HudRules.ReadX, HudRules.ReadY2,
                                       HudRules.PersonLine(m), palette, glyphs, "white", "void");
                // the high-water mark: at the limit the count itself goes to the alarm's colour, so the number
                // that ends a run does not read like the two numbers beside it
                if (m.Hired >= m.HireLimit)
                    painted += DrawReading(buffer, w, h, HudRules.ReadX, HudRules.ReadY1,
                                           HudRules.DayHireLine(m), palette, glyphs, "warn", "void");
                // ...and the sentence, once, in the strip above the monitor
                if (m.Hired >= m.HireLimit)
                    painted += DrawReading(buffer, w, h, HudRules.LimitX, HudRules.LimitY,
                                           HudRules.LimitLine, palette, glyphs, "warn", "void");
                // ---- WHY CONTAIN IS DEAD, SAID WHERE THE PAD IS (v130.70) --------------------------------
                // He reported the pad as broken: "contain is unclickable even if I have read the letter and check
                // alerts". He had read the paperwork; he had not looked at the PERSON, and nothing had ever told
                // him those were different things. The sentence is printed only while the pad is dead, on the row
                // under the hire warning, in the quiet strip that is already clear of the monitor and the board.
                if (HudRules.SaysWhyContainIsLocked(m))
                    painted += DrawReading(buffer, w, h, HudRules.ContainHintX, HudRules.ContainHintY,
                                           HudRules.ContainLockedLine, palette, glyphs, "textdim", "void");
                // the chip's own fill is gone from this row (it was the greeting's, and the greeting now owns
                // the person's name on row 2), so nothing here paints a background behind the type
                // the pips, under the band word: five blocks, filled by score
                Color32 pip = Key(palette, "cyan_2");
                for (int i = 0; i < HudRules.Pips; i++)
                {
                    int px, py, pw, ph;
                    HudRules.PipRect(i, out px, out py, out pw, out ph);
                    DrawPip(buffer, w, h, px, py, pw, ph, HudRules.PipFilled(m.Security, i), pip);
                    painted += pw * ph;
                }
                // ---- THE BOARD'S BAND READING (v130.25, UI pass). This line was `paper_1` (luma 0.18) on the
                // desk's own background (0.03): a 0.14 gap, where the bar for a 5x7 font at this size is 0.30.
                // It was the least legible copy on the screen and it was the one place the hire count was said
                // twice, in two columns, in two colours. `muted` is 0.47 against the same dark -- and the count
                // is 13 cells of the board's 102 px, so it cannot grow into the ALERTS tab below it.
                painted += DrawReading(buffer, w, h, HudRules.BoardX + 4, HudRules.BoardY + 23,
                                       HudRules.BoardLine(m.Trust),
                                       palette, glyphs, "muted", "void");
            }
            return painted;
        }

        /// <summary>
        /// THE READING BAND (v130.25, BUG-104). Two rows of 5x7 type over a photographic-ish room, so the type
        /// needs a backing of its own -- and it must be EXACTLY its own: the band starts one pixel above the
        /// first cell and stops one pixel below the last, and its right edge is read off the longest line the
        /// rules will ever print (`HudRules.ReadBandW`). Anything taller or wider is a panel, and a panel in
        /// this corner is what the retired greeting chip was: it cut the day line in half at y 4 and ran 40 px
        /// of empty fill out to x 118. Measured here: 13 cells = 65 px of type inside a 72 px band.
        /// </summary>
        public static int DrawReadBand(Color32[] buffer, int w, int h, IDictionary<string, Color32> palette,
                                       IGlyphSource glyphs, string row1, string row2)
        {
            if (buffer == null || palette == null) return 0;
            Color32 fill = Key(palette, "void");
            Color32 edge = Key(palette, "steel_1");
            // the band hugs the type it is behind: as wide as the longer row, never wider (v130.25). A fixed
            // width leaves a slab of empty black hanging off the end of the words, which is the "untidy" the
            // player is complaining about, and a band narrower than its type is a reading with a black box
            // through it.
            int cells = System.Math.Max(row1 == null ? 0 : row1.Length, row2 == null ? 0 : row2.Length);
            if (cells > HudRules.ReadCols) cells = HudRules.ReadCols;
            int cw = glyphs == null ? 7 : glyphs.Pitch;   // the band hugs a PITCH-wide pen (BUG-135)
            int x0 = HudRules.ReadX - 2, x1 = x0 + cells * cw + 3;
            int y0 = HudRules.ReadY1 - 1, y1 = HudRules.ReadBottom - 2;      // ReadBottom is the plate's row
            int painted = 0;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    // a lit edge on the top row only: a full box in this corner reads as a card, and this is a
                    // strip of type, not a card
                    Plot(buffer, w, h, x, y, y == y0 ? edge : fill);
                    painted++;
                }
            return painted;
        }

        /// <summary>
        /// A chip: a filled box with a lit top edge, no label, no action. Used by the greeting (v130.19) so the
        /// copy printed on it has an edge to respect -- the same reason the night's card grew a page.
        /// (v130.25: nothing calls this any more -- the reading band does. Kept because the night's card and the
        /// manual are built from the same box, and deleting the painter is how the next person re-invents it.)
        /// </summary>
        public static int DrawChip(Color32[] buffer, int w, int h, int x, int top, int cw, int ch,
                                   IDictionary<string, Color32> palette)
        {
            if (buffer == null || palette == null) return 0;
            Color32 fill = Key(palette, "panel");
            Color32 edge = Key(palette, "steel_2");
            int painted = 0;
            for (int yy = top; yy < top + ch; yy++)
                for (int xx = x; xx < x + cw; xx++)
                { Plot(buffer, w, h, xx, yy, yy == top ? edge : fill); painted++; }
            return painted;
        }

        /// <summary>Centres a reading on an object's rect, for the labels that sit on a plate.</summary>
        public static int CentredX(HudObject o, string text, IGlyphSource glyphs)
        {
            if (o == null || glyphs == null || string.IsNullOrEmpty(text)) return o == null ? 0 : o.X;
            int span = text.Length * glyphs.Pitch - (glyphs.Pitch - glyphs.CellW);
            return o.X + (o.W - span) / 2;
        }
    }
}
