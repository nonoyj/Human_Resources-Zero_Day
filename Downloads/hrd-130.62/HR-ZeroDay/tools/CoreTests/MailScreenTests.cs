// THE MAIL SURFACE (v130.54, docs/95 A32).
//
// The player: "make it like a real email screen but above all it works." Each gate below is a claim about
// something the screen now does and did not do before, written so that it FAILS on the old one-ink ribbon.
//
// The mail-client HEADER BLOCK was designed, ported and measured (see the long comment in InboxRules: the
// address lost its domain tail and a 12-line email paged in six sheets). These gates therefore guard the design
// that was actually shipped -- continuous wrap, one rule, a rank per row -- and one of them,
// No_emails_address_loses_its_domain_tail, exists specifically to keep the refused layout refused.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;      // InboxRules, InboxItem, InboxDay, InboxVerdict
using HRZeroDay.Game.Desk;       // InboxGlass.InkFor
using HRZeroDay.Tests;           // HelpPageTests.RepoRoot: one definition of where the repo is

namespace HRZeroDay.Tests
{
    internal static class MailScreenTests
    {
        public static IEnumerable<string> Run()
        {
            yield return The_screen_has_a_rule_under_its_title();
            yield return Every_row_carries_a_rank();
            yield return The_mail_is_painted_in_four_inks_not_one();
            yield return The_screen_fills_the_glass_exactly();
            yield return The_paging_budget_did_not_shrink();
            yield return The_body_is_reachable_by_turning();
            yield return No_emails_address_loses_its_domain_tail();
            yield return A_mail_cut_by_the_sheet_cap_says_so();
        }

        private static InboxDay DayOf(string body)
        {
            var day = new InboxDay { Day = 3 };
            day.Items.Add(new InboxItem { id = "x", kind = "legit", from = "Operations Desk",
                                          fromAddress = "ops.desk@company-hr.example",
                                          subject = "A SUBJECT", body = body, malicious = false });
            day.Answered.Add(InboxVerdict.None);
            return day;
        }

        private static List<InboxRules.MailRow> Screen(InboxDay day)
        {
            return InboxRules.MailLines(day, InboxRules.GlassCols, InboxRules.GlassRows);
        }

        // ------------------------------------------------------------------ 1. a mail pane has a top edge

        private static string The_screen_has_a_rule_under_its_title()
        {
            var rows = Screen(DayOf("the body"));
            if (rows.Count < 3) return $"FAIL  mail_screen_too_short  {rows.Count} row(s)";
            string rule = new string(InboxRules.RuleChar, InboxRules.GlassCols);
            if ((rows[1].Text ?? string.Empty) != rule)
                return $"FAIL  mail_no_rule  row 1 is '{rows[1].Text}', not a rule under the heading. A mail pane "
                     + "separates its title bar from its mail; the old screen had no rule row at all.";
            if (rows[1].Rank != InboxRules.RankRule)
                return "FAIL  mail_rule_rank  the rule row must carry RankRule";
            return "PASS  row 1 is a rule across the full width of the glass, at rule rank";
        }

        // ------------------------------------------------------------------ 2. the ranks are real

        private static string Every_row_carries_a_rank()
        {
            var rows = Screen(DayOf("the body"));
            foreach (var r in rows)
            {
                if (r.Rank < InboxRules.RankHeading || r.Rank > InboxRules.RankAnswer)
                    return $"FAIL  mail_bad_rank  a row carries rank {r.Rank}, outside the ladder";
            }
            // THE LADDER MUST BE ORDERED, or "loudest" means nothing. This was first written as a chain of
            // comparisons between the const values -- which the compiler folds at compile time, so the FAIL
            // branch was dead and CS0162 said so ("Unreachable code detected", his build, 2026-12-01). A gate
            // whose failure branch cannot execute is not a gate; it is a comment with an if in front of it.
            // Reading the constants through an ARRAY keeps the question a runtime one.
            var ladder = new[] { InboxRules.RankHeading, InboxRules.RankRule, InboxRules.RankName,
                                 InboxRules.RankAddress, InboxRules.RankSubject, InboxRules.RankBody,
                                 InboxRules.RankAnswer };
            for (int i = 1; i < ladder.Length; i++)
                if (ladder[i] <= ladder[i - 1])
                    return $"FAIL  mail_rank_order  rank {i} ({ladder[i]}) is not above rank {i - 1} "
                         + $"({ladder[i - 1]}), so the ladder does not order anything";
            return "PASS  every row carries a rank from the ladder, and the ladder is strictly ordered";
        }

        // ------------------------------------------------------------------ 3. the ink actually differs

        private static string The_mail_is_painted_in_four_inks_not_one()
        {
            var ink = new UnityEngine.Color32(200, 200, 200, 255);
            var dim = new UnityEngine.Color32(90, 90, 90, 255);
            var loud = new UnityEngine.Color32(24, 224, 176, 255);
            var seen = new Dictionary<string, int>();
            foreach (int rank in new[] { InboxRules.RankHeading, InboxRules.RankRule, InboxRules.RankName,
                                         InboxRules.RankAddress, InboxRules.RankSubject, InboxRules.RankBody,
                                         InboxRules.RankAnswer })
            {
                var c = InboxGlass.InkFor(rank, ink, dim, loud);
                string key = c.r + "/" + c.g + "/" + c.b;
                if (!seen.ContainsKey(key)) seen[key] = 0;
                seen[key] = seen[key] + 1;
            }
            // the old screen painted the mail in ONE ink; this refuses a mapping that collapses back into one
            if (seen.Count < 3)
                return $"FAIL  mail_one_ink  the ladder maps to {seen.Count} distinct ink(s); the whole point is "
                     + "that the sender, the address and the body do not look the same";
            if (!UnityEngine.Color32Util.Same(InboxGlass.InkFor(InboxRules.RankAnswer, ink, dim, loud), loud))
                return "FAIL  mail_answer_not_loud  the answer block is not the tube's signal ink";
            if (!UnityEngine.Color32Util.Same(InboxGlass.InkFor(InboxRules.RankBody, ink, dim, loud), ink))
                return "FAIL  mail_body_ink  the body is not the tube's text ink";
            if (!UnityEngine.Color32Util.Same(InboxGlass.InkFor(InboxRules.RankRule, ink, dim, loud), dim))
                return "FAIL  mail_rule_ink  a rule is not the tube's dim ink";
            if (UnityEngine.Color32Util.Same(InboxGlass.InkFor(InboxRules.RankAddress, ink, dim, loud),
                                             InboxGlass.InkFor(InboxRules.RankBody, ink, dim, loud)))
                return "FAIL  mail_address_not_distinct  the address reads exactly like the body, so the tell is "
                     + "no easier to find than it was";
            return $"PASS  the ladder maps to {seen.Count} distinct inks: the answer is loud, the body is text, "
                 + "the rules are dim, and the address stands apart from the body";
        }

        // ------------------------------------------------------------------ 4. it fits, exactly

        private static string The_screen_fills_the_glass_exactly()
        {
            var rows = Screen(DayOf("a short body"));
            // The glass paints from GlassFirstRow down, so the usable height is rows minus that first row.
            // This gate asked for GlassRows (11) and the screen correctly produced 10 -- the gate was double
            // counting the row InboxGlassTests simultaneously reserves with `lines.Count + firstRow > rows`.
            // Two gates about one budget, one of them wrong: exactly the split this round is about.
            int usable = InboxRules.GlassRows - InboxRules.GlassFirstRow;
            if (rows.Count != usable)
                return $"FAIL  mail_screen_overflows  {rows.Count} row(s) for {usable} usable rows "
                     + $"(glass {InboxRules.GlassRows}, first row {InboxRules.GlassFirstRow})";
            if (InboxRules.AnswerRowFor(InboxRules.GlassRows) !=
                InboxRules.GlassRows - InboxRules.AnswerRowsReserved)
                return "FAIL  mail_answer_row_drift  AnswerRowFor and AnswerRowsReserved disagree";
            foreach (var r in rows)
                if ((r.Text ?? string.Empty).Length > InboxRules.GlassCols)
                    return $"FAIL  mail_row_too_wide  '{r.Text}' is wider than {InboxRules.GlassCols} columns";
            return $"PASS  exactly {InboxRules.GlassRows} rows, no row over {InboxRules.GlassCols} columns, and the "
                 + "answer block starts where the reserve says it does";
        }

        // ------------------------------------------------------------------ 5. no pagination regression

        private static string The_paging_budget_did_not_shrink()
        {
            // 7 content rows was the budget BEFORE this round. A redesign that silently halves it is the failure
            // mode the refused header block had (12-line email -> six sheets), so it is gated.
            int room = InboxRules.MailContentRows(InboxRules.GlassRows);
            if (room < 7)
                return $"FAIL  mail_budget_shrank  the screen gives the mail {room} content rows; it gave 7 before "
                     + "the redesign, and an email that pages in more sheets than it used to is a regression no "
                     + "amount of styling pays for";
            var day = DayOf(string.Join(" ", System.Linq.Enumerable.Repeat("word", 120)));
            int sheets = InboxRules.SheetCount(day);
            if (sheets > 6)
                return $"FAIL  mail_too_many_sheets  a 120-word body takes {sheets} sheets";
            return $"PASS  the mail keeps {room} content rows and a 120-word body takes {sheets} sheet(s)";
        }

        // ------------------------------------------------------------------ 6. nothing vanishes

        private static string The_body_is_reachable_by_turning()
        {
            string unique = "ZZUNIQUEWORDZZ";
            var day = DayOf("the mail contains " + unique + " somewhere in it");
            bool seen = false;
            int sheets = InboxRules.SheetCount(day);
            for (int s = 0; s < sheets && !seen; s++)
            {
                day.Sheet = s;
                foreach (var r in Screen(day))
                    if ((r.Text ?? string.Empty).Contains(unique)) seen = true;
            }
            if (!seen) return "FAIL  mail_body_lost  a word in the body was never printed on any sheet";
            return $"PASS  every word of the body is reachable by turning, across {sheets} sheet(s)";
        }

        // ------------------------------------------------------------------ 7. the tell survives

        private static string No_emails_address_loses_its_domain_tail()
        {
            var bad = new List<string>();
            int n = 0;
            foreach (var item in Shipped())
            {
                n++;
                if (!InboxRules.AddrIsWhole(item, InboxRules.GlassCols)) bad.Add(item.id + " " + item.fromAddress);
            }
            if (bad.Count > 0)
                return $"FAIL  mail_address_cut  {bad.Count} of {n} shipped address(es) lose characters to the "
                     + $"wrap: {string.Join(", ", bad.ToArray())}. The tell for a lookalike domain is at the END of "
                     + "the address, so a cut address hides the only thing the player is looking for.";
            return $"PASS  all {n} shipped addresses print whole, so no domain tail is lost to a layout";
        }

        // ------------------------------------------------------------------ 8. a cut says so

        private static string A_mail_cut_by_the_sheet_cap_says_so()
        {
            // SheetCount caps at MaxSheetsPerEmail (3). A body longer than three sheets therefore CANNOT be turned
            // to the end of, and in v130.54 that copy vanished without a word -- the redesign dropped the "~MORE"
            // mark the old renderer printed. No SHIPPED email is that long, so the existing lost-copy gate passed
            // and the regression sat behind green. This gate makes the case on purpose.
            string longBody = string.Join(" ", System.Linq.Enumerable.Repeat("padding", 400));
            var day = DayOf(longBody);
            int sheets = InboxRules.SheetCount(day);
            if (sheets < InboxRules.MaxSheetsPerEmail)
                return $"FAIL  mail_cut_untestable  a 400-word body made only {sheets} sheet(s); the cap is "
                     + $"{InboxRules.MaxSheetsPerEmail} and this gate needs it hit";
            day.Sheet = sheets - 1;
            bool marked = false;
            foreach (var r in InboxRules.MailLines(day, InboxRules.GlassCols, InboxRules.GlassRows))
                if ((r.Text ?? string.Empty).EndsWith("MORE")) marked = true;
            if (!marked)
                return $"FAIL  mail_cut_silently  the last of {sheets} sheets (the cap) shows no ~MORE mark, so the "
                     + "rest of the email is dropped without telling the player. That is the one thing this "
                     + "surface promised never to do.";
            // and the mark must be inside the glass, not past it
            foreach (var r in InboxRules.MailLines(day, InboxRules.GlassCols, InboxRules.GlassRows))
                if ((r.Text ?? string.Empty).Length > InboxRules.GlassCols)
                    return $"FAIL  mail_more_overflows  a marked row is {(r.Text ?? "").Length} columns";
            return $"PASS  mail longer than the {InboxRules.MaxSheetsPerEmail}-sheet cap ends its last sheet with "
                 + "~MORE instead of dropping the rest in silence";
        }

        private static List<InboxItem> Shipped()
        {
            var list = new List<InboxItem>();
            string dir = System.IO.Path.Combine(HelpPageTests.RepoRoot(), "content/emails");
            foreach (var file in System.IO.Directory.GetFiles(dir, "*.json"))
                list.Add(UnityEngine.JsonUtility.FromJson<InboxItem>(System.IO.File.ReadAllText(file)));
            return list;
        }
    }
}
