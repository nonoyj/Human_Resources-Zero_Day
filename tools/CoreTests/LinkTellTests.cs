using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class LinkTellTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("applicant_letters_no_longer_carry_security_links", ApplicantLettersNoLongerCarrySecurityLinks);
            yield return Check("staff_inbox_pair_uses_canonical_real_reference_and_reserved_hostile_host", StaffInboxPairIsSafeAndFair);
            yield return Check("full_link_host_comparison_is_visible_on_first_mail_sheet", FullLinkComparisonIsOnFirstSheet);
            yield return Check("refuse_or_report_before_simulation_blocks_all_link_effects", RefuseBeforeSimulationBlocks);
            yield return Check("simulation_is_local_and_hostile_effect_is_one_shot", SimulationIsOneShot);
            yield return Check("simulation_control_tracks_link_availability", SimulationControlTracksAvailability);
            yield return Check("carryover_deadlines_and_per_message_receipts_survive_save", CarryoverDeadlinesAndReceiptsPersist);
        }

        private static void ApplicantLettersNoLongerCarrySecurityLinks()
        {
            for (int seed = 1; seed <= 80; seed++)
            {
                var generator = new RunGenerator(seed);
                for (int day = 1; day <= 5; day++)
                    foreach (var applicant in generator.GenerateDay(day))
                    {
                        True(string.IsNullOrEmpty(applicant.applicationUrl), "generated applicant still has a URL: " + applicant.id);
                        True(string.IsNullOrEmpty(applicant.officialDomain), "generated applicant still has a link-comparison host: " + applicant.id);
                        True(!applicant.tellsPresent.Contains(TellCatalog.ApplicationLinkMismatch),
                             "application-link tell remains in applicant truth/scoring: " + applicant.id);
                        var letter = Paperwork.For(applicant, seed);
                        True(!letter.body.Contains("APPLICATION LINK:") && !letter.body.Contains("LINK HOST:") &&
                             !letter.body.Contains("OFFICIAL DOMAIN:"), "applicant letter still carries link-training copy");
                    }
            }
        }

        private static void StaffInboxPairIsSafeAndFair()
        {
            var all = ShippedMail();
            InboxItem safe = all.Find(x => x != null && x.id == "email_legit_it");
            InboxItem hostile = all.Find(x => x != null && x.id == "email_lookalike_it");
            True(safe != null && hostile != null, "the staff-originated training pair is missing");
            True(!safe.malicious && hostile.malicious, "safe/hostile polarity is wrong");
            True(InboxRules.LinkHost(safe.linkUrl) == "www.nist.gov" && safe.expectedDomain == "www.nist.gov",
                 "safe example is not the canonical NIST host");
            True(InboxRules.LinkHost(hostile.linkUrl).EndsWith(".invalid", StringComparison.Ordinal),
                 "hostile URL must be a reserved non-resolving .invalid host");
            True(hostile.expectedDomain == safe.expectedDomain, "pair does not share the same stated canonical host");
            True(InboxRules.FairnessProblem(hostile, safe) == string.Empty, "the link pair is not fair: " +
                 InboxRules.FairnessProblem(hostile, safe));
            True(InboxLoader.Reject(safe).Length == 0 && InboxLoader.Reject(hostile).Length == 0,
                 "the shipped link pair is rejected by the content loader");
            True(hostile.TellText.Contains("HTTPS alone"), "lesson does not explicitly reject HTTPS-as-trust");
        }

        private static void FullLinkComparisonIsOnFirstSheet()
        {
            var item = ShippedMail().Find(x => x != null && x.id == "email_lookalike_it");
            True(item != null, "hostile staff-link fixture is missing");
            var day = new InboxDay
            {
                Day = 2,
                Items = new List<InboxItem> { item },
                Answered = new List<InboxVerdict> { InboxVerdict.None },
                ArrivalDays = new List<int> { 2 },
                DeadlineDays = new List<int> { 2 },
                LinkOpened = new List<bool> { false },
                LinkReceipts = new List<string> { string.Empty },
                DeadlinePenaltyApplied = new List<bool> { false }
            };
            var rows = InboxRules.MailLines(day, InboxRules.GlassCols, InboxRules.GlassRows);
            string firstSheet = string.Empty;
            for (int i = 0; i < rows.Count && i < 2 + InboxRules.MailContentRowsFrom(
                     InboxRules.GlassFirstRow, InboxRules.GlassRows); i++)
                firstSheet += rows[i].Text + Environment.NewLine;
            True(firstSheet.Contains("EXPECT www.nist.gov"), "expected official host is not on sheet one");
            True(firstSheet.Contains("HOST nist-review.invalid"), "actual hostile host is not on sheet one: " + firstSheet.Replace(Environment.NewLine, " | "));
            string printedUrl = string.Empty;
            bool readingUrl = false;
            int firstSheetEnd = 2 + InboxRules.MailContentRowsFrom(InboxRules.GlassFirstRow, InboxRules.GlassRows);
            for (int i = 0; i < rows.Count && i < firstSheetEnd; i++)
            {
                string line = rows[i].Text ?? string.Empty;
                if (line.StartsWith("LINK ", StringComparison.Ordinal))
                {
                    readingUrl = true;
                    printedUrl += line.Substring(5).Trim();
                }
                else if (readingUrl && line.Length > 0 &&
                         !line.StartsWith("ADDR", StringComparison.Ordinal) &&
                         !line.StartsWith("SUBJ", StringComparison.Ordinal) &&
                         !line.StartsWith("PRESS", StringComparison.Ordinal) &&
                         !line.StartsWith("ANSWER", StringComparison.Ordinal))
                    printedUrl += line.Trim();
                else if (readingUrl) break;
            }
            True(printedUrl == item.linkUrl, "complete literal URL is not on sheet one; got '" + printedUrl + "'");
            True(InboxRules.SheetCount(day) >= 1, "link mail has no readable sheet");
        }

        private static void RefuseBeforeSimulationBlocks()
        {
            foreach (var verdict in new[] { InboxVerdict.Refuse, InboxVerdict.Report })
            {
                var day = OneMessage(true);
                day.Answered[0] = verdict;
                var result = InboxRules.SimulateLinkOpen(day, 0);
                True(!result.Opened && result.WasBlocked && result.Breach == 0 && result.TrustDelta == 0,
                     verdict + " before click did not block the simulation");
                True(!day.LinkOpened[0], "blocked simulation mutated clicked state");
            }
        }

        private static void SimulationIsOneShot()
        {
            var malicious = OneMessage(true);
            var first = InboxRules.SimulateLinkOpen(malicious, 0);
            True(first.Opened && first.Breach == 1 && first.TrustDelta == -10,
                 "hostile simulation did not produce its bounded in-game consequence");
            True(first.Receipt.Contains("NO SITE WAS OPENED"), "receipt fails to state external navigation was suppressed");
            var second = InboxRules.SimulateLinkOpen(malicious, 0);
            True(!second.Opened && second.WasBlocked && second.Breach == 0 && second.TrustDelta == 0,
                 "repeat simulation duplicated the compromise");

            var safe = OneMessage(false);
            var clean = InboxRules.SimulateLinkOpen(safe, 0);
            True(clean.Opened && clean.Breach == 0 && clean.TrustDelta == 0,
                 "safe official reference produced a security consequence");
            True(clean.Receipt.Contains("NAVIGATION SUPPRESSED"), "safe example does not suppress external navigation");
            True(!ApplicationOpenCallExists(), "game source contains a browser/navigation call for email links");
        }

        private static void SimulationControlTracksAvailability()
        {
            var day = OneMessage(false);
            var model = new HudModel
            {
                InboxOpen = true, InboxAvailable = true, InboxDay = day,
                InboxAnswered = false, InboxLinkAvailable = true
            };
            var pad = HudRules.Objects(model).Find(x => x.Id == HudId.InboxSimOpen);
            True(pad != null && pad.Clickable, "a link-bearing unanswered message has no live SIM OPEN pad");
            model.InboxLinkAvailable = false;
            pad = HudRules.Objects(model).Find(x => x.Id == HudId.InboxSimOpen);
            True(pad != null && !pad.Clickable, "SIM OPEN stays live without an available link");
            model.InboxAnswered = true;
            model.InboxLinkAvailable = true;
            pad = HudRules.Objects(model).Find(x => x.Id == HudId.InboxSimOpen);
            True(pad != null && !pad.Clickable, "SIM OPEN remains dead after the email is answered");
        }

        private static void CarryoverDeadlinesAndReceiptsPersist()
        {
            var safe = OneMessage(false).Items[0];
            var hostile = OneMessage(true).Items[0];
            var fyi = new InboxItem
            {
                id = "fyi-fixture", kind = "legit", from = "OFFICE NOTICE", subject = "Building notice",
                body = "The west lift will be serviced on Friday; no action or reply is needed.",
                malicious = false, requiresResponse = false
            };
            var day = new InboxDay
            {
                Day = 2,
                Items = new List<InboxItem> { safe, hostile, fyi },
                Answered = new List<InboxVerdict> { InboxVerdict.None, InboxVerdict.None, InboxVerdict.None },
                ArrivalDays = new List<int> { 2, 2, 2 },
                DeadlineDays = new List<int> { 2, 2, 2 },
                LinkOpened = new List<bool> { false, false, false },
                LinkReceipts = new List<string> { string.Empty, string.Empty, string.Empty },
                DeadlinePenaltyApplied = new List<bool> { false, false, false }
            };
            True(day.Unanswered == 2, "FYI mail incorrectly counts as actionable backlog");
            True(InboxRules.DeadlineLine(day, 2, 2) == "FYI - NO REPLY REQUIRED", "FYI does not say no reply required");
            var safeOpen = InboxRules.SimulateLinkOpen(day, 0);
            var hostileOpen = InboxRules.SimulateLinkOpen(day, 1);
            True(safeOpen.Opened && hostileOpen.Opened, "two distinct link simulations did not both run");
            True(day.LinkReceiptAt(0) != day.LinkReceiptAt(1), "per-message simulation receipts overwrote each other");
            int cost = InboxRules.ApplyMissedDeadlines(day, 3);
            True(cost == -4, "two actionable missed deadlines should cost exactly -4 trust; got " + cost);
            True(InboxRules.ApplyMissedDeadlines(day, 4) == 0, "missed-deadline cost repeated on a later day");
            True(InboxRules.DeadlineLine(day, 0, 3).Contains("ONCE"), "overdue display does not state the one-time charge");
            True(InboxRules.DeadlineReceiptLine(2, -4) == "MISSED 2 DEADLINES. TRUST -4 (ONCE).",
                 "summary receipt does not report exact missed-deadline count and trust delta");

            var pool = new List<InboxItem> { safe, hostile };
            int missed;
            var next = InboxRules.BuildWithCarryover(77, 3, pool, InboxRules.SaveState(day), out missed);
            True(missed == 0, "a persisted deadline charge was charged again when carrying forward");
            int safeIndex = next.Items.FindIndex(x => x.id == safe.id);
            int hostileIndex = next.Items.FindIndex(x => x.id == hostile.id);
            True(safeIndex >= 0 && hostileIndex >= 0, "unanswered actionable messages did not carry to day 3");
            True(next.LinkReceiptAt(safeIndex) == day.LinkReceiptAt(0) &&
                 next.LinkReceiptAt(hostileIndex) == day.LinkReceiptAt(1),
                 "multiple simulation receipts were not restored to their own messages");
            True(next.Items.FindIndex(x => x.id == fyi.id) < 0, "FYI mail was incorrectly carried as an actionable backlog item");

            var overdueUnpaid = new InboxDay
            {
                Day = 2,
                Items = new List<InboxItem> { safe },
                Answered = new List<InboxVerdict> { InboxVerdict.None },
                ArrivalDays = new List<int> { 2 },
                DeadlineDays = new List<int> { 2 },
                LinkOpened = new List<bool> { false },
                LinkReceipts = new List<string> { string.Empty },
                DeadlinePenaltyApplied = new List<bool> { false }
            };
            var chargedNextDay = InboxRules.BuildWithCarryover(77, 3, pool,
                InboxRules.SaveState(overdueUnpaid), out missed);
            True(missed == 1, "first day past deadline did not produce a positive one-message receipt count");
            int chargedIndex = chargedNextDay.Items.FindIndex(x => x.id == safe.id);
            True(chargedIndex >= 0 && chargedNextDay.DeadlinePenaltyApplied[chargedIndex],
                 "late message was not marked charged before its cost receipt was saved");

            var resumed = InboxRules.BuildWithCarryover(77, 3, pool, InboxRules.SaveState(next), out missed);
            True(missed == 0 && resumed.LinkReceiptAt(safeIndex) == day.LinkReceiptAt(0) &&
                 resumed.LinkReceiptAt(hostileIndex) == day.LinkReceiptAt(1),
                 "same-day save/resume lost per-message link receipts or recharged deadlines");
        }

        private static bool ApplicationOpenCallExists()
        {
            string root = HelpPageTests.RepoRoot();
            foreach (var file in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "unity/Assets/Scripts"), "*.cs",
                                                                  System.IO.SearchOption.AllDirectories))
            {
                string text = System.IO.File.ReadAllText(file);
                if (text.Contains("Application.OpenURL(") || text.Contains("Process.Start(") ||
                    text.Contains("UnityWebRequest.Get(") && text.Contains("linkUrl")) return true;
            }
            return false;
        }

        private static List<InboxItem> ShippedMail()
        {
            var all = new List<InboxItem>();
            string dir = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "content/emails");
            foreach (var file in System.IO.Directory.GetFiles(dir, "*.json"))
                all.Add(UnityEngine.JsonUtility.FromJson<InboxItem>(System.IO.File.ReadAllText(file)));
            return all;
        }

        private static InboxDay OneMessage(bool malicious)
        {
            var item = new InboxItem
            {
                id = malicious ? "hostile-fixture" : "safe-fixture",
                kind = malicious ? "lookalike_domain" : "legit",
                from = "SECURITY DESK",
                fromAddress = "security@company-hr.example",
                subject = "REFERENCE",
                body = "A clearly readable training message.",
                malicious = malicious,
                linkUrl = malicious ? "https://check.training.invalid/verify" : "https://www.nist.gov",
                expectedDomain = malicious ? "www.nist.gov" : "www.nist.gov",
                tell = malicious ? new InboxTell { id = "host", textSurface = "THE HOST DOES NOT MATCH." } : null
            };
            return new InboxDay
            {
                Day = 2,
                Items = new List<InboxItem> { item },
                Answered = new List<InboxVerdict> { InboxVerdict.None },
                ArrivalDays = new List<int> { 2 },
                DeadlineDays = new List<int> { 2 },
                LinkOpened = new List<bool> { false },
                DeadlinePenaltyApplied = new List<bool> { false }
            };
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
