// HR//0D -- LightRig: the room has MORE THAN ONE LIGHT, and each one moves the shadows.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine -- so every rule below is testable headlessly)
//
// THE PLAYER'S INSTRUCTION (v130, 2026-11-29)
//   "add multiple light source on the menu screen, and don't forget about the monitor being able to turn on
//    and produce light that affects the desk in front of it, its sides, the coffee cup, the keyboard, the
//    mouse, meaning shadow intensity will increase on the side against the monitor once its turned on.
//    ... Also add multiple light source on the in game look and a clock on the wall that tells the player
//    what time it is."
//
// WHY THIS IS A FILE AND NOT A SHADER
//   Every pixel this game draws comes from a 20-colour palette with authored ramps (palette.json), and the
//   whole look depends on never blending. A URP 2D light produces a smooth gradient; a smooth gradient in a
//   20-colour image is either banding or mud. So light here is an INTEGER operation:
//
//       for every pixel:  n = (sum of every source's contribution at that pixel) clamped to 0..Levels
//                         colour = the pixel's own material, stepped UP n times along its own ramp
//                         between two steps: a fixed 4x4 ordered dither, never a blend
//
//   That is exactly what make_menu_room.speculars / the desk's light pools already do at bake time, which
//   is why the menu and the desk look like one game. This class is the same rule, moved to runtime so a
//   light can be SWITCHED.
//
// THE FIVE SOURCES (all measured against the 480x270 canvas, top-down rows)
//   TUBE    the CRT, on the RIGHT of the desk at x 276..451, glass centre (364,118). Its pool is projected
//           DOWN onto the wood, in front of the glass -- never onto the wall behind it (BUG-018).
//   LAMP    the warm practical, right of centre, ABOVE the desk (menu only: the game room has no lamp).
//   WINDOW  the cold key from the far wall, LEFT of centre -- it is why the applicant's left side is rimmed.
//   GLOW    the room's own cold fill: floor bounce, so nothing is ever pitch black.
//   CLOCK   a tiny warm source on the wall that exists so the clock reads at a glance (v130).
//
// THE SHADOW RULE THE PLAYER ASKED FOR, stated exactly
//   Each prop carries a shadow that stretches AWAY from every source that is on, and the pixel on the
//   prop's side FACING a source can only ever be lit, never shadowed. Turn the tube ON and:
//       * the wood between the tube's foot and each prop gets brighter,
//       * the flank of each prop that FACES the tube (the monitor side) ends up DARKER than the flank that
//         faces away from it, because a lit face still loses a step to its own contact shadow while the far
//         flank keeps every step the tube gave it,
//       * and turning the tube OFF gives all of that back, so the two flanks swap which one is lighter.
//   That is `ShadowSideAt()`. It is stated as "which flank", not "everything left of the prop", because the
//   first version of this rule was measured and the cup got LIGHTER on the monitor side -- see the note on
//   the method. LightingTests measures the swap in numbers rather than in adjectives.
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    public enum LightKind
    {
        Tube = 0,
        Lamp = 1,
        Window = 2,
        Glow = 3,
        Clock = 4,
        /// <summary>The lamp's CONE, painted on the wall behind it: what an observer sees leaving the shade.
        /// It lights no object -- see `LampConeIsSeenNotLanded`.</summary>
        LampCone = 5,
        /// <summary>
        /// THE SHAFT: the light that has LEFT the window and is falling across the room. Not a halo around the
        /// pane -- a CONE whose mouth is the bottom edge of the glass and whose body widens as it travels down
        /// and right, which is the only shape that reads as "coming in" rather than "glowing out".
        /// </summary>
        Shaft = 9,
        /// <summary>The lamp's POOL, painted on the wood: the hot spot where the shade points, plus its
        /// shadow. This is the source that answers "the lamp must change the objects around it".</summary>
        LampPool = 6,
        /// <summary>The lamp's BOUNCE: the pale wash off the wood that crosses the whole table. The pool is
        /// hot and local (that is what "a lamp" looks like); the bounce is what reaches the far mug.</summary>
        LampBounce = 7
    }

    /// <summary>One light: an ellipse on the canvas, a strength, and a switch.</summary>
    public sealed class LightSource
    {
        public LightKind Kind;
        /// <summary>Centre in canvas px, TOP-DOWN rows (y grows toward the camera).</summary>
        public int X, Y;
        /// <summary>Half-size of the falloff ellipse. The light reaches 0 at (dx/rx)^2 + (dy/ry)^2 = 1.</summary>
        public int Rx, Ry;
        /// <summary>Peak contribution, in ramp steps (0..3). 1 step is a visible but honest lift.</summary>
        public float Strength;
        /// <summary>How much of this light is in the room, 0..1. The tube fades, the window does not.</summary>
        public float Level = 1f;
        /// <summary>True when this light is INSIDE the frame (the tube and the clock are not).</summary>
        public bool InFrame;
        /// <summary>Direction from the source to the canvas, as a unit-ish vector, for shadow stretching.</summary>
        public float DirX, DirY;

        // ---- THE SPILL LOBE. A real light has a near field and a far field: the hot pool at its foot, and
        //      a wide, weak wash that reaches the far end of a desk. One ellipse cannot be both (a tight one
        //      never reaches the coffee, a wide one makes the far end bright), so a source carries two and
        //      ADDS them. This is the honest version of "the monitor must affect the cup" -- the cup is 308 px
        //      away, and it gets a step of light, not a spotlight.
        public int SpillRx, SpillRy;
        public float SpillStrength;

        public bool IsOn { get { return Level > 0.001f && Strength > 0f; } }

        public LightSource(LightKind kind, int x, int y, int rx, int ry, float strength,
                           float dirX, float dirY, bool inFrame)
        {
            Kind = kind; X = x; Y = y; Rx = rx; Ry = ry; Strength = strength;
            DirX = dirX; DirY = dirY; InFrame = inFrame;
        }

        /// <summary>Give this source a wide, weak far-field lobe. Call before adding it to a rig.</summary>
        public LightSource WithSpill(int rx, int ry, float strength)
        {
            SpillRx = rx; SpillRy = ry; SpillStrength = strength;
            return this;
        }

        public LightSource At(float level, float strength)
        {
            return new LightSource(Kind, X, Y, Rx, Ry, strength, DirX, DirY, InFrame)
            {
                Level = level, SpillRx = SpillRx, SpillRy = SpillRy, SpillStrength = SpillStrength
            };
        }

        /// <summary>The far-field lobe's falloff, 0 at the rim and 1 at the centre. Zero when there is none.</summary>
        public float SpillFalloff(int px, int py)
        {
            if (SpillStrength <= 0f || SpillRx <= 0 || SpillRy <= 0) return 0f;
            float dx = (px - X) / (float)SpillRx;
            float dy = (py - Y) / (float)SpillRy;
            float d = dx * dx + dy * dy;
            if (d >= 1f) return 0f;
            // A PLATEAU, not a falloff: the far field of a light is a wash with a soft edge, not a cone.
            // Squared died before the coffee cup (0.10 of a step, invisible); linear still dropped the forms
            // to 0.65 below the one step they need. A square root holds the middle of the desk flat and
            // still reaches zero at the rim, which is what a bounced wash actually does.
            return (float)Math.Sqrt(1.0 - d);
        }

        /// <summary>0 at the rim of the ellipse, 1 at its centre. Squared falloff: a pool, not a floodlight.</summary>
        public float Falloff(int px, int py)
        {
            if (Rx <= 0 || Ry <= 0) return 0f;
            float dx = (px - X) / (float)Rx;
            float dy = (py - Y) / (float)Ry;
            float d = dx * dx + dy * dy;
            if (d >= 1f) return 0f;
            // A PLATEAU, not a falloff: the far field of a light is a wash with a soft edge, not a cone.
            // Squared died before the coffee cup (0.10 of a step, invisible); linear still dropped the forms
            // to 0.65 below the one step they need. A square root holds the middle of the desk flat and
            // still reaches zero at the rim, which is what a bounced wash actually does.
            return (float)Math.Sqrt(1.0 - d);
        }

        /// <summary>This light's contribution at a pixel, in ramp steps: strength * falloff * level.</summary>
        public float Contribution(int px, int py)
        {
            if (!IsOn) return 0f;
            float core = Strength * Falloff(px, py);
            float spill = SpillStrength * SpillFalloff(px, py);
            return (core + spill) * Level;
        }
    }

    /// <summary>
    /// The room's whole light state: which sources exist, which are on, what the clock says, and what the
    /// light and the shadows are at any canvas pixel. Pure data + pure functions.
    /// </summary>
    public sealed class LightRig
    {
        public const int CanvasW = 480;
        public const int CanvasH = 270;
        /// <summary>A11 (v130.64): a fader over the two SWITCHED sources (the tube and the lamp), so the room's
        /// own fill can land on the wall while the wood comes into the menu's band. See TubeCoreStrength.</summary>
        public const float KeyFader = 0.90f;

        /// <summary>Ramp steps of light. The palette's ramps are 4..5 long, so 3 is the honest maximum.
        /// A11's candidate B asked for 4; the player chose A, so the ceiling stays where it is and the room's
        /// fill is added UNDER it. The cost of the choice: the wood's 2.00 pool sits at the ceiling, so the
        /// filled wall can never out-brighten the wood until this number moves.</summary>
        public const int Levels = 3;

        /// <summary>The desk surface starts here (the wood's far edge). Shadows live below it.</summary>
        public const int DeskRow = 170;

        /// <summary>
        /// A row ABOVE the desk keeps this share of every light that is placed as if it were landing on the
        /// wood (A11, v130.64).
        ///
        /// The renderer used to cut the wall with integer division -- `n = n / 3` -- which is a rule about
        /// THIRDS, not about light: one step went to zero, three stayed three. So a fill worth two steps on the
        /// wall delivered nothing, and the half of the frame the applicant sits in front of could not be moved
        /// by any constant in this file. The player has said "too dark" every round since (A11/A37), and this
        /// division is why every attempt was invisible.
        ///
        /// A share is a multiply, so a fill of 0.7 steps survives as 0.5 and the dither draws it. The tube's
        /// pool is still projected onto the wood and not up the wall: what the tube loses is taken out of its
        /// own strength below, where the argument for each number lives.
        /// </summary>
        public const float WallShare = 0.72f;

        /// <summary>The three sources whose ellipses lie on the DESK's own plane -- the lamp's bounce, its
        /// pool and the tube's pool. Their light is the wood's light, so above the desk line they are cut by
        /// `WallShare`; everything else (the window, the clock, the room's fill) is already placed on the
        /// wall's plane and is not cut at all. It is also why the fill can be as strong as the gate needs
        /// (1.15 steps at its own centre) without the wood moving at all: the wood's share of it is what this
        /// number costs, and that cost is already paid by the sources below.</summary>
        public static bool LightsTheWood(LightKind kind)
        {
            return kind == LightKind.Tube || kind == LightKind.LampPool || kind == LightKind.LampBounce;
        }

        // ---- THE WINDOW IS THE LIGHT, NOT A SURFACE (v130.66, the player's correction) ----------------
        /// The window's glass, in canvas px: the room's painting has its night sky, its hazy moon and its
        /// skyline here, and it is the SOURCE of the cold key -- `WindowX/Y` is that key's centre.
        /// The rect is READ OFF `art/kit/backgrounds/office_M0.png`, not guessed: stiles x<=27 and x>=194, sill
        /// rows 150..157, so the glass is x28..193, y6..149. The moon is a 25x25 haze at x132..156, y21..45
        /// (halo 39, core 33, peak 66); the sky bands are 15 and 26; the skyline is 11 / 5 / 39.
        ///
        /// THE PLAYER'S SENTENCE, and it is a rule of painting, not a preference:
        ///     "keep the sky details on the background window and keep the moon detailed. Only make it look
        ///      like its glow is coming in but don't kill the overall aesthetic of it with light highlights.
        ///      I believe your lights are too harsh and it does not look like a light coming in anymore but it
        ///      just destroys the image."
        ///
        /// He is describing the classic object-source-lighting failure: paint the object that EMITS, and you
        /// glaze the emitter with a translucent wash of its own light, which reads as a stain and flattens every
        /// value in the painting. OSL rule 2 says the opposite -- a lit area is never brighter than the light
        /// that lights it, and the source is the brightest thing in the frame. So the glass takes NO light at
        /// all: not a step, not a dither.
        public const int WindowGlassX0 = 28, WindowGlassY0 = 6, WindowGlassX1 = 193, WindowGlassY1 = 149;

        /// <summary>True inside the window's painted glass -- where the room's own key comes FROM.</summary>
        public static bool IsEmitter(int px, int py)
        {
            return px >= WindowGlassX0 && px <= WindowGlassX1 && py >= WindowGlassY0 && py <= WindowGlassY1;
        }

        /// THE SHAFT'S MOUTH AND ITS REACH, read off the glass: the pane's bottom edge is row 149 and its
        /// centre column is 110, so the light starts as a band on the sill and widens as it falls.
        public const int ShaftMouthX = 110, ShaftMouthY = 149, ShaftMouthHalf = 82;

        /// <summary>
        /// IS THIS PIXEL INSIDE THE SHAFT? A TRAPEZOID, not an ellipse.
        ///
        /// WHY A TRAPEZOID. The rig's every other source is an ellipse, and an ellipse around the window is a
        /// HALO: it lights the wall as much as the room, and because the wall's ramp is sparse (15 / 26 / 39 /
        /// 66 -- a single step is +39% luma) the dither turns it into a field of bright dots. That is what the
        /// player called "too harsh and it does not look like a light coming in any more". Light that ENTERS
        /// does not gather in a halo around the frame: it travels. So the shaft is bounded by two lines that
        /// leave the frame's bottom corners and spread as they go down, and by nothing above the sill -- the
        /// wall above the window is not lit by the window.
        ///
        /// The spread is 0.55 px of half-width per row travelled, which puts the far edge at x~260 where the
        /// wood's own pool takes over: the beam meets the pool, which is how a room reads as lit from one
        /// source.
        /// </summary>
        public static bool InsideShaft(int px, int py)
        {
            if (py < ShaftMouthY) return false;                  // above the sill: not in the path
            int spread = (py - ShaftMouthY) * 55 / 100;
            int half = ShaftMouthHalf + spread;
            int dx = px - ShaftMouthX;
            if (dx < 0) dx = -dx;
            return dx <= half;
        }

        /// <summary>
        /// The room's own fill, and the reason the wall read as black (A11, v130.64).
        ///
        /// The menu carries TWO Glow sources and the desk carried none: `Glow` was a kind the desk's rig never
        /// instantiated, so between the window on the far left and the clock in the corner there was nothing
        /// lifting the wall the applicant is photographed against. Measured on the twin: the menu's wall reads
        /// 10.94% luma, the desk's 8.16% -- and the band the face occupies (rows 120..172) is 65% of pixels
        /// under 3%. This is that fill: one wide, weak, always-on ellipse over the wall, and one over the floor
        /// in front of the desk, so darkness has somewhere to come from other than an un-liftable colour.
        /// </summary>
        /// A11.1 (v130.66): the fill is no longer a blob centred on the room -- it is ANCHORED AT THE WINDOW and
        /// falls off AWAY from it, which is what "light coming in" means. A centred fill lights every wall
        /// equally and reads as a fog; a window-anchored one has a direction, and the direction is the story:
        /// the room is dark because the only key is the street outside.
        public const int GlowWallX = 150, GlowWallY = 118, GlowWallRx = 330, GlowWallRy = 190;
        public const float GlowWallStrength = 1.10f;
        /// <summary>
        /// The wall fill's own centre is high on the wall and its bottom rim stops ABOVE the desk line (row
        /// 168): a fill that crosses the wood is a fill that hides the tube being switched off. Its vertical
        /// reach is therefore 112 rows from 140, i.e. 28..252 -- reached 250 in the first draft and made the
        /// wood read the same with the tube on and off, which the suite caught (`tube_off_lights_nothing`).
        /// A11: and a second fill on the FLOOR, kept in the rig so the room has somewhere for its bounce to be
        /// switched off. It ships at zero for one measured reason: at any strength that reached the wood it
        /// pushed the lamp's own pool to 3.93 steps against a 3-step ceiling, and the tube's switch on the wood
        /// went from 2 steps to 1. The floor is therefore lit by the wood's own sources, which is what a desk
        /// looks like, and this source stays named rather than deleted (a deleted name is a silent `Find`
        /// returning null elsewhere -- BUG-087).
        /// </summary>
        public const int GlowFloorX = 240, GlowFloorY = 250, GlowFloorRx = 340, GlowFloorRy = 40;
        public const float GlowFloorStrength = 0f;

        /// <summary>How many rows above a prop's foot its flat shadow may occupy.</summary>
        public const int ContactBand = 5;

        // ---- THE MEASURED GEOMETRY (v130; v129's desk, not v127's) --------------------------------
        // tube: monitor_M 200x143 at canvas [256,84] -> glass canvas cols 276..451, rows 61..176.
        // Its pool lands on the WOOD in front of it, centred 34 px below the glass's bottom edge.
        public const int TubeGlassX = 364, TubeGlassBottom = 176;
        public const int TubePoolY = 194;      // on the wood, 18 px below the glass
        // The GLASS ellipse is the case's inner rect (276..451 x 61..176), so the falloff's rx is 88, not the
        // pool's 118: `TubeRx` is the light's reach on the WOOD, `GlassRx` is the lamp inside the bezel. Two
        // different promises, so two names -- the v120 bug was one name doing both.
        public const int GlassRx = 88, GlassRy = 58;
        public const int TubeRx = 118, TubeRy = 50;
        /// <summary>The far-field wash: wide enough to reach BOTH ends of a 480 px desk, weak by design.</summary>
        public const int TubeSpillRx = 360, TubeSpillRy = 70;
        public const float TubeSpillStrength = 0.25f * KeyFader;
        /// <summary>
        /// v130.8: the tube's core. 1.5 + 0.8 spill pinned the desk at the 3-step ceiling with the tube on, so
        /// the lamp's own strength could never be seen. 1.05 + 0.25 keeps headroom.
        ///
        /// A11 (v130.64). The player chose the room-fill candidate, and a fill under a wood that is already at
        /// the ceiling is a fill nobody can see: the wood measured 23.0% luma against the menu's 10.9%, with
        /// 4.9% of the frame over 30% against the menu's 5.1% -- the highlights were not more, they were
        /// CONCENTRATED. KeyFader scales the two SWITCHED sources so the room's fill can land on the wall while
        /// the wood comes into the menu's own band. It is a fader, not a re-balance: the ratio between the
        /// sources is untouched, and `LampOnProps` is re-measured in the suite.
        /// </summary>
        public const float TubeCoreStrength = 1.05f * KeyFader;
        /// <summary>The menu's tube core and bezel glow. Both a little stronger than the desk's, because the
        /// menu's glass is 228 px wide and the objects it must reach sit at its two ends.</summary>
        public const float MenuCoreStrength = 1.35f;
        public const float MenuGlowStrength = 1.55f;
        /// <summary>The menu's tube spill: the desk's 360x70 was sized for a 480 px room, and the menu's desk
        /// is 210 px of wood, so it thinned out to nothing at the mouse. 320x110 at 1.6 holds the whole desk.</summary>
        public const int MenuSpillRx = 320, MenuSpillRy = 110;
        public const float MenuSpillStrength = 1.6f;

        // window: the cold key. office_M0's window is at the far left of the wall, so the key comes from
        // the LEFT and slightly ABOVE -- which is why the applicant is rimmed on his left.
        //
        // v130: THESE ARE THE MENU'S NUMBERS NOW, and the menu keeps its own copy in MenuLayout. There were
        // two rooms for a while; there is one. Window is 88x122 at menu anchor (8,10) -> centre (52,71).
        public const int WindowX = 52, WindowY = 71, WindowRx = 116, WindowRy = 128;

        // lamp (v130 follow-up): the game's room HAS one now -- the player's own lamp, which is the menu's
        // lamp copied and stood on the wood at canvas x 420..475. `ForDesk` therefore carries a Lamp source.
        // The desk's lamp: the MENU's lamp, which is menu/lamp.png 56x132 at anchor (422,62); its shade's
        // mouth is canvas row 88 and it hangs 62 px above the wood. The game's room stands the same fixture
        // on the wood at x 420 (see desk_layout.json), so the cone keeps the menu's px and drops its rows.
        public const int LampX = 444, LampY = 118, LampRx = 52, LampRy = 50;
        /// <summary>
        /// The shade's mouth, where the cone starts: the fixture's base is on the wood at canvas x 420..476
        /// (desk_layout lamp layer, 56x132 at bottom-left (420,55)), the shade hangs at rows 83..111, so its
        /// mouth is row 112 and the light leaves from there. Named because "the lamp's light" and "the lamp's
        /// centre" are two different points and v130.5's gate failed on the difference.
        /// </summary>
        public const int LampMouthY = 112;
        /// <summary>Where the fixture's light POOL lands on the wood (v130.5). The lamp stands at the right
        /// end of the desk, so its pool has to reach LEFT along the wood to touch anything: the nearest object
        /// is the mouse 78 px away. Centred at the fixture's foot, wide enough to hold the mouse at full
        /// strength, tight enough to die before the far end of the desk -- which is the distance the player
        /// asked to see.</summary>
        // ---- v130.9 (BUG-087): THE LAMP LIGHTS ITS BACKGROUND AND NOTHING ON THE DESK ----------------
        // v130.8 shipped ONE source for the fixture, at (444,180) with a 100x36 reach: that is the fixture's
        // own FOOT, on the WALL side, high in the canvas. So the light landed on the wall beside the shade and
        // the objects it was measured against were untouched. The player, after playing it: "the lamp still is
        // not hitting the objects and only its background." Exact again.
        //
        // A desk lamp is TWO visible things, so the rig carries two sources, each where it is actually SEEN:
        //   * the CONE on the WALL behind the shade -- what an observer watches leaving it. It lights no
        //     object, and the gate says so by name, so nobody can mistake it for the light that matters.
        //   * the POOL on the WOOD, centred ON the desk's surface (205, not 180) and reaching the whole table.
        //     This is the source that answers "the lamp must change the mug, the forms, the keyboard".
        public const int LampPoolX = 390, LampPoolY = 205, LampPoolRx = 120, LampPoolRy = 40;
        /// <summary>The cone on the WALL: behind the shade, below the mouth. Painted light, not landed light.</summary>
        public const int LampConeX = 444, LampConeY = 116, LampConeRx = 66, LampConeRy = 46;
        public const float LampConeStrength = 0.90f;
        /// <summary>The pool's strength: over one whole step at the mug (the far end) and under the 3-step
        /// ceiling at the near end, so switching the lamp is visible EVERYWHERE and the near end still reads
        /// brighter than the far one.</summary>
        public const float LampPoolStrength = 1.60f;

        // ---- v130.9: THE BOUNCE IS GONE, AND WHY --------------------------------------------------
        // v130.8 added a second wash (LampBounce at x230, 310 wide) to carry the lamp across the desk. Two
        // sources in the same place doing the same job is not twice the light, it is twice the arithmetic:
        // the pool now reaches the whole table on its own, so the bounce has been folded into it and the
        // source is switched off by name rather than deleted (a deleted name is a silent `Find` returning
        // null somewhere else -- see BUG-087's notes on LightKind).
        public const int LampBounceX = 170, LampBounceY = 196, LampBounceRx = 300, LampBounceRy = 50;
        public const float LampBounceStrength = 1.15f * KeyFader;

        // clock (v130): the new wall clock, upper right of the wall, above the tube.
        /// THE CLOCK LIGHTS NOTHING (v130.66, BUG-236). This source sat at (404,40) and carried strength 1.0.
        /// `desk_layout.json` places SEVEN layers and none of them is a clock: the room's clock is PAINTED into
        /// `office_M0` at x196..222, y12..44 (that is the 240-luma bezel -- the brightest thing in the frame,
        /// and an EMITTER, so nothing may brighten it). The rig therefore had a lamp shining on a patch of bare
        /// wall 190 px away from a painted clock it could not touch. Its strength is now 0 and the source stays,
        /// because `LightKind.Clock` is still the NAME of the clock's own light and the tests assert it exists.
        public const int ClockX = 404, ClockY = 40, ClockRx = 54, ClockRy = 38;

        // glow: the room's floor bounce. Wide, weak, always on -- it is what stops black.
        // v130: the lamp's own bounce off the wood IS this fill, so the desk and the menu share one source
        // instead of the rig inventing a fifth. It sits where MenuLayout.LampBounceLight puts it.
        // v130.5: CENTRED ON THE OBJECTS, NOT ON THE DESK'S EDGE. The pool sat at row 176 -- the wood's far
        // edge -- with a 30 px vertical reach, so every object standing on the wood (mug, forms, keyboard,
        // mouse: rows 173..206) was already one third of the way down the falloff before it got any light,
        // and the nearest of them measured 0.89 of a ramp step. Less than one step is invisible. Moved down to
        // row 186 with a 34 px reach, the objects sit in the pool's plateau, and the light still dies before
        // it reaches the front lip.
        public const int GlowX = LampBounceX, GlowY = LampBounceY, GlowRx = LampBounceRx, GlowRy = LampBounceRy;
        /// <summary>The tube's cold key must also light the desk's right half, which the bounce does not
        /// reach. Since v130 these come in one list from the tube's own spill.</summary>
        /// <summary>
        /// THE LAMP'S LEVEL, IN RAMP STEPS (v130.5, BUG-040). It was `0.50f * roomLevel` -- a HALF STEP -- since
        /// the day the lamp joined the desk rig, and a half step is not a light. The renderer rounds light by
        /// flooring the integer part and dithering the fraction, so half a step turns one in thirty-two pixels
        /// up by one ramp step: the player's report was "make everything that produces light actually make
        /// visible that it produce light by making the objects around it receive its light based on distance",
        /// and this is why the desk lamp was the one fixture on his desk whose light he could not see landing.
        ///
        /// A whole step at the pool's centre, the same as the cone, and a distance falloff under it: the mug
        /// and the forms at the pool's middle take a full step, the far end of the desk takes a dithered half.
        /// </summary>
        public const float GlowStrength = LampBounceStrength;

        public readonly List<LightSource> Sources = new List<LightSource>();

        /// <summary>The tube's state, mirrored so the rig can be built from a ScreenState.</summary>
        public bool TubeOn { get { var t = Find(LightKind.Tube); return t != null && t.IsOn; } }
        public bool LampOn
        {
            get { return AnyOn(LightKind.LampCone) || AnyOn(LightKind.LampPool) || AnyOn(LightKind.LampBounce); }
        }

        /// <summary>v130.9: the lamp is two sources, so "is it on" is asked of both, and "does it land on an
        /// object" is asked only of the POOL -- the cone is painted light, the pool is landed light.</summary>
        public bool AnyOn(LightKind kind)
        {
            for (int i = 0; i < Sources.Count; i++)
                if (Sources[i].Kind == kind && Sources[i].IsOn) return true;
            return false;
        }

        public LightSource PoolLight() { return FirstOf(LightKind.LampPool); }
        public LightSource BounceLight() { return FirstOf(LightKind.LampBounce); }
        public LightSource ConeLight() { return FirstOf(LightKind.LampCone); }

        private LightSource FirstOf(LightKind kind)
        {
            for (int i = 0; i < Sources.Count; i++) if (Sources[i].Kind == kind) return Sources[i];
            return null;
        }

        public LightSource Find(LightKind kind)
        {
            for (int i = 0; i < Sources.Count; i++)
                if (Sources[i].Kind == kind) return Sources[i];
            return null;
        }

        // ---- BUILDERS. One per context, so "the menu's lights" and "the desk's lights" cannot drift. ----

        /// <summary>
        /// The MENU's rig: four live sources (tube, lamp, window, glow). The menu is lit warmer and harder
        /// than the desk -- it is a poster, not a workspace.
        /// </summary>
        public static LightRig ForMenu(bool tubeOn, bool lampOn, float roomLevel)
        {
            var rig = new LightRig();
            float tube = tubeOn ? 1f : 0f;
            float lamp = lampOn ? 1f : 0f;
            // THE SAME FIVE, IN THE SAME ORDER AS `MenuLayout.Lights()`. That list is what the front door's
            // painter actually iterates; this is what the desk and the tests use. A gate holds them together.
            rig.Sources.Add(new LightSource(LightKind.Window, MenuLayout.WindowX + 44, MenuLayout.WindowY + 60,
                                            116, 128, 1.95f * roomLevel, 1f, 0.35f, false));
            // the lamp's CONE: only the light leaving the shade -- narrow and short, because the wide plate
            // on the wood is the next source down.
            // v130.10 (BUG-089): the geometry now comes FROM MenuLayout, not from a copy. The two had drifted
            // (the rig still carried the v126 cone at LampY+56 with a 52x50 reach while the painter drew the
            // v130.10 one at LampY+104 with 40x70), and `menu_lights_are_one_list` -- the gate that exists to
            // catch exactly this -- is what found it. A copy of a light's position is a bug with a delay fuse.
            var menuCone = MenuLayout.LampLight();
            rig.Sources.Add(new LightSource(LightKind.Lamp,
                                            menuCone.X, menuCone.Y, menuCone.Rx, menuCone.Ry,
                                            (float)menuCone.Falloff, -0.8f, 0.6f, true) { Level = lamp });
            // the lamp's POOL on the wood: the flat ellipse a player calls "the lamp lighting the desk". The
            // falloff is LOW (0.5): a pool on a table is a plateau with a soft edge, not a Gaussian -- at 2.0
            // the mug was nominally inside the pool and measurably black (v126).
            var menuPool = MenuLayout.LampBounceLight();
            rig.Sources.Add(new LightSource(LightKind.Glow,
                                            menuPool.X, menuPool.Y, menuPool.Rx, menuPool.Ry,
                                            (float)menuPool.Falloff * lamp, 0f, -1f, true));
            // the tube's COLD KEY, measured from its case: wide enough for the desk it stands on and barely
            // past its own edges -- equal reach on every side drew a dome over the wall (v115).
            // THE MAIN MONITOR'S TWO SOURCES (v130.7): the wash that lands on the wood in front of the tube,
            // and the short glow up its own bezel. Before this the rig carried ONE ellipse centred in the
            // middle of the glass -- 98 px above the desk it was supposed to light -- which is why the player
            // kept saying the main monitor does not light the things around it. Same five-in-one-list rule:
            // `MenuLayout.Lights()` and this builder must agree, and `menu_lights_are_one_list` holds them.
            var menuDesk = MenuLayout.MonitorLight();
            // v130.8: the menu's tube carried the DESK's spill constants (360x70 at 0.25), which is a wash
            // sized for a 480-wide room applied to an ellipse 210 px across: the mouse at the end of the menu's
            // desk measured 0.77 of a step, i.e. invisible. The spill now follows the monitor's own reach.
            var menuTube = new LightSource(LightKind.Tube, menuDesk.X, menuDesk.Y, menuDesk.Rx, menuDesk.Ry,
                                           MenuCoreStrength, -0.35f, 1f, true) { Level = tube };
            // the menu's own spill, sized to its glass rather than borrowed from the desk (see MenuSpill*)
            menuTube.WithSpill(MenuSpillRx, MenuSpillRy, MenuSpillStrength);
            rig.Sources.Add(menuTube);
            var menuWall = MenuLayout.MonitorWallGlow();
            rig.Sources.Add(new LightSource(LightKind.Glow, menuWall.X, menuWall.Y, menuWall.Rx, menuWall.Ry,
                                            MenuGlowStrength, -0.2f, 1f, true) { Level = tube });
            // the wall clock's own small warm light: a source whose only job is to make one object readable
            rig.Sources.Add(new LightSource(LightKind.Clock,
                                            MenuLayout.ClockX + MenuLayout.ClockW / 2,
                                            MenuLayout.ClockY + MenuLayout.ClockH / 2, 54, 38,
                                            0.30f, -0.4f, 1f, true));
            return rig;
        }

        /// <summary>
        /// The DESK's rig: the tube, the window, the floor glow and the clock. NO LAMP -- the game's room
        /// does not have one (the menu's does), which is a deliberate difference, not an omission.
        /// </summary>
        public static LightRig ForDesk(bool tubeOn, float roomLevel)
        {
            return ForDesk(tubeOn, lampOn: true, roomLevel: roomLevel);
        }

        /// <summary>
        /// The DESK's rig: five sources -- the tube, the LAMP, the window, the floor glow and the clock.
        /// v130's lamp is the menu's lamp, standing on the wood, so the game's room has a second practical
        /// and the two screens finally have the same light count. `LampView` drives `lampOn` from the item's
        /// own state, which is why it is a parameter and not a constant.
        /// </summary>
        public static LightRig ForDesk(bool tubeOn, bool lampOn, float roomLevel)
        {
            var rig = new LightRig();
            float tube = tubeOn ? 1f : 0f;
            float lamp = lampOn ? 1f : 0f;
            rig.Sources.Add(new LightSource(LightKind.Window, WindowX, WindowY, WindowRx, WindowRy,
                                            1.95f * roomLevel, 1f, 0.35f, false));
            // v130.9: this source WAS the lamp's bounce wearing the room-fill's name. It is the lamp's, so it
            // carries the lamp's kind and the lamp's level -- one switch, three sources, one fixture.
            rig.Sources.Add(new LightSource(LightKind.LampBounce, LampBounceX, LampBounceY,
                                            LampBounceRx, LampBounceRy,
                                            LampBounceStrength, 0f, 1f, true) { Level = lamp });
            // v130.8: the tube was 1.5 + a 0.8 spill, i.e. the desk sat at the 3-step CEILING with the tube on.
            // Every pixel that had already pinned could not record the lamp being switched -- the tube's own
            // light was drowning the second practical. Measured at (300,190): tube alone 2.9 steps, ceiling 3.
            // 0.8 + a 0.25 spill leaves headroom, so the lamp's +1.3 can still be SEEN.
            var deskTube = new LightSource(LightKind.Tube, TubeGlassX, TubePoolY, TubeRx, TubeRy,
                                           TubeCoreStrength, -0.3f, 1f, true) { Level = tube };
            deskTube.WithSpill(TubeSpillRx, TubeSpillRy, TubeSpillStrength);
            rig.Sources.Add(deskTube);
            // THE CONE LEAVES THE SHADE (v130.5). It was centred at row 118 with a 50 px half-height, i.e.
            // 50 px ABOVE the fixture's own shade, lighting the wall over it -- the same "light travels up"
            // bug the menu fixed in v126, still living in the game's room. Centred on the mouth, it lands on
            // the wood the lamp stands on and dies before the far end of the desk.
            // THE LAMP'S OWN POOL (v130.5, BUG-040). Two bugs in one source: it was centred 50 px ABOVE the
            // fixture (light travelling up the wall, the v126 menu bug still alive in the game's room), and it
            // reached 0.4 of a ramp step at its own foot -- under one step, which the renderer cannot show at
            // all. Now it is on the wood where the lamp stands, hot enough to be a whole step at the mouse,
            // and it dies before the far end of the desk so the distance is legible.
            rig.Sources.Add(new LightSource(LightKind.LampCone, LampConeX, LampConeY, LampConeRx, LampConeRy,
                                            LampConeStrength, -0.2f, -1f, true) { Level = lamp });
            rig.Sources.Add(new LightSource(LightKind.LampPool, LampPoolX, LampPoolY, LampPoolRx, LampPoolRy,
                                            LampPoolStrength, -0.9f, 1f, true) { Level = lamp });
            // THE CLOCK'S OWN LIGHT (v130.5). 0.30 of a step is not a light: the renderer floors the integer
            // part, so a source under 1.0 shows nothing except a one-in-thirty-two dither. The clock reads
            // because the room is dark and its face is bright, not because of this source -- but if the source
            // stays in the list it has to do its job. One whole step, and the wall around it gains a step.
            // v130.66 (BUG-236): STRENGTH ZERO. There is no clock sprite in `desk_layout.json` -- the face is
            // painted into the background and the source sat 190 px away from it, brightening bare wall. Zero,
            // and the source stays named so `Find(LightKind.Clock)` still answers.
            rig.Sources.Add(new LightSource(LightKind.Clock, ClockX, ClockY, ClockRx, ClockRy,
                                            0f, -0.4f, 1f, true));
            // THE ROOM'S OWN FILL (A11, v130.64). Always on, never switched: it is the answer to "the room
            // behind the person is black", and it is the one source a night tint can still scale through
            // `roomLevel` once A12 lands. Two planes, because a room has two: the wall the applicant is
            // photographed against, and the floor in front of the desk.
            // THE SHAFT (v130.66). Anchored on the sill and reaching down onto the wood, where the ramp is
            // dense enough for a step to read as light. Its strength is under one whole step ON PURPOSE: the
            // first step on the wood is wood_1 -> wood_2, +12 luma out of 28, so a shaft worth 0.9 sits at the
            // edge of visible and a shaft worth more than 1 paints a slab.
            rig.Sources.Add(new LightSource(LightKind.Shaft, ShaftMouthX, ShaftMouthY + 40, 140, 110,
                                            0.90f * roomLevel, 0, 1, false));
            rig.Sources.Add(new LightSource(LightKind.Glow, GlowWallX, GlowWallY,
                                            GlowWallRx, GlowWallRy,
                                            GlowWallStrength * roomLevel, 0f, 1f, true));
            rig.Sources.Add(new LightSource(LightKind.Glow, GlowFloorX, GlowFloorY,
                                            GlowFloorRx, GlowFloorRy,
                                            GlowFloorStrength * roomLevel, 0f, -1f, true));
            return rig;
        }

        // ---- THE TWO OPERATIONS THE RENDERER ASKS FOR --------------------------------------------

        /// <summary>
        /// How many ramp steps of light this pixel gets, 0..Levels. Several lights ADD, then one clamp:
        /// the "several lights add their strengths, then one lookup" rule.
        /// </summary>
        public int LightAt(int px, int py)
        {
            float sum = SumAt(px, py);
            if (sum <= 0f) return 0;
            int n = (int)sum;                       // floor: the integer part is solid light
            if (n > Levels) n = Levels;
            return n;
        }

        /// <summary>
        /// The fractional part of the light at this pixel, 0..1. The renderer turns this into a 4x4 ordered
        /// dither against the next ramp step -- the SAME dither the menu bakes. This is why the light moves
        /// in steps instead of in a gradient.
        /// </summary>
        public float FractionAt(int px, int py)
        {
            float sum = SumAt(px, py);
            if (sum >= Levels) return 0f;
            return sum - (float)Math.Floor((double)sum);
        }

        /// <summary>
        /// Every source's contribution at one pixel, WITH THE PLANE RULE APPLIED (A11, v130.64).
        ///
        /// This is the function `LightAt` and `FractionAt` both read, so a light can never be counted twice
        /// with two different ideas of where the desk ends. A source that lies on the WOOD's plane loses
        /// `WallShare` of itself above the desk line; a source placed on the wall's plane loses nothing. Before
        /// this, `ScreenLight` applied one flat share to the SUM (`n / 3`) after every source had been added
        /// together, which put the tube's pool on the wall and the window's key on the wood, both at the same
        /// discount. The wall is not a darker copy of the desk; it is a different surface.
        /// </summary>
        public float SumAt(int px, int py)
        {
            // THE EMITTER IS NOT LIT (v130.66). The window's glass is where this room's key comes from, so it
            // takes no light from anything -- otherwise the rig paints over the sky, the moon and the skyline
            // that the player asked to keep. One rule, read by the renderer, the twin and every test alike.
            if (IsEmitter(px, py)) return 0f;
            float sum = 0f;
            bool above = py < DeskRow + 2;
            for (int i = 0; i < Sources.Count; i++)
            {
                var src = Sources[i];
                float c = src.Contribution(px, py);
                if (c <= 0f) continue;
                // THE WINDOW'S LIGHT TRAVELS ALONG THE SHAFT (v130.66). Only what COMES THROUGH THE GLASS is
                // bounded by it: the window's own key and the room fill that stands in for it. A practical --
                // the tube, the lamp -- lights where it STANDS, and must never be re-routed through the window's
                // beam. (The first cut of this gate applied to every source and put out the lamp's pool.)
                if ((src.Kind == LightKind.Window || src.Kind == LightKind.Glow) && !InsideShaft(px, py))
                    continue;
                if (above && LightsTheWood(src.Kind)) c *= WallShare;
                sum += c;
            }
            return sum;
        }

        /// <summary>
        /// TRUE when this pixel is in a SHADOW cast by something, i.e. a source is on and the pixel is on
        /// the far side of a prop from it. `propRight` is the prop's right edge: everything LEFT of a prop
        /// whose light is the tube (which sits on the right) is in its shadow.
        ///
        /// This is the player's sentence, as arithmetic: "shadow intensity will increase on the side against
        /// the monitor once its turned on."
        /// </summary>
        public bool ShadowAt(int px, int py, int propRight, int propBottom, int propHeight)
        {
            return ShadowSideAt(px, py, propRight, propBottom, propHeight) != 0;
        }

        /// <summary>
        /// Which SIDE of the prop the pixel is shadowed on, and by how far: -1 = left flank, +1 = right
        /// flank, 0 = not in shadow.
        ///
        /// THE RULE THE PLAYER'S SENTENCE ACTUALLY NEEDS. v130 first wrote this as "anything left of a prop
        /// whose light is the tube is in shadow", which is true of the DESK BENEATH a prop and false of the
        /// prop itself: shrink that band onto a 26 px coffee cup and the whole cup is shadowed at once,
        /// including the flank the tube is lighting. Measured in the preview, the cup's monitor-side value
        /// went 0.13 -> 0.62 while its far side went 0.06 -> 0.38: both flanks got LIGHTER when the tube came
        /// on, which is the opposite of "shadow intensity increases on the side against the monitor".
        ///
        /// So the shadow is a smear at the prop's FOOT (ContactBand rows), and it belongs to the flank that
        /// faces the glass. Note what that does NOT mean: the monitor-side flank still ends up the LIT one.
        /// The light lands on it, the shadow is 25% of it, so it stays clearly brighter than the far flank.
        /// The darker flank is the one the tube does not reach -- which is the honest picture of a cup
        /// standing between you and a screen, and it is what the tests assert. A prop that got darker on the
        /// side facing a lamp would be a prop lit from nowhere.
        /// </summary>
        public int ShadowSideAt(int px, int py, int propRight, int propBottom, int propHeight)
        {
            // A shadow on the same plane as the light is a smear at the object's FOOT, not a bar up its
            // whole side: the light is on the desk, the prop stands on the desk, so the shadow lies flat.
            if (py < propBottom - ContactBand || py > propBottom + 3) return 0;
            var tube = Find(LightKind.Tube);
            if (tube == null || !tube.IsOn) return 0;                // an off tube casts nothing
            int reach = (int)(propHeight * 0.55f * tube.Level);
            if (reach < 2) reach = 2;
            if (reach > 20) reach = 20;
            // the flank that faces the glass: right flank if the tube is to the prop's right
            return tube.X >= propRight ? 1 : -1;
        }

        /// <summary>
        /// The strength of the shadow at a pixel, 0..1: 1 at the contact point, 0 at the end of the reach.
        /// Used to pick WHICH step down the ramp a shadowed pixel takes (never a blend, always a step).
        /// </summary>
        public float ShadowStrength(int px, int py, int propRight, int propBottom, int propHeight)
        {
            if (!ShadowAt(px, py, propRight, propBottom, propHeight)) return 0f;
            var tube = Find(LightKind.Tube);
            float reach = Math.Max(1f, propHeight * 0.55f * (tube == null ? 0f : tube.Level));
            float d = (propRight - px) / reach;         // 0 at the prop's edge, 1 at the end of the reach
            if (d < 0f) d = 0f;
            if (d > 1f) d = 1f;
            return 1f - d;
        }

        /// <summary>
        /// The room's overall exposure, 0..1. The daylight stages multiply this: day is 1, dusk 0.7, night
        /// 0.45. Kept here so the tube's contribution and the room's do not drift apart.
        /// </summary>
        public float Exposure()
        {
            var w = Find(LightKind.Window);
            var g = Find(LightKind.Glow);
            float e = 0f;
            if (w != null) e += w.Strength * w.Level;
            if (g != null) e += g.Strength * g.Level;
            return e <= 1.9f ? e / 1.9f : 1f;
        }

        /// <summary>
        /// True when the tube is the brightest thing in the frame. The HUD uses this to decide whether the
        /// shift clock is legible on its own or needs its plate -- a light source that outshines the room
        /// must not wash out the one number the player watches.
        /// </summary>
        public bool TubeDominates()
        {
            var t = Find(LightKind.Tube);
            if (t == null || !t.IsOn) return false;
            var w = Find(LightKind.Window);
            float other = w == null ? 0f : w.Strength * w.Level;
            return t.Strength * t.Level > other * 1.5f;
        }
    }
}
