using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    internal static class IdentityInvestigationTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return CheckTheLeadComesFromTheWalkWithoutNamingTheAI();
            yield return CheckTheFirstLeadAppearsInTheDaySummaryWithoutNamingTheAI();
            yield return CheckIdentityWaitsForALaterWalk();
            yield return CheckTheInvestigationDoesNotChangeSecurityScore();
        }

        private static string CheckTheLeadComesFromTheWalkWithoutNamingTheAI()
        {
            var clue = IdentityInvestigation.LeadFor(new SweepTrace { Id = "chair_warm", Severity = 2 });
            if (clue != "BADGE AND CHAIR DISAGREE. CHECK OVERNIGHT RECORDS.")
                return "FAIL  the carried lead was not derived from the prior walk: " + clue;
            if (clue.Contains(" AI ") || clue.Contains("SYNTHETIC") || clue.Contains("IDENTITY"))
                return "FAIL  the first lead reveals what the investigation is meant to establish";
            if (IdentityInvestigation.LeadFor(new SweepTrace { Id = "quiet", Severity = 0 }) != string.Empty)
                return "FAIL  a quiet/non-evidence trace opened an investigation";
            return "PASS  a concrete prior-walk clue is carried without identifying the AI";
        }

        private static string CheckTheFirstLeadAppearsInTheDaySummaryWithoutNamingTheAI()
        {
            const string receipt = "THE WALK ENDED AT THE CORRIDOR. 2 THINGS WERE NOT YOURS.";
            var evidence = new SweepTrace { Id = "chair_warm", Severity = 2 };
            string line = IdentityInvestigation.AppendDaySummaryLead(receipt, evidence);
            if (!line.StartsWith(receipt) || !line.Contains("AFTER-HOURS INTRUDER") ||
                !line.Contains("NORTHSTAR APPLICATION WAS LEFT OPEN"))
                return "FAIL  the first substantive walk summary is missing the intruder/application clue: " + line;
            if (line.Contains(" AI ") || line.Contains("SYNTHETIC") || line.Contains("IDENTITY"))
                return "FAIL  the first summary clue identifies the intruder too early: " + line;
            if (!IntroScriptRules.IsPaintable(line))
                return "FAIL  the new summary clue contains an unpaintable character: " + line;
            // GameHud sizes this upper-left text panel at 0.5 + chars * 0.19 * 0.55 world units;
            // the line must stay within the 15-unit right edge of the 480x270 camera.
            double rightEdge = 1.0 + line.Length * 0.19 * 0.55;
            if (rightEdge > 15.0)
                return "FAIL  the day-summary clue overruns the canvas: " + line.Length + " chars, right=" + rightEdge;
            if (IdentityInvestigation.AppendDaySummaryLead(receipt,
                    new SweepTrace { Id = "quiet", Severity = 0 }) != receipt)
                return "FAIL  a quiet day added an intruder clue to the summary";
            return "PASS  first walk summary reports an intruder and application clue without revealing AI identity";
        }

        private static string CheckIdentityWaitsForALaterWalk()
        {
            int stage = IdentityInvestigation.StageAfterWalk(IdentityInvestigation.None, true);
            if (stage != IdentityInvestigation.LeadCarried || !IdentityInvestigation.HasUnresolvedLead(stage) ||
                IdentityInvestigation.IsIdentityRevealed(stage))
                return "FAIL  the first walk did not leave a hidden-identity lead";
            if (IdentityInvestigation.StageAfterWalk(stage, false) != stage)
                return "FAIL  a quiet/non-evidence later walk revealed identity";
            stage = IdentityInvestigation.StageAfterWalk(stage, true);
            if (stage != IdentityInvestigation.Corroborated || IdentityInvestigation.HasUnresolvedLead(stage) ||
                !IdentityInvestigation.IsIdentityRevealed(stage))
                return "FAIL  a later investigation did not corroborate and reveal the AI presence";
            if (IdentityInvestigation.StageAfterWalk(stage, true) != stage)
                return "FAIL  a completed investigation advanced repeatedly";
            return "PASS  identity remains hidden until a distinct later walk corroborates the lead";
        }

        private static string CheckTheInvestigationDoesNotChangeSecurityScore()
        {
            var lead = SecurityRules.IdentityLeadAlert("MUG TRACE. CHECK THE AFTER-HOURS ACCESS LOG.", 2);
            var confirmed = SecurityRules.Alert(AlertKind.IdentityConfirmed, 3, null);
            if (lead.Delta != 0 || confirmed.Delta != 0)
                return "FAIL  investigative narrative changed the company's rating";
            if (lead.Line.Contains("AI") || !confirmed.Line.Contains("AI"))
                return "FAIL  the alert text exposed identity too early or failed to reveal it later";
            if (!IntroScriptRules.IsPaintable(lead.Line) || !IntroScriptRules.IsPaintable(confirmed.Line))
                return "FAIL  an investigation alert cannot be painted by the shipped atlas";
            return "PASS  investigation alerts are visible, paintable narrative and do not alter score";
        }
    }
}
