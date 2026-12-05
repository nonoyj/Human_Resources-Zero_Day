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
//     It paints roster-owned people only. Doors, stairs, the lift and the desk are already part of the side-view
//     background; drawing them again as generic overlays hid the art and could invent locations. Every person is
//     anchored by the rules at the 72 px drawn height and the measured side-view floor row.

using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class SweepPeople
    {
        // Reused frame scratch: Repaint may run every rendered frame, so per-call full-page buffers would
        // create avoidable mobile GC pressure. The walk view and its tests paint serially on the main thread.
        private static Color32[] _litLayer;
        private static byte[] _litAlpha;

        /// <summary>
        /// Draws the roster-owned people on the floor, in room coordinates MINUS the camera, onto the page raster.
        /// Structural anchors (desk, exit, stairs, lift) are already drawn in the background and are not repeated.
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
                if (a.Kind != WalkAnchorKind.Person) continue;
                int sx = a.X - camX;
                // Keep figures fully in frame rather than clamping them to the wall.
                if (sx < -12 || sx > w + 12) continue;
                Figure(buf, w, h, sx, floorRow, ink, dim, a.IsMachine, warm, cold);
                drawn++;
            }
            return drawn;
        }

        /// <summary>
        /// Draw roster figures into a temporary alpha layer, then apply the same fixed-source light field and
        /// one-pixel source-facing silhouette response used by the animated walker. World coordinates are restored
        /// from the camera offsets, so the highlight is anchored to room emitters, never to the moving view/player.
        /// </summary>
        public static int DrawLit(Color32[] buf, int w, int h, WalkFloor floor, int camX, int camY,
                                  Color32 ink, Color32 dim, Color32 warm, Color32 cold)
        {
            if (buf == null || floor == null || w <= 0 || h <= 0 || buf.Length < w * h) return 0;
            int length = w * h;
            if (_litLayer == null || _litLayer.Length < length) _litLayer = new Color32[length];
            if (_litAlpha == null || _litAlpha.Length < length) _litAlpha = new byte[length];
            Array.Clear(_litLayer, 0, length);
            Array.Clear(_litAlpha, 0, length);
            var layer = _litLayer;
            var alpha = _litAlpha;
            int drawn = Draw(layer, w, h, floor, camX, camY, ink, dim, warm, cold);
            if (drawn == 0) return 0;
            for (int i = 0; i < length; i++) alpha[i] = layer[i].a;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                int roomY = y + camY;
                for (int x = 0; x < w; x++)
                {
                    int index = row + x;
                    Color32 c = layer[index];
                    if (c.a == 0) continue;
                    float nx, ny;
                    if (!Core.Rules.SweepLighting.SilhouetteNormal(alpha, w, h, x, y, out nx, out ny))
                        layer[index] = Shade(c, x + camX, roomY, 0f, 0f);
                    else
                        layer[index] = Shade(c, x + camX, roomY, nx, ny);
                }
            }
            for (int i = 0; i < length; i++)
                if (layer[i].a != 0) buf[i] = layer[i];
            return drawn;
        }

        private static Color32 Shade(Color32 c, int roomX, int roomY, float nx, float ny)
        {
            int packed = (c.r << 16) | (c.g << 8) | c.b;
            int shaded = Core.Rules.SweepLighting.ShadeRgbWithEdge(packed, roomX, roomY, 0, nx, ny);
            return new Color32((byte)(shaded >> 16), (byte)(shaded >> 8), (byte)shaded, c.a);
        }

        /// <summary>
        /// A PERSON: a procedural side-view silhouette at the player's 72 px drawn height. A machine standing
        /// where a person should be uses the warm eye strip, so walking into somebody is a second chance to NOTICE,
        /// never a label that gives the answer away for free.
        /// </summary>
        private static void Figure(Color32[] buf, int w, int h, int cx, int floorRow,
                                   Color32 ink, Color32 dim, bool machine, Color32 warm, Color32 cold)
        {
            // Use the player's drawn height and keep the proportional anatomy continuous at the 72 px choice.
            // Independent integer truncation used to leave 4 px of empty space above the feet. Allocate the
            // rounded head/neck/belt/knee first, then let the jacket take the exact remainder to floor contact.
            int H = WalkState.WalkerDrawH;
            int topPad = 0;
            int headH = (H * 13 + 48) / 96;
            int neckH = Math.Max(1, (H * 2 + 48) / 96);
            int beltH = Math.Max(1, (H * 2 + 48) / 96);
            int upperH = H * 23 / 96;
            int kneeH = Math.Max(1, H / 96);
            int lowerH = H * 20 / 96;
            int shoeH = H * 4 / 96;
            int bodyH = H - topPad - headH - neckH - beltH - upperH - kneeH - lowerH - shoeH;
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
    }
}
