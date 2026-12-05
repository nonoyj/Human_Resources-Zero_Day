// HR//0D -- player-facing names for the six existing reason choices.
// Assembly: HRZeroDay.Core (pure C#; no UnityEngine)
// These names clarify the current categories only; they do not add or score categories.
namespace HRZeroDay.Core.Data
{
    public static class EvidenceReasonCopy
    {
        public static string Label(EvidenceCategory category)
        {
            switch (category)
            {
                case EvidenceCategory.SyntheticMedia: return "SYNTH MEDIA";
                case EvidenceCategory.DocInconsistency: return "DOC MISMATCH";
                case EvidenceCategory.Impersonation: return "IMPERSONATION";
                case EvidenceCategory.Coercion: return "COERCION";
                case EvidenceCategory.SocialEngineering: return "SOCIAL ENG.";
                case EvidenceCategory.Insufficient: return "INSUFFICIENT";
                default: return "UNKNOWN REASON";
            }
        }
    }
}
