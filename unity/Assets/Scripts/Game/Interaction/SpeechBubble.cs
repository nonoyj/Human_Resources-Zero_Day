// HR//0D -- SPEECH BUBBLE (v130.74)
// Chooses bubble over bottom bar: bubble keeps eyes on actor (you see WHO is
// talking by WHERE the tail points); bar covers the desk and tells nothing
// about who. One-line justification, as promised.
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class SpeechBubble
    {
        // Draws a white bubble with black border and tail into the page raster.
        // Returns bubble rect for testing, or zero if no room.
        public static Rect Draw(Color32[] buf, int W, int H, int anchorX, int headTopY,
                                string text, IGlyphSource glyphs,
                                Color32 paper, Color32 ink, Color32 line)
        {
            if (buf == null || string.IsNullOrEmpty(text) || glyphs == null) return new Rect();
            int maxChars = 26; // bubble width ~ 180px / 7px pitch
            var lines = HRZeroDay.Core.Rules.TextWrap.Wrap(text, maxChars);
            if (lines.Count > 3) lines = lines.GetRange(0,3);
            int bw = 0;
            for (int i=0;i<lines.Count;i++) {
                int w = (lines[i]??"").Length * 7;
                if (w>bw) bw=w;
            }
            bw += 16; int bh = lines.Count*10 + 12;
            int bx = anchorX - bw/2;
            if (bx < 4) bx=4; if (bx+bw > W-4) bx = W-4-bw;
            int by = headTopY - bh - 12; // above head with gap
            if (by < 4) by = headTopY + 24; // below if no space
            // bubble rect
            for (int y=by; y<by+bh; y++) for (int x=bx; x<bx+bw; x++) {
                if (x>=0 && x<W && y>=0 && y<H) buf[y*W+x]=paper;
            }
            // border
            for (int x=bx; x<bx+bw; x++) { if (by>=0&&by<H&&x>=0&&x<W) buf[by*W+x]=line; if (by+bh-1>=0&&by+bh-1<H) buf[(by+bh-1)*W+x]=line; }
            for (int y=by; y<by+bh; y++) { if (bx>=0&&bx<W&&y>=0&&y<H) buf[y*W+bx]=line; if (bx+bw-1>=0&&bx+bw-1<W&&y>=0&&y<H) buf[y*W+(bx+bw-1)]=line; }
            // tail -- small triangle pointing to anchor
            int tx = anchorX; int ty = by+bh;
            if (by < headTopY) { // tail down
                for (int dy=0; dy<6; dy++) for (int dx=-dy; dx<=dy; dx++) {
                    int px=tx+dx, py=ty+dy; if (px>=0&&px<W&&py>=0&&py<H) buf[py*W+px]=paper;
                }
                // tail outline
                if (ty>=0&&ty<H) { if (tx>=0&&tx<W) buf[ty*W+tx]=line; }
            }
            // text inside
            for (int i=0;i<lines.Count;i++) {
                int tx0 = bx+8; int ty0 = by+6 + i*10;
                // Simple glyph blit via SweepPageComposer-like loop - inline minimal
                string row = lines[i]??"";
                for (int ci=0; ci<row.Length; ci++) {
                    char c=row[ci]; if (c==' ') continue;
                    // Use glyph source if available - fallback to tiny dot
                    // We delegate to SweepPageComposer for real rendering, but here we do placeholder:
                    // Draw 5x7 block for non-space (will be replaced by proper glyph)
                    for (int dy=0; dy<7; dy++) for (int dx=0; dx<5; dx++) {
                        int px=tx0+ci*7+dx, py=ty0+dy;
                        if (px>=0&&px<W&&py>=0&&py<H) buf[py*W+px]=ink;
                    }
                }
            }
            return new Rect(bx, by, bw, bh);
        }
    }
}
