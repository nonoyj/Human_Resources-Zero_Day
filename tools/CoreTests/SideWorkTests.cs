// A09: day budget, one clue per fork, visible-field-only sourcing, and save/resume.
using System.Collections.Generic;
using System.Reflection;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class SideWorkTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return BudgetContract();
            yield return EvidenceUsesOnlyRecordFacts();
            yield return SaveResumeKeepsForkBudgetAndClaim();
            yield return DayCloseResetsBudget();
            yield return HudForkIsOnlyAvailableDuringDebrief();
            yield return StepOutUsesLiveHudActionTable();
        }

        private static string BudgetContract()
        {
            if (SideWorkRules.MinutesPerDay != 480 || SideWorkRules.StepOutCostMinutes != 15)
                throw new System.Exception("A09 budget is not the approved 480/15-minute contract");
            if (!SideWorkRules.CanStepOut(true, false, 15) || SideWorkRules.CanStepOut(true, false, 14) ||
                SideWorkRules.CanStepOut(false, false, 480) || SideWorkRules.CanStepOut(true, true, 480))
                throw new System.Exception("STEP OUT availability violates fork, one-use, or zero-minute rules");
            return "PASS  A09 uses 480 minutes/day; STEP OUT costs 15 and is disabled below cost, outside a fork, or after use";
        }

        private static string EvidenceUsesOnlyRecordFacts()
        {
            var a = new ApplicantRecord
            {
                id = "sidework-test", fullName = "TEST APPLICANT", age = 30,
                graduationYear = 2020, yearsExperience = 9, employer = "EXAMPLE CO",
                employerFounded = 2000, employmentStartYear = 2021,
                idNumber = "12345670", archetypeRaw = (int)Archetype.SyntheticCloned,
                groundTruthRaw = (int)GroundTruth.Human,
                tellsPresent = new List<string> { TellCatalog.EmployerFounded }
            };
            var clue = SideWorkRules.EvidenceFromApplicant(a);
            if (clue == null || clue.Id.IndexOf(TellCatalog.ExpVsGrad, System.StringComparison.Ordinal) < 0 ||
                clue.Text != TellCatalog.Get(TellCatalog.ExpVsGrad).Wording)
                throw new System.Exception("the side-work clue did not come from the recomputed visible career contradiction");
            return "PASS  side-work evidence is recomputed from applicant profile fields, not archetype/truth/tell flags";
        }

        private static string SaveResumeKeepsForkBudgetAndClaim()
        {
            var first = new DeskSession(1000);
            first.OpenSideWorkFork(true, 0);
            var clue = first.StepOutForEvidence();
            if (clue == null || first.ShiftMinutesRemaining != 465 || !first.SideWorkUsedThisFork || !first.SideWorkForkOpen)
                throw new System.Exception("STEP OUT failed to spend once while preserving the open fork receipt state");
            var save = new SaveData();
            first.WriteTo(save);
            var resumed = new DeskSession(save);
            if (resumed.ShiftMinutesRemaining != 465 || !resumed.SideWorkForkOpen || !resumed.SideWorkUsedThisFork ||
                resumed.LatestSideWorkEvidenceText.IndexOf(clue.Text, System.StringComparison.Ordinal) < 0)
                throw new System.Exception("save/resume lost A09 minutes, fork state, or clue receipt");
            var again = resumed.StepOutForEvidence();
            if (again != null)
                throw new System.Exception("a claimed side-work clue was claimable again after resume");
            return "PASS  remaining minutes, open/used fork state, latest clue, and claimed evidence survive save/resume";
        }

        private static string DayCloseResetsBudget()
        {
            var session = new DeskSession(1000);
            session.OpenSideWorkFork(true, 0);
            if (session.StepOutForEvidence() == null || session.ShiftMinutesRemaining != 465)
                throw new System.Exception("test could not spend the day budget before day close");
            session.CloseDay();
            if (session.ShiftMinutesRemaining != SideWorkRules.MinutesPerDay || session.SideWorkForkOpen)
                throw new System.Exception("day close did not reset the shared minutes and clear the old fork");
            return "PASS  day close restores 480 minutes and clears the prior interview fork";
        }

        private static string StepOutUsesLiveHudActionTable()
        {
            var game = new DeskBootstrap();
            var session = new DeskSession(1000);
            session.OpenSideWorkFork(true, 0);
            typeof(DeskBootstrap).GetProperty("Session").GetSetMethod(true).Invoke(game, new object[] { session });
            typeof(DeskBootstrap).GetField("_showingDebrief", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(game, true);
            var hud = new GameHudObjects();
            hud.Bind(game);
            hud.Act(HudId.StepOut);
            if (session.ShiftMinutesRemaining != 465 || !session.SideWorkUsedThisFork ||
                string.IsNullOrEmpty(session.LatestSideWorkEvidenceText))
                throw new System.Exception("acting on the actual HudId.StepOut did not execute DeskBootstrap.StepOut and spend once");
            return "PASS  GameHudObjects.Act(STEP OUT) reaches DeskBootstrap.StepOut, deducts 15 minutes, and records the clue";
        }

        private static string HudForkIsOnlyAvailableDuringDebrief()
        {
            var available = HudRules.Objects(new HudModel { ShowingDebrief = true, SideWorkForkOpen = true,
                CanStepOut = true, SideWorkMinutesRemaining = 15 });
            var step = available.Find(o => o.Id == HudId.StepOut);
            var next = available.Find(o => o.Id == HudId.Continue);
            if (step == null || !step.Clickable || !HudRules.HasAction(HudId.StepOut) || next == null ||
                next.Label != "NEXT APPLICANT")
                throw new System.Exception("the open debrief fork did not expose actionable STEP OUT / NEXT APPLICANT choices");
            var exhausted = HudRules.Objects(new HudModel { ShowingDebrief = true, SideWorkForkOpen = true,
                CanStepOut = false, SideWorkMinutesRemaining = 0 });
            step = exhausted.Find(o => o.Id == HudId.StepOut);
            if (step == null || step.Clickable)
                throw new System.Exception("zero minutes did not leave a visibly disabled STEP OUT control");
            var closed = HudRules.Objects(new HudModel { ShowingDebrief = true, SideWorkForkOpen = false });
            if (closed.Exists(o => o.Id == HudId.StepOut))
                throw new System.Exception("STEP OUT was shown outside the persisted fork state");
            return "PASS  the debrief offers a real STEP OUT control, preserves a disabled zero-minute affordance, and hides it outside the fork";
        }
    }
}
