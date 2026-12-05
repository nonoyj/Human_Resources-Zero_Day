// HR//0D -- slow-burn carryover from the after-hours walk into a later identity investigation.
// Assembly: HRZeroDay.Core (pure C#, no UnityEngine).
using System;

namespace HRZeroDay.Core.Rules
{
    /// <summary>
    /// The walk does not name the AI. Its clue arrives on the following shift; a later walk can corroborate
    /// the pattern and only then identify it as a machine presence. This state is persisted in SaveData.
    /// Separate from Sweep roaming/cast rules: it changes no NPC movement, TALK, or WATCH behavior.
    /// </summary>
    public static class IdentityInvestigation
    {
        public const int None = 0;
        public const int LeadCarried = 1;
        public const int Corroborated = 2;

        public static bool HasSubstantiveEvidence(SweepTrace trace)
        {
            return trace != null && trace.Severity > 0 && !string.IsNullOrEmpty(trace.Id) && trace.Id != "quiet";
        }

        public static int StageAfterWalk(int currentStage, bool hasSubstantiveEvidence)
        {
            if (!hasSubstantiveEvidence) return currentStage < None ? None : currentStage;
            if (currentStage <= None) return LeadCarried;
            if (currentStage == LeadCarried) return Corroborated;
            return Corroborated;
        }

        public static string LeadFor(SweepTrace trace)
        {
            if (trace == null || trace.Severity <= 0 || string.IsNullOrEmpty(trace.Id)) return string.Empty;
            // The player receives an investigative lead, not a name or a classification.
            switch (trace.Id)
            {
                case "mug_moved": return "MUG TRACE. CHECK THE AFTER-HOURS ACCESS LOG.";
                case "chair_warm": return "BADGE AND CHAIR DISAGREE. CHECK OVERNIGHT RECORDS.";
                case "lift_waits": return "LIFT LOG PREDATES CLOSE. KEEP IT FOR FOLLOW-UP.";
                default: return "TRACE HAS AN AFTER-HOURS TIME. KEEP IT OPEN FOR FOLLOW-UP.";
            }
        }

        /// <summary>
        /// A first substantive walk leaves a brief summary receipt: confirm an after-hours intruder, then point
        /// toward an application file as the quiet clue. The clue suggests an attempt to join the company but
        /// deliberately does not identify the intruder as an AI; that requires later corroboration.
        /// </summary>
        public static string AppendDaySummaryLead(string receipt, SweepTrace trace)
        {
            if (!HasSubstantiveEvidence(trace)) return receipt ?? string.Empty;
            const string clue = "AFTER-HOURS INTRUDER. A NORTHSTAR APPLICATION WAS LEFT OPEN.";
            if (string.IsNullOrEmpty(receipt)) return clue;
            return receipt.TrimEnd() + " " + clue;
        }

        public static bool HasUnresolvedLead(int stage)
        {
            return stage == LeadCarried;
        }

        public static bool IsIdentityRevealed(int stage)
        {
            return stage >= Corroborated;
        }

        public static string LeadAlertLine { get { return "FOLLOW-UP OPEN: AN AFTER-HOURS TRACE NEEDS A SECOND RECORD."; } }
        public static string ConfirmedAlertLine { get { return "THE RECORDS CORROBORATE IT: THE AFTER-HOURS PRESENCE WAS AN AI."; } }
    }
}
