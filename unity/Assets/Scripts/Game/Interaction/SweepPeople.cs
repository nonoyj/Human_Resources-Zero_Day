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
                DrawFigurePose(buf, w, h, sx, floorRow, a.Pose, a.Facing, ink, dim, a.IsMachine, warm, cold,
                               a.Action, a.AnimationPhase);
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
        /// A PERSON: a small, readable environmental vignette rather than a generic upright employee. The chosen
        /// pose is tied to the room affordance: reach toward the corridor glass, curl beside the archive cartons,
        /// or kneel into a server rack. Asymmetric silhouettes and empty gaps between limbs carry the action at
        /// gameplay scale. Machine-people keep the warm eye strip so the player still has to notice them.
        /// </summary>
        private static void DrawFigurePose(Color32[] buf, int w, int h, int cx, int floorRow,
                                           WalkFigurePose pose, int facing, Color32 ink, Color32 dim,
                                           bool machine, Color32 warm, Color32 cold,
                                           WalkFigureAction action, float animationPhase)
        {
            int f = facing < 0 ? -1 : 1;
            // A restrained, slow breath: two-pixel stepped rise/fall over several seconds, not a bobbing loop.
            int breath = (int)System.Math.Round((System.Math.Sin(animationPhase * 0.72f) + 1.0) * 0.5);
            int headX, headY;
            // Shoes/feet first: their dark contact points sit exactly on the room floor. Thick stepped strokes
            // are intentionally few-frame pixel-art key poses, not smooth skeleton animation.
            if (pose == WalkFigurePose.InspectWall)
            {
                Stroke(buf, w, h, cx - 8, floorRow - 2, cx - 6, floorRow - 25, 6, ink);
                Stroke(buf, w, h, cx + 8, floorRow - 2, cx + 4, floorRow - 23, 6, ink);
                Stroke(buf, w, h, cx - 6, floorRow - 25, cx + 1 * f, floorRow - 31, 5, dim);
                Stroke(buf, w, h, cx + 4, floorRow - 23, cx + 10 * f, floorRow - 29, 5, dim);
                // Lean into the wall; the shoulders are not level and one foot braces behind the body.
                Stroke(buf, w, h, cx - 3 * f, floorRow - 30 - breath, cx + 7 * f, floorRow - 50 - breath, 12, ink);
                Stroke(buf, w, h, cx + 1 * f, floorRow - 45, cx + 17 * f, floorRow - 43, 5, dim);
                Stroke(buf, w, h, cx + 17 * f, floorRow - 43, cx + 24 * f, floorRow - 48, 4, warm);
                Stroke(buf, w, h, cx - 3 * f, floorRow - 43, cx - 15 * f, floorRow - 35, 5, dim);
                headX = cx + 8 * f; headY = floorRow - 58 - breath;
            }
            else if (pose == WalkFigurePose.RepairServer)
            {
                // One knee down, one boot planted; torso and arm reach into the rack's lower service bay.
                Stroke(buf, w, h, cx - 10 * f, floorRow - 2, cx - 10 * f, floorRow - 17, 6, dim);
                Stroke(buf, w, h, cx - 10 * f, floorRow - 17, cx + 2 * f, floorRow - 20, 6, ink);
                Stroke(buf, w, h, cx + 9 * f, floorRow - 2, cx + 5 * f, floorRow - 22, 6, ink);
                Stroke(buf, w, h, cx + 5 * f, floorRow - 22, cx - 3 * f, floorRow - 27, 5, dim);
                Stroke(buf, w, h, cx - 4 * f, floorRow - 24 - breath, cx - 12 * f, floorRow - 45 - breath, 12, ink);
                Stroke(buf, w, h, cx - 7 * f, floorRow - 39, cx - 23 * f, floorRow - 39, 5, dim);
                Stroke(buf, w, h, cx - 23 * f, floorRow - 39, cx - 28 * f, floorRow - 34, 4, warm);
                Stroke(buf, w, h, cx - 2 * f, floorRow - 38, cx + 10 * f, floorRow - 31, 5, dim);
                headX = cx - 12 * f; headY = floorRow - 52 - breath;
            }
            else
            {
                // Curled low beside the paper cartons: knees drawn inward, chin tucked, arms locked around the body.
                Stroke(buf, w, h, cx - 11, floorRow - 2, cx - 10, floorRow - 15, 6, dim);
                Stroke(buf, w, h, cx - 10, floorRow - 15, cx + 3, floorRow - 13, 6, ink);
                Stroke(buf, w, h, cx + 9, floorRow - 2, cx + 12, floorRow - 14, 6, dim);
                Stroke(buf, w, h, cx + 12, floorRow - 14, cx + 3, floorRow - 18, 6, ink);
                Stroke(buf, w, h, cx - 2, floorRow - 16 - breath, cx + 1, floorRow - 37 - breath, 12, ink);
                Stroke(buf, w, h, cx - 3, floorRow - 29, cx + 11, floorRow - 22, 5, dim);
                Stroke(buf, w, h, cx + 11, floorRow - 22, cx + 6, floorRow - 34, 4, warm);
                Stroke(buf, w, h, cx + 1, floorRow - 34, cx - 10, floorRow - 24, 5, dim);
                headX = cx - 4; headY = floorRow - 45 - breath;
            }

            // Each slow beat has a different readable intent while retaining the pose that belongs to this room.
            // LookBack turns the asymmetric head; Reach and Withdraw move one arm; Listen raises a hand to the ear.
            if (action == WalkFigureAction.LookBack)
                headX -= 5 * f;
            if (action == WalkFigureAction.Reach)
                Stroke(buf, w, h, cx + 2 * f, floorRow - 39, cx + 21 * f, floorRow - 43, 4, dim);
            else if (action == WalkFigureAction.Listen)
                Stroke(buf, w, h, cx - 2 * f, floorRow - 38, cx + 7 * f, floorRow - 52, 4, dim);
            else if (action == WalkFigureAction.Withdraw)
                Stroke(buf, w, h, cx - 7 * f, floorRow - 36, cx + 9 * f, floorRow - 41, 5, dim);
            else if (action == WalkFigureAction.Freeze)
                Fill(buf, w, h, cx + 12 * f, floorRow - 56, 2, 2, warm);
            DrawHead(buf, w, h, headX, headY, ink, dim, machine, warm);
            // A small broken floor shadow, not a bright underline; keep the feet grounded without making a halo.
            Fill(buf, w, h, cx - 13, floorRow - 1, 10, 1, cold);
            Fill(buf, w, h, cx + 4, floorRow - 1, 8, 1, cold);
        }

        private static void DrawHead(Color32[] buf, int w, int h, int cx, int cy,
                                     Color32 body, Color32 dim, bool machine, Color32 warm)
        {
            Fill(buf, w, h, cx - 3, cy - 7, 7, 2, body);
            Fill(buf, w, h, cx - 5, cy - 5, 10, 8, body);
            Fill(buf, w, h, cx - 4, cy + 3, 8, 3, body);
            Fill(buf, w, h, cx - 4, cy + 2, 2, 2, dim); // a single asymmetrical ear/shadow notch
            if (machine)
                Fill(buf, w, h, cx - 3, cy - 1, 7, 2, warm);
            else
                Fill(buf, w, h, cx + 3, cy - 2, 1, 1, dim);
        }

        private static void Stroke(Color32[] buf, int w, int h, int x0, int y0, int x1, int y1,
                                   int thickness, Color32 color)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Fill(buf, w, h, x0 - thickness / 2, y0 - thickness / 2, thickness, thickness, color);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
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
