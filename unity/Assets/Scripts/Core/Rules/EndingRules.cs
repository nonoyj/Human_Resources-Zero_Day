using System.Collections.Generic;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    /// <summary>The authored, player-facing ending document. Kept pure data so routing and content checks run headlessly.</summary>
    public sealed class EndingCopy
    {
        public string Id;
        public string Title;
        public string Outcome;
        public List<string> Body = new List<string>();
        public List<string> CouldHaveDone = new List<string>();
    }

    public static class EndingRules
    {
        private static readonly string[] Ids =
        {
            "ending_hold_the_line", "ending_capture", "ending_erosion",
            "ending_ghost_grade", "ending_burnout"
        };

        public static IList<string> KnownIds { get { return Ids; } }

        /// <summary>
        /// Resolve the three legacy outcome cases with explicit authored counterparts. The current roster plans
        /// make the hire-limit case unreachable (A03), so only survival and trust defeat are currently playable;
        /// keep its direct mapping ready without claiming that the player can trigger it. The remaining authored
        /// documents stay loadable by ID, but are not attached to unrelated enum values without a specified cause.
        /// </summary>
        public static string IdForOutcome(RunOutcome outcome)
        {
            switch (outcome)
            {
                case RunOutcome.Survived: return "ending_hold_the_line";
                case RunOutcome.DefeatedPerfectEmployee: return "ending_capture";
                case RunOutcome.DefeatedGhostQuota: return "ending_erosion";
                default: return null;
            }
        }

        public static string AuthoredOutcomeForId(string id)
        {
            switch (id)
            {
                case "ending_hold_the_line": return "win";
                case "ending_capture": return "defeat_capture";
                case "ending_erosion": return "defeat_trust";
                case "ending_ghost_grade": return "defeat_distractor";
                case "ending_burnout": return "defeat_quit";
                default: return null;
            }
        }

        public static bool IsKnownId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < Ids.Length; i++) if (Ids[i] == id) return true;
            return false;
        }

        public static bool IsValid(EndingCopy copy)
        {
            if (copy == null || !IsKnownId(copy.Id) || string.IsNullOrWhiteSpace(copy.Title) ||
                copy.Outcome != AuthoredOutcomeForId(copy.Id) || copy.Body == null || copy.Body.Count == 0 ||
                copy.CouldHaveDone == null || copy.CouldHaveDone.Count == 0) return false;
            for (int i = 0; i < copy.Body.Count; i++)
                if (string.IsNullOrWhiteSpace(copy.Body[i])) return false;
            for (int i = 0; i < copy.CouldHaveDone.Count; i++)
                if (string.IsNullOrWhiteSpace(copy.CouldHaveDone[i])) return false;
            return true;
        }

        public static string FillRunTokens(string line, int trust, int corruption, int caught, int total, int wrongful)
        {
            if (line == null) return string.Empty;
            return line.Replace("{trust}", trust.ToString())
                       .Replace("{corruption}", corruption.ToString())
                       .Replace("{caught}", caught.ToString())
                       .Replace("{total}", total.ToString())
                       .Replace("{wrongful}", wrongful.ToString());
        }
    }
}
