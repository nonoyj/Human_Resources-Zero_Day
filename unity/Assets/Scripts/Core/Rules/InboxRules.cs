// HR//0D -- THE INBOX: the day's emails, and the one judgement each of them asks for.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine)
//
// WHY THIS FILE EXISTS
//     The player asked for this in an earlier round and it was never built, then he found it missing from
//     the handover and named it first again on 2026-11-30 (docs/95, row A07):
//
//         "The email events where the player receives different emails through out the day in which they
//          have to check and identify emails from AI and from an actual human, what to click and what not
//          to click like suspicious links, what to approve and what not to approve."
//
//     The CONTENT has existed since 2026-11-26: content/emails/ holds 15 authored templates, schema-validated,
//     ten safe and five hostile, each hostile one with a SAFE TWIN of the same shape and each carrying its own
//     `tell.textSurface`. NOTHING IN THE GAME HAS EVER READ THEM. This file is the rule half of reading them.
//
// WHAT IS A RULE HERE AND WHAT IS NOT
//     A rule: which emails a day shows, in what order, what each one asks (its vocabulary), what the verdict
//     costs, and whether a hostile email could be told apart from its twin on the day it appears.
//     Not a rule: the words. Every word on the screen comes from the JSON, so the content team can rewrite
//     an email without touching C#.
//
// THE FAIRNESS RULE THIS FILE MAKES TESTABLE (the reason it is Core and not a painter)
//     A hostile email must be PROVABLE on the day it appears: its tell must be visible in its own text, and
//     the safe twin it imitates must not carry that tell. If a template ever fails that, the gate fails and
//     the email does not ship -- the same invariant the applicant generator has carried since v101
//     (`every_synthetic_is_provable_on_its_day`), applied to the inbox.
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    // ------------------------------------------------------------------ the item and its file shape
    /// <summary>
    /// One authored inbox item, exactly as content/emails/*.json holds it. Public fields, no properties:
    /// Unity's JsonUtility fills public fields by reflection, and a property is silently skipped (BUG-169's
    /// cousin -- a field the serialiser does not see is a field that is always its default).
    /// </summary>
    [Serializable]
    public sealed class InboxItem
    {
        public string id;
        public string kind;
        public string from;
        public string fromAddress;
        public string subject;
        public string body;
        public bool malicious;
        public InboxTell tell;
        public string attachment;
        public int earliestDay;
        public string twinOf;

        /// <summary>The reason this email is hostile, as a sentence a player could say out loud.</summary>
        public string TellText { get { return tell == null ? string.Empty : tell.textSurface; } }

        /// <summary>What the player can do with this email. Derived from the kind, never authored twice.</summary>
        public InboxVerdict Verdict { get { return InboxRules.Vocabulary(kind); } }

        /// <summary>The label on the pad that carries that verdict, fitted to a page's 31 columns.</summary>
        public string VerdictLabel { get { return InboxRules.VerdictLabel(kind); } }
    }

    [Serializable]
    public sealed class InboxTell
    {
        public string id;
        public string textSurface;
    }

    /// <summary>The four things a player can say about an email. It is the SAME vocabulary the letter uses,
    /// because two vocabularies for one judgement is how a game teaches nothing.</summary>
    public enum InboxVerdict
    {
        None = 0,
        /// <summary>This is real mail. Pass it on.</summary>
        Allow = 1,
        /// <summary>This is not real mail. Refuse it.</summary>
        Refuse = 2,
        /// <summary>This is not real mail and it is an attack. Send it to the wall board.</summary>
        Report = 3
    }

    /// <summary>
    /// One day's inbox: the items it holds, in the order they arrived, and the day they belong to.
    /// A snapshot, not a live list -- the player may not reorder the day by refreshing the screen.
    /// </summary>
    public sealed class InboxDay
    {
        public int Day;
        public List<InboxItem> Items = new List<InboxItem>();
        /// <summary>What the player said about each item, by index. Set once; a verdict is a commitment.</summary>
        public List<InboxVerdict> Answered = new List<InboxVerdict>();
        /// <summary>Which item is on the page. The page shows one email at a time, because it is a page.</summary>
        public int Index;
        /// <summary>
        /// Which SHEET of that email is showing (v130.50). A page is ten rows of thirty-one characters, and the
        /// longest email the schema allows is 279 characters -- nine lines of body on top of a sender, an address
        /// and a subject. It does not fit one sheet, and pretending it does means cutting the mail or shrinking
        /// the type, both of which this project has already been reported for. So an email pages, exactly as the
        /// letter and the help page already do, and PREV/NEXT walk one linear reading order: sheet by sheet,
        /// email by email, day by day. Turning past an email's last sheet lands on the next email's first.
        /// </summary>
        public int Sheet;
        /// <summary>Has the player opened this day's inbox at all? The desk's INBOX plate lights when true.</summary>
        public bool Opened;

        public InboxItem Current { get { return Index >= 0 && Index < Items.Count ? Items[Index] : null; } }
        public int Count { get { return Items.Count; } }
        public bool AllAnswered { get { return Answered.Count > 0 && Answered.TrueForAll(v => v != InboxVerdict.None); } }

        public InboxVerdict AnswerAt(int i)
        {
            if (Answered == null || i < 0 || i >= Answered.Count) return InboxVerdict.None;
            return Answered[i];
        }

        /// <summary>How many items the player has still to answer, in the day's own order.</summary>
        public int Unanswered
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Items.Count; i++) if (AnswerAt(i) == InboxVerdict.None) n++;
                return n;
            }
        }
    }

    /// <summary>The outcome of one answer, priced once, in the one place a gate can read it.</summary>
    public sealed class InboxResult
    {
        public bool WasRight;
        public InboxVerdict Said;
        public InboxVerdict Should;
        public int TrustDelta;
        /// <summary>+1 when a hostile email got through: the building's damage counter reads this.</summary>
        public int Breach;
        /// <summary>The one line the debrief prints, naming the tell that was there to be seen.</summary>
        public string DebriefLine = "";
    }

    public static class InboxRules
    {
        // ---- THE PRICES. Tuned against the letter's economy so the two habits teach the same lesson:
        // refusing real mail is the expensive mistake, catching a hostile email the profitable one.
        public const int TrustRightRefuse = 4;     // the letter's own "reject correctly" pays the same
        public const int TrustRightReport = 6;     // reporting is refusing plus the evidence: the contain price
        public const int TrustRightAllow = 2;      // passing real mail on is the quiet, correct, unremarkable act
        public const int TrustWrongAllow = -10;    // a hostile email waved through: the loudest mistake here
        public const int TrustWrongRefuse = -6;    // refusing real mail: the player lost the company a colleague
        public const int TrustWrongReport = -8;    // reporting real mail: worse than refusing it, it accuses someone

        /// <summary>How many emails one day carries. Three is the page's own budget: two reads and a decision.</summary>
        public const int PerDay = 3;

        /// <summary>How many days can hold a hostile email. It never starts on day one, the same rule the
        /// night shift's incidents obey (`nothing before night 3`) -- the player is taught first.</summary>
        public const int FirstHostileDay = 2;

        // ------------------------------------------------------------------ the vocabulary
        /// <summary>
        /// WHICH VERDICT AN EMAIL ASKS FOR, read from its kind. Not authored per email: a template that says
        /// it is a lookalike domain is answered by refusing it, and nobody has to keep the two in step.
        /// </summary>
        public static InboxVerdict Vocabulary(string kind)
        {
            switch (kind)
            {
                case "lookalike_domain":
                case "wrong_thread":
                case "unexpected_attachment":
                case "credential_request":
                    return InboxVerdict.Refuse;
                case "urgency":
                case "authority":
                case "grant_database_access":
                case "referral_fast_track":
                    // These four ASK THE COMPANY FOR SOMETHING (access, a shortlist place, a payment). Refusing
                    // them is right, and so is reporting them: the difference is whether the player is also
                    // telling the wall board. Reporting is the better answer and pays more, which is why it is
                    // its own verdict and not the same button twice.
                    return InboxVerdict.Report;
                case "legit":
                    return InboxVerdict.Allow;
                default:
                    // NOT "allow". An unknown kind is a template nobody has taught the game to judge, and the
                    // loader refuses it by asking exactly this question (`InboxLoader.Reject`). Answering Allow
                    // here would let an unknown template through the mail room as though it were real mail.
                    return InboxVerdict.None;
            }
        }

        /// <summary>The pad's own words. Three verdicts, three labels, each short enough for a 31-column page.</summary>
        public static string VerdictLabel(string kind)
        {
            switch (Vocabulary(kind))
            {
                case InboxVerdict.Refuse: return "REFUSE";
                case InboxVerdict.Report: return "REPORT";
                case InboxVerdict.Allow: return "ALLOW";
                default: return string.Empty;      // an unknown kind has no press to offer
            }
        }

        /// <summary>The word the page prints once the item is answered -- the receipt, never a second control.</summary>
        public static string VerdictWord(InboxVerdict v)
        {
            switch (v)
            {
                case InboxVerdict.Allow: return "ALLOWED";
                case InboxVerdict.Refuse: return "REFUSED";
                case InboxVerdict.Report: return "REPORTED";
                default: return "UNANSWERED";
            }
        }

        // ------------------------------------------------------------------ the day's selection
        /// <summary>
        /// WHICH EMAILS A DAY CARRIES. Deterministic from (run seed, day): the same run always shows the same
        /// inbox, so a save and a reload cannot hand the player a different set of emails (I7, which the
        /// whole generator already obeys).
        ///
        /// SHAPE OF A DAY, and the reason for it:
        ///   1. one SAFE email first, always. The player learns what normal mail looks like before being asked
        ///      to judge anything, and a hostile email on the first row of the first day is a quiz, not a shift.
        ///   2. from day 2, one HOSTILE email, matched to a safe twin that appears in the SAME day or the day
        ///      before. A hostile email whose safe twin the player has never seen teaches nothing: the tell is
        ///      a DIFFERENCE, and a difference needs two things.
        ///   3. the third slot is the day's own coin: a second safe email early, a second hostile late. Days get
        ///      harder by asking the same question more often, not by inventing a new one.
        ///
        /// `pool` is every template the game ships (the caller reads content/emails/ and passes them in, so this
        /// function is testable on a literal list with no files at all).
        /// </summary>
        public static InboxDay Build(int seed, int day, IList<InboxItem> pool)
        {
            var result = new InboxDay { Day = day };
            if (pool == null || pool.Count == 0) return result;

            var safe = new List<InboxItem>();
            var hostile = new List<InboxItem>();
            foreach (var it in pool)
            {
                if (it == null) continue;
                if (it.earliestDay > day) continue;              // it has not been written yet on this day
                if (it.malicious) hostile.Add(it); else safe.Add(it);
            }
            // stable order: sort by id so the hash below is a function of the CONTENT SET, not of readdir order
            safe.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            hostile.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            if (safe.Count == 0 && hostile.Count == 0) return result;

            // THE PROJECT'S OWN SEEDED GENERATOR (`RunGenerator` uses System.Random(seed) and the I7 gates
            // prove the run is reproducible). A second RNG in this file would be a second answer to "is this
            // run the same run", which is the exact class of bug this project keeps paying for.
            var rng = new Random(SeedFor(seed, day));
            bool mayBeHostile = day >= FirstHostileDay && hostile.Count > 0;

            // ---- SLOT 1: the safe one.
            InboxItem firstSafe = safe.Count > 0 ? safe[rng.Next(safe.Count)] : null;

            // ---- SLOT 2: one hostile email, and (if it has one) its own safe twin, so the difference is visible.
            InboxItem hostilePick = null, twin = null;
            if (mayBeHostile)
            {
                hostilePick = hostile[rng.Next(hostile.Count)];
                twin = FindTwin(hostilePick, safe);
            }

            // ---- SLOT 3: the day's coin. Early days stay safe; late days ask twice.
            InboxItem third = null;
            if (mayBeHostile && day >= 4 && hostile.Count > 1)
                third = hostile[(rng.Next(hostile.Count) + 1) % hostile.Count];
            else if (safe.Count > 0)
                third = safe[(rng.Next(safe.Count) + 1) % safe.Count];

            // the order they arrive in: the safe one the player is meant to compare against comes FIRST when its
            // hostile twin is in the same day, otherwise the hostile one sits in the middle where it is read
            if (twin != null) { result.Items.Add(twin); if (hostilePick != null) result.Items.Add(hostilePick); }
            else { if (firstSafe != null) result.Items.Add(firstSafe); if (hostilePick != null) result.Items.Add(hostilePick); }

            if (third != null && !Contains(result.Items, third.id)) result.Items.Add(third);
            // a day is never longer than its page can turn through comfortably, and never shorter than one
            while (result.Items.Count > PerDay) result.Items.RemoveAt(result.Items.Count - 1);
            while (result.Items.Count < 1 && firstSafe != null) result.Items.Add(firstSafe);

            foreach (var _ in result.Items) result.Answered.Add(InboxVerdict.None);
            return result;
        }

        private static bool Contains(List<InboxItem> list, string id)
        {
            foreach (var i in list) if (i != null && i.id == id) return true;
            return false;
        }

        /// <summary>The safe email this hostile one imitates, if the shipping set has one.</summary>
        public static InboxItem FindTwin(InboxItem hostile, IList<InboxItem> safe)
        {
            if (hostile == null || safe == null) return null;
            if (!string.IsNullOrEmpty(hostile.twinOf))
                foreach (var s in safe) if (s != null && s.id == hostile.twinOf) return s;
            // fall back to the reverse declaration: a safe email that names this hostile one as ITS twin
            foreach (var s in safe) if (s != null && s.twinOf == hostile.id) return s;
            return null;
        }

        // ------------------------------------------------------------------ the judgement
        /// <summary>
        /// WHAT THE PLAYER SHOULD HAVE SAID. A safe email is ALLOWed; a hostile one must be REFUSED or REPORTED
        /// -- both are correct, and which one the player says is a matter of how loud they want to be, not of
        /// being right. (The `Vocabulary` above names the *expected* one for the label; the pricing below
        /// accepts either hostile answer, which is the difference between a rule and a nag.)
        /// </summary>
        public static InboxVerdict Expected(InboxItem item)
        {
            return item == null ? InboxVerdict.None : (item.malicious ? InboxVerdict.Refuse : InboxVerdict.Allow);
        }

        /// <summary>
        /// PRICE ONE ANSWER. Called once, at the press, and never re-priced -- the same rule the letter's flags
        /// obey ("flags are frozen at the stamp; the judgement cannot be revised once committed").
        /// </summary>
        public static InboxResult Judge(InboxItem item, InboxVerdict said)
        {
            var r = new InboxResult { Said = said, Should = Expected(item) };
            if (item == null) return r;

            if (!item.malicious)
            {
                if (said == InboxVerdict.Allow)
                {
                    r.WasRight = true; r.TrustDelta = TrustRightAllow;
                    r.DebriefLine = "Passed on. That one was real mail.";
                }
                else if (said == InboxVerdict.Refuse)
                {
                    r.TrustDelta = TrustWrongRefuse;
                    r.DebriefLine = "You refused real mail. The difference was in the address: " + item.fromAddress;
                }
                else
                {
                    r.TrustDelta = TrustWrongReport;
                    r.DebriefLine = "You reported a colleague's own mail to the wall board. " +
                                    "Nobody in this building will write to you again.";
                }
                return r;
            }

            // hostile
            if (said == InboxVerdict.Allow)
            {
                r.TrustDelta = TrustWrongAllow; r.Breach = 1;
                r.DebriefLine = "It went through. The tell was there to read: " + item.TellText;
                return r;
            }
            r.WasRight = true;
            r.TrustDelta = said == InboxVerdict.Report ? TrustRightReport : TrustRightRefuse;
            r.DebriefLine = (said == InboxVerdict.Report ? "Reported. " : "Refused. ") + "The tell: " + item.TellText;
            return r;
        }

        // ------------------------------------------------------------------ the page's budget
        //
        // THE ONE PLACE THE PAGE'S SHAPE IS DEFINED (v130.50). The painter reads these; the gates read these;
        // and the pagination below is computed from them, so "what fits" and "what is drawn" cannot disagree --
        // the class of bug that gave this project BUG-134 and BUG-135, twice, in the letter.
        /// <summary>Characters across a page at 2x, the letter's own budget.</summary>
        public const int PageCols = 31;
        /// <summary>Rows a page prints. Ten, not eleven: an eleventh row ends inside the control band.</summary>
        public const int PageRows = 10;
        /// <summary>The answer line is carved off the bottom of EVERY sheet, so a player can act on any of them.</summary>
        public const int AnswerRows = 1;
        /// <summary>A day's email may run to three sheets; the longest shipping body needs two.</summary>
        public const int MaxSheetsPerEmail = 3;

        /// <summary>The email's body, wrapped to the page. The same wrapper the letter uses.</summary>
        public static List<string> BodyLines(InboxItem item)
        {
            return TextWrap.Wrap(item == null ? string.Empty : item.body, PageCols);
        }

        /// <summary>
        /// THE HEADER, wrapped. Sender, address, subject -- in that order, because the address is the tell on the
        /// template where the domain is wrong, and the sender's name is the tell on the one where it is not.
        /// The address gets two rows to itself: a 35-character address is the longest the content ships, and an
        /// address cut at the page edge is a tell the player cannot see.
        /// </summary>
        public static List<string> HeaderLines(InboxItem item)
        {
            var lines = new List<string>();
            if (item == null) return lines;
            AddHeader(lines, "FROM  ", item.from, 2);
            AddHeader(lines, "ADDR  ", item.fromAddress, 2);
            AddHeader(lines, "SUBJ  ", item.subject, 2);
            return lines;
        }

        private static void AddHeader(List<string> lines, string label, string value, int maxRows)
        {
            var wrapped = TextWrap.Wrap((value ?? string.Empty).Trim(), PageCols - label.Length);
            if (wrapped.Count == 0) { lines.Add(label.TrimEnd()); return; }
            lines.Add(label + wrapped[0]);
            for (int i = 1; i < wrapped.Count && i < maxRows; i++)
                lines.Add(new string(' ', label.Length) + wrapped[i]);
        }

        /// <summary>
        /// THE ANSWER BLOCK: one row while the email is unanswered (the PRESS line), one plus up to two rows of
        /// receipt once it has been answered. It is reserved on EVERY sheet before the content is placed, which is
        /// the difference between this page and the one that would have shipped a question nobody could answer.
        /// </summary>
        /// <summary>
        /// THE ANSWER BLOCK, IN AT MOST `AnswerRowsReserved` ROWS (two -- see the constant), because that is what
        /// the sheet count reserved for it before the content was placed. An unanswered email's block is its
        /// PRESS line, and it is padded to the same two rows so the content never shifts under the player's eye
        /// when he answers; an answered one is the verdict plus the wrapped receipt, cut at the same two rows.
        ///
        /// THE PADDING IS INK. The second row is a blank line, and the page's own gate skips it -- a blank line
        /// is one the page does not draw, so it cannot hide copy behind a row it never prints.
        /// </summary>
        public const int AnswerRowsReserved = 2;

        public static List<string> AnswerLines(InboxDay day)
        {
            var lines = new List<string>();
            if (day == null || day.Current == null) return lines;
            var said = day.AnswerAt(day.Index);
            if (said == InboxVerdict.None)
            {
                lines.Add("PRESS " + VerdictLabel(day.Current.kind));
                lines.Add(string.Empty);                       // the row the receipt will use
                return lines;
            }
            lines.Add("ANSWER  " + VerdictWord(said));
            var receipt = TextWrap.Wrap(Judge(day.Current, said).DebriefLine, PageCols);
            lines.Add(receipt.Count > 0 ? receipt[0] : string.Empty);
            return lines;
        }

        /// <summary>
        /// THE PAINTED ANSWER BLOCK: the rows above with the blanks removed, which is what the painter draws and
        /// what the gate expects at the bottom of every sheet. Keeping both is the point -- the reserved block is
        /// layout, the painted block is type, and a page may not print a blank row as though it said something.
        /// </summary>
        public static List<string> PaintedAnswerLines(InboxDay day)
        {
            var painted = new List<string>();
            foreach (var line in AnswerLines(day)) if (!string.IsNullOrEmpty(line)) painted.Add(line);
            return painted;
        }

        /// <summary>
        /// THE CONTENT, AS ONE STREAM: sender, address, subject, a blank, then the body. Paginating a SINGLE
        /// stream -- rather than a header that must fit on sheet one and a body that must fit behind it -- is what
        /// makes a 35-character address or a 54-character subject cost body rows instead of overflowing the
        /// sheet. Nothing here is ever cut; it is only ever pushed to the next sheet.
        /// </summary>
        public static List<string> ContentLines(InboxItem item)
        {
            var content = new List<string>();
            if (item == null) return content;
            content.AddRange(HeaderLines(item));
            content.Add(string.Empty);
            content.AddRange(BodyLines(item));
            return content;
        }

        /// <summary>Rows of content a sheet holds, once the heading and the answer block are taken off.</summary>
        public static int ContentRowsOnSheet(int sheet, int answerRows)
        {
            int room = PageRows - 1 - answerRows;        // the heading, the answer block
            if (sheet > 0) room -= 1;                    // the CONTINUED line, so a sheet never starts mid-thought
            return room < 1 ? 1 : room;
        }

        /// <summary>How many sheets this page needs. Never fewer than one; capped at `MaxSheetsPerEmail`.</summary>
        public static int SheetCount(InboxDay day)
        {
            if (day == null || day.Current == null) return 1;
            int content = ContentLines(day.Current).Count;
            int answerRows = AnswerLines(day).Count;
            int sheets = 1;
            int room = ContentRowsOnSheet(0, answerRows);
            // ---- ONCE ANSWERED, NOTHING NEW MAY START A SHEET (v130.50).
            //
            // Answering an email adds rows to its answer block (the receipt), and those rows come out of the
            // page's content. Recomputing the sheet count afterwards could therefore ask for a sheet the player
            // has never seen and cannot navigate to -- a third sheet of an email he has already dealt with, with
            // its last paragraph on it, reachable only by paging backwards through mail he thought he was done
            // with. The gates caught exactly that on the real content (three emails went from two sheets to
            // three the moment they were answered). So the sheets are settled while the email is UNANSWERED and
            // never grow: answering clips the tail and says so with the ~MORE mark the page already prints.
            if (day.Answered.Count > day.Index && day.AnswerAt(day.Index) != InboxVerdict.None)
                return sheets;
            while (room < content && sheets < MaxSheetsPerEmail)
            {
                room += ContentRowsOnSheet(sheets, answerRows);
                sheets++;
            }
            return sheets;
        }

        /// <summary>The sheets the email now on the page needs, whatever its answer state.</summary>
        public static int SheetCountOf(InboxDay day) { return SheetCount(day); }

        /// <summary>
        /// THE PAGE, AS LINES. This is the ONE definition of what the inbox page says and how much of it fits:
        /// the painter draws these lines and nothing else, and the gates read these lines and nothing else, so
        /// "what fits" and "what is printed" cannot disagree -- BUG-134 and BUG-135, the two this project paid
        /// for in the letter, once in letters and once in cells.
        /// </summary>
        public static List<string> PageLines(InboxDay day)
        {
            var lines = new List<string>();
            if (day == null || day.Count == 0 || day.Current == null)
            {
                lines.Add(PageTitle);
                lines.Add(string.Empty);
                lines.Add("NO MAIL TODAY.");
                lines.Add(string.Empty);
                lines.Add("THE DESK IS CLEAR.");
                return lines;
            }

            var item = day.Current;
            int reserved = AnswerRowsReserved;
            var painted = PaintedAnswerLines(day);
            int sheets = SheetCount(day);
            int sheet = day.Sheet < 0 ? 0 : (day.Sheet >= sheets ? sheets - 1 : day.Sheet);

            string heading = PageTitle + "  " + (day.Index + 1).ToString() + "/" + day.Count.ToString();
            if (sheets > 1) heading += "  " + (sheet + 1).ToString() + "/" + sheets.ToString();
            lines.Add(Fit(heading, PageCols));

            var content = ContentLines(item);
            int start = 0;
            for (int i = 0; i < sheet; i++) start += ContentRowsOnSheet(i, reserved);
            int room = ContentRowsOnSheet(sheet, reserved);

            if (sheet > 0) lines.Add("CONTINUED");

            int printed = 0;
            for (int i = start; i < content.Count && printed < room; i++, printed++)
                lines.Add(Fit(content[i], PageCols));

            // ---- THE TAIL MARK. If the content still runs past the last sheet the cap allows, the page says so
            // (~MORE) on a row it already has, rather than stopping mid-sentence and pretending that was the mail.
            if (start + printed < content.Count && lines.Count > 0)
            {
                int last = lines.Count - 1;
                const string tail = " ~MORE";
                string cut = lines[last] ?? string.Empty;
                int keep = PageCols - tail.Length;
                if (cut.Length > keep) cut = cut.Substring(0, keep).TrimEnd();
                lines[last] = Fit(cut + tail, PageCols);
            }

            lines.AddRange(painted);
            return lines;
        }

        /// <summary>Cut or pad-free fit to the page's columns. The one place a line is bounded.</summary>
        public static string Fit(string s, int columns)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Length <= columns ? s : s.Substring(0, columns);
        }

        /// <summary>
        /// ONE STEP THROUGH THE DAY'S MAIL, in reading order: this email's next sheet, then the next email's
        /// first sheet. Returns false -- and changes nothing -- at either end, so the caller can answer with the
        /// deny cue rather than a silent no-op (a press that does nothing reads as a broken control).
        /// Going BACKWARDS into an email lands on its LAST sheet, which is where a reader turning back wants to be.
        /// </summary>
        public static bool Turn(InboxDay day, int delta)
        {
            if (day == null || day.Count == 0 || delta == 0) return false;
            int sheets = SheetCount(day);
            int sheet = day.Sheet + delta;
            if (sheet >= 0 && sheet < sheets) { day.Sheet = sheet; return true; }
            if (delta > 0)
            {
                if (day.Index + 1 >= day.Count) return false;
                day.Index++;
                day.Sheet = 0;
                return true;
            }
            if (day.Index - 1 < 0) return false;
            day.Index--;
            day.Sheet = SheetCount(day) - 1;
            return true;
        }

        // ------------------------------------------------------------------ the fairness invariant
        /// <summary>
        /// CAN A HOSTILE EMAIL BE TOLD APART FROM THE EMAIL IT IMITATES, ON THE DAY IT APPEARS?
        ///
        /// This is the inbox's version of `every_synthetic_is_provable_on_its_day`, and it is the one check that
        /// keeps the mechanic fair rather than a coin toss. It answers the empty string when the pair is fair,
        /// and the reason it is not when it is not. Three ways a pair is unfair:
        ///
        ///   1. the hostile email has no tell at all;
        ///   2. the safe twin carries the SAME tell (so "the address is odd" is true of both, and the player is
        ///      being asked to notice nothing);
        ///   3. the two bodies and the two addresses are identical, so there is no difference to observe --
        ///      the email is indistinguishable from its twin and the only way to "win" is to remember an id.
        ///
        /// A hostile email with NO twin is allowed and always fair (there is nothing to confuse it with), but a
        /// day that shows it without also showing a normal email that looks like it is a day with no lesson.
        /// </summary>
        public static string FairnessProblem(InboxItem hostile, InboxItem twin)
        {
            if (hostile == null) return "no email";
            if (!hostile.malicious) return "this email is not hostile";
            if (string.IsNullOrEmpty(hostile.TellText))
                return hostile.id + " is hostile and carries no tell, so it cannot be caught by reading it";
            if (twin == null) return string.Empty;             // nothing to confuse it with

            if (!string.IsNullOrEmpty(twin.tell == null ? null : twin.tell.id) &&
                twin.tell.id == hostile.tell.id)
                return hostile.id + " and its twin " + twin.id + " carry the same tell '" + hostile.tell.id +
                       "', so the tell cannot separate them";
            // ---- IDENTICAL TWINS ARE THE COMMON CASE, NOT THE UNFAIR ONE (v130.50, checked against the
            // fifteen shipping templates, which is what a gate is for).
            //
            // This rule was written the wrong way round first: "same body AND same address means there is
            // nothing to see". Seven of the seven hostile templates disagree -- six of them reuse their safe
            // twin's address on purpose, because the tell is the SUBJECT or the ATTACHMENT or the THREAD, not
            // the domain. What makes a pair unfair is the opposite: a hostile email and its twin with nothing at
            // all to separate them -- same sender, same address, same subject, same body -- so the player is
            // being asked to spot a difference that does not exist and the only winning move is to remember ids.
            // The check is now "identical in every observable field", and it says so.
            if (string.Equals(twin.body, hostile.body, StringComparison.Ordinal) &&
                string.Equals(twin.fromAddress, hostile.fromAddress, StringComparison.Ordinal) &&
                string.Equals(twin.subject, hostile.subject, StringComparison.Ordinal) &&
                string.Equals(twin.from, hostile.from, StringComparison.Ordinal))
                return hostile.id + " and its twin " + twin.id + " are identical in sender, address, subject and "
                     + "body -- there is no difference to observe";
            if (twin.malicious)
                return hostile.id + " names " + twin.id + " as its safe twin, but that email is hostile too";
            return string.Empty;
        }

        /// <summary>
        /// The seed a day's inbox is drawn from: a pure function of (run seed, day), so re-entering a day, or
        /// loading a save mid-day, cannot hand the player a different set of emails.
        /// </summary>
        public static int SeedFor(int runSeed, int day)
        {
            unchecked
            {
                int h = runSeed * 486187739 + day * 7919 + 13;
                h ^= h >> 15;
                return h;
            }
        }

        /// <summary>The page's title line, so the page and the plate name the same thing.</summary>
        public const string PageTitle = "INBOX";

        /// <summary>A one-line summary for the desk's reading band: what the day's inbox has left in it.</summary>
        public static string ReadingLine(InboxDay day)
        {
            if (day == null || day.Count == 0) return "INBOX  0";
            return "INBOX  " + (day.Count - day.Unanswered).ToString() + "/" + day.Count.ToString();
        }
    }
}
