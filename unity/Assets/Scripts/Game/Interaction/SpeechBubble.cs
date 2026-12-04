// HR//0D -- SPEECH BUBBLE (v130.74)
// Chooses a small contextual bubble over a permanent label: it keeps the cue beside the person or object
// it names, and only appears while the player is close enough to act.
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class SpeechBubble
    {
        // Draws a compact bubble into the page raster. Returns its rect, or zero if no room.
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
