using System;
using HRZeroDay.Core.Rules;

// Prints the ACTUAL rows the glass will paint, so a layout change can be seen rather than argued about.
internal static class DumpMail
{
    public static void Main()
    {
        Show("lookalike (hostile, unread)",
             "Regional Recruitment", "hr-it@company-hr-support.example",
             "QUOTA TRACKER - WEEK 47",
             "Please confirm the tracker before the audit closes.", "hostile");
        Show("quota (real, unread)",
             "Operations Desk", "ops.desk@company-hr.example",
             "QUOTA TRACKER - WEEK 47",
             "Numbers are due Friday. Reply with the confirmed headcount.", "legit");
        Show("long name (real, unread)",
             "Regional Recruitment Office", "recruitment@company-hr.example",
             "APPLICATION CLOSURE NOTICE FOR THE OPEN POSITION",
             "The posting closes at the end of the week and the shortlist follows.", "legit");
        Show("quota (real, ANSWERED)",
             "Operations Desk", "ops.desk@company-hr.example",
             "QUOTA TRACKER - WEEK 47",
             "Numbers are due Friday.", "legit", InboxVerdict.Allow);
    }

    private static void Show(string title, string from, string addr, string subject, string body,
                             string kind, InboxVerdict answered = InboxVerdict.None)
    {
        var day = new InboxDay { Day = 3 };
        day.Items.Add(new InboxItem
        {
            id = title, kind = kind, from = from, fromAddress = addr,
            subject = subject, body = body, malicious = kind == "hostile"
        });
        day.Answered.Add(answered);

        string bar = "+" + new string('-', 25) + "+";
        Console.WriteLine(title);
        Console.WriteLine(bar);
        var rows = InboxRules.MailLines(day, InboxRules.GlassCols, InboxRules.GlassRows);
        foreach (var r in rows)
            Console.WriteLine("|" + (r.Text ?? "").PadRight(InboxRules.GlassCols) + "|");
        Console.WriteLine(bar);
        Console.WriteLine("  rows: " + rows.Count + " (glass " + InboxRules.GlassRows +
                          ", first " + InboxRules.GlassFirstRow + "), sheets " + InboxRules.SheetCount(day));
        Console.WriteLine();
    }
}
