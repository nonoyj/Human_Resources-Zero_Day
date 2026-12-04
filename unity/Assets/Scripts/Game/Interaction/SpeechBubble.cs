// HR//0D -- SPEECH BUBBLE (v130.74)
// Chooses a small contextual bubble over a permanent label: it keeps the cue beside the person or object
// it names, and only appears while the player is close enough to act.
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class SpeechBubble
    {
        /// <summary>Draws an in-range verb as glowing, original-color glyphs with no backing plate.</summary>
        public static Rect DrawCueLabel(Color32[] buf, int W, int H, int anchorX, int topY,
                                        string text, IGlyphSource glyphs, Color32 color)
        {
            if (buf == null || string.IsNullOrEmpty(text) || glyphs == null) return new Rect();
            int pitch = glyphs.Pitch > 0 ? glyphs.Pitch : glyphs.CellW + 2;
            int textW = text.Length == 0 ? 0 : text.Length * pitch - (pitch - glyphs.CellW);
            if (textW <= 0 || textW > W - 8 || glyphs.CellH <= 0) return new Rect();
            int x0 = anchorX - textW / 2;
            if (x0 < 4) x0 = 4;
            if (x0 + textW > W - 4) x0 = W - 4 - textW;
            if (topY < 4) topY = 4;
            if (topY + glyphs.CellH > H - 4) topY = H - 4 - glyphs.CellH;

            // Soft per-glyph halo only. Empty spaces remain the room pixels; no rectangle or opaque plate is filled.
            for (int ci = 0; ci < text.Length; ci++)
                for (int gy = 0; gy < glyphs.CellH; gy++)
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                    {
                        if (!glyphs.InkAt(text[ci], gx, gy)) continue;
                        int px = x0 + ci * pitch + gx, py = topY + gy;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                if (dx == 0 && dy == 0) continue;
                                int hx = px + dx, hy = py + dy;
                                if (hx < 0 || hx >= W || hy < 0 || hy >= H) continue;
                                Blend(buf, hy * W + hx, color, 64);
                            }
                    }
            // Paint exact authored color last so the cue itself never shifts toward a generic background color.
            for (int ci = 0; ci < text.Length; ci++)
                for (int gy = 0; gy < glyphs.CellH; gy++)
                    for (int gx = 0; gx < glyphs.CellW; gx++)
                        if (glyphs.InkAt(text[ci], gx, gy))
                        {
                            int px = x0 + ci * pitch + gx, py = topY + gy;
                            if (px >= 0 && px < W && py >= 0 && py < H) buf[py * W + px] = color;
                        }
            return new Rect(x0, topY, textW, glyphs.CellH);
        }

        private static void Blend(Color32[] buf, int index, Color32 tint, int alpha)
        {
            Color32 under = buf[index];
            int inv = 255 - alpha;
            byte outA = under.a > alpha ? under.a : (byte)alpha;
            buf[index] = new Color32(
                (byte)((tint.r * alpha + under.r * inv) / 255),
                (byte)((tint.g * alpha + under.g * inv) / 255),
                (byte)((tint.b * alpha + under.b * inv) / 255), outA);
        }

        // Draws a compact dialogue bubble into the page raster. Returns its rect, or zero if no room.
        public static Rect Draw(Color32[] buf, int W, int H, int anchorX, int headTopY,
                                string text, IGlyphSource glyphs,
                                Color32 paper, Color32 ink, Color32 line)
        {
            if (buf == null || string.IsNullOrEmpty(text) || glyphs == null) return new Rect();
            int pitch = glyphs.Pitch > 0 ? glyphs.Pitch : glyphs.CellW + 2;
            int maxChars = 26;
            var lines = HRZeroDay.Core.Rules.TextWrap.Wrap(text, maxChars);
            if (lines.Count > 3) lines = lines.GetRange(0, 3);
            int textW = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                int chars = (lines[i] ?? string.Empty).Length;
                int width = chars == 0 ? 0 : chars * pitch - (pitch - glyphs.CellW);
                if (width > textW) textW = width;
            }
            int bw = textW + 16;
            int bh = lines.Count * (glyphs.CellH + 3) + 12;
            if (bw > W - 8 || bh > H - 8) return new Rect();
            int bx = anchorX - bw / 2;
            if (bx < 4) bx = 4;
            if (bx + bw > W - 4) bx = W - 4 - bw;
            int by = headTopY - bh - 12;
            if (by < 4) by = headTopY + 24;
            if (by + bh + 6 >= H) by = H - bh - 7;
            if (by < 4) return new Rect();

            for (int y = by; y < by + bh; y++)
                for (int x = bx; x < bx + bw; x++)
                    if (x >= 0 && x < W && y >= 0 && y < H) buf[y * W + x] = paper;
            for (int x = bx; x < bx + bw; x++)
            {
                if (by >= 0 && by < H && x >= 0 && x < W) buf[by * W + x] = line;
                if (by + bh - 1 >= 0 && by + bh - 1 < H && x >= 0 && x < W) buf[(by + bh - 1) * W + x] = line;
            }
            for (int y = by; y < by + bh; y++)
            {
                if (bx >= 0 && bx < W && y >= 0 && y < H) buf[y * W + bx] = line;
                if (bx + bw - 1 >= 0 && bx + bw - 1 < W && y >= 0 && y < H) buf[y * W + bx + bw - 1] = line;
            }

            // A tiny down-tail points to the actual target. All writes are clipped to the raster.
            int tx = anchorX;
            int ty = by + bh;
            for (int dy = 0; dy < 5; dy++)
                for (int dx = -dy; dx <= dy; dx++)
                {
                    int px = tx + dx, py = ty + dy;
                    if (px >= 0 && px < W && py >= 0 && py < H)
                        buf[py * W + px] = (Mathf.Abs(dx) == dy) ? line : paper;
                }

            for (int li = 0; li < lines.Count; li++)
            {
                string row = lines[li] ?? string.Empty;
                int penX = bx + 8;
                int top = by + 6 + li * (glyphs.CellH + 3);
                for (int ci = 0; ci < row.Length; ci++)
                {
                    for (int gy = 0; gy < glyphs.CellH; gy++)
                        for (int gx = 0; gx < glyphs.CellW; gx++)
                        {
                            int px = penX + gx, py = top + gy;
                            if (px >= bx + 1 && px < bx + bw - 1 && py >= by + 1 && py < by + bh - 1 &&
                                px >= 0 && px < W && py >= 0 && py < H && glyphs.InkAt(row[ci], gx, gy))
                                buf[py * W + px] = ink;
                        }
                    penX += pitch;
                }
            }
            return new Rect(bx, by, bw, bh);
        }
    }
}
