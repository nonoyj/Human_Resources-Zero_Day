// HR//0D -- authored, localized clipboard observations (v132).
// Pure C#: this is not a biometric matcher, an identity verdict, evidence, or a decision rule.
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    public static class ClipboardObservationRules
    {
        /// <summary>
        /// The player has asked for a small observation at the photo, not a comparison result. Keep the copy
        /// anchored to visible art and local to one region; never describe a match, mismatch, defect, or identity.
        /// Region zero is the portrait's upper hairline, the authored visual area used on this page.
        /// </summary>
        public static string Observation(string spriteKey, int region)
        {
            // This phrasing describes the visible crop itself. It deliberately does not say what the player
            // should conclude from it, and never exposes generated truth/tell flags. The regions are portrait
            // quadrants (upper-left, upper-right, lower-left, lower-right), not evidence targets.
            switch (region)
            {
                case 0:
                    return Appearances.IdPortraitDiffersFromLive(spriteKey)
                        ? "HAIRLINE: ROUNDED POINT ABOVE DARK HAIR."
                        : "HAIRLINE: DARK EDGE MEETS PHOTO BACKGROUND.";
                case 1: return "TEMPLE: HAIRLINE CURVES AT PHOTO EDGE.";
                case 2: return "CHEEK: LIGHT ACROSS THE LOWER LEFT.";
                default: return "JAW: SHADOW SOFTENS AT PHOTO'S LOWER EDGE.";
            }
        }

        /// <summary>Intentional side-effect contract: inspection is free and never produces evidence.</summary>
        public static bool CostsTime { get { return false; } }
        public static bool IsProof { get { return false; } }
        public static bool ChangesDecision { get { return false; } }
    }
}
