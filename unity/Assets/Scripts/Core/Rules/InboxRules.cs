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
using HRZeroDay.Core.Data;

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
        /// <summary>Literal visible URL. It is never opened by a browser; only the local SIMULATE OPEN action reads it.</summary>
        public string linkUrl;
        /// <summary>The host the internal staff mail claims is expected. Safe references use their canonical host.</summary>
        public string expectedDomain;
        /// <summary>All current mail is triaged in-game; this field supports authored no-response notices without a penalty.</summary>
        public bool requiresResponse = true;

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
        /// <summary>Per-message arrival/due dates and one-shot outcomes; kept parallel to Items/Answered for JsonUtility-free core rules.</summary>
        public List<int> ArrivalDays = new List<int>();
        public List<int> DeadlineDays = new List<int>();
        public List<bool> LinkOpened = new List<bool>();
        public List<string> LinkReceipts = new List<string>();
        public List<bool> DeadlinePenaltyApplied = new List<bool>();
        /// <summary>Which item is on the page. The page shows one email at a time, because it is a page.</summary>
        public int Index;
        /// <summary>
        /// Which SHEET of that email is showing (v130.50). A page is ten rows of thirty-one characters, and the
        /// longest email the schema allows is 279 characters -- nine lines of body on top of a sender, an address
        /// and a subject. It does not fit one sheet, and pretending it does means cutting the mail or shrinking
        /// the type, both of which this project has already been reported for. So an email pages, exactly as the
        /// letter and the help page already do, and PREV/NEXT walk one linear reading order: sheet by sheet,
        /// a completed email's receipt, then the next email. Turning back from a receipt returns to that email's last sheet;
        /// the email's own sheet count never changes when it is answered.
        /// </summary>
        public int Sheet;
        /// <summary>Transient full-receipt glass view. Not saved; re-opening returns to the email itself.</summary>
        public bool ReceiptView;
        /// <summary>Has the player opened this day's inbox at all? The desk's INBOX plate lights when true.</summary>
        public bool Opened;

        public InboxItem Current { get { return Index >= 0 && Index < Items.Count ? Items[Index] : null; } }
        public int Count { get { return Items.Count; } }
        public bool AllAnswered
        {
            get
            {
                if (Items == null || Items.Count == 0) return false;
                for (int i = 0; i < Items.Count; i++)
                    if (Items[i] != null && Items[i].requiresResponse && AnswerAt(i) == InboxVerdict.None) return false;
                return true;
            }
        }

        public InboxVerdict AnswerAt(int i)
        {
            if (Answered == null || i < 0 || i >= Answered.Count) return InboxVerdict.None;
            return Answered[i];
        }

        public string LinkReceiptAt(int i)
        {
            return LinkReceipts != null && i >= 0 && i < LinkReceipts.Count
                ? (LinkReceipts[i] ?? string.Empty) : string.Empty;
        }

        /// <summary>How many items the player has still to answer, in the day's own order.</summary>
        public int Unanswered
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Items.Count; i++)
                    if (Items[i] != null && Items[i].requiresResponse && AnswerAt(i) == InboxVerdict.None) n++;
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

    /// <summary>Outcome of an explicitly selected, local-only link simulation.</summary>
    public sealed class InboxLinkResult
    {
        public bool Opened;
        public bool WasBlocked;
        public int TrustDelta;
        public int Breach;
        public string Receipt = string.Empty;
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
        /// <summary>One modest trust cost on the first day after an actionable message's displayed deadline.</summary>
        public const int MissedDeadlineTrustCost = -2;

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

        /// <summary>The word the page prints once the item is answered -- the verdict, never a second control.</summary>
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
            //
            // IT MAY NEVER ORPHAN A TWIN (v130.51). The first version of this slot simply picked a second
            // hostile on day 4+, and the gate found the consequence on seed 2 day 4: `m-04 shown without
            // m-01`. A hostile email arriving in slot 3 with no safe email beside it is the one day this
            // feature cannot teach from -- the player has nothing to compare the address against, which is
            // the whole lesson. So a hostile third is only allowed when ITS OWN twin is already on the page;
            // otherwise the day asks a second safe question instead.
            InboxItem third = null;
            if (mayBeHostile && day >= 4 && hostile.Count > 1)
            {
                var candidate = hostile[(rng.Next(hostile.Count) + 1) % hostile.Count];
                var candidateTwin = FindTwin(candidate, safe);
                if (candidateTwin != null && Contains(result.Items, candidateTwin.id) && !Contains(result.Items, candidate.id))
                    third = candidate;
            }
            if (third == null && safe.Count > 0)
            {
                // a second safe email, never the one already chosen
                for (int attempt = 0; attempt < safe.Count; attempt++)
                {
                    var pick = safe[(rng.Next(safe.Count) + attempt) % safe.Count];
                    if (!Contains(result.Items, pick.id)) { third = pick; break; }
                }
            }

            // the order they arrive in: the safe one the player is meant to compare against comes FIRST when its
            // hostile twin is in the same day, otherwise the hostile one sits in the middle where it is read
            if (twin != null) { result.Items.Add(twin); if (hostilePick != null) result.Items.Add(hostilePick); }
            else { if (firstSafe != null) result.Items.Add(firstSafe); if (hostilePick != null) result.Items.Add(hostilePick); }

            if (third != null && !Contains(result.Items, third.id)) result.Items.Add(third);
            // a day is never longer than its page can turn through comfortably, and never shorter than one
            while (result.Items.Count > PerDay) result.Items.RemoveAt(result.Items.Count - 1);
            while (result.Items.Count < 1 && firstSafe != null) result.Items.Add(firstSafe);

            foreach (var item in result.Items)
            {
                result.Answered.Add(InboxVerdict.None);
                result.ArrivalDays.Add(day);
                result.DeadlineDays.Add(day);
                result.LinkOpened.Add(false);
                result.DeadlinePenaltyApplied.Add(false);
            }
            return result;
        }

        /// <summary>
        /// Rebuilds today's queue from deterministic content plus a saved prior queue. Existing unresolved mail is
        /// carried first (oldest deadline first); new mail joins behind it. Answered mail is retained only when
        /// restoring the same day. No identity or score is inferred from the template's host string.
        /// </summary>
        public static InboxDay BuildWithCarryover(int seed, int day, IList<InboxItem> pool,
                                                   IList<InboxMessageSave> saved, out int missedDeadlineCount)
        {
            missedDeadlineCount = 0;
            var result = new InboxDay { Day = day };
            var lookup = new Dictionary<string, InboxItem>(StringComparer.Ordinal);
            if (pool != null)
                foreach (var item in pool)
                    if (item != null && !string.IsNullOrEmpty(item.id) && !lookup.ContainsKey(item.id))
                        lookup.Add(item.id, item);

            bool restoringSameDay = false;
            if (saved != null)
                foreach (var state in saved)
                    if (state != null && state.snapshotDay == day) { restoringSameDay = true; break; }

            if (saved != null)
            {
                foreach (var state in saved)
                {
                    if (state == null || string.IsNullOrEmpty(state.templateId)) continue;
                    if (restoringSameDay ? state.snapshotDay != day : state.answered != (int)InboxVerdict.None) continue;
                    InboxItem item;
                    if (!lookup.TryGetValue(state.templateId, out item)) continue;
                    if (!restoringSameDay && !item.requiresResponse) continue;
                    Append(result, item, state.arrivalDay, state.deadlineDay,
                           (InboxVerdict)state.answered, state.linkOpened, state.deadlinePenaltyApplied);
                    if (state.linkOpened && result.LinkReceipts.Count > 0)
                        result.LinkReceipts[result.LinkReceipts.Count - 1] = state.linkReceipt ?? string.Empty;
                }
            }

            if (!restoringSameDay)
            {
                var fresh = Build(seed, day, pool);
                foreach (var item in fresh.Items)
                {
                    bool alreadyQueued = false;
                    foreach (var existing in result.Items)
                        if (existing != null && existing.id == item.id) { alreadyQueued = true; break; }
                    if (!alreadyQueued) Append(result, item, day, day, InboxVerdict.None, false, false);
                }
                // Both values are negative trust deltas: dividing the applied delta by the per-message cost
                // yields a positive count for the bootstrap's summary receipt.
                missedDeadlineCount = ApplyMissedDeadlines(result, day) / MissedDeadlineTrustCost;
            }
            return result;
        }

        private static void Append(InboxDay day, InboxItem item, int arrivalDay, int deadlineDay,
                                  InboxVerdict answered, bool linkOpened, bool deadlinePenaltyApplied)
        {
            day.Items.Add(item);
            day.Answered.Add(answered);
            day.ArrivalDays.Add(arrivalDay);
            day.DeadlineDays.Add(deadlineDay);
            day.LinkOpened.Add(linkOpened);
            day.LinkReceipts.Add(string.Empty);
            day.DeadlinePenaltyApplied.Add(deadlinePenaltyApplied);
        }

        /// <summary>Apply the bounded missed-deadline consequence once per actionable unanswered message.</summary>
        public static int ApplyMissedDeadlines(InboxDay day, int currentDay)
        {
            if (day == null) return 0;
            int delta = 0;
            int count = Math.Min(day.Items == null ? 0 : day.Items.Count,
                                 Math.Min(day.DeadlineDays == null ? 0 : day.DeadlineDays.Count,
                                          day.DeadlinePenaltyApplied == null ? 0 : day.DeadlinePenaltyApplied.Count));
            for (int i = 0; i < count; i++)
            {
                var item = day.Items[i];
                if (item == null || !item.requiresResponse || day.AnswerAt(i) != InboxVerdict.None ||
                    day.DeadlinePenaltyApplied[i] || currentDay <= day.DeadlineDays[i]) continue;
                day.DeadlinePenaltyApplied[i] = true;
                delta += MissedDeadlineTrustCost;
            }
            return delta;
        }

        public static string DeadlineReceiptLine(int missedCount, int trustDelta)
        {
            if (missedCount <= 0) return string.Empty;
            return "MISSED " + missedCount + " DEADLINES. TRUST " + trustDelta + " (ONCE).";
        }

        public static string DeadlineLine(InboxDay day, int index, int currentDay)
        {
            if (day == null || index < 0 || index >= day.Count) return string.Empty;
            if (!day.Items[index].requiresResponse) return "FYI - NO REPLY REQUIRED";
            if (day.AnswerAt(index) != InboxVerdict.None) return "CLOSED - " + VerdictWord(day.AnswerAt(index));
            if (index < day.DeadlineDays.Count && currentDay > day.DeadlineDays[index])
                return index < day.DeadlinePenaltyApplied.Count && day.DeadlinePenaltyApplied[index]
                    ? "OVERDUE -2 TRUST (ONCE)"
                    : "OVERDUE - RESOLVE NOW";
            int due = index < day.DeadlineDays.Count ? day.DeadlineDays[index] : currentDay;
            return "DUE D" + due;
        }

        /// <summary>Runs an explicitly requested local simulation. No URL is ever resolved or launched.</summary>
        public static InboxLinkResult SimulateLinkOpen(InboxDay day, int index)
        {
            var result = new InboxLinkResult();
            if (day == null || index < 0 || index >= day.Count || day.Items[index] == null ||
                !day.Items[index].requiresResponse || string.IsNullOrEmpty(day.Items[index].linkUrl) ||
                day.AnswerAt(index) != InboxVerdict.None)
            {
                result.WasBlocked = true;
                result.Receipt = "NO LIVE LINK ACTION. REPORT OR REFUSE FIRST TO BLOCK IT.";
                return result;
            }
            while (day.LinkOpened.Count <= index) day.LinkOpened.Add(false);
            if (day.LinkOpened[index])
            {
                result.WasBlocked = true;
                result.Receipt = "SIMULATION ALREADY RUN. NO SECOND EFFECT.";
                return result;
            }
            day.LinkOpened[index] = true;
            result.Opened = true;
            if (day.Items[index].malicious)
            {
                result.TrustDelta = -10;
                result.Breach = 1;
                result.Receipt = "SIMULATED INCIDENT: HOST MISMATCH. NO SITE WAS OPENED.";
            }
            else result.Receipt = "SAFE REFERENCE. EXTERNAL NAVIGATION SUPPRESSED.";
            while (day.LinkReceipts.Count <= index) day.LinkReceipts.Add(string.Empty);
            day.LinkReceipts[index] = result.Receipt;
            return result;
        }

        public static List<InboxMessageSave> SaveState(InboxDay day)
        {
            var saved = new List<InboxMessageSave>();
            if (day == null) return saved;
            for (int i = 0; i < day.Count; i++)
            {
                var item = day.Items[i];
                if (item == null) continue;
                saved.Add(new InboxMessageSave
                {
                    templateId = item.id,
                    snapshotDay = day.Day,
                    arrivalDay = i < day.ArrivalDays.Count ? day.ArrivalDays[i] : day.Day,
                    deadlineDay = i < day.DeadlineDays.Count ? day.DeadlineDays[i] : day.Day,
                    answered = (int)day.AnswerAt(i),
                    linkOpened = i < day.LinkOpened.Count && day.LinkOpened[i],
                    linkReceipt = i < day.LinkOpened.Count && day.LinkOpened[i] ? day.LinkReceiptAt(i) : string.Empty,
                    deadlinePenaltyApplied = i < day.DeadlinePenaltyApplied.Count && day.DeadlinePenaltyApplied[i]
                });
            }
            return saved;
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

        // ------------------------------------------------------------------ the mail, as lines
        //
        // THE HEADER, WRAPPED. Sender, address, subject -- in that order, because the address is the tell on the
        // template where the domain is wrong and the sender's name is the tell on the ones where it is not.
        // The address gets two rows to itself: the longest the content ships is 35 characters, and an address cut
        // at the screen's edge is a tell the player cannot see.
        public static List<string> HeaderLines(InboxItem item)
        {
            var lines = new List<string>();
            if (item == null) return lines;
            AddHeader(lines, "FROM  ", item.from, 2, GlassCols);
            if (!string.IsNullOrEmpty(item.linkUrl))
            {
                // A player must see the comparison before deciding, not turn past sender boilerplate to find it.
                // Put the expected host and full literal URL immediately after the sender; ADDR/SUBJ follow.
                if (!string.IsNullOrEmpty(item.expectedDomain))
                    AddHeader(lines, "EXPECT ", item.expectedDomain, 2, GlassCols);
                AddHeader(lines, "HOST  ", LinkHost(item.linkUrl), 3, GlassCols);
                AddHeader(lines, "LINK  ", item.linkUrl, 4, GlassCols);
            }
            AddHeader(lines, "ADDR  ", item.fromAddress, 2, GlassCols);
            AddHeader(lines, "SUBJ  ", item.subject, 2, GlassCols);
            return lines;
        }

        public static string LinkHost(string linkUrl)
        {
            Uri uri;
            return Uri.TryCreate(linkUrl, UriKind.Absolute, out uri) ? uri.Host.ToLowerInvariant() : string.Empty;
        }

        private static void AddHeader(List<string> lines, string label, string value, int maxRows, int cols)
        {
            string key = (label ?? string.Empty).Trim();
            bool addressLike = key == "ADDR" || key == "HOST" || key == "EXPECT" || key == "LINK";
            var wrapped = addressLike
                // A host/URL is not prose. Break only at URL delimiters and retain every character, because the
                // last host label is the tell. The address-aware wrapper is shared with the letter and tests.
                ? TextWrap.WrapAddress((value ?? string.Empty).Trim(), cols - label.Length)
                : TextWrap.Wrap((value ?? string.Empty).Trim(), cols - label.Length);
            if (wrapped.Count == 0) { lines.Add(label.TrimEnd()); return; }
            lines.Add(label + wrapped[0]);
            for (int i = 1; i < wrapped.Count && i < maxRows; i++)
                lines.Add(new string(' ', label.Length) + wrapped[i]);
        }

        /// <summary>The body at the glass's width. The same wrapper the letter and the walk use.</summary>
        public static List<string> BodyLines(InboxItem item)
        {
            return TextWrap.Wrap(item == null ? string.Empty : item.body, GlassCols);
        }

        /// <summary>
        /// THE ANSWER BLOCK, IN AT MOST `AnswerRowsReserved` ROWS, because that is what every glass page reserves
        /// for it before the mail is placed. Unanswered it is the PRESS line, padded to two rows so the mail does
        /// not shift under the player's eye when he answers; answered it is the verdict plus a clear instruction
        /// to use NEXT for the complete receipt view.
        /// </summary>
        public const int AnswerRowsReserved = 2;

        public static List<string> AnswerLines(InboxDay day)
        {
            var lines = new List<string>();
            if (day == null || day.Current == null) return lines;
            var said = day.AnswerAt(day.Index);
            if (said == InboxVerdict.None)
            {
                bool opened = day.LinkOpened != null && day.Index < day.LinkOpened.Count && day.LinkOpened[day.Index];
                lines.Add(opened ? "SIMULATION RAN" : "PRESS " + VerdictLabel(day.Current.kind));
                var linkReceipt = opened ? TextWrap.Wrap(day.LinkReceiptAt(day.Index), GlassCols) : new List<string>();
                lines.Add(linkReceipt.Count > 0 ? linkReceipt[0] : string.Empty);
                return lines;
            }
            lines.Add("ANSWER  " + VerdictWord(said));
            // The full receipt is now its own glass view. Never leave a fragment looking like the whole reason.
            bool lastMailSheet = day.Sheet + 1 >= SheetCount(day);
            lines.Add(lastMailSheet ? "NEXT: RECEIPT" : "NEXT: MAIL / RECEIPT");
            return lines;
        }

        /// <summary>The answer block with its blank row removed: what the glass prints and the gates expect at the
        /// bottom of every page. The reserved block is layout; this is type.</summary>
        public static List<string> PaintedAnswerLines(InboxDay day)
        {
            var painted = new List<string>();
            foreach (var line in AnswerLines(day)) if (!string.IsNullOrEmpty(line)) painted.Add(line);
            return painted;
        }

        /// <summary>Cut to the screen's columns. The one place a line is bounded.</summary>
        public static string Fit(string s, int columns)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Length <= columns ? s : s.Substring(0, columns);
        }

        // ------------------------------------------------------------------ the glass
        //
        // THE INBOX IS READ ON THE MONITOR (v130.51, and it was the player's idea, in his own words):
        //
        //     "when inbox is clicked, maybe we should make the monitor switch between inbox and applicant
        //      details"
        //
        //     and again, having seen the first draft of this round:
        //
        //     "why does the page close when looking at another email, maybe the page itself should transition
        //      not overlap each other"
        //
        // He is right on both counts, and for one reason: this game's screen IS the CRT. A sheet the size of a
        // letter that covers the desk is a second paper metaphor, and every other page in the game (the letter,
        // the help page, the night card) is already a sheet because those things are READ ON PAPER. Mail is not
        // -- mail is on the screen the hiring officer already has. So the inbox takes the glass, the way the
        // applicant's card does, and the desk stays a desk underneath.
        //
        // WHAT THAT MEANS FOR THE LAYOUT. The monitor glass is not the letter's sheet: it is 175 x 116 art px
        // holding 20 columns and 10 rows at one-to-one type, i.e. about a third of the letter's copy per line and
        // the same number of lines. A 279-character body is therefore ~14 lines on the glass -- more than one
        // screen -- so the SAME pagination rule applies, computed from these numbers instead of the sheet's.
        // This block is that rule, and the ONLY difference between it and the sheet's is the budget.
        /// <summary>Columns of type across the glass: 175 px / (5 px glyph + 2 px gap).</summary>
        public const int GlassCols = 25;
        /// <summary>
        /// The pen's horizontal step on the glass: the 5 px glyph cell plus the font's 2 px letter gap. Column
        /// count and column POSITION both come from this one number (MonitorScreen.LetterGap), so a change to the
        /// font's spacing moves the wrap width and the pixel layout together instead of leaving one behind.
        /// </summary>
        public const int GlyphPitch = 7;
        /// <summary>Rows of type down the glass: 116 px / (7 px glyph + 3 px gap).</summary>
        public const int GlassRows = 11;
        /// <summary>
        /// Where the mail's text starts on the glass. The card's own heading rows are printed by the CARD (the
        /// presenter repaints them each frame), so the mail is laid out BELOW them -- one row of heading and one
        /// of gap. The presenter clamps this to the glass it actually has, which is the number the gates measure.
        /// </summary>
        public const int GlassFirstRow = 1;

        /// <summary>
        /// How many glass pages one email may run to. Three is enough for every template the content ships (the
        /// longest is 17 lines against 7 rows a page) and short enough that a run of pages never feels like a
        /// document: mail on a CRT is skimmed, and a fourth page would be a report.
        /// </summary>
        public const int MaxSheetsPerEmail = 3;

        /// <summary>The rows of mail a glass page holds, once its heading and answer block are taken off.</summary>
        public static int GlassContentRows(int firstRow, int rows)
        {
            // ONE BUDGET. This used to compute its own copy of the sum, and `SheetCount` paginated with THIS one
            // while the painter laid out with that one -- two formulas that happened to agree at 7. Now the
            // screen owns the number and paging asks it, so a future change to either cannot split them.
            // v130.56: it must also HONOUR the first row, or the glass pays for the heading twice.
            return MailContentRowsFrom(firstRow, rows);
        }

        /// <summary>
        /// THE MAIL, WRAPPED TO THE GLASS: sender, address, subject, a blank, the body -- one stream, because
        /// paginating a single stream is what lets a 35-character address or a 54-character subject cost body
        /// rows instead of overflowing the screen.
        /// </summary>
        public static List<string> GlassContent(InboxItem item, int cols)
        {
            var content = new List<string>();
            if (item == null) return content;
            foreach (var h in HeaderLines(item)) content.AddRange(TextWrap.Wrap(h, cols));
            content.Add(string.Empty);
            foreach (var b in BodyLines(item)) content.AddRange(TextWrap.Wrap(b, cols));
            return content;
        }

        /// <summary>
        /// HOW MANY GLASS PAGES THIS MAIL NEEDS. Settled from the email copy and independent of answer state.
        /// The full receipt is a separate stop in the existing turn sequence, so answering never steals body rows
        /// or changes an email's pagination behind the player's back.
        /// </summary>
        public static int SheetCount(InboxDay day)
        {
            if (day == null || day.Current == null) return 1;
            int cols = GlassCols, firstRow = GlassFirstRow, rows = GlassRows;
            int content = GlassContent(day.Current, cols).Count + 1; // one explicit DUE/OVERDUE/FYI row
            int room = GlassContentRows(firstRow, rows);
            int sheets = (content + room - 1) / room;
            if (sheets < 1) sheets = 1;
            if (sheets > MaxSheetsPerEmail) sheets = MaxSheetsPerEmail;
            return sheets;
        }

        /// <summary>The sheets the email now on the page needs, whatever its answer state.</summary>
        public static int SheetCountOf(InboxDay day) { return SheetCount(day); }

        /// <summary>One step through mail, optional full receipt, then the next email. False without mutation at
        /// either end. Backwards from an email lands on the prior receipt if answered, otherwise its last sheet.</summary>
        public static bool Turn(InboxDay day, int delta)
        {
            if (day == null || day.Count == 0 || delta == 0) return false;

            // Receipt is one extra stop in the existing PREV/NEXT sequence, after the email's last sheet.
            // It does not change the email's sheet count or consume any of its body rows.
            bool answered = day.Current != null && day.Current.requiresResponse &&
                            day.AnswerAt(day.Index) != InboxVerdict.None;
            if (day.ReceiptView && answered)
            {
                if (delta < 0)
                {
                    day.ReceiptView = false;
                    return true;                 // answer-time entry returns to the exact mail sheet the player read
                }
                int nextSheet = day.Sheet + 1;
                if (nextSheet < SheetCount(day))
                {
                    day.Sheet = nextSheet;
                    day.ReceiptView = false;
                    return true;
                }
                if (day.Index + 1 >= day.Count) return false;
                day.Index++;
                day.Sheet = 0;
                day.ReceiptView = false;
                return true;
            }
            day.ReceiptView = false;

            int sheets = SheetCount(day);
            int sheet = day.Sheet + delta;
            if (sheet >= 0 && sheet < sheets) { day.Sheet = sheet; return true; }
            if (delta > 0)
            {
                if (answered)
                {
                    day.ReceiptView = true;
                    return true;
                }
                if (day.Index + 1 >= day.Count) return false;
                day.Index++;
                day.Sheet = 0;
                return true;
            }
            if (day.Index - 1 < 0) return false;
            day.Index--;
            day.Sheet = SheetCount(day) - 1;
            day.ReceiptView = day.Current != null && day.Current.requiresResponse &&
                              day.AnswerAt(day.Index) != InboxVerdict.None;
            return true;
        }

        /// <summary>
        /// THE GLASS PAGE, as lines: the heading (INBOX n/N and, when the mail runs long, sheet s/S), then as
        /// much of the email as the glass holds, then the answer block. Same pagination as the sheet -- `SheetCount`
        /// -- because the SHEETS ARE THE MAIL'S, not the surface's: turning the glass must walk exactly the pages
        /// the letter would have, or the player learns two different shapes for one email.
        /// </summary>
        // ------------------------------------------------------------------ THE MAIL SURFACE (v130.54, A32)
        //
        // The player: "make it like a real email screen but above all it works." The second half was the
        // instruction; this block is an honest attempt at the first half, and it records what the glass cannot do.
        //
        // WHAT WAS WRONG, and it is not a guess: the mail was ONE STREAM of rows -- sender, address, subject, a
        // blank, the body -- wrapped to 25 columns and painted in a SINGLE INK. His screenshot shows the result: a
        // wall of pale text with nothing saying where the sender stops and the mail begins, because nothing
        // distinguished the rows. Three ranks of ink existed on the tube and the mail used one of them.
        //
        // WHAT WAS TRIED AND REFUSED, MEASURED. The obvious mail-client layout -- a fixed header block with a
        // label gutter, two rules, then the body:
        //
        //     0 INBOX 1/1 1/6       1 --------------
        //     2 FROM Operations Desk
        //     3 ADDR ops.desk@company-hr.
        //     4 SUBJ ACTION REQUIRED: quo
        //     5 --------------
        //     6 ..body..             7 ..body..            8 --------------
        //     9 PRESS REFUSE        10
        //
        // Ported faithfully and run against the shipped content before any C# changed. It is WORSE, twice over:
        //
        //   * a 5-column gutter plus three fixed rows leaves TWO body rows, so a 12-line email pages in SIX
        //     sheets instead of three. Six pages of two lines is not a mail client, it is a stutter.
        //   * the address prints as `ops.desk@company-hr.` -- the domain TAIL is cut off, and the tail is exactly
        //     where the tell lives (`company-hr.examp1e`, one character swapped). The layout would have hidden
        //     the single thing the player is reading the header FOR.
        //
        // The second failure is fatal on its own, and no amount of restyling fixes it: 25 columns cannot hold a
        // 5-column gutter and a 35-character address at the same time. So the header stays in the CONTINUOUS
        // WRAP it already had -- which is what lets an address wrap across two rows and stay whole -- and what
        // this block adds is the two things the glass CAN afford:
        //
        //   1. A RULE under the heading, so the screen has a top edge the way a mail pane does, and the body is
        //      visibly the mail rather than more of the preamble.
        //   2. A RANK ON EVERY ROW, so the sender's name, the address, the subject and the body are painted in
        //      DIFFERENT INKS instead of one. Rank is assigned where the row is BUILT; the painter maps it to a
        //      palette colour. The old painter decided ink by matching the start of the string ("PRESS ", "ADDR"),
        //      which meant editing a label silently demoted its row.
        //
        // WHAT IS DELIBERATELY STILL NOT BUILT: a LIST of the day's mail. Three emails, a three-item list, on a
        // glass that would give two rows to the body. A/D and PREV/NEXT already turn through the day. If the day
        // grows past three, this comment is where to notice that the arithmetic has changed.

        /// <summary>
        /// THE INK LADDER. Higher rank = louder. One place, so the painter and the layout cannot disagree about
        /// which row is which -- see InboxGlass.InkFor for the mapping to the tube's three inks.
        /// </summary>
        public const int RankHeading = 0, RankRule = 1, RankLabel = 2, RankName = 3, RankAddress = 4,
                         RankSubject = 5, RankBody = 6, RankAnswer = 7;

        /// <summary>One row of the mail surface: the words, and how loud they are.</summary>
        public sealed class MailRow
        {
            public string Text;
            /// <summary>One of the Rank* constants. The painter owns the palette; this owns the ordering.</summary>
            public int Rank;
            public MailRow(string text, int rank) { Text = text; Rank = rank; }
        }

        /// <summary>The mark a page shows when the sheet cap stops the player turning to the rest of the mail.</summary>
        public const string MoreMark = "~MORE";

        /// <summary>The rule a mail pane puts under its title bar. Drawn, not typed from a glyph.</summary>
        public const char RuleChar = '-';

        /// <summary>The rule's own row, directly under the heading: row 1 of the glass.</summary>
        public const int MailRuleRow = 1;

        /// <summary>
        /// HOW MANY ROWS OF MAIL ONE GLASS PAGE HOLDS. Every fixed row is taken off here and nowhere else.
        ///
        /// THE OFF-BY-ONE THAT SHIPPED (v130.56, found by my own gates the first time this repo could compile
        /// them). This said `rows - 1 - 1 - AnswerRowsReserved` -- heading, rule, answer block -- which is 7 on
        /// an 11-row glass. But `MailLines` prints heading, rule, then `room` content rows and THEN the answer
        /// block: that is 2 + room + 2 = 11 only when room is 7, and the gate counts from the first row BELOW
        /// the rule (`GlassFirstRow = 1`), so it saw 7 content rows + 2 answer rows = 9 rows under a row-1
        /// start, i.e. row 10 of an 11-row glass occupied after the answer block had already claimed 9 and 10.
        /// The extra row was the rule. The comment above even said "No other fixed rows", while the code
        /// subtracted a rule that the heading arithmetic had already counted.
        ///
        /// The budget is now `rows` minus three names, written once: heading, rule, and the answer block. The
        /// old `firstRow` argument was a second way to say the same thing by hand, and it is why two formulas
        /// drifted apart in the first place.
        /// </summary>
        public static int MailContentRows(int rows)
        {
            int room = rows - 1 - 1 - AnswerRowsReserved;     // heading + rule + answer block
            return room < 1 ? 1 : room;
        }

        /// <summary>
        /// THE ROWS THAT FIT BELOW `firstRow`. The glass, the crate and the tube paint from a first row down, so
        /// the budget they share is the same arithmetic asked a different question -- one implementation, so a
        /// caller cannot get a different answer than the screen.
        /// </summary>
        public static int MailContentRowsFrom(int firstRow, int rows)
        {
            return MailContentRows(rows - firstRow);
        }

        /// <summary>The row the answer block starts on, derived so it cannot drift from MailContentRows.</summary>
        public static int AnswerRowFor(int rows) { return rows - AnswerRowsReserved; }

        /// <summary>
        /// THE SCREEN. One sheet of one email, as rows carrying their own ink rank. `cols` and `rows` are the
        /// glass measured from the shipped font by the caller (InboxGlass.Columns / Rows).
        /// </summary>
        public static List<MailRow> MailLines(InboxDay day, int cols, int rows)
        {
            var lines = new List<MailRow>();
            if (day == null || day.Count == 0 || day.Current == null)
            {
                lines.Add(new MailRow(Fit(PageTitle, cols), RankHeading));
                lines.Add(new MailRow(Fit(new string(RuleChar, cols), cols), RankRule));
                lines.Add(new MailRow(Fit("NO MAIL TODAY.", cols), RankBody));
                return lines;
            }

            var item = day.Current;
            if (day.ReceiptView && item.requiresResponse && day.AnswerAt(day.Index) != InboxVerdict.None)
                return ReceiptLines(day, cols, rows);

            int sheets = SheetCount(day);
            int sheet = day.Sheet < 0 ? 0 : (day.Sheet >= sheets ? sheets - 1 : day.Sheet);

            string heading = PageTitle + " D" + day.Day.ToString() + " " + (day.Index + 1).ToString() + "/" + day.Count.ToString();
            if (sheets > 1) heading += " " + (sheet + 1).ToString() + "/" + sheets.ToString();
            lines.Add(new MailRow(Fit(heading, cols), RankHeading));
            lines.Add(new MailRow(Fit(new string(RuleChar, cols), cols), RankRule));

            // THE CONTENT, ranked per row. Same wrap as before -- an address still wraps whole across two rows,
            // which is why the tell survives. HeaderLines() emits FROM/ADDR/SUBJ; each is given its own rank here.
            int room = MailContentRowsFrom(GlassFirstRow, rows);
            int start = 0;
            for (int i = 0; i < sheet; i++) start += room;
            var content = RankedContent(item, cols);
            content.Insert(0, new MailRow(Fit(DeadlineLine(day, day.Index, day.Day), cols), RankAnswer));
            int printed = 0;
            for (int i = start; i < content.Count && printed < room; i++, printed++)
                lines.Add(content[i]);
            // A CUT MUST SAY SO (v130.55). `SheetCount` caps at MaxSheetsPerEmail = 3, so mail longer than three
            // sheets is NOT reachable by turning -- and in v130.54 that copy simply vanished. The old renderer
            // ended a truncated page with "~MORE"; the redesign dropped that mark while writing the mail surface,
            // and the gate that refuses lost copy (`The_mail_is_never_silently_dropped`) still passed because no
            // SHIPPED email is long enough to hit the cap. A latent regression behind a green gate, found by
            // reading the paging cap instead of trusting the suite.
            // The mark REPLACES a printed row -- it never adds one. The first cut of this block appended it
            // after the padding loop, which pushed the sheet to 12 rows on an 11-row glass and buried the
            // answer block ("prints '' where 'PRESS ALLOW' belongs"). Four of my own gates refused it the
            // moment I could finally compile: inbox_glass_overflows, inbox_glass_answer_buried,
            // inbox_glass_template_overflows. The rule the file already states in capitals is that the body
            // pads rather than the block moving up; a mark that adds a row breaks exactly that.
            if (printed == 0) { lines.Add(new MailRow(string.Empty, RankBody)); printed = 1; }
            while (printed < room) { lines.Add(new MailRow(string.Empty, RankBody)); printed++; }

            // WHEN THE PAGE MUST SAY "THERE IS MORE", AND WHEN IT MUST NOT (v130.56, BUG-205).
            //
            // Dumping the real screen (proof/dumpmail) showed what stamping every cut page did:
            //
            //     |SUBJ APPLICATION CLOSURE |
            //     |NOTICE FOR THE OPEN ~MORE|     <- the word POSITION was eaten to fit the mark
            //     | ~MORE                   |     <- a row holding nothing but the mark
            //
            // Two faults in one: the mark REPLACED body words, and it appeared on pages that had already told
            // the player the same thing in the heading (`INBOX 1/1 1/2`). A page that says 1/2 needs no
            // marker; it needs the next sheet.
            //
            // The mark is owed in exactly one situation: the content continues but the SHEET CAP means the
            // player cannot turn to it. Then the heading still reads `3/3` and would be lying. So it goes on
            // its own row, in the padding, and never over a printed word.
            bool continuesBeyondCap = (sheet + 1) >= sheets
                                   && sheets >= MaxSheetsPerEmail
                                   && content.Count > sheets * room;
            if (continuesBeyondCap)
            {
                // the last padded row, which is blank by construction
                lines[lines.Count - 1] = new MailRow(Fit(MoreMark, cols), RankBody);
            }

            // THE ANSWER BLOCK, ALWAYS TWO ROWS, ALWAYS LAST. `AnswerLines` (not PaintedAnswerLines) is used on
            // purpose: the unanswered block is ["PRESS REFUSE", ""] and the answered one is ["ANSWER ...",
            // "NEXT: RECEIPT" or "NEXT: MAIL / RECEIPT"]. Filtering the blank -- which is what the painter used to do -- made the
            // screen TEN rows when unanswered and ELEVEN when answered, so every email grew a row the instant the
            // player judged it. Measured while porting this layout; the block's own doc comment has warned about
            // the shift since v130.50 and nothing enforced it.
            var answer = AnswerLines(day);
            for (int i = 0; i < AnswerRowsReserved; i++)
                lines.Add(new MailRow(Fit(i < answer.Count ? answer[i] : string.Empty, cols), RankAnswer));
            return lines;
        }

        /// <summary>
        /// The answered email's complete receipt on a separate glass view. It uses the full screen below the
        /// normal heading/rule instead of taking rows away from email pagination. Shipped receipts fit in the
        /// remaining eight rows; the generated raster gate sweeps every template and verdict to enforce that.
        /// </summary>
        public static List<MailRow> ReceiptLines(InboxDay day, int cols, int rows)
        {
            var lines = new List<MailRow>();
            if (day == null || day.Current == null) return lines;
            var said = day.AnswerAt(day.Index);
            if (said == InboxVerdict.None) return lines;

            string heading = PageTitle + " D" + day.Day.ToString() + " " +
                             (day.Index + 1).ToString() + "/" + day.Count.ToString() + " RECEIPT";
            lines.Add(new MailRow(Fit(heading, cols), RankHeading));
            lines.Add(new MailRow(Fit(new string(RuleChar, cols), cols), RankRule));
            lines.Add(new MailRow(Fit("ANSWER  " + VerdictWord(said), cols), RankAnswer));
            foreach (var line in TextWrap.WrapReceipt(Judge(day.Current, said).DebriefLine, cols))
                lines.Add(new MailRow(Fit(line, cols), RankBody));
            return lines;
        }

        /// <summary>
        /// The content stream with a rank per row: the three header rows carry their own ranks, the blank spacer
        /// and every body row carry RankBody. Wrapping stays the ORIGINAL single stream, so the row budget and
        /// the pagination are byte-for-byte what they were -- only the ink changes.
        /// </summary>
        public static List<MailRow> RankedContent(InboxItem item, int cols)
        {
            var rows = new List<MailRow>();
            if (item == null) return rows;
            var heads = HeaderLines(item);
            for (int i = 0; i < heads.Count; i++)
            {
                int rank = i == 0 ? RankName : (i == 2 ? RankSubject : (i >= 1 ? RankAddress : RankBody));
                foreach (var w in TextWrap.Wrap(heads[i], cols))
                    rows.Add(new MailRow(Fit(w, cols), rank));
            }
            rows.Add(new MailRow(string.Empty, RankBody));
            foreach (var b in BodyLines(item))
                rows.Add(new MailRow(Fit(b, cols), RankBody));
            return rows;
        }

        /// <summary>
        /// DOES THE ADDRESS SURVIVE THE SCREEN? Not "does it fit one row" -- it does not, and it does not need to:
        /// the wrap puts it on two rows and keeps every character. This asks the question that actually matters:
        /// is the LAST LABEL of the domain printed somewhere the player can read it? The tell for a lookalike is
        /// one character at the end of the domain, so a screen that truncates it is an unfair screen.
        /// </summary>
        public static bool AddrIsWhole(InboxItem item, int cols)
        {
            if (item == null) return true;
            string addr = (item.fromAddress ?? string.Empty).Trim();
            if (addr.Length == 0) return true;
            // The layout and this question must use the SAME wrapper or they cannot agree (v130.56, BUG-204):
            // the screen wraps an address with WrapAddress and this used to ask Wrap, so the gate was checking
            // a layout the screen had stopped using.
            return TextWrap.AddressFitsWhole(addr, cols);
        }
        /// <summary>
        /// THE SAME SCREEN AS PLAIN STRINGS. Kept because a page of mail is still READ as text by the gates that
        /// check the words fit, the answer block is present, and nothing is silently dropped -- those questions are
        /// about the copy, not about the ink. The painter uses MailLines (it needs the ranks); everything that only
        /// needs to know what the screen SAYS uses this. One screen, two views, no second layout to keep in step.
        /// </summary>
        public static List<string> GlassLines(InboxDay day, int cols, int firstRow, int rows)
        {
            var text = new List<string>();
            foreach (var row in MailLines(day, cols, rows)) text.Add(row.Text ?? string.Empty);
            return text;
        }

        /// <summary>
        /// WHICH PADS THE GLASS SHOWS (v130.51), in the glass's own reading order, left to right. He asked for the
        /// page's controls to change with what is on the screen: the three verdicts are the MAIL's, so they are on
        /// the glass under the mail; the way out and the turns belong to the SURFACE, and they stay where every
        /// other screen in this game keeps them. One list, so the rules and the paint cannot disagree, and a gate
        /// can walk it.
        /// </summary>
        public static List<string> GlassPads()
        {
            return new List<string> { "ALLOW", "REFUSE", "REPORT" };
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

            if (!string.IsNullOrEmpty(hostile.linkUrl))
            {
                if (string.IsNullOrEmpty(twin.linkUrl))
                    return hostile.id + " has a link but its safe twin has no comparable link";
                if (!string.Equals(hostile.expectedDomain, twin.expectedDomain, StringComparison.OrdinalIgnoreCase))
                    return hostile.id + " and its twin disagree about the expected official host";
                if (string.Equals(LinkHost(hostile.linkUrl), LinkHost(twin.linkUrl), StringComparison.OrdinalIgnoreCase))
                    return hostile.id + " and its twin have the same visible link host";
                if (!string.Equals(LinkHost(twin.linkUrl), twin.expectedDomain, StringComparison.OrdinalIgnoreCase))
                    return twin.id + " does not use its stated canonical host";
            }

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
        /// <summary>
        /// THE READING LINE: how much mail is LEFT, out of how much the day brought -- "INBOX  2/2", "INBOX  1/3".
        ///
        /// It shipped as `Count - Unanswered` (v130.50), which is the number of emails ALREADY ANSWERED, and it
        /// is the wrong half of the fraction: a fresh day's inbox read "INBOX 0/1" on the desk, which says the
        /// player has nothing to do, and it counted UP as he worked through the mail. The plate is a to-do, so it
        /// counts down. `Unanswered` is already exactly that number -- the shipped gate was right and this
        /// function was wrong, which is the reverse of the usual direction and worth the comment.
        /// </summary>
        public static string ReadingLine(InboxDay day)
        {
            if (day == null || day.Count == 0) return "INBOX  0";
            return "INBOX  " + day.Unanswered.ToString() + "/" + day.Count.ToString();
        }
    }
}
