// HR//0D -- LEGACY palette-zone helper retained for historical offline comparisons only.
// The live game no longer calls this file: fixed-source linear RGB lighting lives in SweepLighting.cs.
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    public enum SweepLightZone { Ultraviolet, SicklyFluorescent }

    /// <summary>Old room-zone lookup and palette remap. Not used by the live room or walker render path.</summary>
    public static class SweepAtmosphere
    {
        // A fixed architectural boundary, measured in the 960 px room, not in screen coordinates.
        // The short ordered-dither transition prevents a hard colour seam while remaining palette-stepped.
        public const int ZoneBoundary = 480;
        public const int TransitionHalfWidth = 32;

        private static readonly int[,] Bayer4 = new int[4, 4]
        {
            { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 }
        };

        public static SweepLightZone ZoneAt(int worldX)
        {
            return worldX < ZoneBoundary ? SweepLightZone.Ultraviolet : SweepLightZone.SicklyFluorescent;
        }

        /// <summary>Palette-only architectural recolour. Returns the source unchanged for non-architecture.</summary>
        public static int GradeArchitecture(int packedRgb, int worldX, int pixelY,
                                            IDictionary<string, int> palette)
        {
            if (palette == null) return packedRgb;
            int index = -1;
            for (int i = 0; i < 4; i++)
            {
                int c;
                if ((palette.TryGetValue("wall_" + i, out c) && c == packedRgb) ||
                    (palette.TryGetValue("steel_" + i, out c) && c == packedRgb))
                { index = i; break; }
            }
            if (index < 0) return packedRgb;

            int uv, mold;
            if (!palette.TryGetValue("ultraviolet_" + index, out uv) ||
                !palette.TryGetValue("mold_" + index, out mold)) return packedRgb;

            int leftEdge = ZoneBoundary - TransitionHalfWidth;
            int rightEdge = ZoneBoundary + TransitionHalfWidth;
            if (worldX <= leftEdge) return uv;
            if (worldX >= rightEdge) return mold;

            // Ordered, fixed Bayer selection across the built room. The boundary is world-anchored, so
            // camera motion cannot make a lighting patch follow the character or swim across the art.
            int threshold = Bayer4[pixelY & 3, worldX & 3];
            int progress16 = (worldX - leftEdge) * 16 / (rightEdge - leftEdge);
            return progress16 > threshold ? mold : uv;
        }

        public static string RampPrefixAt(int worldX)
        {
            return ZoneAt(worldX) == SweepLightZone.Ultraviolet ? "ultraviolet" : "mold";
        }

    }
}
