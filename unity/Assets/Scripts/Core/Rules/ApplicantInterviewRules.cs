// HR//0D -- A48 applicant-interview copy rules (v181).
// This surface accepts only values already printed on the applicant clipboard.
using System;

namespace HRZeroDay.Core.Rules
{
    public static class ApplicantInterviewRules
    {
        /// <summary>The first approved, neutral prompt needs the employer value printed on the clipboard front.</summary>
        public static bool HasExperienceTopic(string employer)
        {
            return !string.IsNullOrWhiteSpace(employer);
        }

        /// <summary>The whole starter exchange needs both rendered clipboard values to be usable.</summary>
        public static bool HasExperienceEntry(string employer, int yearsExperience)
        {
            return HasExperienceTopic(employer) && yearsExperience >= 0;
        }

        /// <summary>Ask only what the application lists; do not describe a claim as verified or contradictory.</summary>
        public static string ExperienceQuestion(string employer)
        {
            if (!HasExperienceTopic(employer)) return string.Empty;
            return "How much experience does your application list with " + employer.Trim() + "?";
        }

        /// <summary>A named, attributable restatement of visible fields; this is not an evidence or truth verdict.</summary>
        public static string ExperienceStatement(int yearsExperience, string employer)
        {
            if (!HasExperienceTopic(employer) || yearsExperience < 0) return string.Empty;
            return "It lists " + yearsExperience + " years with " + employer.Trim() + ".";
        }
    }
}
