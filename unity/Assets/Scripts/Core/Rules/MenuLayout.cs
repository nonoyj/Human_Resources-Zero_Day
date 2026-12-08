// HR//0D -- MenuLayout: the front door's room, frame and light. Pure data, no UnityEngine.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine)
//
// THE ROOM (v118, ADR-021) -- the player's reference still, translated into a 480x270 frame:
//
//     cold key, high left            the monitor, larger and nearer        warm practical, right
//     +--------------------+   +------------------------------+   +----------------+
//     |  window  88x122    |   |   the tube the menu lives in  |   | lamp    server  |
//     |  at (8, 10)        |   |   260x186 at (104, 10)        |   | (396,92) (452,80)
//     +--------------------+   +------------------------------+   +----------------+
//          six small screens on a rail at (372, 96), silhouettes against the wall
//     ------------- desk 480x120 at (0, 150): cold pool under the tube, warm pool under the lamp -------
//
//   Every number here is canvas px, 480x270, y DOWN from the top-left -- the same numbers the twin
//   renderer (tools/art/make_menu_composite.py) and the sprite generator draw, so the preview cannot
//   drift from the game.
//
// THE LIGHT (docs/16-light-study.md #10, docs/20-v118-cinematic.md)
//   Six rules, and each one is a line of code somewhere:
//     1. TWO sources with opposite temperature: a COLD key (the tube) and a WARM practical (the lamp).
//        A frame lit by one temperature is a monochrome frame, however pretty the colour is.
//     2. The materials own their from-to ramps (menu_palette.py). Light chooses a STEP; it never
//        repaints a surface in the light's own colour.
//     3. Ambient light adds ONE step per source (MaxLift), two where two sources overlap (MaxTotalLift).
//        Emitters -- the screens, the funnel, LEDs -- are skipped.
//     4. Falloff is dithered along the distance, not banded: at 480x270 a hard band edge draws a ring.
//     5. Shadows are LIFTED, not crushed: the darkest surface is `void`, never pure black, and the
//        vignette only touches the outer corners.
//     6. Emissive things BREATHE, and nothing else moves except the dust and the smoke.
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    public static class MenuLayout
    {
        public const int W = 480, H = 270;

        // ---- the room's furniture, in draw order (back to front)
        public const int WindowX = 8, WindowY = 10;        // menu/window.png        88x122
        // v119: the cluster is BIGGER and it stands on a TABLE WITH LEGS. The sprite now carries the table
        // top AND its legs, down to the floor plane behind the desk (StackFootY), so the whole thing is
        // attached to the ground instead of hanging on the wall -- that was the player's "the table floats
        // together with the monitor". It also had to move LEFT: a 116 px wide sprite at 372 would have run
        // into the server.
        // v119.1: 366, not 330 -- the cluster must start RIGHT of the monitor's case (which ends at 364) or
        // the case's hard edge slices two screens in half. See the note in make_menu_room.py::monitor_stack.
        public const int StackX = 366, StackY = 44;        // menu/monitor_stack.png 70x108, table on the floor
        public const int LampX = 422, LampY = 62;          // menu/lamp.png          56x132 -- the warm key
                                                           // 422, not 424: the pole is at sprite
                                                           // x+27 and the server starts at 452
        public const int ServerX = 452, ServerY = 80;      // menu/server.png        26x112, three-quarter view

        // ---- the monitor the menu lives in: menu/crt.png 260x186, glass 228x152 at (26,12)
        public const int CrtX = 104, CrtY = 10;

        // ---- THE WALL CLOCK (v130). The game's room gained a clock, and the front door is the same room, so
        // it gains one too: 30x30 at menu anchor (376,12) -- menu/clock.png, sprite-painted, hands written by
        // RoomClock. It is a FIXTURE, not a prop: it hangs on the wall, it is never lit from the desk, and it
        // carries its own small warm source so it reads at a glance in a dark room.
        public const int ClockX = 376, ClockY = 12, ClockW = 30, ClockH = 30;
        public const int GlassX = CrtX + 26;
        public const int GlassY = CrtY + 12;
        public const int GlassW = 228, GlassH = 152;

        /// <summary>
        /// A CRT's tube is a rounded box: every corner is cut and the picture is smaller than the tube.
        /// Text is measured against THIS inset, not against the flat glass rect (v116 shipped a tagline
        /// that sat on the curve).
        /// </summary>
        public const int TubeInset = 4;

        // ---- the desk: a 120 px slab whose top surface starts 26 px into the sprite
        public const int DeskY = 150;                      // menu/desk.png 480x120
        public const int DeskTopY = DeskY + 26;            // the slab's far edge
        public const int DeskSurfaceY = DeskY + 26;        // its top surface, where the props stand
        public const int DeskEdgeY = DeskY + 26 + 38;      // its front edge

        // ---- sprite sizes, mirrored from tools/art/make_menu_room.py. The tests read these.
        public const int CrtW = 260, CrtH = 186;
        public const int WindowW = 88, WindowH = 160;
        public const int StackW = 70, StackH = 108;

        /// <summary>
        /// The six tubes of the cluster, in canvas px: (x, y, w, h). They are NOT a grid -- the top row is
        /// 30/32/30 wide, the bottom row 28/30/34, the rows interlock by 2-3 px and the whole block sags to
        /// the right, because that is what "disarranged while sticking to each other" looks like. The art
        /// (make_menu_room.py) and MenuView both index this table, so a click on a screen and the screen
        /// that lights up can never disagree.
        /// </summary>
        /// <summary>
        /// The GLOW LAYER (v119). Each entry is a sprite and where it sits on the canvas. These are blitted
        /// AFTER the light pass and AFTER the vignette: a halo must not be darkened by the corner it is
        /// glowing through, and keeping the layer separate is what lets one source be tuned alone. Every
        /// glow sprite is transparent everywhere it does not emit, so the blit is a straight overlay.
        /// </summary>
        public static readonly string[] GlowSprites =
        {
            // ONE sprite, the size of the canvas: it is a distance-transform band map over the room's real
            // emitters (the glazing, the lit tubes, the lamp's mouth), so it hugs whatever shapes the art
            // gives it. Splitting it per-object would mean three overlapping band maps fighting at their
            // intersections; one map has one answer everywhere.
            "menu/glow",
            // v130.11 (BUG-090): the lamp's own halo is a SECOND sprite, so it can be switched. The warm bands
            // used to be baked into the map above, and a glow is read from a COLOUR -- the runtime had no way to
            // ask whether the lamp was on, so K took the light off the desk and left the halo burning. The two
            // layers now also have different shapes: `glow` is the distance map of the window and the tubes,
            // `lamp_glow` is a CAST (apex at the shade's mouth, widening as it falls, landing on the wood).
            "menu/lamp_glow",
        };

        /// <summary>The canvas position of each GlowSprites entry.</summary>
        public static readonly int[][] GlowPos =
        {
            new[] { 0, 0 },        // 480x270
            new[] { 0, 0 },        // 480x270 -- the lamp's cast, same canvas
        };

        /// <summary>
        /// How much light a halo pixel carries, WEAKEST FIRST. A glow sprite's colour is not a colour to
        /// paint with, it is a STRENGTH: the index in this ramp says how many steps to lift the surface
        /// under it (0 lifts nothing, 4 is the hot core and is painted as-is). This is why the glow layer
        /// can never put a cyan blob on the wall -- it can only walk a material up its own ramp.
        /// </summary>
        public static readonly string[] GlowRamp =
        {
            "teal_2", "cyan_0", "cyan_1",                                    // 0-2, cold: lift 1, then 2
            "amber_1", "amber_2", "amber_3",                                 // 3-5, warm: the lamp's steps
            "cyan_2",                                                        // 6, emissive: a specular in the
                                                                             //    highlight pass, painted as-is
            "amber_4",
        };

        /// <summary>The index of a glow colour in GlowRamp, or -1 when the pixel is not part of the ramp.</summary>
        public static int GlowStrength(string paletteKey)
        {
            for (int i = 0; i < GlowRamp.Length; i++) if (GlowRamp[i] == paletteKey) return i;
            return -1;
        }

        public const int GlowHotLen = 3;      // the length of each half of GlowRamp
        public const int GlowEmissive = 6;    // the first index that is PAINTED rather than lifting
        public const int GlowTintDiv = 6;     // leftover strength -> dithered tint: 1/8 of the pixels per step

        public static readonly int[][] StackCells = new int[][]
        {
            new[] { 367, 44, 32, 24 }, new[] { 399, 46, 34, 23 },
            new[] { 366, 69, 33, 26 }, new[] { 398, 68, 35, 27 },
            new[] { 368, 95, 31, 24 }, new[] { 400, 96, 33, 23 },
        };

        public const int StackTableTop = 120;              // y of the table's slab (its front edge), canvas px
        public const int StackFootY = 152;                 // the feet meet the floor plane here, behind the desk
                                                           // slab: the desk is drawn after the stack, so it
                                                           // interrupts the legs exactly at its far edge
        public const int ServerW = 26, ServerH = 112;
        public const int LampW = 56, LampH = 132;
        public const int LampPoleX = LampX + 27, LampPoleW = 2;    // see MenuTests: the POLE must clear the
                                                                   // server; the shade's overhang is deliberate
                                                                   // and hangs over the wall behind it
        public const int FloorY = 196;

        // ---- type inside the glass: 2x title with TIGHT tracking, 2x ZERO DAY close under it, 1x rows
        public const int TitleScale = 2;
        /// <summary>
        /// THE PLAYER'S TYPE CHANGE (v118): "the full title thicker and letters closer together".
        /// The atlas is a 5x7 bitmap; the only way to make it THICKER is to bleed each glyph 1 px to the
        /// right, and the only way to tighten it is a 1 px cell gap instead of 2. Both together give a
        /// 2x title that is 15 glyphs wide in 162 px instead of 178 -- and it weighs more, which is what
        /// "thicker" means at this size.
        /// </summary>
        public const int TitleBleed = 1;
        public const int TitleGap = 1;             // cell gap for the title only (rows keep LetterGap)
        public const int TitleTop = GlassY + 9;
        public const int SubtitleTop = GlassY + 26;    // "closer to the title": 3 px under the 2x cap
        public const int TaglineTop = GlassY + 52;
        public const int RuleTop = GlassY + 66;

        // The Credits page has the same title/tagline, then four exact contributor lines. Keep each line
        // inside the tube and reserve the bottom band for the existing single BACK control and footer.
        public const int CreditsNamesTop = GlassY + 61;
        public const int CreditsNameStep = 9;
        public const int CreditsRuleTop = GlassY + 100;
        public const int CreditsPillTop = GlassY + 104;

        // ---- the option rows: 5 rows, 1 px of air, anchored under the rule
        public const int PillX = GlassX + 40;
        public const int PillW = 148;
        public const int PillH = 13;
        public const int PillStep = 14;            // root rows keep one pixel of air between targets
        public const int SettingsPillStep = 13;    // six settings targets tile at full 13 px touch height
        public const int PillTop = GlassY + 70;    // v119.4: 70, not 72 -- the block sits a row higher so
        // The six-row in-shift menu needs six full 13 px targets plus their 1 px gutters. Raise only this
        // screen's header/rule/rows by 14 px so the final row clears the fixed footer without shrinking targets.
        public const int PauseContentLift = 14;
        public static int PauseTaglineTop { get { return TaglineTop - PauseContentLift; } }
        public static int PauseRuleTop { get { return RuleTop - PauseContentLift; } }
        public static int PausePillTop { get { return PillTop - PauseContentLift; } }
        public static int RowStep(int count) { return count == 6 ? SettingsPillStep : PillStep; }
        public static int SettingsFooterTop { get { return RuleTop - 7; } }
                                                   // the footer has room below it instead of sitting on the
                                                   // tube's bottom lip (BUG-085)
        // Explicit end zones on the two settings volume rows. Their painted -/+ marks are also the touch routes;
        // keep the center label/bar area available for the existing row select/confirm behavior.
        public const int VolumeAdjustHitWidth = 18;
        public static int VolumeAdjustAt(int x)
        {
            if (x >= PillX - 2 && x < PillX + VolumeAdjustHitWidth) return -1;
            if (x >= PillX + PillW - VolumeAdjustHitWidth && x < PillX + PillW + 2) return 1;
            return 0;
        }
        public static int FooterTop { get { return GlassY + GlassH - 12; } }

        // ---- THE KEYBOARD'S TEXT WINDOW (v119.5). Off the tube, on the desk's front face, hanging under
        // the keyboard the player clicked (desk.png puts the keys at (300,186) 84x20). 192 px wide holds
        // 27 glyph cells at the atlas's 7 px pitch, which is what the line table in MenuView is sized to.
        // X sits so the box is centred under the keys: keyboard (300..384) centre 342, box 192 wide -> 246.
        public const int TypeWindowX = 246, TypeWindowY = 206;
        public const int TypeWindowW = 192, TypeWindowH = 34;

        // The atlas is 5x7, 2 px letter gap, 3 px line gap (art/kit/fonts/monitor_font_5x7.json).
        public const int GlyphW = 5, GlyphH = 7, LetterGap = 2, LineGap = 3;

        /// <summary>The rect text is allowed to occupy: the glass, pulled in by the tube's corner cut.</summary>
        public static int TextX { get { return GlassX + TubeInset; } }
        public static int TextY { get { return GlassY + TubeInset; } }
        public static int TextW { get { return GlassW - 2 * TubeInset; } }
        public static int TextH { get { return GlassH - 2 * TubeInset; } }

        public static int TextCols { get { return TextW / (GlyphW + LetterGap); } }
        public static int TextRows { get { return (TextH + LineGap) / (GlyphH + LineGap); } }

        /// <summary>
        /// The width of a line drawn at `scale` with the title's tracking and bleed. The view and the
        /// tests measure with THIS function, so a change to the tracking cannot leave the gate behind.
        /// </summary>
        public static int LineWidth(string text, int scale)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int cell = (GlyphW + TitleGap) * scale;
            return text.Length * cell - TitleGap * scale + TitleBleed;
        }

        /// <summary>Body-text width shared by the painter's centering and its fit gates.</summary>
        public static int BodyLineWidth(string text, int scale)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return text.Length * (GlyphW + LetterGap) * scale - LetterGap * scale;
        }

        // ------------------------------------------------------------------ light
        //
        // HOW THE ROOM IS LIT (docs/16-light-study.md #10)
        //
        // Each material has a ramp of 3-5 steps in menu_palette.py. A light raises a surface ONE step
        // along its own ramp; it never replaces the surface with the light's colour. That is the whole
        // difference between a lit room and a colour filter, and it is why v116 (which swapped pixels
        // for `glow_teal`) looked like an aquarium.

        /// <summary>Material ramps, in order. A light only ever moves a surface from one entry to the next.</summary>
        public static readonly string[,] Ramps =
        {
            { "wall_0", "wall_1" },
            { "wall_1", "wall_2" },
            // v119: the LIT steps. The wall and the floor needed one more entry each or the glow had no
            // value left to lift into -- see menu_palette.py's v119 note.
            { "wall_2", "wall_3" },
            { "floor_0", "floor_1" },
            { "floor_1", "floor_2" },
            { "floor_2", "floor_3" },
            { "floor_3", "floor_4" },
            { "wood_0", "wood_1" },
            { "wood_1", "wood_2" },
            { "wood_2", "wood_3" },
            { "wood_3", "wood_4" },
            { "steel_0", "steel_1" },
            { "steel_1", "steel_2" },
            // v130.10 (BUG-088): the step ABOVE the prop. The keyboard and the mouse are drawn in steel_2,
            // so with steel_2 as the last step the desk's light had nowhere to go on either of them: the
            // bake computed its two steps, the ladder walk ran out of rungs, and the pixels did not move.
            // "The lamp lights the table but not the objects" was a missing MATERIAL, not a missing light.
            { "steel_2", "steel_3" },
            { "key_0", "key_1" },
            { "key_1", "key_2" },
            { "key_2", "key_3" },
            { "mouse_0", "mouse_1" },
            { "mouse_1", "mouse_2" },
            { "mouse_2", "mouse_3" },
            { "paper_0", "paper_1" },
            { "paper_1", "paper_2" },
            { "paper_2", "paper_3" },
            { "cup_0", "cup_1" },
            { "cup_1", "cup_2" },
            { "cup_2", "cup_3" }
        };

        /// <summary>
        /// The LADDER ITSELF, as one function (v130.11, BUG-090): colour key -> the next step of its own
        /// material, resolved against a palette.
        ///
        /// This exists because it was written out TWICE -- once inside MenuView's painter and once, differently,
        /// inside a test -- and the test measured the copy. Five rounds of green gates said the light reached the
        /// mug while the player's screenshot said the mug was still at its unlit colour, and both statements
        /// were true: the test walked a ladder re-derived from palette.json, the game walked one built from the
        /// palette it had actually loaded. There is now one function. The painter calls it, the gate calls it,
        /// and a gate that calls this CANNOT disagree with what ships.
        /// </summary>
        /// <remarks>
        /// `has` is "does this palette key exist", not the palette itself: this file is Core and must not name a
        /// Unity type. The painter passes `palette.ContainsKey`; a gate passes the keys it decoded from the
        /// shipped json. One function, two callers, one answer.
        /// </remarks>
        public static Dictionary<string, string> Ladder(Func<string, bool> has)
        {
            var up = new Dictionary<string, string>();
            if (has == null) return up;
            for (int i = 0; i < Ramps.GetLength(0); i++)
            {
                string a = Ramps[i, 0], b = Ramps[i, 1];
                if (!has(a) || !has(b)) continue;
                if (!up.ContainsKey(a)) up[a] = b;
            }
            return up;
        }

        /// <summary>How many rungs of the declared ladder this palette can actually resolve.</summary>
        public static int LadderMissing(Func<string, bool> has, out string first)
        {
            first = null;
            if (has == null) { first = "no palette"; return Ramps.GetLength(0); }
            int missing = 0;
            for (int i = 0; i < Ramps.GetLength(0); i++)
            {
                if (has(Ramps[i, 0]) && has(Ramps[i, 1])) continue;
                missing++;
                if (first == null) first = Ramps[i, 0] + " -> " + Ramps[i, 1];
            }
            return missing;
        }

        /// <summary>
        /// One step PER SOURCE, no more. A room lit by two lamps is not twice as bright as a room lit by one,
        /// and in pixel art a second step is the difference between "lit" and "washed out".
        /// </summary>
        public const int MaxLift = 1;

        /// <summary>
        /// ...and TWO steps where two sources overlap (v130.10, BUG-089).
        ///
        /// MaxLift above is a cap on what one source may ask for. It was also, until now, the cap on the SUM
        /// -- and that is a different rule with a different consequence. Where the tube's cold wash and the
        /// lamp's warm pool overlap, the sum was clamped back to one step, so the lamp contributed literally
        /// NOTHING: switching it changed 7% of the mug, because the tube had already taken the one step that
        /// existed. The player's "the lamp lights the table side but not the objects around it" is, at the
        /// pixel level, exactly this -- the objects are where the two lights overlap.
        ///
        /// A second step is what the room is FOR. MenuView.Light has carried an `if (add > 1)` branch since
        /// v119 -- dead code under a sum cap of 1 -- because the design was always "cold key plus warm
        /// practical", and an overlap of the two is the one place the warmth is supposed to show. Two steps
        /// is also the ceiling the palette was built for: the darkest step of every material has three or
        /// four steps above it, so the wash-out MaxLift guards against still cannot happen.
        /// </summary>
        public const int MaxTotalLift = 2;

        /// <summary>
        /// How far the tube's cold light reaches. It reaches DOWN much further than sideways, because a
        /// screen lights the desk it stands on and only spills a little past its own edges. An equal
        /// reach on every side drew a visible dome over the wall (v115).
        /// </summary>
        public const int FadeReach = 62;      // sideways
        public const int FadeDrop = 96;       // down, onto the desk and its front face

        /// <summary>Cold light: the tube's own, measured from the case. Strength 1 step, tight falloff.</summary>
        /// <summary>
        /// THE MAIN MONITOR'S LIGHT, AND IT MUST LAND (v130.7). The player, after three rounds of asking:
        /// "For the menu, I meant the main monitor to light up and produce light to the surrounding objects."
        ///
        /// The tube's source was one big ellipse centred on the middle of the GLASS -- i.e. 98 px UP THE WALL
        /// from the desk it is supposed to light. It lifted the wall around the bezel beautifully and reached
        /// the wood at 0.25 of a ramp step, so nothing on the desk could show it. That is the same shape of
        /// bug as the lamp's cone in v130.5 (a source measured from the object instead of from what it lights).
        ///
        /// Now: a SPILL that is centred ON THE WOOD in front of the tube -- the keyboard, the mouse and the
        /// forms are inside its plateau -- plus a small WALL GLOW so the bezel itself still reads as emitting.
        /// Two sources with two jobs, named, instead of one ellipse failing both.
        /// </summary>
        public static LightSource MonitorLight()
        {
            // on the desk surface, in front of the glass's bottom edge (GlassY+GlassH = 174)
            return new LightSource(GlassX + GlassW / 2, DeskY + 34, 210, 46, 1.30, 1);
        }

        /// <summary>The bezel's own glow: short reach, up the wall, so the tube looks like it is emitting.</summary>
        public static LightSource MonitorWallGlow()
        {
            return new LightSource(GlassX + GlassW / 2, GlassY + GlassH - 18, 150, 74, 1.80, 1);
        }

        /// <summary>Cold fill: the window, high and left. It lifts the back wall and never the desk.</summary>
        public static LightSource WindowLight()
        {
            return new LightSource(WindowX + 44, WindowY + 60, 116, 128, 1.95, 1);
        }

        public static LightSource LampLight()
        {
            // THE CONE, from the bulb (v126, third placement, and the first one taken from the artwork).
            // menu/lamp.png is 56x132 at anchor (422,62); its SHADE is sprite rows 8..28, so the bulb's mouth
            // is canvas row 88 and the desk surface is canvas row 150 -- the bulb hangs 62 px ABOVE the wood.
            // Both earlier placements centred the pool at rows 158/172, which is inside the desk band but on
            // the lamp's own stem and base: the cone lit the fixture and the wall behind it and left the wood
            // and the paper dark. Now the CONE is only the light leaving the shade -- narrow (rx 46) and short
            // (ry 62), rows 68..192, x 398..490 -- and the wide pool on the desk is its own source below.
            // v130.10 (BUG-089): "Menu lamp still lights up background instead of desk space." Measured as the
            // DIFFERENCE the lamp alone makes, the shipped cone+pool were 1% wood, 0% wall, 74% the lamp's own
            // body: a source that only ever touches the object that emits it is a highlight, not a light.
            // (The old cone sat at (444,118) with Ry 50 -- rows 68..168, entirely above the desk surface.)
            // The cone now hangs from the shade's mouth (sprite rows 8..28) down to row 236, so it is the
            // light FALLING, and it stops one row short of LampY + 132: a cone may not reach the wood, that
            // is the pool's job, and the tests say so.
            // v130.11 (BUG-090): narrower and lower. At (444,166) 40x70 the cone's left edge (x404) reached
            // the monitor stack at x366..436 and lit the wall the player says should stay dark. (452,176) 30x56
            // covers x422..482, rows 120..232: still under the shade's mouth, still off the wood (that is the
            // pool's job), and no longer touching the stack.
            return new LightSource(LampX + 30, LampY + 114, 30, 56, 1.00, 1);
        }

        /// <summary>
        /// THE POOL ON THE DESK (v126). What a player calls "the lamp lighting the desk" is not the cone at
        /// all -- it is the flat ellipse of light lying ON the surface. The old bounce was 118x26 centred at
        /// (LampX+20, DeskY+34) = (442,184): it covered x 324..560 and stopped dead at the lamp, so the mug
        /// (x272) and the keyboard (x300..390) sat outside it while the wall took 31% of the lift. This one is
        /// centred between the lamp and the keyboard (384) and 160 px wide, so the MUG at x269 is not merely
        /// "inside the ellipse" but genuinely lit.
        ///
        /// THE FALLOFF IS 0.5, NOT 2.0, and that is the whole fix. Light adds up as (1 - r)^Falloff, so a
        /// squared falloff is a spike: at the mug r was 0.97 and the lift was 0.0006 -- nominally inside the
        /// pool, measurably black. A pool of light lying on a table is a PLATEAU with a soft edge, not a
        /// Gaussian, so the exponent is low and the edge is where the dither does the work. ry 30 still keeps
        /// it on the wood (rows 146..206) and off the front face below; it never reaches the tube.
        /// </summary>
        public static LightSource LampBounceLight()
        {
            // v130.10 (BUG-089): the pool was 160x30 centred at (384,176) -- thirty pixels deep on a band
            // that is thirty-eight tall, starting exactly on the far edge, so the wood in front of the mug and
            // the papers never lit. It is now 240x30 centred one row below the far edge: it spans x132..612
            // (clipped to the canvas) so it covers the mug at x269 and the papers at x479, it lies wholly on
            // the wood (rows 180..210 against DeskTopY 176 and DeskEdgeY 214), and its falloff is BROAD
            // (0.70) because the falloff, not the strength, is what makes it reach: Strength is capped at
            // MaxLift = 1, so a tight core adds nothing at its edges.
            return new LightSource(LampX - 50, DeskY + 30, 240, 30, 0.70, 1);
        }

        /// <summary>True when this light IS the lamp's -- so the front door can switch it off.</summary>
        /// <summary>v130.7: the tube carries two sources now -- the wash it throws on the wood and the glow it
        /// leaves on its own bezel. Both are the monitor's, so a switch for the monitor removes both.</summary>
        public static bool IsTubeLight(LightSource l)
        {
            var wash = MonitorLight();
            var glow = MonitorWallGlow();
            return (l.X == wash.X && l.Y == wash.Y) || (l.X == glow.X && l.Y == glow.Y);
        }

        public static bool IsLampLight(LightSource l)
        {
            // BOTH lamp sources switch with the fixture: turning the lamp off must also take its bounce away,
            // or the desk keeps a warm pool with nothing above it making it.
            var cone = LampLight();
            var bounce = LampBounceLight();
            return (l.X == cone.X && l.Y == cone.Y) || (l.X == bounce.X && l.Y == bounce.Y);
        }

        public static LightSource[] Lights()
        {
            // v120: the lamp contributes TWO sources (the cone and its bounce off the desk).
            // v130: plus the CLOCK's own small warm light, so the wall clock reads at a glance on the front
            // door too, and so this list and `LightRig.ForMenu` are the same five in the same order. Two
            // lists of one room is how the pool ended up on the wall in v120 while the tests were green;
            // `menu_lights_are_one_list` now holds them against each other.
            return new[] { WindowLight(), LampLight(), LampBounceLight(), MonitorLight(), MonitorWallGlow(),
                           ClockLight() };
        }

        /// <summary>
        /// The wall clock's light (v130). Small, warm, on the wall right of the tube: it exists so the clock
        /// is legible in a dark room, and so the room has a source whose only job is to make one object
        /// readable -- the same reason a real office clock has its own small fixture.
        /// </summary>
        public static LightSource ClockLight()
        {
            return new LightSource(ClockX + ClockW / 2, ClockY + ClockH / 2, 54, 38, 0.30, 1);
        }

        /// <summary>
        /// Dust: a thin film of motes that FALL. The player asked for exactly this -- v116's dust was a
        /// static vignette, which reads as dirt on the lens, not as air in a room.
        ///
        /// Counts are small on purpose: 30 motes over 480x270 is air; 300 is a snowstorm.
        /// </summary>
        public const int DustCount = 30;
        public const double DustFallSpeed = 5.5;      // px per second, downward
        public const double DustDriftSpeed = 1.7;     // px per second, leftward (the room's draught)
        public const int DustBrightest = 2;           // the mote's brightest step (a 1-2 px dot)

        /// <summary>
        /// A Wang-mix hash for a mote's properties. (x*73856093 ^ y*19349663) &amp; 15 is periodic at 16 px
        /// and draws a screen-door mesh; this one is uncorrelated between neighbours.
        /// </summary>
        public static uint DustHash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return h;
        }

        public static readonly int[] Bayer4 =
        {
             0,  8,  2, 10,
            12,  4, 14,  6,
             3, 11,  1,  9,
            15,  7, 13,  5
        };

        public struct LightSource
        {
            public int X, Y;         // centre, canvas px
            public int Rx, Ry;       // radius of the outermost reach
            public double Falloff;   // 1.0 linear, >1 tighter, <1 broader
            public int Strength;     // ramp steps added at the core (1..MaxLift)

            public LightSource(int x, int y, int rx, int ry, double falloff, int strength)
            {
                X = x; Y = y; Rx = rx; Ry = ry; Falloff = falloff; Strength = strength;
            }
        }

        // ------------------------------------------------------------------ the six wall screens
        /// <summary>
        /// The rail of screens behind the monitor. Each screen runs its own cycle, offset so the six never
        /// blink together; one of them is the BREACH screen, which floods red at random and is the only
        /// place the AI's colour appears in the room.
        /// </summary>
        /// <summary>
        /// v119: the tubes are painted INSIDE their own case now, so they are no longer a grid. The old
        /// (StackScreenX/Y/W/H) grid is what made the cluster read as one wall of grey rectangles in v118:
        /// the paint code drew an identical box in the same six places no matter how the art was arranged.
        /// </summary>
        public const int StackBezel = 4;                  // case thickness around the tube
        public const int StackChin = 6;                   // ...and the moulding under it, where the badge lives

        /// <summary>The cybersecurity readouts the screens cycle through. Two lines, 5x7, upper case.</summary>
        public static readonly string[][] StackReadouts =
        {
            new[] { "NODE 07/12", "LIVE 98.2%" },
            new[] { "AUTH 0X4F2", "HANDSHAKE" },
            new[] { "ICE BREACH", "TRACE FAILED" },
            new[] { "PORT 22", "MONITOR" },
            new[] { "SYS.ROOT", "?? INTRUDER" },
            new[] { "KEY ROTATE", "DONE" }
        };

        /// <summary>
        /// The breach beat: a random screen, every 14 to 26 seconds, for 1.4 s. Rationed on purpose --
        /// an alarm that fires constantly stops being an alarm (docs/17 #4, motion_manifest.py).
        /// </summary>
        public const double BreachMin = 14.0, BreachMax = 26.0, BreachHold = 1.4;

        /// <summary>How fast a screen's readout changes. Slow: these are machines, not a slot machine.</summary>
        public const double StackCycle = 2.6;

        // ------------------------------------------------------------------ selection & confirm
        //
        // SELECTION vs CONFIRM (v120). Two states, two looks, and the rules live here so the view cannot
        // invent a third:
        //
        //   ARMED      the row the pointer / keys are on. A CYAN frame and a glowing label, no fill -- it is a
        //              target being aimed at, not a decision.
        //   CONFIRMED  the row that was pressed and is waiting for its second press on TOUCH. The frame goes
        //              WHITE-hot and the label inverts to `void` on a lit fill: the only place in the UI where
        //              a fill is brighter than the text, which is what makes "already pressed" unmissable.
        //
        // Mouse and keyboard never see CONFIRMED for longer than one frame: a mouse click IS a decision, and
        // asking a desktop player to press twice would be a tax. Touch asks twice because a thumb on a glass
        // panel has no hover, and a single tap that fires is how a player credits the wrong screen.
        public const float TouchConfirmSeconds = 1.5f;

        /// <summary>How long a touch must wait between arming a row and confirming it. 0 disables the step.</summary>
        public static float ConfirmWindow(bool touchInput) { return touchInput ? TouchConfirmSeconds : 0f; }

        // ------------------------------------------------------------------ rows
        public struct Pill
        {
            public int X, Y, W, H;
            public string Fill, TextInk;
        }

        /// <summary>
        /// HIT TESTING (v119). Every rectangle the pointer can land on is derived here, from the same
        /// numbers the art and the text are drawn from, so a hover highlight can never sit somewhere the
        /// pointer is not. Row 0's pill starts at PillTop and each row is PillStep tall; the tube's rows
        /// extend 2 px past the pill on every side so a near-miss still counts -- a 13 px target is small
        /// enough without asking the player to be pixel-perfect.
        /// </summary>
        public static int RowAt(int x, int y, int count)
        {
            return RowAt(x, y, count, PillTop);
        }

        public static int RowAt(int x, int y, int count, int top)
        {
            if (count <= 0) return -1;

            // ---- v119.5, BUG-086: THE FRONT DOOR IS NOW A DOOR, NOT A HIT-REGION -------------------
            //
            // The player reported: "clicking randomly anywhere outside the monitor clicks whatever is
            // highlighted on the screen". Two separate holes did that, and both were in this function:
            //
            //   1. the ROW bands were clamped instead of rejected -- `i >= count` returned `count - 1`, so
            //      anything below the last pill counted as the last pill, and `y < top` returned row 0. A
            //      click anywhere in the tube's lower half therefore chose CREDITS;
            //   2. the only horizontal test was the pill's own 2 px slop -- the tube's glass, the bezel and
            //      the whole 480x270 frame were not consulted at all.
            //
            // The rule that replaces it is physical: a row is under the pointer only if the pointer is on
            // that row's pill and inside the monitor's glass. Everything else is the room, and a click on
            // the room does nothing (see DeskBootstrap.MenuClick -- it no longer falls back to Choose).
            if (!InGlass(x, y)) return -1;
            if (x < PillX - 2 || x >= PillX + PillW + 2) return -1;
            int step = RowStep(count);
            int bottom = top + count * step;
            // The 2 px slop is OUTSIDE the block only, and it is TWO pixels -- not the whole tube. Inside
            // the block the bands tile exactly, so borders belong to a row; below the block the last row
            // owns exactly its 2 px of slop and nothing further. The old code clamped EVERY y below the block
            // onto the last row, which is why a click anywhere on the lower half of the screen chose
            // CREDITS (BUG-086).
            if (y < top - 2 || y >= bottom + 2) return -1;
            if (y >= bottom) return count - 1;            // the 2 px slop under the block belongs to the last row
            int i = (y - top) / step;                    // exact band, no rounding, no overlap
            if (i < 0) i = 0;
            if (i >= count) return -1;                    // unreachable by construction; kept as a guard
            return i;
        }

        /// <summary>Is this canvas point on the monitor's picture area? The front door's input boundary.</summary>
        public static bool InGlass(int x, int y)
        {
            return x >= GlassX && x < GlassX + GlassW && y >= GlassY && y < GlassY + GlassH;
        }

        /// <summary>
        /// The FIVE-row block as one rect: the pills plus their 2 px slop, inside the glass. The pointer
        /// uses it to light the whole block's edge, so it is obvious which part of the screen is live.
        /// </summary>
        public static bool InRowBlock(int x, int y, int count)
        {
            return InRowBlock(x, y, count, PillTop);
        }

        public static bool InRowBlock(int x, int y, int count, int top)
        {
            if (count <= 0) return false;
            if (!InGlass(x, y)) return false;
            return x >= PillX - 2 && x < PillX + PillW + 2 &&
                   y >= top - 2 && y < top + count * RowStep(count) + 2;
        }

        /// <summary>Which tube of the monitor cluster the pointer is over, or -1. Uses StackCells.</summary>
        public static int StackCellAt(int x, int y)
        {
            for (int i = 0; i < StackCells.Length; i++)
            {
                int[] c = StackCells[i];
                if (x >= c[0] && x < c[0] + c[2] && y >= c[1] && y < c[1] + c[3]) return i;
            }
            return -1;
        }

        /// <summary>The lamp's chimney and shade: clicking it toggles the room light.</summary>
        public static bool InLamp(int x, int y)
        {
            // The hit box was a 36 px column down the middle of a 56x132 sprite, so it caught 63% of the
            // fixture's painted pixels -- and the part it MISSED was the shade, the only part of a lamp a
            // player aims at (v130.5). A target is where the object is DRAWN.
            //
            // ---- v130.45, BUG-168: AND THEN IT WAS TOO GENEROUS ------------------------------------
            // The player: "the lamp in the menu can be clicked anywhere near it, not exactly in it." He was
            // describing 2 px of slop plus a width nobody had measured. `menu/lamp.png` is a 56x132 file whose
            // INK is only x 8..52 and y 0..119: twelve empty rows at the bottom, and a fixture that is 2 px
            // wide for most of its height. The old box accepted x 420..479 and y 62..193, i.e. 10 px of
            // NOTHING either side of the lamp and 13 px of NOTHING under its base -- so a click on the desk
            // beside or below it switched it. That is exactly what "anywhere near it" means.
            //
            // The rects below are the fixture's own three parts, MEASURED off the PNG's alpha channel (the
            // gate `the menu lamp answers where it is drawn` re-measures them from the file every round):
            //   the shade  ink x 8..52,  y  0..57   -> canvas x 430..474, y  62..119
            //   the pole   ink x 27..28, y 55..113  -> canvas x 449..450, y 117..175
            //   the base   ink x 19..36, y 114..119 -> canvas x 441..458, y 176..181
            // The pole is widened to the BASE's own width (18 px), because a 2 px target cannot be aimed at
            // and the widening stays inside the fixture's own outline. Nothing outside that outline answers.
            if (x >= 430 && x <= 474 && y >= 62 && y <= 119) return true;        // the shade
            if (x >= 441 && x <= 458 && y >= 119 && y <= 176) return true;       // the pole (base-width)
            if (x >= 441 && x <= 458 && y >= 176 && y <= 181) return true;       // the base
            return false;
        }

        /// <summary>The keyboard on the desk: the first hint that the desk is a surface, not a backdrop.</summary>
        public static bool InKeyboard(int x, int y)
        {
            // desk.png draws it at (300, desky+26+10) = (300, 186), 84x20 -- see make_menu_room.py
            return x >= 300 && x < 384 && y >= 186 && y < 206;
        }

        public static Pill Row(int index, string fill, string ink)
        { return Row(index, fill, ink, 0); }

        public static Pill Row(int index, string fill, string ink, int count)
        {
            return Row(index, fill, ink, count, PillTop);
        }

        public static Pill Row(int index, string fill, string ink, int count, int top)
        {
            return new Pill
            {
                X = PillX,
                Y = top + index * RowStep(count),
                W = PillW,
                H = PillH,
                Fill = fill,
                TextInk = ink
            };
        }
    }

    /// <summary>One row of the front door: a label, its ink, and what it is.</summary>
    public sealed class MenuRow
    {
        public MenuAction Action;
        public string Label;
        public string Ink;
        public bool Selected;

        public MenuRow(MenuAction action, string label, string ink, bool selected)
        {
            Action = action; Label = label; Ink = ink; Selected = selected;
        }
    }

    /// <summary>The front door's words: the concept's rows, and nothing that is not a row.</summary>
    public static class MenuScreenText
    {
        public const string Title = "HUMAN RESOURCES";
        public const string Subtitle = "ZERO DAY";
        public const string Tagline = "NOT EVERY APPLICANT IS A PERSON";
        public const string CreditsTagline = "Assisted by Arena AI Agent";
        public static readonly string[] CreditsNames =
        {
            "Madredano, Ilczar June;",
            "Amarante, John Kyle;",
            "Arabaca, Monica Sophia;",
            "Dela Cruz, Jrome."
        };

        /// <summary>
        /// THE ROOT SCREEN, IN THE ORDER IT IS PAINTED AND PRESSED (v130.5, BUG-042).
        ///
        /// This method used to BUILD the five rows itself while `MenuRules.Root` built them again, and the two
        /// disagreed in exactly the state the player was in. A first-run profile has NO CONTINUE: the logic
        /// offers four rows (START, NEW SHIFT, FIELD MANUAL, SETTINGS/Credits...) and this painter always
        /// painted five, with CONTINUE first. So index 1 -- the row under the pointer when he clicked the
        /// second line -- meant NEW SHIFT to the screen and FIELD MANUAL to the game, and "clicking new run
        /// does not do anything" was the best available description of what he saw: the menu closed onto the
        /// manual, or did nothing visible at all. His own v130.4 screenshot shows it: five rows on a run with
        /// no save.
        ///
        /// The row model now comes from ONE place. If the paint and the action can drift again, they drift
        /// together, and `the_painted_rows_are_the_rows_that_fire` fails on the build instead of in his hands.
        /// </summary>
        public static List<MenuRow> Root(bool hasSave, bool runInProgress, int index)
        {
            var rows = new List<MenuRow>();
            var items = MenuRules.Root(hasSave, runInProgress);
            for (int i = 0; i < items.Count; i++)
                rows.Add(Row(items[i].Action, items[i].Label, index == i));
            return rows;
        }

        public static List<MenuRow> Pause(int index)
        {
            var rows = new List<MenuRow>();
            var items = MenuRules.Pause();
            for (int i = 0; i < items.Count; i++)
                rows.Add(Row(items[i].Action, items[i].Label, index == i));
            return rows;
        }

        public static List<MenuRow> SurrenderConfirm(int index)
        {
            var rows = new List<MenuRow>();
            var items = MenuRules.SurrenderConfirm();
            for (int i = 0; i < items.Count; i++)
                rows.Add(Row(items[i].Action, items[i].Label, index == i));
            return rows;
        }

        public static List<MenuRow> Settings(bool muted, float room, float sfx, int index)
        {
            var rows = new List<MenuRow>();
            rows.Add(Row(MenuAction.None, Volume("ROOM", room), index == 0));
            rows.Add(Row(MenuAction.None, Volume("SOUND", sfx), index == 1));
            rows.Add(Row(MenuAction.None, muted ? "SOUND: OFF" : "SOUND: ON", index == 2));
            rows.Add(Row(MenuAction.OpenConsent, "DATA & CONSENT", index == 3));
            rows.Add(Row(MenuAction.ReplayTutorial, "PRACTICE AGAIN", index == 4));
            rows.Add(Row(MenuAction.Back, "BACK", index == 5));
            return rows;
        }

        public static List<MenuRow> Consent(bool granted, bool decided, int index)
        {
            var rows = new List<MenuRow>();
            rows.Add(Row(MenuAction.None, granted ? "[X] SHARE DATA" : "[ ] SHARE DATA", index == 0));
            rows.Add(Row(MenuAction.Back, "BACK", index == 1));
            return rows;
        }

        /// <summary>
        /// Two short artifact prompts and three real navigation rows. Explanations are not clickable pseudo-buttons;
        /// PREV/NEXT/BACK are the only choices, and page bounds are reflected as disabled rows.
        /// </summary>
        public static List<MenuItem> ManualRows(int page)
        {
            page = ManualRules.ClampPage(page);
            int first = ManualRules.StartIndex(page);
            int count = ManualRules.CountOnPage(page);
            string a = count > 0 ? ManualRules.Entries[first].Label : string.Empty;
            string b = count > 1 ? ManualRules.Entries[first + 1].Label : "CHECK CONTEXT FIRST";
            return new List<MenuItem>
            {
                new MenuItem(MenuAction.None, a, false),
                new MenuItem(MenuAction.None, b, false),
                new MenuItem(MenuAction.ManualPrev, "PREV PAGE", page > 0),
                new MenuItem(MenuAction.ManualNext, "NEXT PAGE", page + 1 < ManualRules.PageCount),
                new MenuItem(MenuAction.Back, "BACK", true)
            };
        }

        public static string Volume(string what, float level)
        {
            // Five cells leave room for the painted minus/plus touch targets at both ends of the pill.
            return what + " " + MenuRules.Bar(level, 5) + " " + MenuRules.Percent(level);
        }

        private static MenuRow Row(MenuAction action, string label, bool selected)
        {
            return new MenuRow(action, label, selected ? "cyan_2" : "paper_2", selected);
        }
    }
}
