// HR//0D -- GuidedPracticeRules: a first-run sandbox, never a live shift.
// Assembly: HRZeroDay.Core (pure C#)
//
// The tutorial teaches the existing desk/inbox sequence through safe, explicit exercises. Every answer is
// evaluated against authored practice text only; it never calls scoring, trust, security, generation, or URL code.
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    public static class TutorialRules
    {
        public const int StepCount = 6;
        public const int ChoiceCount = 2;
        public const int ChoiceFirst = 0;
        public const int ChoiceSecond = 1;
        public const int Continue = -1;
        public const int Skip = -2;

        private static readonly string[] Titles =
        {
            "START HERE", "INSPECT FIRST", "NAME A REASON", "CHECK THE HOST", "SAFE REFERENCE", "READY FOR DAY ONE"
        };

        private static readonly string[][] Copy =
        {
            new[] { "THIS PRACTICE IS SEPARATE FROM YOUR RUN.", "NO TRUST, SECURITY, TIME OR RESULTS CHANGE." },
            new[] { "SAMPLE FILE: TWO RECORDS GIVE DIFFERENT START DATES.", "INSPECT THE FILE BEFORE YOU MAKE A DECISION." },
            new[] { "THE SAMPLE DATES CONFLICT.", "WHICH REASON FITS THE FACT YOU CAN SEE?" },
            new[] { "EXPECTED HOST: WWW.NIST.GOV", "VISIBLE HOST: NIST-REVIEW.INVALID", "REPORT OR ALLOW?" },
            new[] { "EXPECTED HOST: WWW.NIST.GOV", "VISIBLE HOST: WWW.NIST.GOV", "ALLOW OR REPORT?" },
            new[] { "LIVE CHOICES AFFECT YOUR SHIFT. PRACTICE DOES NOT.", "REPLAY THIS LESSON ANY TIME FROM SETTINGS." }
        };

        private static readonly string[,] Choices =
        {
            { "CONTINUE", "SKIP" },
            { "INSPECT FILE", "STAMP NOW" },
            { "DOC MISMATCH", "INSUFFICIENT" },
            { "REPORT", "ALLOW" },
            { "ALLOW", "REPORT" },
            { "FINISH", "REPLAY LATER" }
        };

        public static int ClampStep(int step) { return step < 0 ? 0 : (step >= StepCount ? StepCount - 1 : step); }
        public static string Title(int step) { return Titles[ClampStep(step)]; }
        public static IList<string> Lines(int step) { return Copy[ClampStep(step)]; }
        public static bool HasChoice(int step) { return step >= 1 && step <= 4; }
        public static string ChoiceLabel(int step, int choice)
        {
            step = ClampStep(step);
            if (choice < 0 || choice >= ChoiceCount) return string.Empty;
            return Choices[step, choice];
        }

        public static int CorrectChoice(int step)
        {
            switch (step)
            {
                case 1: return ChoiceFirst; // inspect before stamping
                case 2: return ChoiceFirst; // the visible practice dates conflict
                case 3: return ChoiceFirst; // report a reserved hostile mismatch
                case 4: return ChoiceFirst; // matching official reference; no navigation
                default: return Continue;
            }
        }

        public static bool IsCorrectChoice(int step, int choice)
        {
            return HasChoice(step) && choice == CorrectChoice(step);
        }

        public static string Feedback(int step, int choice)
        {
            step = ClampStep(step);
            if (!HasChoice(step)) return string.Empty;
            if (!IsCorrectChoice(step, choice))
            {
                if (step == 1) return "PRACTICE: INSPECT BEFORE YOU COMMIT.";
                if (step == 2) return "PRACTICE: MATCH THE REASON TO THE VISIBLE FACT.";
                if (step == 3) return "PRACTICE: THE HOSTS DIFFER. EXTERNAL OPENING IS DISABLED.";
                return "PRACTICE: COMPARE THE HOST, NOT HTTPS ALONE.";
            }
            switch (step)
            {
                case 1: return "GOOD. INSPECT FIRST; THE EXERCISE HAS NO LIVE EFFECT.";
                case 2: return "GOOD. DOC MISMATCH NAMES THE TWO CONFLICTING DATES.";
                case 3: return "GOOD. REPORT. NO SITE OR NETWORK REQUEST WAS MADE.";
                case 4: return "GOOD. ALLOW THE MATCHING REFERENCE. NO SITE WAS OPENED.";
                default: return "PRACTICE RECORDED. NOTHING IN THE RUN CHANGED.";
            }
        }

        public static bool CanAdvance(int step, int selectedChoice)
        {
            step = ClampStep(step);
            return !HasChoice(step) || IsCorrectChoice(step, selectedChoice);
        }

        public static bool IsActionValid(int step, int action)
        {
            step = ClampStep(step);
            if (action == Skip) return true;
            if (action == Continue) return CanAdvance(step, Continue);
            return HasChoice(step) && action >= 0 && action < ChoiceCount;
        }
    }
}
