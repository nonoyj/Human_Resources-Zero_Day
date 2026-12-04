// HR//0D -- THE PEOPLE ON THE FLOOR (v130.72, BUG-250)
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS
//     He walked a floor with nine employees on it and said: "There's also no alerts, nor one person standing on
//     the floor." Both halves were true, and they had the same cause.
//
//     `WalkState.BuildAnchors` placed people, lifts, stairs and doors on every floor, and `WalkRules.WalkAnchor`
//     even had a `Verb` -- TALK, WATCH, TAKE THE LIFT -- that the strip printed when you reached one. NOTHING DREW
//     THEM. `SweepView` painted the room and the walker and no third thing, so the player was told they were three
//     steps from a person, could press ACTION on the space that person occupied, and read a sentence about
//     somebody who was not on the screen. A place you can talk to is a place you can see.
//
//     So this paints the anchors the RULES already placed. It decides no position and no name: it reads
//     `WalkFloor.Anchors` and draws each one where the rule put it, at the same 4x scale as the walker, on the same
//     floor row. One silhouette and one palette, because a person and the player are the same kind of thing in a
//     side-on room, and the whole style promise of the sweep is flat two-tone masses with a 1 px edge.

using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class SweepPeople
    {
        /// <summary>
        /// Draws every anchor on the floor, in room coordinates MINUS the camera, onto a top-down page raster.
        /// Returns the number of anchors drawn so a gate can prove the floor is not empty.
        ///
        /// `camX` is the camera's window origin: an anchor at room x 700 is drawn at screen x 700 - camX, and an
        /// anchor outside the window is skipped rather than clamped, because a person clamped to the screen edge
        /// would read as standing in the wall.
        /// </summary>
        public static int Draw(Color32[] buf, int w, int h, WalkFloor floor, int camX,
                               Color32 ink, Color32 dim, Color32 warm, Color32 cold)
        { return Draw(buf,w,h,floor,camX,0,ink,dim,warm,cold); }
        public static int Draw(Color32[] buf, int w, int h, WalkFloor floor, int camX, int camY,
                               Color32 ink, Color32 dim, Color32 warm, Color32 cold)
        {
            if (buf == null || floor == null) return 0;
            int drawn = 0;
            int floorRow = WalkState.FloorRow - camY;
            for (int i = 0; i < floor.Anchors.Count; i++)
            {
                var a = floor.Anchors[i];
                int sx = a.X - camX;
                // the figure is 24 px wide at 4x, like the player; keep it fully on screen or do not draw it
                if (sx < -12 || sx > w + 12) continue;
                switch (a.Kind)
                {
                    case WalkAnchorKind.Person: Figure(buf, w, h, sx, floorRow, ink, dim, a.IsMachine, warm, cold); break;
                    case WalkAnchorKind.Lift:   Doorway(buf, w, h, sx, floorRow, warm, 88, 8); break;
                    case WalkAnchorKind.Stairs: Stairs(buf, w, h, sx, floorRow, dim); break;
                    case WalkAnchorKind.Door:   Doorway(buf, w, h, sx, floorRow, cold, 74, 20); break;
                }
                drawn++;
            }
            return drawn;
        }

        /// <summary>
        /// A PERSON: 24x60 at 4x -- shorter than the player on purpose (the player is 96 px because their feet and
        /// their head both matter to the one animation the walk has). A machine standing where a person should be
        /// is drawn in the warm colour with a flat top, because the walk's WATCH verb exists so that walking into
        /// somebody is a second chance to NOTICE -- never a label that gives the answer away for free.
        /// </summary>
        private static void Figure(Color32[] buf, int w, int h, int cx, int floorRow,
                                   Color32 ink, Color32 dim, bool machine, Color32 warm, Color32 cold)
        {
            // THE SAME HEIGHT AS THE PLAYER, BECAUSE THEY ARE THE SAME KIND OF THING (v130.72). The first draft
            // of this drew people 60 px tall next to a 96 px player -- which is the "mini character" fault he
            // reported, just aimed at somebody else. Every number below is a FRACTION of the walker's own drawn
            // height, so changing WalkerScale moves the whole cast together and cannot drift apart again:
            //     head ≈ 1/7.5 of total height, visible neck, jacket to hip, jointed legs and shoes.
            int H = WalkState.WalkerDrawH;                 // 96 px, shared with the player
            // Anatomical ledger, scaled from the researched 96px figure. Includes 1px top margin:
            // head 13 + neck 2 + jacket 30 + belt 2 + upper leg 23 + knee 1 + lower leg 20 + shoe 4 + margin 1 = 96.
            int topPad = H / 96;
            int headH = H * 13 / 96;                       // ≈ 1/7.4, nearest pixel to 96/7.5
            int neckH = H * 2 / 96;                        // visible neck between head and collar
            int bodyH = H * 30 / 96;                       // ≈ 2.3 head-units; shoulder-to-hip jacket
            int beltH = H * 2 / 96;
            int upperH = H * 23 / 96;                      // ≈1.8 head units to knee
            int kneeH = H * 1 / 96;
            int lowerH = H * 20 / 96;
            int shoeH = H * 4 / 96;
            int bodyW = H * 24 / 96;                       // readable suit, flat shoulder, slight waist taper
            int legW = H * 9 / 96;                         // straight trousers, no skinny taper
            int headW = H * 11 / 96;                       // head width close to side-profile pixel art
            int top = floorRow - H;
            int headX = cx - headW / 2;
            int headY = top + topPad;
            Color32 body = machine ? dim : ink;

            // Rounded head (top and chin rows narrower than the middle); machine is a deliberate flat slab.
            if (machine)
            {
                Fill(buf, w, h, headX, headY, headW, headH, body);
                Fill(buf, w, h, headX, headY, headW, headH / 6, dim);
                Fill(buf, w, h, cx - headW / 3, headY + headH / 2 - 1, (headW / 3) * 2, 3, warm);
            }
            else
            {
                Fill(buf, w, h, headX + 2, headY, headW - 4, 2, body);
                Fill(buf, w, h, headX + 1, headY + 2, headW - 2, headH - 4, body);
                Fill(buf, w, h, headX, headY + 4, headW, headH - 8, body);
                // single rear ear notch; keep the face featureless like the side-view research silhouette
                Fill(buf, w, h, headX, headY + headH / 2, 1, 2, dim);
            }
            // neck, then broad-shouldered jacket to the hip. Shoulder stays flat; waist narrows by 2px.
            int neckY = headY + headH;
            Fill(buf, w, h, cx - 2, neckY, 4, neckH, dim);
            int bodyY = neckY + neckH;
            Fill(buf, w, h, cx - bodyW / 2, bodyY, bodyW, bodyH - 3, body);
            Fill(buf, w, h, cx - bodyW / 2 + 2, bodyY + bodyH - 3, bodyW - 4, 3, body);
            // visible lapel/tie and a two-joint hanging sleeve; cuff and hand finish at the belt/hip line.
            Fill(buf, w, h, cx - 1, bodyY + 3, 2, 4, cold);
            Fill(buf, w, h, cx, bodyY + 7, 1, bodyH / 3, dim);
            int armX = cx - bodyW / 2 - 4;
            Fill(buf, w, h, armX, bodyY + 6, 4, bodyH / 3, dim);       // upper sleeve to elbow
            Fill(buf, w, h, armX, bodyY + 16, 4, bodyH / 3, dim);      // forearm
            Fill(buf, w, h, armX, bodyY + 26, 4, 2, warm);              // cuff
            Fill(buf, w, h, armX + 1, bodyY + 28, 2, 2, warm);          // hand at hip
            // waist belt, articulated upper/lower legs with knee break, and shoes.
            int beltY = bodyY + bodyH;
            Fill(buf, w, h, cx - bodyW / 2 + 1, beltY, bodyW - 2, beltH, dim);
            int legY = beltY + beltH;
            int leftX = cx - bodyW / 2 + 2;
            int rightX = cx + bodyW / 2 - 2 - legW;
            int kneeY = legY + upperH;
            Fill(buf, w, h, leftX, legY, legW, upperH, body);
            Fill(buf, w, h, rightX, legY, legW, upperH, body);
            // a dark 1px separation at each knee makes the two leg segments legible at 4x display.
            Fill(buf, w, h, leftX, kneeY, legW, kneeH, dim);
            Fill(buf, w, h, rightX, kneeY, legW, kneeH, dim);
            int lowerY = kneeY + kneeH;
            Fill(buf, w, h, leftX, lowerY, legW, lowerH, body);
            Fill(buf, w, h, rightX, lowerY, legW, lowerH, body);
            int shoeY = lowerY + lowerH;
            Fill(buf, w, h, leftX - 1, shoeY, legW + 2, shoeH, dim);
            Fill(buf, w, h, rightX - 1, shoeY, legW + 3, shoeH, dim);
            // a 1 px contact shadow so the feet are ON the floor
            Fill(buf, w, h, cx - bodyW / 2 - 4, floorRow - 1, bodyW + 8, 1, cold);
        }

        /// <summary>
        /// A LIFT OR A FIRE DOOR: a lit doorway, drawn at the anchor rather than relying on the room's own art to
        /// happen to have one there. The room art is scenery; an anchor is a thing you can press ACTION on, and it
        /// must be visible wherever the rules choose to put it.
        /// </summary>
        private static void Doorway(Color32[] buf, int w, int h, int cx, int floorRow, Color32 light, int tall, int wide)
        {
            int half = wide / 2;
            // the frame
            Fill(buf, w, h, cx - half - 1, floorRow - tall - 1, wide + 2, tall + 1, light);
            // the opening: darker than the frame, so the frame reads as an edge and not as a slab
            Fill(buf, w, h, cx - half, floorRow - tall, wide, tall - 1, Darken(light, 0.55f));
        }

        /// <summary>The way down: three steps, each one a solid block. Nothing subtle -- it is a landmark.</summary>
        private static void Stairs(Color32[] buf, int w, int h, int cx, int floorRow, Color32 ink)
        {
            int s = 4;
            for (int i = 0; i < 4; i++)
                Fill(buf, w, h, cx - 6 * s + i * 2 * s, floorRow - (i + 1) * s, 14 * s - i * 2 * s, s, ink);
        }

        private static void Fill(Color32[] buf, int w, int h, int x, int y, int cw, int ch, Color32 c)
        {
            for (int yy = y; yy < y + ch; yy++)
            {
                if (yy < 0 || yy >= h) continue;
                int row = yy * w;
                for (int xx = x; xx < x + cw; xx++)
                {
                    if (xx < 0 || xx >= w) continue;
                    buf[row + xx] = c;
                }
            }
        }

        /// <summary>One flat step darker, the only shading this style allows: two tones per mass.</summary>
        private static Color32 Darken(Color32 c, float k)
        {
            return new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a);
        }
    }
}
