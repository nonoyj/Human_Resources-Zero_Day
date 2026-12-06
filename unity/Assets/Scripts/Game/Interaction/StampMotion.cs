// HR//0D -- deterministic sampled motion for the office stamp.
// Kept separate from MonoBehaviour so the actual game profile can be exercised by the headless CoreTests gate.
using System;

namespace HRZeroDay.Game.Interaction
{
    /// <summary>One short drop, one restrained impact, then a settle. No loop and no frame-time dependency.</summary>
    public static class StampMotion
    {
        public const float LiftUnits = 0.125f;    // 2 canvas px at 16 PPU: the 56x20 imprint stays inside its 74x24 hit rect
        public const float ReboundUnits = 0.0625f; // 1 canvas px at 16 PPU: a tactile after-beat, not a bounce loop

        public static void Sample(float normalizedTime, out float lift, out float scaleX, out float scaleY)
        {
            float t = (float)Math.Max(0.0, Math.Min(1.0, normalizedTime));
            float impact = 0f;
            if (t < 0.42f)
            {
                float p = t / 0.42f;
                float ease = 1f - (1f - p) * (1f - p);
                lift = LiftUnits * (1f - ease);
            }
            else if (t < 0.60f)
            {
                float p = (t - 0.42f) / 0.18f;
                impact = 1f - (float)Math.Abs(2f * p - 1f);
                lift = 0f;
            }
            else
            {
                float p = (t - 0.60f) / 0.40f;
                float ease = 1f - (1f - p) * (1f - p);
                lift = ReboundUnits * (1f - ease);
            }
            scaleX = 1f + 0.06f * impact;
            scaleY = 1f - 0.14f * impact;
        }
    }
}
