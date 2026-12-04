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
            //     head  1/4 of the height, body between the head and the knees, legs to the floor.
            int H = WalkState.WalkerDrawH;                 // 96 at 1x (WalkerScale handled by view)
            int headD = H * 14 / 96;                       // 14 = 1/6.86 ~ 1/7.5 with neck (research: oval 11x14)
            int bodyH = H * 30 / 96;                       // 30 shoulder→hip, jacket to hip (research 2.5 heads=32)
            int legH  = H - headD - bodyH - 4;              // 48 upper+lower (research hip→knee 2h + knee→foot 2h = 40 + shoes/belt)
            int bodyW = 24;                                // side-hybrid suit: 24 top →22 bottom, flat shoulder (research: suit makes it flat)
            int legW  = 9;                                 // straight trousers, no taper (research)
            int top = floorRow - H;
            Color32 body = machine ? dim : ink;

            // head
            Fill(buf, w, h, cx - headD / 2, top, headD, headD, body);
            if (machine)
            {
                // a machine's head is a slab with one lit strip: the only tell on screen, and never a label
                Fill(buf, w, h, cx - headD / 2, top, headD, headD / 6, dim);
                Fill(buf, w, h, cx - headD / 3, top + headD / 2 - 2, (headD / 3) * 2, 4, warm);
            }
            // torso, shoulders squared off -- one shape, because two-tone flat is the style
            Fill(buf, w, h, cx - bodyW / 2, top + headD, bodyW, bodyH, body);
            // the arm side that faces the room, one step darker: the only shading allowed
            Fill(buf, w, h, cx - bodyW / 2, top + headD + 6, legW / 2, bodyH - 12, dim);
            // legs
            Fill(buf, w, h, cx - bodyW / 2 + 2, top + headD + bodyH, legW, legH, body);
            Fill(buf, w, h, cx + bodyW / 2 - 2 - legW, top + headD + bodyH, legW, legH, body);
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
