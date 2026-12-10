// HR//0D -- A09 between-interview side work. The clue is derived from visible applicant fields only.
using System;
using HRZeroDay.Core.Data;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    public sealed class SideWorkEvidence
    {
        public string Id;
        public string Text;
        public string Source;
    }

    public static class SideWorkRules
    {
        public const int MinutesPerDay = 480;
        public const int StepOutCostMinutes = 15;

        public static bool CanStepOut(bool forkOpen, bool alreadyUsed, int remainingMinutes)
        {
            return forkOpen && !alreadyUsed && remainingMinutes >= StepOutCostMinutes;
        }

        /// <summary>Build one source-backed clue from displayed record values, never archetype or truth flags.</summary>
        public static SideWorkEvidence EvidenceFromApplicant(ApplicantRecord applicant)
        {
            if (applicant == null) return null;
            var factual = applicant.RecomputeFactualTells();
            if (factual != null && factual.Count > 0)
            {
                string tellId = factual[0];
                var tell = TellCatalog.Get(tellId);
                return new SideWorkEvidence
                {
                    Id = Safe(applicant.id) + ":" + tellId,
                    Source = "APPLICANT RECORD / " + Safe(applicant.fullName),
                    Text = tell.Wording
                };
            }

            // A clean record still yields a clue: a neutral, cross-checkable fact, not a claim of deception.
            return new SideWorkEvidence
            {
                Id = Safe(applicant.id) + ":employment_crosscheck",
                Source = "APPLICANT RECORD / " + Safe(applicant.fullName),
                Text = "EMPLOYMENT LEAD: " + Safe(applicant.fullName) + " lists " + Safe(applicant.employer) +
                       " from " + applicant.employmentStartYear + "; company founded " + applicant.employerFounded + "."
            };
        }

        private static string Safe(string value) { return string.IsNullOrEmpty(value) ? "UNKNOWN" : value; }
    }
}
