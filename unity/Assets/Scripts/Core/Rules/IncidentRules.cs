// HR//0D -- IncidentRules: the night the building fought back.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine) -> testable headlessly, identical on every platform
//
// THE PLAYER'S ASK (2026-11-30, verbatim):
//   "Is it possible for us to have events where the AI tries to compromise the companies data and the player
//    has to take proper response in order to mitigate it, the user is guided by the game on what to do and
//    will give him puzzles to solve."
//
// This file is THE RULE. It decides what is happening, what the correct response is, how much damage an
// answer stops or lets through, and what it costs. It draws nothing and owns no text on screen: the view is
// IncidentView, and the copy lives HERE so that a gate can read every line without a renderer.
//
// WHY AN INCIDENT AND NOT ANOTHER APPLICANT
//   An applicant asks "is this a person". An incident asks "what is happening, and what do I do about it".
//   It reuses the one resource the game already makes precious -- time you would have spent verifying -- so
//   it competes with the desk instead of sitting beside it. The player who ignores the alarm to read a letter
//   is the player the real attack is aimed at.
//
// WHAT IS TAUGHT, WITHOUT A LECTURE (each incident names a move an attacker really makes)
//   Ransomware       offline backups are the answer, and paying is what makes them work
//   PasswordSpray    one long passphrase and not reusing it; lockout is not the enemy
//   Phishing         the phone call is the check; the email is the attack
//   USBDrop          never plug in a found device
//   MFA Fatigue      the push nobody asked for is the attack, and you say so
//   DataExfil        data leaving is quieter than data changing
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    /// <summary>One thing that can go wrong at night. Six, and only six: a fifth was cut, not deferred.</summary>
    public enum IncidentKind
    {
        None = 0,
        Ransomware,
        PasswordSpray,
        Phishing,
        UsbDrop,
        MfaFatigue,
        DataExfil
    }

    /// <summary>One thing the player can actually do. Exactly one is right; the others are the tempting errors.</summary>
    public enum IncidentResponse
    {
        None = 0,
        RestoreOffline,      // Ransomware, right
        PayDemand,           // Ransomware, wrong -- and the worst wrong answer in the set
        IsolateOffline,      // Ransomware, half
        LockAndPassphrase,   // PasswordSpray, right
        BlockIp,             // PasswordSpray, half
        ResetEveryone,       // PasswordSpray, wrong
        CallTheNumber,       // Phishing, right
        ReplyAndAsk,         // Phishing, wrong (it is the attacker)
        PurgeAndIgnore,      // Phishing, half
        HandToSecurity,      // UsbDrop, right
        PlugItIn,            // UsbDrop, wrong
        JarIt,               // UsbDrop, half
        DenyAndReport,       // MfaFatigue, right
        ApproveIt,           // MfaFatigue, wrong
        WaitItOut,           // MfaFatigue, half
        CutTheFeed,          // DataExfil, right
        ChangePasswords,     // DataExfil, half
        RestartServers       // DataExfil, wrong
    }

    /// <summary>What one answer was worth. Damage is what got through; it is never negative, never hidden.</summary>
    public sealed class IncidentOutcome
    {
        public IncidentKind Kind;
        public bool Correct;
        public int DamagePrevented;     // of MaxDamage
        public int DamageSuffered;
        public int TrustDelta;          // charged at the time the answer is given
        public int CorruptionGained;    // 1 only when the answer let the whole thing through
        public string DebriefLine;      // what the game says, one line, upper case, paintable
        public string TeachingLine;     // the concept behind the mechanic, for the day summary
        public int MaxDamage;           // so the view can print "41 OF 60 STOPPED"
    }

    /// <summary>The three answers an incident offers, in a fixed order, so the layout cannot drift.</summary>
    public sealed class IncidentPlan
    {
        public IncidentKind Kind;
        public IncidentResponse[] Options = new IncidentResponse[3];
        public int MaxDamage;           // 60 / 45 / 35 by kind
        public int Right, Half, Wrong;  // which slot holds right / half / wrong
        public string Alarm;            // the headline the CRT screams at 02:14
        public string Detail;           // two lines: what the log shows
        public bool TriggeredBySkillGap; // cause receipt for the approved hire + access chain
    }

    public static class IncidentRules
    {
        // ---- the timing (v130.17). At most one incident a night, and only after the third day: the player
        // must know the building before the building turns on them.
        public const int FirstNight = 3;
        public const int NightSeconds = 75;      // the alarm runs while the player is still reading
        public const int CorruptionsGainedIfIgnored = 1;

        // ---- the price, in the same trust the desk already uses
        public const int TrustRight = 4;
        public const int TrustHalf = -1;
        public const int TrustWrong = -6;
        public const int TrustIgnored = -8;

        /// <summary>Does tonight have an incident? Steady, seeded: the same run always has the same night.</summary>
        public static IncidentKind ForNight(int day, int seed, int corruption)
        {
            if (day < FirstNight) return IncidentKind.None;
            // Severity follows the room: a building that is already corrupt is a building someone is inside.
            // A clean five days gets exactly one incident, on night 4 -- enough to teach, not enough to punish.
            int nights = day - FirstNight + 1;                  // 1 on day 3, 2 on day 4, 3 on day 5
            int picked = NightSeed(seed, day);
            if (corruption >= 2) return Roll(picked, nights + 1);
            if (corruption == 1) return Roll(picked, nights);
            // corruption 0: night 4 only
            return day == 4 ? Roll(picked, 1) : IncidentKind.None;
        }

        /// <summary>
        /// The approved skills/access chain substitutes the existing DataExfil incident for this night's seeded
        /// kind. No extra incident, response, damage, trust price, or corruption rule is created.
        /// </summary>
        public static IncidentKind ForNight(int day, int seed, int corruption, bool skillTriggeredDataExfil)
        {
            if (day < FirstNight) return IncidentKind.None;
            return skillTriggeredDataExfil ? IncidentKind.DataExfil : ForNight(day, seed, corruption);
        }

        private static int NightSeed(int seed, int day)
        {
            unchecked { return Math.Abs((seed * 7919) + (day * 104729) + 17) % 1000; }
        }

        /// <summary>How many incidents the run has to show, given a night count. Used by the generator gate.</summary>
        private static IncidentKind Roll(int value, int count)
        {
            // six kinds, in the order they are taught. A kind is never the SAME one twice in a run because the
            // caller walks forward; this function only decides WHICH of the six starts tonight.
            if (count <= 0) return IncidentKind.None;
            int start = value % 6;
            return (IncidentKind)((int)IncidentKind.Ransomware + start);
        }

        // ---- the plan: what the alarm says and which slot is right
        public static IncidentPlan Plan(IncidentKind kind)
        {
            var p = new IncidentPlan();
            p.Kind = kind;
            p.Right = 0; p.Half = 1; p.Wrong = 2;     // fixed; the OPTIONS are shuffled by slot below
            switch (kind)
            {
                case IncidentKind.Ransomware:
                    p.MaxDamage = 60;
                    p.Alarm = "FILES ARE BEING ENCRYPTED.";
                    p.Detail = "EVERY SHARED DRIVE IS RENAMING ITSELF .LOCKED. A NOTE DEMANDS 4.2 BTC.";
                    p.Options[0] = IncidentResponse.RestoreOffline;
                    p.Options[1] = IncidentResponse.IsolateOffline;
                    p.Options[2] = IncidentResponse.PayDemand;
                    break;
                case IncidentKind.PasswordSpray:
                    p.MaxDamage = 45;
                    p.Alarm = "SOMETHING IS GUESSING PASSWORDS.";
                    p.Detail = "1,204 FAILED LOGINS IN 40 MINUTES. THE ACCOUNTS ARE NOT LOCKED YET.";
                    p.Options[0] = IncidentResponse.LockAndPassphrase;
                    p.Options[1] = IncidentResponse.BlockIp;
                    p.Options[2] = IncidentResponse.ResetEveryone;
                    break;
                case IncidentKind.Phishing:
                    p.MaxDamage = 35;
                    p.Alarm = "PAYROLL WANTS NEW BANK DETAILS.";
                    p.Detail = "IT CAME FROM HR0D-SECURE.NET. THE REAL DOMAIN IS HR0D.NET.";
                    p.Options[0] = IncidentResponse.CallTheNumber;
                    p.Options[1] = IncidentResponse.PurgeAndIgnore;
                    p.Options[2] = IncidentResponse.ReplyAndAsk;
                    break;
                case IncidentKind.UsbDrop:
                    p.MaxDamage = 35;
                    p.Alarm = "A DRIVE WAS LEFT AT RECEPTION.";
                    p.Detail = "8 GB, UNLABELLED, WITH A FOLDER CALLED 'SALARIES - FINAL'.";
                    p.Options[0] = IncidentResponse.HandToSecurity;
                    p.Options[1] = IncidentResponse.JarIt;
                    p.Options[2] = IncidentResponse.PlugItIn;
                    break;
                case IncidentKind.MfaFatigue:
                    p.MaxDamage = 45;
                    p.Alarm = "PUSHES: ELEVEN, NOBODY ASKED.";
                    p.Detail = "NOBODY AT THE DESK ASKED TO SIGN IN. THE PROMPTS KEEP COMING.";
                    p.Options[0] = IncidentResponse.DenyAndReport;
                    p.Options[1] = IncidentResponse.WaitItOut;
                    p.Options[2] = IncidentResponse.ApproveIt;
                    break;
                case IncidentKind.DataExfil:
                    p.MaxDamage = 60;
                    p.Alarm = "FILES ARE LEAVING THE BUILDING.";
                    p.Detail = "190 MB LEFT THE BUILDING IN THE LAST HOUR. NOTHING WAS DELETED.";
                    p.Options[0] = IncidentResponse.CutTheFeed;
                    p.Options[1] = IncidentResponse.ChangePasswords;
                    p.Options[2] = IncidentResponse.RestartServers;
                    break;
                default:
                    p.MaxDamage = 0;
                    p.Alarm = "";
                    p.Detail = "";
                    break;
            }
            return p;
        }

        /// <summary>Builds the existing DataExfil plan with a cause receipt only when the approved chain fires.</summary>
        public static IncidentPlan Plan(IncidentKind kind, bool triggeredBySkillGap)
        {
            var p = Plan(kind);
            if (triggeredBySkillGap && kind == IncidentKind.DataExfil)
            {
                p.TriggeredBySkillGap = true;
                p.Detail = "A HIRED TASK MISSED ACCESS CONTROL. A GRANTED ACCOUNT IS EXPORTING.";
            }
            return p;
        }

        /// <summary>Seeded answer-order variant. Only the three existing choices move; rules and prices do not.</summary>
        public static IncidentPlan Plan(IncidentKind kind, bool triggeredBySkillGap, int runSeed, int day)
        {
            var plan = Plan(kind, triggeredBySkillGap);
            if (kind == IncidentKind.None) return plan;

            // Select one of the six permutations from a stable seed/day/kind hash. This does not use or perturb
            // System.Random, and replaying/resuming the same night gives the same visible order.
            int permutation = AnswerOrderHash(runSeed, day, kind) % 6;
            int[][] slots =
            {
                new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 },
                new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 }
            };
            var original = (IncidentResponse[])plan.Options.Clone();
            for (int slot = 0; slot < 3; slot++) plan.Options[slot] = original[slots[permutation][slot]];
            plan.Right = SlotOf(plan, original[0]);
            plan.Half = SlotOf(plan, original[1]);
            plan.Wrong = SlotOf(plan, original[2]);
            return plan;
        }

        public static IncidentPlan Plan(IncidentKind kind, int runSeed, int day)
        {
            return Plan(kind, false, runSeed, day);
        }

        private static int AnswerOrderHash(int seed, int day, IncidentKind kind)
        {
            unchecked
            {
                uint x = (uint)seed ^ ((uint)day * 0x9E3779B9u) ^ ((uint)kind * 0x85EBCA6Bu);
                x ^= x >> 16; x *= 0x7FEB352Du;
                x ^= x >> 15; x *= 0x846CA68Bu;
                x ^= x >> 16;
                return (int)(x % 6u);
            }
        }

        /// <summary>Where a response sits among the three offered answers: 0 right, 1 half, 2 wrong, -1 absent.</summary>
        public static int SlotOf(IncidentPlan plan, IncidentResponse r)
        {
            for (int i = 0; i < 3; i++) if (plan.Options[i] == r) return i;
            return -1;
        }

        /// <summary>
        /// The one function the game calls. It is pure: same plan, same answer, same numbers, every time. The
        /// incident cannot be "rolled again", which is what stops a player from re-reading until it is kind.
        /// </summary>
        public static IncidentOutcome Answer(IncidentPlan plan, IncidentResponse answer, string answerLabel)
        {
            var o = new IncidentOutcome();
            o.Kind = plan.Kind;
            o.MaxDamage = plan.MaxDamage;
            int slot = SlotOf(plan, answer);

            if (slot == plan.Right)
            {
                o.Correct = true;
                o.DamagePrevented = plan.MaxDamage;
                o.DamageSuffered = 0;
                o.TrustDelta = TrustRight;
                o.CorruptionGained = 0;
                o.DebriefLine = RightLine(plan.Kind);
                o.TeachingLine = TeachingOf(plan.Kind);
                return o;
            }

            if (slot == plan.Half)
            {
                // The half answer contains the damage without ending the cause: the alarm stops, the reason
                // does not. A third of it gets through, and that is what makes it not-right rather than wrong.
                o.Correct = false;
                o.DamageSuffered = plan.MaxDamage / 3;
                o.DamagePrevented = plan.MaxDamage - o.DamageSuffered;
                o.TrustDelta = TrustHalf;
                o.CorruptionGained = 0;
                o.DebriefLine = "CONTAINED, NOT STOPPED. " + HalfLine(plan.Kind);
                o.TeachingLine = TeachingOf(plan.Kind);
                return o;
            }

            // Wrong, or nothing pressed at all. Both let it land; ignoring is worse, because it is a choice
            // not to look. Corruption moves by one on either, and the day summary says so.
            o.Correct = false;
            o.DamageSuffered = plan.MaxDamage;
            o.DamagePrevented = 0;
            bool ignored = slot < 0;
            o.TrustDelta = ignored ? TrustIgnored : TrustWrong;
            o.CorruptionGained = CorruptionsGainedIfIgnored;
            o.DebriefLine = ignored
                ? "THE ALARM RAN OUT. " + WrongLine(plan.Kind)
                : WrongLine(plan.Kind);
            o.TeachingLine = TeachingOf(plan.Kind);
            return o;
        }

        /// <summary>What the incident teaches, in one line, printed on the day summary.</summary>
        public static string TeachingOf(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return "BACKUPS THAT LIVE OFFLINE ARE THE ONLY ONES AN ATTACKER CANNOT REACH.";
                case IncidentKind.PasswordSpray: return "ONE LONG PASSPHRASE, NEVER REUSED. LOCKOUT IS NOT THE ENEMY.";
                case IncidentKind.Phishing:      return "THE EMAIL IS THE ATTACK. THE PHONE CALL IS THE CHECK.";
                case IncidentKind.UsbDrop:       return "A DEVICE YOU FOUND IS A DEVICE SOMEONE LEFT FOR YOU.";
                case IncidentKind.MfaFatigue:    return "A PUSH NOBODY ASKED FOR IS THE ATTACK. SAY SO OUT LOUD.";
                case IncidentKind.DataExfil:     return "DATA LEAVING IS QUIETER THAN DATA CHANGING.";
                default:                          return "";
            }
        }

        private static string RightLine(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return "RESTORED FROM THE OFFLINE SET. NOTHING WAS PAID, NOTHING WAS LOST.";
                case IncidentKind.PasswordSpray: return "LOCKED THE SPRAYED ACCOUNTS, PUT A PASSPHRASE RULE UP. THE GUESSING STOPPED.";
                case IncidentKind.Phishing:      return "YOU CALLED THE NUMBER YOU ALREADY HAD. THE REQUEST WAS FAKE.";
                case IncidentKind.UsbDrop:       return "SECURITY TOOK IT. NOBODY PLUGGED IT IN.";
                case IncidentKind.MfaFatigue:    return "DENIED EVERY PUSH AND REPORTED IT. THE PROMPTS STOPPED.";
                case IncidentKind.DataExfil:     return "CUT THE OUTBOUND FEED. THE LAST HOUR IS THE ONLY HOUR THAT LEFT.";
                default:                          return "";
            }
        }

        private static string HalfLine(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return "THE HOST IS ISOLATED SO THE ENCRYPTION STOPPED, BUT THE SHARES ARE STILL LOCKED.";
                case IncidentKind.PasswordSpray: return "THAT IP IS BLOCKED. IT WILL COME FROM ANOTHER ONE TOMORROW.";
                case IncidentKind.Phishing:      return "THE MAIL IS GONE. THE SENDER STILL KNOWS THIS DESK ANSWERS.";
                case IncidentKind.UsbDrop:       return "IT IS IN A DRAWER, STILL TALKING TO NOTHING. NOBODY WILL EXAMINE IT.";
                case IncidentKind.MfaFatigue:    return "YOU IGNORED THE PROMPTS. WHOEVER IS ON THE OTHER END IS STILL TRYING.";
                case IncidentKind.DataExfil:     return "PASSWORDS CHANGED. THE CONNECTION THAT IS ALREADY OPEN DOES NOT CARE.";
                default:                          return "";
            }
        }

        private static string WrongLine(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return "THEY TOOK THE MONEY AND THE FILES STAYED LOCKED. THEY ALWAYS DO.";
                case IncidentKind.PasswordSpray: return "EVERY ACCOUNT RESET AT ONCE. THE BUILDING LOST A DAY AND THE GUESSING CONTINUES.";
                case IncidentKind.Phishing:      return "YOU REPLIED. NOW THEY KNOW A NAME, A DESK AND A TIME.";
                case IncidentKind.UsbDrop:       return "THE FOLDER WAS NOT SALARIES. IT RAN ON INSERT.";
                case IncidentKind.MfaFatigue:    return "ONE APPROVAL. ONE SESSION. THEY ARE INSIDE.";
                case IncidentKind.DataExfil:     return "A RESTART IS A PAUSE. THE FEED RESUMED WHERE IT LEFT OFF.";
                default:                          return "";
            }
        }
    }
}
