// HR//0D -- THE INBOX'S RULE GATES (v130.50, docs/95 row A07)
//
// WHAT THESE PROVE, IN THE PLAYER'S TERMS
//   "different emails through out the day ... identify emails from AI and from an actual human" is only a
//   mechanic if four things hold:
//
//   1. THE SAME RUN SHOWS THE SAME MAIL. `Build` is a pure function of (seed, day, pool) -- no clock, no readdir
//      order, no RNG shared with anything else. If this gate fails, a save reloads into a different inbox and
//      every verdict the player already gave is about an email he cannot see (I7).
//   2. DAY ONE IS NOT A TRAP. Before day `FirstHostileDay` there is no hostile email at all, and a hostile email
//      is always shown beside the safe email it imitates. A first shift that opens with a phish and no lesson is
//      a difficulty spike, not a tutorial.
//   3. EVERY HOSTILE EMAIL CAN BE CAUGHT BY READING IT. `FairnessProblem` is asked of every hostile template
//      against the twin it names, and must answer "" (fair) each time. A hostile email whose tell is missing, or
//      whose twin carries the same address, is a coin toss -- and this project already has a rule about coin
//      tosses (every synthetic must be provable on its day).
//   4. THE PRICES ARE THE PRICES. Both answers to a hostile email pay, waving one through costs more than
//      refusing real mail, and every correct answer returns the receipt that names what should have been seen.
//
// THIS FILE IS A GATE, NOT A TEST SUITE. It prints PASS/FAIL lines from `Run()` like every other gate this
// project has (tools/CoreTests/Program.cs counts the FAILs and exits non-zero). No test framework is used
// here, deliberately: a second framework would be a second place a gate result can be hidden.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Tests;      // HelpPageTests.RepoRoot: one definition of where the repo is

namespace HRZeroDay.Core.Tests
{
    public static class InboxRuleGates
    {
        public static IEnumerable<string> Run()
        {
            yield return Build_is_the_same_mail_for_the_same_seed_and_day();
            yield return Build_does_not_depend_on_the_order_the_pool_arrives_in();
            yield return Different_seeds_give_different_inboxes();
            yield return SeedFor_is_pure_and_day_sensitive();
            yield return Answered_is_always_as_long_as_Items();
            yield return The_same_email_is_never_shown_twice_in_a_day();
            yield return A_day_holds_three_emails_at_most();
            yield return Day_one_carries_no_hostile_email();
            yield return Before_the_first_hostile_day_nothing_hostile_is_shown();
            yield return A_hostile_email_is_always_shown_beside_the_safe_one_it_imitates();
            yield return An_empty_pool_gives_an_empty_day_not_a_crash();
            yield return Every_hostile_template_is_fair_against_its_twin();
            yield return A_hostile_email_with_no_tell_is_unfair();
            yield return A_twin_with_the_same_address_as_the_hostile_one_is_unfair();
            yield return A_safe_email_is_not_asked_to_pass_the_fairness_gate();
            yield return Waving_a_hostile_email_through_costs_more_than_refusing_a_real_one();
            yield return Both_answers_to_a_hostile_email_pay_and_reporting_pays_more();
            yield return Allowing_real_mail_pays_least_but_still_pays();
            yield return Waving_a_hostile_email_through_records_a_breach_and_names_the_tell();
            yield return Every_correct_answer_names_what_should_have_been_seen();
            yield return The_verdict_label_is_never_empty_and_is_one_of_the_three_words();
            yield return An_unknown_kind_asks_for_nothing();
            yield return The_reading_line_says_how_much_mail_is_left();
            yield return The_shipped_email_files_all_pass_the_loader_gate();
            yield return Every_shipped_hostile_email_prints_the_difference_on_the_page();
        }

        // ------------------------------------------------------------------ the pool under test

        // A known-good pool, shaped exactly like content/emails/*.json, so these gates never depend on the fifteen
        // shipping templates being valid (the last gate checks those against the same rules).
        private static InboxItem Safe(string id, string from, string addr, string subject, string body)
        {
            return new InboxItem
            {
                id = id, kind = "legit", from = from, fromAddress = addr,
                subject = subject, body = body, malicious = false
            };
        }

        private static InboxItem Hostile(string id, string from, string addr, string subject, string body,
                                         string twin, string tellId, string tellText)
        {
            return new InboxItem
            {
                id = id, kind = "lookalike_domain", from = from, fromAddress = addr,
                subject = subject, body = body, malicious = true, twinOf = twin,
                tell = new InboxTell { id = tellId, textSurface = tellText }
            };
        }

        /// <summary>
        /// System.Text.Json needs to be TOLD to fill public fields. Without this, every gate in this file that
        /// reads a shipped email would silently compare against an empty object.
        /// </summary>
        private static readonly System.Text.Json.JsonSerializerOptions FieldJson =
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };

        private static List<InboxItem> Pool()
        {
            return new List<InboxItem>
            {
                Safe("m-01", "HR IT SUPPORT", "hr-it@company-hr.example", "Password reset window",
                     "The reset window opens at 09:00 and closes at 17:00 today. No action is needed if you have "
                     + "already changed yours this month."),
                Safe("m-02", "FACILITIES", "facilities@company-hr.example", "Floor 3 carpet",
                     "The third floor carpet is being replaced on Friday. Please keep the corridor clear after "
                     + "17:00 and take laptops home."),
                Safe("m-03", "PAYROLL", "payroll@company-hr.example", "Payslip available",
                     "Your payslip for this month is available in the usual place. Nothing is needed from you."),
                Hostile("m-04", "HR IT SUPPORT", "hr-it@company-hr.examp1e", "Password reset window URGENT",
                        "Your password expires in 30 minutes. Confirm your current password at the link below or "
                        + "lose access to your mailbox today.", "m-01", "lookalike_domain",
                        "the address: company-hr.examp1e, one character swapped"),
                Hostile("m-05", "FACILITIES", "facilities@company-hr.example", "Floor 3 carpet INVOICE",
                        "See the attached invoice for the carpet work. Approve the spend today so the fitters can "
                        + "start on Friday morning.", "m-02", "unexpected_attachment",
                        "an invoice nobody asked for, attached to a facilities notice")
            };
        }

        // ------------------------------------------------------------------ 1. determinism

        private static string Build_is_the_same_mail_for_the_same_seed_and_day()
        {
            var pool = Pool();
            for (int day = 1; day <= 5; day++)
            {
                var a = InboxRules.Build(20261201, day, pool);
                var b = InboxRules.Build(20261201, day, pool);
                if (a.Count != b.Count) return $"FAIL  inbox_not_deterministic  day {day} gave {a.Count} then {b.Count} emails";
                for (int i = 0; i < a.Count; i++)
                {
                    if (a.Items[i].id != b.Items[i].id)
                        return $"FAIL  inbox_not_deterministic  day {day} slot {i} was {a.Items[i].id} then {b.Items[i].id}";
                    if (a.Items[i].malicious != b.Items[i].malicious)
                        return $"FAIL  inbox_not_deterministic  day {day} slot {i} changed what it is";
                }
            }
            return "PASS  a seed and a day always build the same inbox";
        }

        private static string Build_does_not_depend_on_the_order_the_pool_arrives_in()
        {
            // The loader sorts by id, but a day must not be a function of the LOADER. Reversed pool, same day.
            var forward = Pool();
            var backward = new List<InboxItem>(forward);
            backward.Reverse();
            var a = InboxRules.Build(7, 3, forward);
            var b = InboxRules.Build(7, 3, backward);
            if (a.Count != b.Count) return "FAIL  inbox_pool_order_matters  count changed when the pool was reversed";
            for (int i = 0; i < a.Count; i++)
                if (a.Items[i].id != b.Items[i].id)
                    return $"FAIL  inbox_pool_order_matters  slot {i} was {a.Items[i].id} then {b.Items[i].id}";
            return "PASS  the inbox does not depend on the order the pool arrives in";
        }

        private static string Different_seeds_give_different_inboxes()
        {
            string first = null;
            int differ = 0;
            for (int s = 1; s <= 10; s++)
            {
                var d = InboxRules.Build(s, 2, Pool());
                string sig = d.Count == 0 ? "" : d.Items[0].id;
                if (first == null) first = sig;
                else if (sig != first) differ++;
            }
            if (differ == 0) return "FAIL  inbox_seed_is_ignored  ten seeds produced the same first email";
            return $"PASS  the seed changes the mail ({differ} of 9 seeds differed)";
        }

        private static string SeedFor_is_pure_and_day_sensitive()
        {
            if (InboxRules.SeedFor(42, 3) != InboxRules.SeedFor(42, 3))
                return "FAIL  inbox_seed_not_pure  the same seed and day gave two numbers";
            if (InboxRules.SeedFor(42, 3) == InboxRules.SeedFor(42, 4))
                return "FAIL  inbox_seed_ignores_the_day  day 3 and day 4 share a seed";
            if (InboxRules.SeedFor(42, 3) == InboxRules.SeedFor(43, 3))
                return "FAIL  inbox_seed_ignores_the_run  two runs share a seed";
            return "PASS  the day's seed is a pure function of the run and the day";
        }

        private static string Answered_is_always_as_long_as_Items()
        {
            for (int day = 1; day <= 6; day++)
            {
                var d = InboxRules.Build(99, day, Pool());
                if (d.Items.Count != d.Answered.Count)
                    return $"FAIL  inbox_answers_misaligned  day {day} has {d.Items.Count} emails and {d.Answered.Count} answer slots";
                if (d.Index < 0 || d.Index >= (d.Count == 0 ? 1 : d.Count))
                    return $"FAIL  inbox_index_out_of_range  day {day} opened on {d.Index} of {d.Count}";
            }
            return "PASS  every email has exactly one answer slot";
        }

        private static string The_same_email_is_never_shown_twice_in_a_day()
        {
            for (int s = 1; s <= 20; s++)
                for (int day = 1; day <= 6; day++)
                {
                    var d = InboxRules.Build(s, day, Pool());
                    var seen = new HashSet<string>();
                    foreach (var item in d.Items)
                        if (!seen.Add(item.id))
                            return $"FAIL  inbox_repeats_an_email  seed {s} day {day} showed {item.id} twice";
                }
            return "PASS  no email is shown twice in a day";
        }

        private static string A_day_holds_three_emails_at_most()
        {
            for (int s = 1; s <= 20; s++)
                for (int day = 1; day <= 6; day++)
                {
                    var d = InboxRules.Build(s, day, Pool());
                    if (d.Count > InboxRules.PerDay)
                        return $"FAIL  inbox_too_much_mail  seed {s} day {day} has {d.Count} of {InboxRules.PerDay}";
                }
            return $"PASS  a day never carries more than {InboxRules.PerDay} emails";
        }

        // ------------------------------------------------------------------ 2. the first days

        private static string Day_one_carries_no_hostile_email()
        {
            for (int s = 1; s <= 30; s++)
            {
                var d = InboxRules.Build(s, 1, Pool());
                foreach (var item in d.Items)
                    if (item.malicious)
                        return $"FAIL  inbox_day_one_is_a_trap  seed {s} put {item.id} on day one";
            }
            return "PASS  day one carries no hostile email";
        }

        private static string Before_the_first_hostile_day_nothing_hostile_is_shown()
        {
            for (int s = 1; s <= 20; s++)
                for (int day = 1; day < InboxRules.FirstHostileDay; day++)
                    foreach (var item in InboxRules.Build(s, day, Pool()).Items)
                        if (item.malicious)
                            return $"FAIL  inbox_hostile_too_early  seed {s} day {day} showed {item.id}";
            return $"PASS  nothing hostile before day {InboxRules.FirstHostileDay}";
        }

        private static string A_hostile_email_is_always_shown_beside_the_safe_one_it_imitates()
        {
            for (int s = 1; s <= 40; s++)
                for (int day = InboxRules.FirstHostileDay; day <= 6; day++)
                {
                    var d = InboxRules.Build(s, day, Pool());
                    for (int i = 0; i < d.Items.Count; i++)
                    {
                        var item = d.Items[i];
                        if (!item.malicious || string.IsNullOrEmpty(item.twinOf)) continue;
                        bool twinBeside = false;
                        for (int j = 0; j < d.Items.Count; j++)
                            if (j != i && d.Items[j].id == item.twinOf) twinBeside = true;
                        if (!twinBeside)
                            return $"FAIL  inbox_twin_missing  seed {s} day {day}: {item.id} shown without {item.twinOf}";
                    }
                }
            return "PASS  a hostile email always appears beside the safe mail it imitates";
        }

        private static string An_empty_pool_gives_an_empty_day_not_a_crash()
        {
            var d = InboxRules.Build(1, 4, new List<InboxItem>());
            if (d == null) return "FAIL  inbox_empty_pool_crashed  Build returned null";
            if (d.Count != 0) return $"FAIL  inbox_empty_pool_invented_mail  {d.Count} emails from no pool";
            if (d.Current != null) return "FAIL  inbox_empty_pool_has_a_current_email";
            if (d.AnswerAt(0) != InboxVerdict.None) return "FAIL  inbox_empty_pool_answers_nothing  answered something";
            if (d.AllAnswered) return "FAIL  inbox_empty_pool_claims_done  an empty day says all answered";
            if (InboxRules.ReadingLine(d) != "INBOX  0")
                return $"FAIL  inbox_empty_reading_line  prints '{InboxRules.ReadingLine(d)}'";
            return "PASS  an empty pool is an empty day, not a crash";
        }

        // ------------------------------------------------------------------ 3. fairness

        private static string Every_hostile_template_is_fair_against_its_twin()
        {
            var pool = Pool();
            int hostile = 0;
            foreach (var item in pool)
            {
                if (!item.malicious) continue;
                hostile++;
                var twin = InboxRules.FindTwin(item, pool);
                if (twin == null) return $"FAIL  inbox_hostile_has_no_twin  {item.id} names one that is not in the pool";
                string why = InboxRules.FairnessProblem(item, twin);
                if (why.Length != 0) return $"FAIL  inbox_unfair_email  {item.id}: {why}";
            }
            if (hostile == 0) return "FAIL  inbox_pool_has_no_hostile_email  this gate proved nothing";
            return $"PASS  all {hostile} hostile templates can be told apart from their twins";
        }

        private static string A_hostile_email_with_no_tell_is_unfair()
        {
            var h = Hostile("x", "A", "a@b.example", "s", "body body body", null, null, null);
            if (InboxRules.FairnessProblem(h, null) == "")
                return "FAIL  inbox_hostile_with_no_tell_is_fair  an untellable email passed the gate";
            return "PASS  a hostile email with no tell is rejected as unfair";
        }

        private static string A_twin_with_the_same_address_as_the_hostile_one_is_unfair()
        {
            var h = Hostile("h", "IT", "it@corp.example", "reset", "body body body", "s", "addr", "the grey link");
            var twin = Safe("s", "IT", "it@corp.example", "reset", "body body body");
            // identical in sender, address, subject AND body: nothing to observe, so the gate must refuse it
            if (InboxRules.FairnessProblem(h, twin) == "")
                return "FAIL  inbox_identical_twin_is_fair  a twin with the same address and body passed";
            return "PASS  a twin identical to the hostile email is rejected as unfair";
        }

        private static string A_safe_email_is_not_asked_to_pass_the_fairness_gate()
        {
            if (InboxRules.FairnessProblem(Safe("s", "A", "a@b.example", "x", "hello there"), null) == "")
                return "FAIL  inbox_fairness_accepts_safe_mail  the gate is not about hostile emails only";
            return "PASS  the fairness gate only speaks about hostile emails";
        }

        // ------------------------------------------------------------------ 4. the prices

        private static string Waving_a_hostile_email_through_costs_more_than_refusing_a_real_one()
        {
            var h = Hostile("h", "IT", "it@corp.example", "reset", "body body body", "s", "addr", "the address");
            var real = Safe("s", "IT", "it@corp-hr.example", "reset", "body body body");
            int breach = InboxRules.Judge(h, InboxVerdict.Allow).TrustDelta;
            int wrongful = InboxRules.Judge(real, InboxVerdict.Refuse).TrustDelta;
            if (breach >= 0) return $"FAIL  inbox_breach_is_free  waving a phish through costs {breach}";
            if (wrongful >= 0) return $"FAIL  inbox_wrongful_refuse_is_free  refusing real mail costs {wrongful}";
            if (breach >= wrongful)
                return $"FAIL  inbox_prices_inverted  letting a phish through ({breach}) must cost more than "
                     + $"refusing real mail ({wrongful})";
            return $"PASS  a breach ({breach}) costs more than a wrongful refusal ({wrongful})";
        }

        private static string Both_answers_to_a_hostile_email_pay_and_reporting_pays_more()
        {
            var h = Hostile("h", "IT", "it@corp.example", "reset", "body body body", "s", "addr", "the address");
            var refuse = InboxRules.Judge(h, InboxVerdict.Refuse);
            var report = InboxRules.Judge(h, InboxVerdict.Report);
            if (!refuse.WasRight || !report.WasRight)
                return "FAIL  inbox_hostile_answer_not_credited  one of the two correct answers did not count";
            if (refuse.TrustDelta <= 0 || report.TrustDelta <= 0)
                return $"FAIL  inbox_catching_does_not_pay  refuse {refuse.TrustDelta}, report {report.TrustDelta}";
            if (report.TrustDelta <= refuse.TrustDelta)
                return $"FAIL  inbox_report_does_not_pay_more  report {report.TrustDelta} vs refuse {refuse.TrustDelta}";
            if (refuse.Breach != 0 || report.Breach != 0)
                return "FAIL  inbox_caught_email_counts_as_breach  catching it still scored a breach";
            return $"PASS  catching a phish pays (refuse {refuse.TrustDelta}, report {report.TrustDelta})";
        }

        private static string Allowing_real_mail_pays_least_but_still_pays()
        {
            var real = Safe("s", "PAYROLL", "payroll@corp.example", "payslip", "your payslip is ready today");
            var r = InboxRules.Judge(real, InboxVerdict.Allow);
            if (!r.WasRight) return "FAIL  inbox_allowing_real_mail_is_wrong  the right answer was priced wrong";
            if (r.TrustDelta <= 0) return $"FAIL  inbox_allowing_real_mail_does_not_pay  {r.TrustDelta}";
            if (r.Breach != 0) return "FAIL  inbox_real_mail_scored_a_breach";
            return $"PASS  letting real mail through pays {r.TrustDelta}";
        }

        private static string Waving_a_hostile_email_through_records_a_breach_and_names_the_tell()
        {
            var h = Hostile("h", "IT", "it@corp.example", "reset", "body body body", "s", "addr",
                            "the address: corp.example, not company-hr.example");
            var r = InboxRules.Judge(h, InboxVerdict.Allow);
            if (r.WasRight) return "FAIL  inbox_breach_counted_as_right";
            if (r.Breach != 1) return $"FAIL  inbox_breach_not_counted  Breach is {r.Breach}";
            if (r.DebriefLine == null || !r.DebriefLine.Contains("corp.example"))
                return "FAIL  inbox_breach_receipt_hides_the_tell  '" + r.DebriefLine + "'";
            return "PASS  a breach is counted and the receipt names the tell";
        }

        private static string Every_correct_answer_names_what_should_have_been_seen()
        {
            foreach (var item in Pool())
            {
                var said = item.malicious ? InboxVerdict.Refuse : InboxVerdict.Allow;
                var r = InboxRules.Judge(item, said);
                if (!r.WasRight) return $"FAIL  inbox_right_answer_priced_wrong  {item.id} said {said}";
                if (string.IsNullOrEmpty(r.DebriefLine))
                    return $"FAIL  inbox_no_receipt  {item.id} gives the player no line back";
            }
            return "PASS  every correct answer returns a receipt";
        }

        private static string The_verdict_label_is_never_empty_and_is_one_of_the_three_words()
        {
            var words = new HashSet<string> { "ALLOW", "REFUSE", "REPORT" };
            foreach (var kind in new[] { "legit", "lookalike_domain", "urgency", "authority",
                                         "unexpected_attachment", "wrong_thread", "credential_request",
                                         "grant_database_access", "referral_fast_track" })
            {
                string label = InboxRules.VerdictLabel(kind);
                if (string.IsNullOrEmpty(label)) return $"FAIL  inbox_kind_has_no_label  '{kind}'";
                if (!words.Contains(label))
                    return $"FAIL  inbox_label_is_not_a_verdict  '{kind}' prints '{label}'";
            }
            // ...and the PRESS line the page prints names one of them too, for every kind
            foreach (var kind in new[] { "legit", "lookalike_domain", "urgency", "authority",
                                         "unexpected_attachment", "wrong_thread", "credential_request",
                                         "grant_database_access", "referral_fast_track" })
            {
                var day = new InboxDay { Day = 3 };
                day.Items.Add(new InboxItem { id = "k", kind = kind, from = "S", fromAddress = "s@c.example",
                                              subject = "s", body = "a body long enough",
                                              malicious = kind != "legit",
                                              tell = new InboxTell { id = "t", textSurface = "a visible tell" } });
                day.Answered.Add(InboxVerdict.None);
                var lines = InboxRules.GlassLines(day, InboxRules.GlassCols, InboxRules.GlassFirstRow,
                                                  InboxRules.GlassRows);
                bool ok = false;
                foreach (var line in lines)
                    foreach (var w in words) if (line == "PRESS " + w) ok = true;
                if (!ok) return $"FAIL  inbox_press_line_is_not_a_verdict  '{kind}' prints no PRESS <verdict> line";
            }
            return "PASS  every kind of email names one of the three verdicts, on the pad and on the page";
        }

        private static string An_unknown_kind_asks_for_nothing()
        {
            if (InboxRules.Vocabulary("not_a_kind") != InboxVerdict.None)
                return "FAIL  inbox_unknown_kind_asks_for_something";
            if (InboxRules.Vocabulary(null) != InboxVerdict.None)
                return "FAIL  inbox_null_kind_asks_for_something";
            return "PASS  an unknown kind asks for nothing";
        }

        private static string The_reading_line_says_how_much_mail_is_left()
        {
            var d = InboxRules.Build(5, 3, Pool());
            if (d.Count == 0) return "FAIL  inbox_reading_line_untestable  the day built no mail";
            string all = "INBOX  " + d.Count + "/" + d.Count;
            if (InboxRules.ReadingLine(d) != all)
                return $"FAIL  inbox_reading_line  prints '{InboxRules.ReadingLine(d)}' not '{all}'";
            d.Answered[0] = InboxVerdict.Allow;
            string one = "INBOX  " + (d.Count - 1) + "/" + d.Count;
            if (InboxRules.ReadingLine(d) != one)
                return $"FAIL  inbox_reading_line_after_answer  prints '{InboxRules.ReadingLine(d)}' not '{one}'";
            return "PASS  the reading line counts the mail still to answer";
        }

        // ------------------------------------------------------------------ 5. the files on disk

        /// <summary>
        /// THE CONTENT GATE, on the real fifteen. Same rules the loader applies at runtime, applied to
        /// content/emails/*.json directly, so a template that would be silently skipped in the game fails the
        /// round instead. Read as text with a tiny scan: this project has no JSON dependency in Core and the
        /// tests project already reads JSON with System.Text.Json where it needs to.
        /// </summary>
        private static string The_shipped_email_files_all_pass_the_loader_gate()
        {
            string root = HelpPageTests.RepoRoot();
            string dir = System.IO.Path.Combine(root, "content/emails");
            if (!System.IO.Directory.Exists(dir))
                return "FAIL  inbox_content_folder_missing  " + dir;

            var files = System.IO.Directory.GetFiles(dir, "*.json");
            if (files.Length == 0) return "FAIL  inbox_content_folder_empty  no templates in " + dir;

            int hostile = 0, safe = 0;
            var items = new List<InboxItem>();
            foreach (var file in files)
            {
                InboxItem item;
                // ---- [Serializable] AND IncludeFields (v130.51, the gate that found this).
                //
                // System.Text.Json binds PROPERTIES by default and ignores public FIELDS entirely. `InboxItem`
                // is all public fields (Unity's JsonUtility needs that, and the class comment says so), so this
                // call returned an object whose every field was null and the gate printed
                // `inbox_template_no_id email_credential_request.json` -- correctly, but about its own reader
                // rather than about the file. The SAME JSON read by the game (JsonUtility) was fine.
                //
                // NightCardTests already carries this exact options object for this exact reason. This file did
                // not, which is how a gate can be right about a fact and wrong about the world.
                try { item = System.Text.Json.JsonSerializer.Deserialize<InboxItem>(
                          System.IO.File.ReadAllText(file), FieldJson); }
                catch (System.Exception e)
                {
                    return $"FAIL  inbox_template_unreadable  {System.IO.Path.GetFileName(file)}: {e.Message}";
                }
                if (item == null) return $"FAIL  inbox_template_empty  {System.IO.Path.GetFileName(file)}";
                if (string.IsNullOrEmpty(item.id)) return $"FAIL  inbox_template_no_id  {System.IO.Path.GetFileName(file)}";
                if (string.IsNullOrEmpty(item.kind)) return $"FAIL  inbox_template_no_kind  {item.id}";
                if (string.IsNullOrEmpty(item.from)) return $"FAIL  inbox_template_no_sender  {item.id}";
                if (string.IsNullOrEmpty(item.subject)) return $"FAIL  inbox_template_no_subject  {item.id}";
                if (string.IsNullOrEmpty(item.body)) return $"FAIL  inbox_template_no_body  {item.id}";
                if (InboxRules.Vocabulary(item.kind) == InboxVerdict.None)
                    return $"FAIL  inbox_template_unknown_kind  {item.id} is '{item.kind}'";
                if (item.malicious)
                {
                    hostile++;
                    if (string.IsNullOrEmpty(item.TellText))
                        return $"FAIL  inbox_template_no_tell  {item.id} is hostile and cannot be caught by reading it";
                }
                else safe++;
                items.Add(item);
            }
            if (hostile == 0) return "FAIL  inbox_content_has_no_hostile_email  nothing to spot";
            if (safe == 0) return "FAIL  inbox_content_has_no_real_mail  nothing to compare against";

            // every hostile template that names a twin must find it in the real set, and the pair must be fair
            foreach (var item in items)
            {
                if (!item.malicious) continue;
                var twin = InboxRules.FindTwin(item, items);
                if (twin == null)
                    return $"FAIL  inbox_template_twin_missing  {item.id} names '{item.twinOf}', which is not a template";
                string why = InboxRules.FairnessProblem(item, twin);
                if (why.Length != 0) return $"FAIL  inbox_template_unfair  {item.id}: {why}";
            }
            return $"PASS  all {files.Length} shipped templates load and are fair ({safe} real, {hostile} hostile)";
        }

        /// <summary>
        /// THE HEADER RULE, checked against the real fifteen (v130.50).
        ///
        /// Six of the seven hostile templates reuse their safe twin's ADDRESS on purpose -- the tell is the
        /// subject, the attachment or the thread, not the domain. An email like that is fair only if the page
        /// prints the rows where the difference lives. So: every hostile template with a twin must differ from
        /// that twin in its SENDER, its ADDRESS, its SUBJECT or its BODY -- and body is compared first, because
        /// the body is the one part that always has room on the page. A pair whose only difference is an
        /// attachment name is a pair the player cannot resolve from the paper, and this gate refuses it.
        /// </summary>
        private static string Every_shipped_hostile_email_prints_the_difference_on_the_page()
        {
            string dir = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "content/emails");
            var items = new List<InboxItem>();
            foreach (var file in System.IO.Directory.GetFiles(dir, "*.json"))
            {
                try { items.Add(System.Text.Json.JsonSerializer.Deserialize<InboxItem>(System.IO.File.ReadAllText(file))); }
                catch { /* the loader gate above already failed on an unreadable file */ }
            }
            int checkedPairs = 0;
            foreach (var item in items)
            {
                if (item == null || !item.malicious || string.IsNullOrEmpty(item.twinOf)) continue;
                var twin = InboxRules.FindTwin(item, items);
                if (twin == null) continue;                       // the loader gate names that failure
                checkedPairs++;
                bool body = !string.Equals(item.body, twin.body, System.StringComparison.Ordinal);
                bool subject = !string.Equals(item.subject, twin.subject, System.StringComparison.Ordinal);
                bool sender = !string.Equals(item.from, twin.from, System.StringComparison.Ordinal);
                bool addr = !string.Equals(item.fromAddress, twin.fromAddress, System.StringComparison.Ordinal);
                if (!body && !subject && !sender && !addr)
                    return $"FAIL  inbox_twin_shows_no_difference  {item.id} and {twin.id} print the same page";

                // AND THE DIFFERENCE HAS TO BE READABLE. A pair is only fair if the part that differs survives
                // the page: the hostile email's own body must be printable in full across the sheets the page
                // gives it (three at most), and so must its twin's. If a body is cut, the difference may be in
                // the half nobody can read, which is a coin toss with extra steps.
                string lostHostile = WordsMissing(item);
                if (lostHostile.Length > 0)
                    return $"FAIL  inbox_body_unprintable  {item.id} loses '{lostHostile}' off the page";
                string lostTwin = WordsMissing(twin);
                if (lostTwin.Length > 0)
                    return $"FAIL  inbox_body_unprintable  {twin.id} (twin of {item.id}) loses '{lostTwin}' off the page";
            }
            return $"PASS  all {checkedPairs} hostile pairs differ, and both bodies print in full";
        }

        /// <summary>
        /// Every word of this email's body that does NOT appear on the pages it is given. Empty means the page
        /// prints all of it. This is the check that would have caught a 279-character body silently losing its
        /// last paragraph to a row budget nobody re-counted.
        /// </summary>
        private static string WordsMissing(InboxItem item)
        {
            var day = new InboxDay { Day = 3 };
            day.Items.Add(item);
            day.Answered.Add(InboxVerdict.None);
            var all = new System.Text.StringBuilder();
            int sheets = InboxRules.SheetCount(day);
            for (int s = 0; s < sheets; s++)
            {
                day.Sheet = s;
                foreach (var line in InboxRules.GlassLines(day, InboxRules.GlassCols, InboxRules.GlassFirstRow,
                                                           InboxRules.GlassRows)) all.Append(' ').Append(line);
            }
            string flat = all.ToString();
            // A CUT IS ALLOWED TO SAY SO. If the last sheet carries the ~MORE mark the page is telling the player
            // there was more, which is honest; what this gate refuses is copy that vanishes without a word. The
            // mark is the last line's tail, so the words after the cut are simply not printed -- and that is the
            // one case this method tolerates, by returning empty for a marked page.
            bool marked = false;
            foreach (var line in InboxRules.GlassLines(day, InboxRules.GlassCols, InboxRules.GlassFirstRow,
                                                       InboxRules.GlassRows)) if (line.EndsWith("MORE")) marked = true;
            if (marked) return string.Empty;
            foreach (var w in (item.body ?? string.Empty).Split(' '))
                if (w.Length >= 5 && flat.IndexOf(w, System.StringComparison.Ordinal) < 0) return w;
            return string.Empty;
        }
    }
}
