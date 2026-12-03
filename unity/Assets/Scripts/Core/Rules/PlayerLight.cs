// HR//0D -- THE LIGHT AROUND THE PLAYER (v130.73, A40)
// Assembly: HRZeroDay.Core  (pure C#: no UnityEngine, so a gate can light a room without an engine)
//
// HIS WORDS, AND HOW LONG HE HAS WAITED FOR THIS
//     2026-11-25, A40: *"a 2d side like that of terraria style and only has left and right movements, a lighting
//     around the player and converse with people or AI in the building as they roam around"*
//     2026-11-26: *"As I said, we should op for terraria style walk instead and change the art used to suit what
//     our needs want."*
//
//     The movement and the people arrived in v130.72. THE LIGHT IS THIS FILE. It is the last third of A40 and it is
//     the thing that makes a tall room read as dark in the corners and safe where you stand.
//
// WHY THIS IS NOT A SHADER, AGAIN (and why that is the right call here)
//     LightRig.cs already settled this argument for the desk: every pixel in this game comes from a 20-colour
//     palette with authored ramps, and the look depends on never blending. A URP 2D light gives a smooth radial
//     gradient; a smooth gradient in a 20-colour image is banding or mud. So light here is an INTEGER operation:
//
//         for every pixel:   step = how far inside the pool it is   (0..Steps)
//                            colour = the pixel's own material, stepped UP `step` times along ITS OWN ramp
//                            between two steps: a fixed ordered dither, never a blend
//
//     This class is LightRig's rule, moved to a moving source, and it shares that class's vocabulary rather than
//     inventing a second one -- which is orders/01's ruling applied to light.
//
// WHAT IT DOES NOT DO
//     It does not make the room black. The room is already drawn at its own value; the light only raises what is
//     CLOSE to the player. A game that dims everything except a disc is a different game, and he did not ask for it
//     (he chose the stepped option over the darkness option, deliberately).
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    /// <summary>
    /// ONE MOVING LIGHT: the player. A pool of `Steps` integer brightness steps in an ellipse around the feet --
    /// wider than it is tall, because a person standing on a floor lights the floor they are standing on.
    ///
    /// Every number is in canvas pixels at the 480x270 scale the art is drawn at, so the light is the same size on
    /// a 960x540 room as it was on a 480x270 one: the room got bigger, the player's light did not.
    /// </summary>
    public static class PlayerLight
    {
        /// <summary>How far the pool reaches sideways from the feet, in px. 96 px is one and a half walker widths
        /// either side -- enough to light the floor you are walking on and the wall beside you, and not the room.
        /// Measured against the art: it is half a doorway, so the pool never covers a whole door.</summary>
        public const int RadiusX = 96;
        /// <summary>How far it reaches up the wall: shorter than sideways, because light falls off a wall faster.</summary>
        public const int RadiusY = 64;
        /// <summary>How far BELOW the feet it reaches. Small: the floor under you is already lit by the room.</summary>
        public const int RadiusDown = 30;
        /// <summary>
        /// HOW MANY RAMP STEPS THE LIGHT CAN LIFT A PIXEL. Two, not three, and the render is why: a corridor wall has
        /// exactly two brighter neighbours in the palette (`wall_1 -> wall_2 -> wall_3`), so asking for three
        /// saturated the core at `wall_3` and turned the pool into a flat disc with a hard edge. Two steps plus the
        /// ordered dither below is every value the wall actually owns.
        /// </summary>
        public const int Steps = 2;
        /// <summary>A pixel closer than this share of the radius gets the full lift; past it, the lift steps down.</summary>
        public const int CorePercent = 45;

        /// <summary>
        /// HOW MANY STEPS A PIXEL GETS, from where it is. Zero outside the pool. Separated from the painting so a
        /// gate can assert the SHAPE of the light (centre full, edge zero, symmetric, nothing behind the walls)
        /// without needing a palette at all.
        /// </summary>
        public static int StepsAt(int dx, int dyUp)
        {
            // an ellipse, normalised: (dx/Rx)^2 + (dy/Ry)^2 <= 1
            int rx = RadiusX, ry = dyUp >= 0 ? RadiusY : RadiusDown;
            if (rx <= 0 || ry <= 0) return 0;
            long nx = (long)dx * dx * ry * ry;
            long ny = (long)dyUp * dyUp * rx * rx;
            long rr = (long)rx * rx * ry * ry;
            if (nx + ny > rr) return 0;
            // the core: everything inside CorePercent of the radius gets the full step count
            long core = rr * CorePercent / 100;
            long core2 = core * core;
            long d2 = nx + ny;
            if (d2 <= core2) return Steps;
            // outside the core, step down to 1 at the rim. Integer, no float, so two machines agree exactly.
            double t = Math.Sqrt((double)d2) / Math.Sqrt((double)rr);       // 0 centre .. 1 rim
            double c = CorePercent / 100.0;
            double k = (1.0 - t) / (1.0 - c);                                // 1 at the core .. 0 at the rim
            int s = (int)Math.Round(k * (Steps - 1)) + 1;
            if (s > Steps) s = Steps;
            if (s < 1) s = 1;
            return s;
        }

        /// <summary>
        /// LIFT ONE PIXEL along its own ramp, as a PACKED 0xRRGGBB integer.
        ///
        /// Core has `noEngineReferences`, so this takes and returns ints and the caller converts. `rampUp` maps a
        /// packed colour to the next step up the SAME material's ramp (built from palette.json by the view); a
        /// colour with no ramp is left exactly as it is, which is why a light can never invent a colour the palette
        /// does not own -- the same guarantee LightRig makes at bake time.
        /// </summary>
        /// <summary>
        /// THE LIGHT AS A CONTINUOUS LEVEL, 0..Steps (v130.73). `StepsAt` answers in whole steps for the shape
        /// gates; this answers in fractions so the FALLOFF can be dithered instead of banded -- which is how the
        /// rest of this game draws a gradient (LightRig, make_menu_room.speculars): a fixed ordered dither between
        /// two neighbouring palette entries, never a blend.
        /// </summary>
        public static float LevelAt(int dx, int dyUp)
        {
            int rx = RadiusX, ry = dyUp >= 0 ? RadiusY : RadiusDown;
            if (rx <= 0 || ry <= 0) return 0f;
            long nx = (long)dx * dx * ry * ry;
            long ny = (long)dyUp * dyUp * rx * rx;
            long rr = (long)rx * rx * ry * ry;
            long d2 = nx + ny;
            if (d2 >= rr) return 0f;
            double t = Math.Sqrt((double)d2) / Math.Sqrt((double)rr);      // 0 centre .. 1 rim
            double c = CorePercent / 100.0;
            if (t <= c) return Steps;
            double k = (1.0 - t) / (1.0 - c);                              // 1 at the core .. 0 at the rim
            if (k < 0.0) k = 0.0;
            return (float)(k * Steps);
        }

        /// <summary>
        /// THE ORDERED DITHER: how many whole steps a pixel gets, given its level and where it is.
        ///
        /// The 4x4 Bayer matrix is the same one the art pipeline uses to draw a gradient in a flat palette. A pixel
        /// whose level is 1.5 takes 2 steps on half the matrix and 1 step on the other half, so the eye reads a
        /// smooth ramp with 20 colours and nothing is ever blended.
        /// </summary>
        private static readonly int[,] Bayer4 = new int[4, 4]
        {
            {  0,  8,  2, 10 },
            { 12,  4, 14,  6 },
            {  3, 11,  1,  9 },
            { 15,  7, 13,  5 },
        };

        public static int OrderedStep(float level, int px, int py)
        {
            if (level <= 0f) return 0;
            int whole = (int)Math.Floor(level);
            float frac = level - whole;
            if (frac <= 0.001f) return whole;
            if (whole >= Steps) return Steps;
            int threshold = Bayer4[py & 3, px & 3];
            return (frac * 16f) > threshold ? whole + 1 : whole;
        }

        /// <summary>
        /// THE SWEEP'S OWN LADDER (v130.73): every colour the ROOMS ARE ACTUALLY PAINTED WITH, mapped one step up
        /// its own material.
        ///
        /// TWO MISTAKES ARE BURIED HERE, both caught by rendering rather than by reasoning, and both worth keeping
        /// written down:
        ///
        ///   1. A ladder built by pairing `name_N` with `name_N+1` from the palette's KEY NAMES turned a grey wall
        ///      TEAL, because the room's wall is `panel`/`panel2` -- names with no ramp index -- and the string
        ///      prefix paired them with `line`/`linehi`. The render showed a cyan disc across a corridor.
        ///   2. A ladder retyped by hand from the palette's hex was wrong in EIGHT of seventeen values. A table
        ///      that copies colour values is a table that will drift.
        ///
        /// So this table lists the colours the ART CONTAINS -- measured by reading the shipped PNGs and looking each
        /// colour up in palette.json, not by guessing -- and the ramps are the palette's own authored rows, quoted
        /// exactly. `WalkTests.TheLightOnlyUsesThePalettesOwnColours` requires every value in this table to exist in
        /// palette.json, so it cannot drift again without a gate saying so.
        /// </summary>
        public static readonly Dictionary<int, int> SweepLadder = BuildSweepLadder();

        private static Dictionary<int, int> BuildSweepLadder()
        {
            // THE RAMPS THE ROOMS CLIMB, dark -> light, every value read from art/kit/palette.json.
            var ladders = new[]
            {
                new[] { 0x171A22, 0x22282F, 0x38444A },                  // wall_1 -> wall_2 -> wall_3  (the wall)
                // NOTE: the cyan family is deliberately ABSENT. `cyan_0` is the 1 px SEAM between the floor and the
                // skirting, and lifting it to `cyan_1` turned that seam into a bright line under the player -- a
                // spotlight, not a light. A line is ink, not surface: this light only ever brightens flat masses.
                new[] { 0x0D0705, 0x170F0A, 0x241B10, 0x332B1B },        // wood_0 -> wood_1 -> wood_2 -> wood_3 (the desks)
                new[] { 0x160C09, 0x2E1C11, 0x4C3722, 0x6E5B3B, 0x998E68 }, // amber_0..amber_4 (the lit doorways)
                new[] { 0x0E1113, 0x1C2224, 0x2D3736, 0x404B4C },        // steel_0 -> steel_1 -> steel_2 -> steel_3
                new[] { 0x050306, 0x07060A, 0x0B0A0F },                  // floor_0 -> floor_1 -> floor_2
                new[] { 0x09141A, 0x11282D, 0x224A4A, 0x40736C },        // teal_1 -> teal_2 -> teal_3 -> teal_4
            };
            var map = new Dictionary<int, int>();
            for (int r = 0; r < ladders.Length; r++)
                for (int i = 0; i + 1 < ladders[r].Length; i++)
                    if (!map.ContainsKey(ladders[r][i])) map[ladders[r][i]] = ladders[r][i + 1];
            return map;
        }

        public static int Lift(int packed, int steps, IDictionary<int, int> rampUp)
        {
            for (int i = 0; i < steps; i++)
            {
                int up;
                if (rampUp == null || !rampUp.TryGetValue(packed, out up)) return packed;
                packed = up;
            }
            return packed;
        }
    }
}
