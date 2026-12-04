// HR//0D -- in-world Discover/Look cue for the walk's real action anchors.
// The cues are painted into the room raster, not the UI: a quiet glint marks each visible target and a
// short verb bubble appears only when the rules say that target is currently in reach.
using UnityEngine;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Interaction
{
    public static class SweepTargetCuePainter
    {
        public static int Draw(Color32[] pixels, int w, int h, WalkFloor floor,
                               int cameraX, int cameraY, WalkAnchor inReach,
                               IGlyphSource glyphs, Color32 quiet, Color32 active,
                               Color32 bubble, Color32 ink, Color32 line)
        {
            if (pixels == null || floor == null || floor.Anchors == null) return 0;
            int feet = WalkState.FloorRow - cameraY;
            int count = 0;
            for (int i = 0; i < floor.Anchors.Count; i++)
            {
                WalkAnchor anchor = floor.Anchors[i];
                if (anchor == null) continue;
                int sx = anchor.X - cameraX;
                if (sx < 2 || sx >= w - 2) continue;
                int targetY = TargetY(anchor.Kind, feet);
                if (targetY < 2 || targetY >= h - 2) continue;
                bool selected = object.ReferenceEquals(anchor, inReach);
                Color32 cue = selected ? active : quiet;
                Set(pixels, w, h, sx, targetY - 5, cue);
                Set(pixels, w, h, sx - 1, targetY - 4, cue);
                Set(pixels, w, h, sx, targetY - 4, cue);
                Set(pixels, w, h, sx + 1, targetY - 4, cue);
                Set(pixels, w, h, sx, targetY - 3, cue);
                count++;
            }
            if (inReach != null && glyphs != null)
            {
                int sx = inReach.X - cameraX;
                string text = Prompt(inReach);
                if (!string.IsNullOrEmpty(text))
                {
                    // Keep the bubble below the page caption band and above the target's contact area.
                    int headTop = TargetY(inReach.Kind, feet) - 8;
                    if (headTop < 96) headTop = 96;
                    SpeechBubble.Draw(pixels, w, h, sx, headTop, text, glyphs, bubble, ink, line);
                }
            }
            return count;
        }

        private static int TargetY(WalkAnchorKind kind, int feet)
        {
            switch (kind)
            {
                case WalkAnchorKind.Desk: return feet - 56;       // side-view work surface
                case WalkAnchorKind.Person: return feet - 70;     // head/shoulder area
                case WalkAnchorKind.Stairs: return feet - 30;
                case WalkAnchorKind.Lift: return feet - 80;       // elevator doors/call plate
                default: return feet - 90;                        // room exit door
            }
        }

        private static string Prompt(WalkAnchor anchor)
        {
            switch (anchor.Kind)
            {
                case WalkAnchorKind.Desk: return "INSPECT DESK";
                case WalkAnchorKind.Person: return anchor.IsMachine ? "WATCH" : "TALK";
                case WalkAnchorKind.Lift: return "USE LIFT";
                case WalkAnchorKind.Stairs: return "GO DOWN";
                case WalkAnchorKind.Door: return "ENTER HALL";
                default: return null;
            }
        }

        private static void Set(Color32[] pixels, int w, int h, int x, int y, Color32 colour)
        {
            if (x >= 0 && x < w && y >= 0 && y < h) pixels[y * w + x] = colour;
        }
    }
}
