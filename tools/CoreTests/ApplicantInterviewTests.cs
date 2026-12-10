using System;
using System.Collections.Generic;
using System.IO;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    public static class ApplicantInterviewTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("experience dialogue uses the approved visible clipboard fields", ApprovedVisibleCopy);
            yield return Check("applicant statement never depends on the unverified founding-year field", HiddenFieldDoesNotLeak);
            yield return Check("interview controls are distinct and informational", HudIsSeparateAndFree);
            yield return Check("the reply is clearly attributed as a statement, not proof", ReplyIsAttributed);
            yield return Check("the interview is free and pauses no gameplay clock", InteractionHasNoCost);
        }

        private static string Check(string name, Action check)
        {
            try { check(); return "PASS  " + name; }
            catch (Exception e) { return "FAIL  " + name + ": " + e.Message; }
        }

        private static void True(bool value, string why)
        {
            if (!value) throw new Exception(why);
        }

        private static ApplicantViewData Applicant()
        {
            return new ApplicantViewData
            {
                Id = "fixture-01", FullName = "A. Applicant", Employer = "Northstar Office",
                YearsExperience = 4, EmployerFounded = 1901
            };
        }

        private static void ApprovedVisibleCopy()
        {
            var applicant = Applicant();
            True(ApplicantInterviewRules.ExperienceQuestion(applicant.Employer) ==
                 "How much experience does your application list with Northstar Office?", "prompt differs from approval");
            True(ApplicantInterviewRules.ExperienceStatement(applicant.YearsExperience, applicant.Employer) ==
                 "It lists 4 years with Northstar Office.", "reply differs from approval");
        }

        private static void HiddenFieldDoesNotLeak()
        {
            var applicant = Applicant();
            string before = ApplicantInterviewRules.ExperienceStatement(applicant.YearsExperience, applicant.Employer);
            applicant.EmployerFounded = 9999;
            string after = ApplicantInterviewRules.ExperienceStatement(applicant.YearsExperience, applicant.Employer);
            True(before == after, "the interview reply must not read EmployerFounded");
            True(!before.Contains("1901") && !before.Contains("9999"), "a founding-year value leaked into dialogue");
        }

        private static void HudIsSeparateAndFree()
        {
            var desk = new HudModel
            {
                InterviewApplicant = Applicant(), InterviewTopicAvailable = true
            };
            int dayBefore = desk.Day, subjectBefore = desk.Subject;
            int securityBefore = desk.Security, trustBefore = desk.Trust;
            var controls = HudRules.Objects(desk);
            HudObject action = null;
            foreach (var item in controls) if (item.Id == HudId.Interview) action = item;
            True(action != null && action.Label == "INTERVIEW", "dedicated desk action is missing");
            True(HudRules.HasAction(HudId.Interview), "desk action has no dispatch route");

            desk.InterviewOpen = true;
            var panel = HudRules.Objects(desk);
            bool ask = false, close = false, stamp = false, letterFlag = false;
            foreach (var item in panel)
            {
                if (item.Id == HudId.InterviewAsk) ask = true;
                if (item.Id == HudId.InterviewClose) close = true;
                if (item.Id == HudId.Approve || item.Id == HudId.Reject || item.Id == HudId.Contain) stamp = true;
                if (item.Id == HudId.Flag1 || item.Id == HudId.Flag2 || item.Id == HudId.Flag3 ||
                    item.Id == HudId.Flag4 || item.Id == HudId.Flag5) letterFlag = true;
            }
            True(ask && close, "interview must offer its own ask and close controls");
            True(!stamp && !letterFlag, "interview must not overlap stamping or letter-evidence controls");
            True(desk.Day == dayBefore && desk.Subject == subjectBefore &&
                 desk.Security == securityBefore && desk.Trust == trustBefore,
                 "building interview controls must not mutate gameplay state");

            desk.InterviewAnswered = true;
            panel = HudRules.Objects(desk);
            foreach (var item in panel) True(item.Id != HudId.InterviewAsk, "one prompt only; ASK must disappear after use");
        }

        private static void ReplyIsAttributed()
        {
            var lines = ApplicantInterviewPage.Lines(Applicant(), true);
            bool attribution = false;
            foreach (string line in lines)
                if (line.IndexOf("APPLICANT STATEMENT", StringComparison.Ordinal) >= 0) attribution = true;
            True(attribution, "statement attribution is required");
            True(HelpPage.IsHeading("APPLICANT INTERVIEW"), "the interview title must use the page heading treatment");
            foreach (string line in lines) True(line == null || line.Length <= HelpPage.Cols,
                "dialogue line exceeds the page's 31-character body width: " + line);
            True(!lines.Contains("PROOF") && !lines.Contains("VERIFIED") && !lines.Contains("TRUTH"),
                 "an interview statement must not be presented as proof or ground truth");
        }

        private static void InteractionHasNoCost()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "unity")))
                directory = directory.Parent;
            True(directory != null, "cannot locate repository root from the CoreTests output");
            string path = Path.Combine(directory.FullName, "unity", "Assets", "Scripts", "Game", "Interaction", "DeskBootstrap.cs");
            string source = File.ReadAllText(path);
            int open = source.IndexOf("public bool OpenInterview()", StringComparison.Ordinal);
            int ask = source.IndexOf("public bool AskInterviewExperience()", StringComparison.Ordinal);
            int close = source.IndexOf("public void CloseInterview()", StringComparison.Ordinal);
            int updateDesk = source.IndexOf("private void UpdateDesk()", StringComparison.Ordinal);
            True(open >= 0 && ask > open && close > ask && updateDesk > close, "interview action methods or desk clock owner are missing");
            string openBody = source.Substring(open, ask - open);
            string askBody = source.Substring(ask, close - ask);
            string deskClock = source.Substring(updateDesk, Math.Min(2200, source.Length - updateDesk));
            True(!openBody.Contains("PersistSave") && !openBody.Contains("Session.Tick") &&
                 !openBody.Contains("NumberKey") && !openBody.Contains("Trust") && !openBody.Contains("Security"),
                 "opening the interview must not write a save, tick time, or alter decision resources");
            True(!askBody.Contains("PersistSave") && !askBody.Contains("Session.Tick") &&
                 !askBody.Contains("NumberKey") && !askBody.Contains("Trust") && !askBody.Contains("Security"),
                 "asking must not write a save, tick time, or alter decision resources");
            True(deskClock.Contains("!_interviewOpen") && deskClock.Contains("Session.Tick"),
                 "the live session clock must be suspended for the interview modal");
        }
    }
}
