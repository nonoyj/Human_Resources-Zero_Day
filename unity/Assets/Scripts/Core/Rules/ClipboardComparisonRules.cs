// HR//0D -- an authored, player-requested ID-photo comparison (v131).
// Pure C#: this is not a biometric matcher, an evidence tool, or a decision rule.
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    public enum ClipboardComparison
    {
        Unchecked,
        Matches,
        Differs
    }

    public static class ClipboardComparisonRules
    {
        /// <summary>
        /// The shipped cloned-a portrait is deliberately a different person (art/kit/README.md).
        /// All other document crops are made from the same authored character as the live sprite.
        /// The returned fact only powers the free confirmation; it is never evidence or proof.
        /// </summary>
        public static ClipboardComparison Compare(ApplicantRecord applicant)
        {
            if (applicant == null) return ClipboardComparison.Unchecked;
            return Appearances.IdPortraitDiffersFromLive(Appearances.KeyFor(applicant))
                ? ClipboardComparison.Differs
                : ClipboardComparison.Matches;
        }

        public static string Feedback(ClipboardComparison result)
        {
            switch (result)
            {
                case ClipboardComparison.Differs: return "ID PHOTO SHOWS A DIFFERENT PERSON.";
                case ClipboardComparison.Matches: return "ID PHOTO MATCHES THIS APPLICANT.";
                default: return "TAP THE PHOTO TO COMPARE.";
            }
        }

        /// <summary>Intentional side-effect contract: this action is always free and never produces evidence.</summary>
        public static bool CostsTime { get { return false; } }
        public static bool IsProof { get { return false; } }
    }
}
