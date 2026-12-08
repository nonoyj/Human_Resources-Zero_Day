using System;
using System.Collections.Generic;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;

namespace HRZeroDay.Tests
{
    internal static class StaffTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("fire_removes_one_prior_hire_and_costs_four_trust", FireRemovesHireAndCostsTrust);
            yield return Check("fire_is_once_per_day_and_does_not_change_verdict_counters", FireIsOncePerDayAndSeparateFromVerdicts);
            yield return Check("daily_fire_allowance_resets_after_day_close", DailyFireAllowanceResets);
            yield return Check("hired_roster_and_fire_limit_survive_save_resume", RosterAndFireLimitSurviveSave);
            yield return Check("staff_page_is_exclusive_and_its_controls_fit", StaffPageControlsAndCopy);
        }

        private static void FireRemovesHireAndCostsTrust()
        {
            var shift = new ShiftController(4401);
            var applicant = shift.Today[0];
            shift.Submit(new DecisionInput { Applicant = applicant, Decision = Decision.Approve });
            True(shift.HiredEmployeeIds.Count == 1 && shift.HiredEmployeeIds[0] == applicant.id,
                 "approved applicant was not entered in the active roster (count=" + shift.HiredEmployeeIds.Count +
                 ", applicant=" + applicant.id + ")");
            int trust = shift.Trust;
            int index = shift.CurrentIndex;
            int hired = shift.SyntheticsHired;
            int wrongful = shift.WrongfulRejections;
            True(shift.FireEmployee(applicant.id), "active prior hire could not be dismissed");
            True(shift.HiredEmployeeIds.Count == 0, "dismissed employee remained on the roster");
            True(shift.Trust == trust - ShiftController.FireEmployeeTrustCost && ShiftController.FireEmployeeTrustCost == 4,
                 "dismissal did not cost exactly four trust");
            True(shift.CurrentIndex == index, "firing advanced or changed the applicant queue");
            True(shift.EmployeesFired == 1 && shift.DayEmployeesFired == 1,
                 "run/day firing counters did not record one dismissal");
            True(shift.SyntheticsHired == hired && shift.WrongfulRejections == wrongful,
                 "firing retroactively changed the original hire or rejection ledger");
        }

        private static void FireIsOncePerDayAndSeparateFromVerdicts()
        {
            var shift = new ShiftController(4402);
            var first = shift.Today[0];
            var second = shift.Today[1];
            shift.Submit(new DecisionInput { Applicant = first, Decision = Decision.Approve });
            shift.Submit(new DecisionInput { Applicant = second, Decision = Decision.Approve });
            int rejectedBefore = shift.DayRejected;
            int wrongfulBefore = shift.WrongfulRejections;
            True(shift.FireEmployee(first.id), "first daily dismissal was refused");
            True(!shift.FireEmployee(second.id), "a second daily dismissal was allowed");
            True(!shift.FireEmployee(first.id), "the same employee could be fired twice");
            True(shift.DayRejected == rejectedBefore && shift.WrongfulRejections == wrongfulBefore,
                 "firing altered applicant rejection or wrongful-rejection counters");
            True(shift.HiredEmployeeIds.Count == 1 && shift.HiredEmployeeIds[0] == second.id,
                 "firing removed the wrong employee");
        }

        private static void DailyFireAllowanceResets()
        {
            var shift = new ShiftController(4405);
            foreach (var applicant in shift.Today.ToArray())
                shift.Submit(new DecisionInput { Applicant = applicant, Decision = Decision.Approve });
            True(shift.DayFinished && !shift.RunFinished, "day one did not close cleanly in the reset fixture");
            var result = shift.EndDay();
            True(result.EmployeesFired == 0 && shift.Day == 2, "day one result or transition was wrong");
            True(shift.HiredEmployeeIds.Count > 1, "setup did not preserve multiple prior hires");
            string first = shift.HiredEmployeeIds[0];
            True(shift.FireEmployee(first), "daily allowance did not reset on day two");
            True(shift.EmployeesFired == 1 && shift.DayEmployeesFired == 1,
                 "day two firing counters did not start a new daily allowance");
        }

        private static void RosterAndFireLimitSurviveSave()
        {
            var shift = new ShiftController(4403);
            var applicant = shift.Today[0];
            shift.Submit(new DecisionInput { Applicant = applicant, Decision = Decision.Approve });
            True(shift.FireEmployee(applicant.id), "setup dismissal failed");
            var save = new SaveData();
            shift.WriteTo(save);
            var resumed = ShiftController.FromSave(save);
            True(resumed.EmployeesFired == 1 && resumed.DayEmployeesFired == 1,
                 "firing counters changed across save/resume");
            True(resumed.HiredEmployeeIds.Count == 0, "dismissed employee returned after resume");
            True(!resumed.FireEmployee(applicant.id), "a resumed run granted a second daily dismissal");

            var secondShift = new ShiftController(4404);
            var hired = secondShift.Today[0];
            secondShift.Submit(new DecisionInput { Applicant = hired, Decision = Decision.Approve });
            var rosterSave = new SaveData();
            secondShift.WriteTo(rosterSave);
            var rosterResume = ShiftController.FromSave(rosterSave);
            True(rosterResume.HiredEmployeeIds.Count == 1 && rosterResume.HiredEmployeeIds[0] == hired.id,
                 "active roster did not survive save/resume");
            True(rosterResume.HiredEmployeeAt(0) != null && rosterResume.HiredEmployeeAt(0).fullName == hired.fullName,
                 "saved roster ID did not resolve to the same generated applicant");
        }

        private static void StaffPageControlsAndCopy()
        {
            var model = new HudModel
            {
                StaffOpen = true, StaffHasEmployees = true, StaffCanFire = true,
                StaffCount = 2, StaffIndex = 0, StaffName = "MARIA SANTOS",
                StaffRole = "SYSTEMS ADMINISTRATOR"
            };
            var controls = HudRules.Objects(model);
            var ids = controls.Select(x => x.Id).ToArray();
            True(ids.SequenceEqual(new[] { HudId.StaffClose, HudId.StaffFire, HudId.StaffPrev, HudId.StaffNext }),
                 "staff modal did not own only CLOSE/FIRE/PREV/NEXT: " + string.Join(",", ids));
            True(controls.All(x => x.X >= 12 && x.X + x.W <= 468 && x.Y == HudRules.ControlRow.Y && x.H == HudRules.ControlRow.H),
                 "a staff action escaped the standard sheet control band");
            True(HudRules.Available(HudId.StaffFire, model), "live FIRE action is dead with an active employee");
            model.StaffCanFire = false;
            True(!HudRules.Available(HudId.StaffFire, model), "FIRE stayed active after today's allowance was spent");
            model.StaffCanFire = true;
            var lines = StaffPage.Lines(model);
            True(lines.Contains("NAME: MARIA SANTOS") && lines.Contains("ROLE: SYSTEMS ADMINISTRATOR"),
                 "staff page did not identify the selected person and role");
            True(lines.Any(x => x.Contains("TRUST COST TO FIRE: 4")), "staff page hid the trust cost");
        }

        private static string Check(string name, Action test)
        {
            try { test(); return "PASS  " + name; }
            catch (Exception ex) { return "FAIL  " + name + ": " + ex.Message; }
        }

        private static void True(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }
    }
}
