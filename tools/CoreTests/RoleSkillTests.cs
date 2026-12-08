using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Tests
{
    internal static class RoleSkillTests
    {
        private static readonly string[] Roles =
        {
            "SOC Tier 1 Analyst", "Systems Administrator", "Data Engineer", "Compliance Officer",
            "Network Technician", "Incident Responder", "Database Administrator", "Helpdesk Specialist"
        };

        public static int DumpPage(string[] args)
        {
            string path = args.Length > 1 ? args[1] : "proof/role-skill-check-page-offline.ppm";
            int page = args.Length > 2 ? int.Parse(args[2]) : 1;
            int fromPage = args.Length > 3 ? int.Parse(args[3]) : page;
            int targetPage = args.Length > 4 ? int.Parse(args[4]) : page;
            float progress = args.Length > 5
                ? float.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture) : 1f;
            var person = new ApplicantViewData
            {
                Id = "preview-applicant", FullName = "MARA SANTOS", IdNumber = "73910462", Age = 36,
                Role = "Database Administrator", RoleSkillRatingRaw = (int)RoleSkillRating.CriticalGap,
                University = "VISAYAS TECHNICAL COLLEGE", GraduationYear = 2012,
                Employer = "NORTHWIND LOGISTICS", EmploymentStartYear = 2018,
                YearsExperience = 8, Referral = "PUBLIC POSTING", SpriteKey = "human_solid_a"
            };
            var model = new HudModel
            {
                ClipboardOpen = true, ClipboardPageIndex = progress >= 1f ? targetPage : fromPage,
                ClipboardPageFromIndex = fromPage, ClipboardPageTargetIndex = targetPage,
                ClipboardPageTurnProgress = progress, ClipboardApplicant = person
            };
            var controls = HudRules.Objects(model);
            var pixels = new Color32[480 * 270];
            ClipboardPage.Draw(pixels, 480, 270, HelpPageTests.RealPalette(), HelpPageTests.RealAtlas(),
                              person, "", 0f, 0, controls, fromPage, targetPage, progress);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                var header = Encoding.ASCII.GetBytes("P6\n480 270\n255\n");
                stream.Write(header, 0, header.Length);
                var rgb = new byte[480 * 270 * 3];
                var backdrop = new Color32(18, 21, 28, 255);
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 c = pixels[i];
                    int alpha = c.a;
                    int o = i * 3;
                    rgb[o] = (byte)((c.r * alpha + backdrop.r * (255 - alpha)) / 255);
                    rgb[o + 1] = (byte)((c.g * alpha + backdrop.g * (255 - alpha)) / 255);
                    rgb[o + 2] = (byte)((c.b * alpha + backdrop.b * (255 - alpha)) / 255);
                }
                stream.Write(rgb, 0, rgb.Length);
            }
            Console.WriteLine("offline ClipboardPage render: " + path + " (page " + (page + 1) + "/2); Unity runtime not involved");
            return 0;
        }

        public static IEnumerable<string> RunAll()
        {
            yield return Check("role_tasks_and_work_samples_are_complete_and_paintable", TasksAndSamplesAreComplete);
            yield return Check("skill_rating_is_seeded_repeatable_and_independent_of_truth_input", RatingIsRepeatableAndTruthAgnostic);
            yield return Check("generated_skill_ratings_vary_within_each_truth_group", GeneratedRatingsVaryWithinTruthGroups);
            yield return Check("gap_hire_plus_database_access_breach_triggers_existing_data_exfil", GapHireAndAccessTrigger);
            yield return Check("only_data_access_roles_can_satisfy_the_skill_trigger", NonAccessRoleCannotTrigger);
            yield return Check("skill_trigger_uses_hire_and_role_not_identity_truth", SyntheticGapHireCanSatisfyTrigger);
            yield return Check("database_access_breach_before_gap_hire_still_triggers_once", BreachBeforeGapHireTriggers);
            yield return Check("skill_access_trigger_survives_save_resume_and_is_one_shot", TriggerSurvivesSaveAndIsOneShot);
            yield return Check("triggered_data_exfil_reuses_existing_response_and_prices", TriggeredPlanReusesExistingRules);
        }

        private static string Check(string name, Action test)
        {
            try { test(); return "PASS  " + name; }
            catch (Exception e) { return "FAIL  " + name + ": " + e.Message; }
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void TasksAndSamplesAreComplete()
        {
            foreach (string role in Roles)
            {
                True(RoleSkillRules.IsKnownRole(role), "missing role definition: " + role);
                bool shouldAccess = role == "Systems Administrator" || role == "Data Engineer" ||
                                    role == "Database Administrator";
                True(RoleSkillRules.IsDataAccessRole(role) == shouldAccess,
                     "data-access role classification mismatch: " + role);
                True(!string.IsNullOrEmpty(RoleSkillRules.Task(role)), "missing task: " + role);
                True(RoleSkillRules.Wrap(RoleSkillRules.Task(role)).Length > 0, "task did not wrap: " + role);
                foreach (RoleSkillRating rating in Enum.GetValues(typeof(RoleSkillRating)))
                {
                    string sample = RoleSkillRules.WorkSample(role, rating);
                    True(!string.IsNullOrEmpty(sample), role + " / " + rating + " has no sample");
                    True(RoleSkillRules.Wrap(sample).Length > 0, role + " / " + rating + " did not wrap");
                    True(!string.IsNullOrEmpty(RoleSkillRules.RatingLabel(rating)), "rating label missing: " + rating);
                    True(!string.IsNullOrEmpty(RoleSkillRules.RatingMeaning(rating)), "rating meaning missing: " + rating);
                    foreach (string row in RoleSkillRules.Wrap(sample))
                        True(row.Length <= RoleSkillRules.Columns, "wrapped sample exceeds page columns: " + row);
                }
                True(RoleSkillRules.WorkSample(role, RoleSkillRating.Ready) !=
                     RoleSkillRules.WorkSample(role, RoleSkillRating.CriticalGap),
                     role + " does not distinguish safe from critical work");
            }
        }

        private static void RatingIsRepeatableAndTruthAgnostic()
        {
            foreach (string role in Roles)
            {
                var first = RoleSkillRules.RatingFor(211, "portrait_017", role);
                var second = RoleSkillRules.RatingFor(211, "portrait_017", role);
                True(first == second, role + " rating changed for the same seed/key");
            }
            // Truth and archetype are intentionally not parameters to the rating rule.
            var human = RoleSkillRules.RatingFor(314, "portrait_002", "Database Administrator");
            var synthetic = RoleSkillRules.RatingFor(314, "portrait_002", "Database Administrator");
            True(human == synthetic, "identity truth can alter the role-skill rating");
            var seen = new HashSet<RoleSkillRating>();
            for (int seed = 0; seed < 300; seed++)
                seen.Add(RoleSkillRules.RatingFor(seed, "portrait_000", "Database Administrator"));
            True(seen.Count == 3, "seeded assessment did not reach all three ratings");
        }

        private static void GeneratedRatingsVaryWithinTruthGroups()
        {
            var counts = new int[Roles.Length, 3, 3]; // role, GroundTruth, rating
            for (int seed = 1; seed <= 1000; seed++)
            {
                var generator = new RunGenerator(seed);
                for (int day = 1; day <= 5; day++)
                {
                    foreach (var applicant in generator.GenerateDay(day))
                    {
                        True(RoleSkillRules.IsKnownRole(applicant.role), "generated unknown role " + applicant.role);
                        True(RoleSkillRules.IsValidRating(applicant.roleSkillRatingRaw), "generated invalid rating");
                        int r = Array.IndexOf(Roles, applicant.role);
                        counts[r, (int)applicant.Truth, applicant.roleSkillRatingRaw]++;
                    }
                }
            }
            for (int r = 0; r < Roles.Length; r++)
                for (int truth = 0; truth < 3; truth++)
                {
                    int total = counts[r, truth, 0] + counts[r, truth, 1] + counts[r, truth, 2];
                    True(total > 0, Roles[r] + " has no generated " + (GroundTruth)truth + " applicants");
                    for (int rating = 0; rating < 3; rating++)
                    {
                        True(counts[r, truth, rating] > 0,
                             Roles[r] + " truth=" + (GroundTruth)truth + " never produced rating=" + (RoleSkillRating)rating);
                        double share = (double)counts[r, truth, rating] / total;
                        True(share >= 0.25 && share <= 0.42,
                             Roles[r] + " rating distribution is correlated with truth=" + (GroundTruth)truth +
                             " for " + (RoleSkillRating)rating + " (" + counts[r, truth, rating] + "/" + total +
                             " = " + share.ToString("0.00") + ")");
                    }
                }
        }

        private static DeskSession SessionWithGapHuman(int seed)
        {
            var session = new DeskSession(seed);
            var applicant = session.Shift.Today[session.Shift.CurrentIndex];
            applicant.groundTruthRaw = (int)GroundTruth.Human;
            applicant.archetypeRaw = (int)Archetype.HumanSolid;
            applicant.tellsPresent.Clear();
            applicant.role = "Database Administrator";
            applicant.roleSkillRatingRaw = (int)RoleSkillRating.CriticalGap;
            return session;
        }

        private static InboxItem HostileGrantMail()
        {
            return new InboxItem
            {
                id = "email_grant_access",
                kind = "grant_database_access",
                malicious = true,
                tell = new InboxTell { id = "authority_pressure", textSurface = "authority pressure" }
            };
        }

        private static void GapHireAndAccessTrigger()
        {
            var session = SessionWithGapHuman(81);
            var applicant = session.Shift.Current;
            var scored = ScoringService.Evaluate(new DecisionInput { Applicant = applicant, Decision = Decision.Approve });
            True(scored.IsCorrect && scored.TrustDelta == ScoringService.TrustCorrectHuman,
                 "the skill rating changed the existing identity verdict or price");
            var committed = session.Stamp(Decision.Approve, null, 10);
            True(committed != null && committed.IsCorrect, "the authentic human was not still correctly approvable");
            True(session.Shift.CriticalGapDataAccessHireSeen, "an approved critical-gap data-access hire was not recorded");
            string receipt;
            session.ApplyInboxVerdict(HostileGrantMail(), InboxVerdict.Allow, out receipt);
            True(session.Shift.EmailBreaches == 1, "the existing hostile email breach was not recorded");
            True(session.Shift.DataExfilTriggerPending, "the approved two-condition chain did not become pending");
        }

        private static void NonAccessRoleCannotTrigger()
        {
            var session = SessionWithGapHuman(84);
            var applicant = session.Shift.Current;
            applicant.role = "Helpdesk Specialist";
            session.Stamp(Decision.Approve, null, 10);
            string receipt;
            session.ApplyInboxVerdict(HostileGrantMail(), InboxVerdict.Allow, out receipt);
            True(!session.Shift.CriticalGapDataAccessHireSeen && !session.Shift.DataExfilTriggerPending,
                 "a critical gap in a non-data-access role satisfied the trigger");
        }

        private static void SyntheticGapHireCanSatisfyTrigger()
        {
            var session = SessionWithGapHuman(85);
            var applicant = session.Shift.Current;
            applicant.groundTruthRaw = (int)GroundTruth.Synthetic;
            applicant.archetypeRaw = (int)Archetype.SyntheticPolished;
            var committed = session.Stamp(Decision.Approve, null, 10);
            True(committed != null && !committed.IsCorrect, "fixture did not remain a synthetic identity mistake");
            True(session.Shift.CriticalGapDataAccessHireSeen,
                 "the skill/access consequence incorrectly depended on identity truth");
            string receipt;
            session.ApplyInboxVerdict(HostileGrantMail(), InboxVerdict.Allow, out receipt);
            True(session.Shift.DataExfilTriggerPending,
                 "a hired critical-gap data-access candidate plus the allowed hostile grant did not trigger");
        }

        private static void BreachBeforeGapHireTriggers()
        {
            var session = SessionWithGapHuman(82);
            string receipt;
            session.ApplyInboxVerdict(HostileGrantMail(), InboxVerdict.Allow, out receipt);
            True(!session.Shift.DataExfilTriggerPending, "access breach without a critical-gap hire triggered DataExfil");
            var committed = session.Stamp(Decision.Approve, null, 10);
            True(committed != null && session.Shift.DataExfilTriggerPending,
                 "the two-condition rule depended on which event happened first");
        }

        private static void TriggerSurvivesSaveAndIsOneShot()
        {
            var session = SessionWithGapHuman(83);
            session.Stamp(Decision.Approve, null, 10);
            string receipt;
            session.ApplyInboxVerdict(HostileGrantMail(), InboxVerdict.Allow, out receipt);
            var save = new SaveData();
            session.WriteTo(save);
            var restored = ShiftController.FromSave(save);
            True(restored.DataExfilTriggerPending && restored.CriticalGapDataAccessHireSeen &&
                 restored.GrantDatabaseAccessBreachSeen,
                 "pending skill/access chain was not preserved in save data");
            True(!restored.ConsumeDataExfilTriggerForNight(2) && restored.DataExfilTriggerPending,
                 "the trigger was consumed before the first eligible incident night");
            True(restored.ConsumeDataExfilTriggerForNight(4), "the next eligible night did not consume the trigger");
            True(restored.DataExfilTriggerUsed && !restored.DataExfilTriggerPending,
                 "consumed trigger state was not finalized");
            True(!restored.ConsumeDataExfilTriggerForNight(5), "one approved chain generated more than one forced incident");
        }

        private static void TriggeredPlanReusesExistingRules()
        {
            True(IncidentRules.ForNight(2, 9, 0, true) == IncidentKind.None,
                 "skill/access chain bypassed the no-incident-before-night-3 rule");
            True(IncidentRules.ForNight(4, 9, 0, true) == IncidentKind.DataExfil,
                 "triggered night did not select the existing DataExfil incident");
            var ordinary = IncidentRules.Plan(IncidentKind.DataExfil);
            var triggered = IncidentRules.Plan(IncidentKind.DataExfil, true);
            True(triggered.TriggeredBySkillGap, "triggered plan lacks its cause marker");
            True(triggered.Detail.Contains("HIRED TASK MISSED ACCESS CONTROL") && triggered.Detail.Length <= 72,
                 "cause receipt is absent or exceeds the existing detail budget: " + triggered.Detail);
            True(triggered.MaxDamage == ordinary.MaxDamage && triggered.Options.Length == ordinary.Options.Length,
                 "the trigger changed the existing incident's damage or answer count");
            for (int i = 0; i < 3; i++)
                True(triggered.Options[i] == ordinary.Options[i], "the trigger changed DataExfil answer " + i);
            var normalOutcome = IncidentRules.Answer(ordinary, IncidentResponse.CutTheFeed, "CUT THE FEED");
            var triggeredOutcome = IncidentRules.Answer(triggered, IncidentResponse.CutTheFeed, "CUT THE FEED");
            True(normalOutcome.Correct == triggeredOutcome.Correct &&
                 normalOutcome.TrustDelta == triggeredOutcome.TrustDelta &&
                 normalOutcome.DamageSuffered == triggeredOutcome.DamageSuffered &&
                 normalOutcome.CorruptionGained == triggeredOutcome.CorruptionGained,
                 "trigger changed the existing DataExfil response/pricing contract");
            bool foundUnchangedSeed = false;
            for (int seed = 0; seed < 50; seed++)
                if (IncidentRules.ForNight(4, seed, 0) != IncidentKind.DataExfil &&
                    IncidentRules.ForNight(4, seed, 0, false) == IncidentRules.ForNight(4, seed, 0))
                    foundUnchangedSeed = true;
            True(foundUnchangedSeed, "the no-trigger overload did not retain the original seeded incident selection");
        }
    }
}
