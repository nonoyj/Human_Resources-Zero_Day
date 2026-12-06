// HR//0D -- deterministic sampled swing/press motion for a handled office stamp.
// Kept separate from MonoBehaviour so the actual profile can be checked by headless CoreTests.
using System;

namespace HRZeroDay.Game.Interaction
{
    /// <summary>One anticipatory lift, one arcing swing, one compressed contact, then a quiet settle.</summary>
    public static class StampMotion
    {
        public const float LiftUnits = 0.125f;     // legacy 2 canvas px; kept for serialized/profile compatibility
        public const float ReboundUnits = 0.0625f; // legacy 1 canvas px
        public const float FaceTravelPx = 34f;
        public const float SideTravelPx = 14f;
        public const float SwingDegrees = 42f;

        /// <summary>
        /// Returns the moving stamp's die-face offset from its final target, in canvas pixels, and its pose.
        /// sideSign is +1 for APPROVE and -1 for REJECT so the two tools swing inward from their outer sides.
        /// </summary>
        public static void SampleSwing(float normalizedTime, float sideSign,
            out float offsetX, out float offsetY, out float angleDegrees,
            out float scaleX, out float scaleY)
        {
            float t = (float)Math.Max(0.0, Math.Min(1.0, normalizedTime));
            float sign = sideSign < 0f ? -1f : 1f;
            scaleX = 1f;
            scaleY = 1f;
            if (t < 0.12f)
            {
                // Anticipation: lift and lean a little farther away before the committed stroke.
                float p = Smooth(t / 0.12f);
                offsetX = -sign * (SideTravelPx + 2f * p);
                offsetY = FaceTravelPx + 3f * p;
                angleDegrees = -sign * (SwingDegrees + 5f * p);
                return;
            }
            if (t < 0.70f)
            {
                // Gravity-like acceleration into the target along a short arc, with the die rotating flat.
                float p = (t - 0.12f) / 0.58f;
                float ease = p * p * (3f - 2f * p);
                offsetX = -sign * (SideTravelPx + 2f) * (1f - ease);
                offsetY = FaceTravelPx * (1f - ease);
                angleDegrees = -sign * SwingDegrees * (1f - ease);
                return;
            }
            if (t < 0.82f)
            {
                float p = (t - 0.70f) / 0.12f;
                float impact = 1f - (float)Math.Abs(2f * p - 1f);
                offsetX = 0f;
                offsetY = 0f;
                angleDegrees = 0f;
                scaleX = 1f + 0.04f * impact;
                scaleY = 1f - 0.12f * impact;
                return;
            }
            // A single small lift and handle follow-through; no bounce loop and no lasting drift.
            float settle = Smooth((t - 0.82f) / 0.18f);
            offsetX = 0f;
            offsetY = 1.5f * (1f - settle);
            angleDegrees = sign * 2.5f * (1f - settle);
        }

        // Previous public drop profile retained for compatibility; the production animator calls SampleSwing.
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

        private static float Smooth(float t)
        {
            float p = (float)Math.Max(0.0, Math.Min(1.0, t));
            return p * p * (3f - 2f * p);
        }
    }
}
