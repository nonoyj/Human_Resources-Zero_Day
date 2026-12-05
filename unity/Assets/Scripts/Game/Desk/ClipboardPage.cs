// HR//0D -- the v132 application/ID clipboard, painted in the game's one-pixel raster style.
using System.Collections.Generic;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    public static class ClipboardPage
    {
        private static readonly Dictionary<string, Texture2D> Portraits = new Dictionary<string, Texture2D>();
        private static Color32[] LowerScratch;

        public static int Draw(Color32[] pixels, int w, int h, IDictionary<string, Color32> palette,
                              IGlyphSource glyphs, ApplicantViewData applicant, string observation)
        {
            return Draw(pixels, w, h, palette, glyphs, applicant, observation, 0f, 0);
        }

        public static int Draw(Color32[] pixels, int w, int h, IDictionary<string, Color32> palette,
                              IGlyphSource glyphs, ApplicantViewData applicant, string observation, bool lowered)
        {
            return Draw(pixels, w, h, palette, glyphs, applicant, observation, lowered ? 1f : 0f, 0);
        }

        public static int Draw(Color32[] pixels, int w, int h, IDictionary<string, Color32> palette,
                              IGlyphSource glyphs, ApplicantViewData applicant, string observation, float lowerProgress,
                              int selectedRegion)
        {
            if (pixels == null || w <= 0 || h <= 0 || palette == null || glyphs == null || applicant == null) return 0;
            var paper = Colour(palette, "paper");
            var panel = Colour(palette, "panel");
            var ink = Colour(palette, "ink");
            var line = Colour(palette, "line");
            Fill(pixels, w, h, 0, 0, w, h, panel);
            Fill(pixels, w, h, 10, 10, w - 20, h - 20, paper);
            Frame(pixels, w, h, 10, 10, w - 20, h - 20, ink);
            Fill(pixels, w, h, 18, 18, w - 36, 1, line);
            Text(pixels, w, h, glyphs, "APPLICATION AND ID RECORD", 24, 25, "ink");
            Text(pixels, w, h, glyphs, "PERSON / ISSUED IDENTIFICATION", 24, 43, "ink");

            // Existing 96x96 nearest-neighbour crop, from this applicant's stored deterministic appearance key.
            Fill(pixels, w, h, 22, 58, 100, 100, line);
            Fill(pixels, w, h, 24, 60, 96, 96, ink);
            var portrait = Portrait(applicant.SpriteKey);
            if (portrait != null && portrait.isReadable)
            {
                var src = portrait.GetPixels32();
                int sw = portrait.width, sh = portrait.height;
                int dx = 24, dy = 60, dw = 96, dh = 96;
                for (int sy = 0; sy < dh; sy++)
                    for (int sx = 0; sx < dw; sx++)
                    {
                        int px = dx + sx, py = dy + (dh - 1 - sy); // source bottom-up -> page top-down
                        if (px < 0 || px >= w || py < 0 || py >= h) continue;
                        Color32 c = src[sy * sw + sx];
                        if (c.a != 0) pixels[py * w + px] = c;
                    }
            }
            else
            {
                Text(pixels, w, h, glyphs, "PHOTO", 57, 103, "ink");
            }
            FrameRegion(pixels, w, h, selectedRegion, line);
            Text(pixels, w, h, glyphs, "TAP PHOTO REGION", 29, 163, "ink");
            Text(pixels, w, h, glyphs, "ENTER INSPECTS", 31, 173, "ink");
            Text(pixels, w, h, glyphs, "SPACE: HOLD TO LOWER", 24, 183, "ink");
            Text(pixels, w, h, glyphs, "ARROWS SELECT REGION", 24, 193, "ink");

            int x = 154, y = 60, pitch = 12;
            var rows = new List<string>
            {
                "NAME  " + Safe(applicant.FullName),
                "ID NO " + Safe(applicant.IdNumber),
                "AGE   " + applicant.Age,
                "ROLE  " + Safe(applicant.Role),
                "SCHOOL " + Safe(applicant.University),
                "GRAD  " + applicant.GraduationYear,
                "EMPLOYER " + Safe(applicant.Employer),
                "START " + applicant.EmploymentStartYear,
                "EXP   " + applicant.YearsExperience + " YEARS",
                "REF   " + Safe(applicant.Referral)
            };
            for (int i = 0; i < rows.Count; i++)
                Text(pixels, w, h, glyphs, Fit(rows[i], 43), x, y + i * pitch, "ink");

            Fill(pixels, w, h, 154, 190, w - 178, 1, line);
            string feedback = string.IsNullOrEmpty(observation) ? "TAP A PHOTO REGION TO INSPECT." : observation;
            Text(pixels, w, h, glyphs, Fit(feedback, 43), 154, 199, "ink");
            Text(pixels, w, h, glyphs, "HOLD TO LOWER", 24, 221, "ink");
            Text(pixels, w, h, glyphs, "NO VERDICT OR PROOF", 256, 221, "ink");
            lowerProgress = (float)System.Math.Max(0.0, System.Math.Min(1.0, lowerProgress));
            int shift = (int)System.Math.Round(120.0 * lowerProgress * lowerProgress * (3.0 - 2.0 * lowerProgress));
            if (shift > 0)
            {
                // Move the paper down, not the scene: the transparent upper strip reveals the applicant's face
                // behind it. Smoothstep eases both the press-down and release-raise; the fixed LOWER plate is
                // composed afterwards by the HUD object painter and remains under the thumb.
                if (LowerScratch == null || LowerScratch.Length != pixels.Length) LowerScratch = new Color32[pixels.Length];
                System.Array.Copy(pixels, LowerScratch, pixels.Length);
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 0);
                for (int sy = 0; sy < h - shift; sy++)
                    System.Array.Copy(LowerScratch, sy * w, pixels, (sy + shift) * w, w);
            }
            return 1;
        }

        /// <summary>Returns the photo quadrant at a clipboard-page canvas point, or -1 outside the crop.</summary>
        public static int RegionAt(int x, int yTopDown)
        {
            if (x < 24 || x >= 120 || yTopDown < 60 || yTopDown >= 156) return -1;
            bool right = x >= 72, lower = yTopDown >= 108;
            return (lower ? 2 : 0) + (right ? 1 : 0);
        }

        private static void FrameRegion(Color32[] b, int w, int h, int region, Color32 c)
        {
            if (region < 0 || region > 3) region = 0;
            int x = 24 + (region % 2) * 48;
            int y = 60 + (region / 2) * 48;
            Frame(b, w, h, x, y, 48, 48, c);
        }

        private static Texture2D Portrait(string spriteKey)
        {
            if (string.IsNullOrEmpty(spriteKey)) return null;
            Texture2D cached;
            if (Portraits.TryGetValue(spriteKey, out cached)) return cached;
            string resource = "Art/Kit/portraits/portrait_" + spriteKey + "_96x96";
            cached = Resources.Load<Texture2D>(resource);
            Portraits[spriteKey] = cached;
            return cached;
        }

        private static string Safe(string s) { return string.IsNullOrEmpty(s) ? "-" : s.ToUpperInvariant(); }
        private static string Fit(string s, int columns)
        {
            s = Safe(s);
            return s.Length <= columns ? s : s.Substring(0, columns - 1) + "~";
        }
        private static Color32 Colour(IDictionary<string, Color32> palette, string key)
        {
            Color32 c;
            return palette.TryGetValue(key, out c) ? c : new Color32(255, 0, 255, 255);
        }
        private static void Fill(Color32[] b, int w, int h, int x, int y, int rw, int rh, Color32 c)
        {
            for (int yy = y; yy < y + rh; yy++) for (int xx = x; xx < x + rw; xx++)
                if (xx >= 0 && xx < w && yy >= 0 && yy < h) b[yy * w + xx] = c;
        }
        private static void Frame(Color32[] b, int w, int h, int x, int y, int rw, int rh, Color32 c)
        {
            Fill(b, w, h, x, y, rw, 1, c); Fill(b, w, h, x, y + rh - 1, rw, 1, c);
            Fill(b, w, h, x, y, 1, rh, c); Fill(b, w, h, x + rw - 1, y, 1, rh, c);
        }
        private static void Text(Color32[] b, int w, int h, IGlyphSource glyphs, string value, int x, int y, string colour)
        {
            var rows = new List<MonitorScreenRaster.RasterRow>
            {
                new MonitorScreenRaster.RasterRow { text = value, x = x, top = y, colour = colour }
            };
            MonitorScreenRaster.RenderRows(b, w, h, rows, glyphs, MonitorScreenRaster.RasterClip.Full(w, h));
        }
    }
}
