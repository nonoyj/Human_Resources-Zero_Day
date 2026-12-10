// HR//0D -- A48/v181 applicant interview page, distinct from after-hours SpeechBubble dialogue.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Game.Desk
{
    public static class ApplicantInterviewPage
    {
        public static List<string> Lines(ApplicantViewData applicant, bool answered)
        {
            var lines = new List<string> { "APPLICANT INTERVIEW", "", "PLAYER PROMPT" };
            if (applicant == null || !ApplicantInterviewRules.HasExperienceEntry(applicant.Employer, applicant.YearsExperience))
            {
                lines.Add("NO VISIBLE EXPERIENCE ENTRY.");
                return lines;
            }

            lines.AddRange(HRZeroDay.Core.Rules.TextWrap.Wrap(
                ApplicantInterviewRules.ExperienceQuestion(applicant.Employer).ToUpperInvariant(), HelpPage.Cols));
            if (answered)
            {
                lines.Add("");
                lines.Add("APPLICANT STATEMENT");
                lines.AddRange(HRZeroDay.Core.Rules.TextWrap.Wrap(
                    ApplicantInterviewRules.ExperienceStatement(applicant.YearsExperience,
                        applicant.Employer).ToUpperInvariant(), HelpPage.Cols));
            }
            return lines;
        }

        public static int Draw(Color32[] buffer, int w, int h,
                               IDictionary<string, Color32> palette, IGlyphSource glyphs,
                               ApplicantViewData applicant, bool answered)
        {
            return HelpPage.Draw(buffer, w, h, palette, glyphs, Lines(applicant, answered));
        }
    }
}
