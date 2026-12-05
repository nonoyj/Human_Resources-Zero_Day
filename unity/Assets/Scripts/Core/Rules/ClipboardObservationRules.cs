// HR//0D -- authored, localized clipboard observations (v132).
// Pure C#: this is not a biometric matcher, an identity verdict, evidence, or a decision rule.

namespace HRZeroDay.Core.Rules
{
    public static class ClipboardObservationRules
    {
        /// <summary>
        /// A short note about a visible facial feature in the selected portrait quadrant. It intentionally has
        /// no sprite/person/truth input: inspecting the face cannot reveal whether the ID portrait is the clone,
        /// expose a generated tell, or imply a match. Each note names anatomy, not lighting or image quality.
        /// </summary>
        public static string Observation(int region)
        {
            switch (region)
            {
                case 0: return "BROW: SHORT DARK ARCH.";
                case 1: return "EYE: NARROW DARK EYE.";
                case 2: return "NOSE: STRAIGHT BRIDGE.";
                case 3: return "MOUTH: THIN CLOSED LINE.";
                default: return string.Empty;
            }
        }

        /// <summary>Intentional side-effect contract: inspection is free and never produces evidence.</summary>
        public static bool CostsTime { get { return false; } }
        public static bool IsProof { get { return false; } }
        public static bool ChangesDecision { get { return false; } }
    }
}
