using System;
using System.Collections.Generic;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using UnityEngine;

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
            yield return Check("staff_fire_is_a_distinct_stamped_action_and_file_navigation_is_physical", StaffControlsRenderDistinctly);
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
            int aiHires = 0;
            foreach (var applicant in shift.Today.ToArray())
            {
                bool ai = applicant.Archetype == Archetype.SyntheticPolished ||
                          applicant.Archetype == Archetype.SyntheticCloned ||
                          applicant.Archetype == Archetype.SyntheticCollusion;
                Decision decision;
                if (ai) decision = aiHires++ < 2 ? Decision.Approve : Decision.Reject;
                else if (applicant.Archetype == Archetype.HumanBait) decision = Decision.Reject;
                else decision = Decision.Approve;
                shift.Submit(new DecisionInput { Applicant = applicant, Decision = decision });
            }
            True(shift.DayFinished && !shift.RunFinished && shift.DaySyntheticHired == 2,
                 "day one did not close below the three-AI-hire cap in the reset fixture");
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
            True(controls[0].X < controls[1].X && controls[1].X < controls[2].X && controls[2].X < controls[3].X,
                 "the exit, destructive action, and record turns are out of reading order");
            True(controls[1].Label == "FIRE-4" && controls[1].W == 48,
                 "the firing stamp label or its established target width changed");
            True(HudRules.Available(HudId.StaffFire, model), "live FIRE action is dead with an active employee");
            model.StaffCanFire = false;
            True(!HudRules.Available(HudId.StaffFire, model), "FIRE stayed active after today's allowance was spent");
            model.StaffCanFire = true;
            var lines = StaffPage.Lines(model);
            True(lines.Contains("NAME: MARIA SANTOS") && lines.Contains("ROLE: SYSTEMS ADMINISTRATOR"),
                 "staff page did not identify the selected person and role");
            True(lines.Any(x => x.Contains("FIRE COST: 4 TRUST")), "staff page hid the trust cost");
            True(lines.Any(x => x.Contains("DISMISSAL AVAILABLE TODAY")), "staff page hid the live daily allowance");
        }

        private static void StaffControlsRenderDistinctly()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var model = new HudModel { StaffOpen = true, StaffHasEmployees = true, StaffCanFire = true,
                                      StaffCount = 2, StaffIndex = 0, StaffName = "MARIA SANTOS",
                                      StaffRole = "SYSTEMS ADMINISTRATOR" };
            var objects = HudRules.Objects(model);
            HudObject fire = objects.First(x => x.Id == HudId.StaffFire);
            HudObject close = objects.First(x => x.Id == HudId.StaffClose);
            HudObject prev = objects.First(x => x.Id == HudId.StaffPrev);
            HudObject next = objects.First(x => x.Id == HudId.StaffNext);
            var idle = new Color32[480 * 270];
            True(ObjectPlate.Draw(idle, 480, 270, fire, palette, glyphs) > 0, "FIRE -4 stamp painted no pixels");
            int redInk = idle.Count(pixel => pixel.Equals(ObjectPlate.Key(palette, "red_1")));
            True(redInk > 0, "the idle FIRE control does not carry its dedicated warning-color form");
            foreach (var control in new[] { close, prev, next })
            {
                var pixels = new Color32[480 * 270];
                True(ObjectPlate.Draw(pixels, 480, 270, control, palette, glyphs) > 0,
                     control.Id + " file-object control painted no pixels");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                        if (!control.Contains(x, y))
                            True(pixels[y * 480 + x].Equals(default(Color32)),
                                 control.Id + " drew outside its unchanged hit rectangle");
            }
            fire.State = HudState.Hover;
            var hover = new Color32[480 * 270];
            ObjectPlate.Draw(hover, 480, 270, fire, palette, glyphs);
            True(!SameInside(idle, hover, fire), "FIRE had no distinct hover/focus treatment");
            fire.State = HudState.Armed;
            var pressed = new Color32[480 * 270];
            ObjectPlate.Draw(pressed, 480, 270, fire, palette, glyphs, held: true, pressProgress: 1f);
            True(!SameInside(hover, pressed, fire), "FIRE did not visibly seat under press");
        }

        private static bool SameInside(Color32[] a, Color32[] b, HudObject o)
        {
            for (int y = o.Y; y < o.Y + o.H; y++)
                for (int x = o.X; x < o.X + o.W; x++)
                    if (!a[y * 480 + x].Equals(b[y * 480 + x])) return false;
            return true;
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
