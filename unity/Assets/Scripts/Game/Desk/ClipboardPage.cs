// HR//0D -- the v133 hand-held application/ID clipboard, composed as a transparent diegetic object.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    public static class ClipboardPage
    {
        private static readonly Dictionary<string, Texture2D> Portraits = new Dictionary<string, Texture2D>();
        private static Color32[] SwingScratch;

        public static int Draw(Color32[] pixels, int w, int h, IDictionary<string, Color32> palette,
                              IGlyphSource glyphs, ApplicantViewData applicant, string observation)
        {
            return Draw(pixels, w, h, palette, glyphs, applicant, observation, 0f, 0,
                        new List<HudObject>());
        }

        public static int Draw(Color32[] pixels, int w, int h, IDictionary<string, Color32> palette,
                              IGlyphSource glyphs, ApplicantViewData applicant, string observation, bool lowered)
        {
            return Draw(pixels, w, h, palette, glyphs, applicant, observation, lowered ? 1f : 0f, 0,
                        new List<HudObject>());
        }

        public static int Draw(Color32[] pixels, int w, int h, IDictionary<string, Color32> palette,
                              IGlyphSource glyphs, ApplicantViewData applicant, string observation,
                              float lowerProgress, int selectedRegion)
        {
            return Draw(pixels, w, h, palette, glyphs, applicant, observation, lowerProgress, selectedRegion,
                        new List<HudObject>());
        }

        public static int Draw(Color32[] pixels, int w, int h, IDictionary<string, Color32> palette,
                              IGlyphSource glyphs, ApplicantViewData applicant, string observation,
                              float lowerProgress, int selectedRegion, IList<HudObject> controls)
        {
            if (pixels == null || w <= 0 || h <= 0 || palette == null || glyphs == null || applicant == null) return 0;
            Array.Clear(pixels, 0, pixels.Length); // everything outside the held object leaves the room visible

            int bx = HudRules.ClipboardBoardX, by = HudRules.ClipboardBoardY;
            int bw = HudRules.ClipboardBoardW, bh = HudRules.ClipboardBoardH;
            var wood0 = Colour(palette, "wood_0");
            var wood1 = Colour(palette, "wood_1");
            var wood2 = Colour(palette, "wood_2");
            var wood4 = Colour(palette, "wood_4");
            var paper = Colour(palette, "paper");
            var paper0 = Colour(palette, "paper_0");
            var paper2 = Colour(palette, "paper_2");
            var ink = Colour(palette, "ink");
            var steel0 = Colour(palette, "steel_0");
            var steel2 = Colour(palette, "steel_2");
            var steelHighlight = Colour(palette, "paper_3");
            var cyan = Colour(palette, "cyan_2");

            // A rigid, dark fibreboard back with a real edge, side grain, and a short cast/contact shadow.
            Fill(pixels, w, h, bx + 4, by + 4, bw, bh, Colour(palette, "void"));
            Fill(pixels, w, h, bx, by + 2, bw, bh - 4, wood1);
            Fill(pixels, w, h, bx + 2, by, bw - 4, bh, wood1);
            Fill(pixels, w, h, bx + 2, by + 2, bw - 4, bh - 4, wood2);
            Frame(pixels, w, h, bx + 3, by + 3, bw - 6, bh - 6, wood4);
            Fill(pixels, w, h, bx + bw - 6, by + 8, 2, bh - 16, wood0);

            // Portrait-format paper sits inset on the rigid backing; its ruled form and bottom control rail
            // read as a held clipboard rather than a full-screen modal sheet.
            const int px = 148, py = 29, pw = 184, ph = 214;
            Fill(pixels, w, h, px, py, pw, ph, paper2);
            Fill(pixels, w, h, px + 2, py + 2, pw - 4, ph - 4, paper);
            Frame(pixels, w, h, px, py, pw, ph, paper0);
            Fill(pixels, w, h, px + 10, py + 35, pw - 20, 1, Colour(palette, "line"));
            // A compact but unmistakable spring clamp: hinge, projecting jaw, raised centre pull tab, rivets.
            Fill(pixels, w, h, 206, 16, 68, 18, steel0);
            Fill(pixels, w, h, 210, 16, 60, 12, steel2);
            Fill(pixels, w, h, 214, 18, 52, 3, steelHighlight);
            Fill(pixels, w, h, 213, 27, 54, 5, steel0);
            Fill(pixels, w, h, 218, 27, 44, 2, steelHighlight);
            Fill(pixels, w, h, 229, 13, 22, 7, steelHighlight);
            Fill(pixels, w, h, 235, 11, 10, 5, steel2);
            Fill(pixels, w, h, 237, 13, 6, 3, steel0); // the pull-ring opening
            Fill(pixels, w, h, 214, 21, 3, 3, steelHighlight);
            Fill(pixels, w, h, 263, 21, 3, 3, steelHighlight);

            Text(pixels, w, h, glyphs, "APPLICATION / ID FILE", 160, 42, "ink");
            Text(pixels, w, h, glyphs, "PHOTO AND RECORD", 160, 53, "ink");

            // Existing nearest-neighbour portrait, inset as a photo clipped to paper (not a second screen).
            int photoX = HudRules.ClipboardPhotoX, photoY = HudRules.ClipboardPhotoY;
            int photoSize = HudRules.ClipboardPhotoSize;
            Fill(pixels, w, h, photoX - 3, photoY - 3, photoSize + 6, photoSize + 6, wood0);
            Fill(pixels, w, h, photoX - 1, photoY - 1, photoSize + 2, photoSize + 2, ink);
            var portrait = Portrait(applicant.SpriteKey);
            if (portrait != null && portrait.isReadable)
            {
                var src = portrait.GetPixels32();
                int sw = portrait.width, sh = portrait.height;
                for (int sy = 0; sy < photoSize; sy++)
                    for (int sx = 0; sx < photoSize; sx++)
                    {
                        int tx = photoX + sx, ty = photoY + (photoSize - 1 - sy);
                        if (tx < 0 || tx >= w || ty < 0 || ty >= h) continue;
                        Color32 c = src[(sy * sh / photoSize) * sw + sx * sw / photoSize];
                        if (c.a != 0) pixels[ty * w + tx] = c;
                    }
            }
            else Text(pixels, w, h, glyphs, "PHOTO", photoX + 24, photoY + 34, "ink");
            FrameRegion(pixels, w, h, selectedRegion, cyan);

            // Record facts flow beneath the portrait on the portrait-shaped sheet. Values wrap rather than
            // being clipped; every printed value comes from the applicant record, never an inferred verdict.
            var rows = new List<string>();
            AddWrapped(rows, "NAME " + Safe(applicant.FullName), 24);
            AddWrapped(rows, "ID " + Safe(applicant.IdNumber), 24);
            AddWrapped(rows, "AGE " + applicant.Age + " / " + Safe(applicant.Role), 24);
            AddWrapped(rows, "SCHOOL " + Safe(applicant.University) + " " + applicant.GraduationYear, 24);
            AddWrapped(rows, "WORK " + Safe(applicant.Employer), 24);
            AddWrapped(rows, "START " + applicant.EmploymentStartYear + " EXP " + applicant.YearsExperience, 24);
            AddWrapped(rows, "REF " + Safe(applicant.Referral), 24);
            int rowY = 128;
            for (int i = 0; i < rows.Count && i < 9; i++, rowY += 8)
                Text(pixels, w, h, glyphs, rows[i], 160, rowY, "ink");

            Fill(pixels, w, h, 158, 201, 174, 1, Colour(palette, "line"));
            Text(pixels, w, h, glyphs, "FACE NOTE", 160, 203, "ink");
            Text(pixels, w, h, glyphs,
                 string.IsNullOrEmpty(observation) ? "SELECT A FACE REGION." : Fit(observation, 24),
                 160, 211, "ink");
            Text(pixels, w, h, glyphs, "TAP A PHOTO REGION.", 160, 220, "ink");

            // The only visible buttons are the page's own lower and close controls. Paint them with the same
            // shared object painter as every other control, then swing the whole clipboard and its controls as
            // one object. Input hitboxes remain stable at the raised pose while the player is holding a control.
            if (controls != null)
                for (int i = 0; i < controls.Count; i++)
                    if (controls[i] != null &&
                        (controls[i].Id == HudId.ClipboardLower || controls[i].Id == HudId.ClipboardClose))
                        ObjectPlate.Draw(pixels, w, h, controls[i], palette, glyphs,
                                         false, controls[i].State == HudState.Armed);

            Swing(pixels, w, h, lowerProgress);
            return 1;
        }

        /// <summary>Returns one of four portrait quadrants, or -1 outside the portrait.</summary>
        public static int RegionAt(int x, int yTopDown)
        {
            int px = HudRules.ClipboardPhotoX, py = HudRules.ClipboardPhotoY;
            int size = HudRules.ClipboardPhotoSize;
            if (x < px || x >= px + size || yTopDown < py || yTopDown >= py + size) return -1;
            bool right = x >= px + size / 2, lower = yTopDown >= py + size / 2;
            return (lower ? 2 : 0) + (right ? 1 : 0);
        }

        private static void Swing(Color32[] pixels, int w, int h, float progress)
        {
            float t = Mathf.Clamp01(progress);
            float eased = t * t * (3f - 2f * t);
            float angle = 34f * eased;
            float radians = angle * (float)Math.PI / 180f;
            float cs = (float)Math.Cos(radians), sn = (float)Math.Sin(radians);
            // Wrist pivot at the board's lower-left corner. It follows a short downward arc as the rigid board
            // rotates clockwise; this is intentionally not a vertical slide. The applicant remains behind it.
            float pivotX = HudRules.ClipboardBoardX + 6f;
            float pivotY = HudRules.ClipboardBoardY + HudRules.ClipboardBoardH - 6f;
            float moveY = 34f * eased + 18f * (float)Math.Sin(Math.PI * eased);
            float moveX = 5f * (float)Math.Sin(Math.PI * eased);
            if (SwingScratch == null || SwingScratch.Length != pixels.Length) SwingScratch = new Color32[pixels.Length];
            Array.Copy(pixels, SwingScratch, pixels.Length);
            Array.Clear(pixels, 0, pixels.Length);
            // Inverse-map destination pixel centres. Forward-scattering source pixels creates holes at the
            // raised pose (and can make a mostly-transparent object), especially at half-pixel coordinates.
            for (int ty = 0; ty < h; ty++)
                for (int tx = 0; tx < w; tx++)
                {
                    float outX = tx + 0.5f - pivotX - moveX;
                    float outY = ty + 0.5f - pivotY - moveY;
                    float srcXf = pivotX + outX * cs + outY * sn;
                    float srcYf = pivotY - outX * sn + outY * cs;
                    int sx = (int)Math.Floor(srcXf), sy = (int)Math.Floor(srcYf);
                    if (sx < 0 || sx >= w || sy < 0 || sy >= h) continue;
                    Color32 c = SwingScratch[sy * w + sx];
                    if (c.a != 0) pixels[ty * w + tx] = c;
                }
        }

        private static void AddWrapped(List<string> rows, string text, int columns)
        {
            text = Safe(text);
            var words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string line = string.Empty;
            for (int i = 0; i < words.Length; i++)
            {
                string candidate = line.Length == 0 ? words[i] : line + " " + words[i];
                if (candidate.Length <= columns) line = candidate;
                else
                {
                    if (line.Length > 0) rows.Add(line);
                    line = words[i].Length <= columns ? words[i] : words[i].Substring(0, columns - 1) + "~";
                }
            }
            if (line.Length > 0) rows.Add(line);
        }

        private static void FrameRegion(Color32[] b, int w, int h, int region, Color32 c)
        {
            if (region < 0 || region > 3) region = 0;
            int half = HudRules.ClipboardPhotoSize / 2;
            int x = HudRules.ClipboardPhotoX + (region % 2) * half;
            int y = HudRules.ClipboardPhotoY + (region / 2) * half;
            Frame(b, w, h, x, y, half, half, c);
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
