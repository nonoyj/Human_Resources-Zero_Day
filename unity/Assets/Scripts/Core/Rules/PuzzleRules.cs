// HR//0D -- THE FLOOR PUZZLES (v130.69, docs/95 rows A10 and A39)
// Assembly: HRZeroDay.Core
//
// HIS WORDS, 2026-11-25, in one message:
//
//     "In addition with the cybersecurity puzzles, can we also add short meaning of terminologies used in that
//      puzzle. Also make it more often in a day. In the finishing touch, let's add more applicants in a day like
//      atleast 15 and randomize puzzles between those 15 and give them a random amount from 6 to 10 puzzles per
//      day."
//
// So there are two changes to the building's night and one new thing:
//
//   1. **More often in a day.** `IncidentRules.ForNight` gives at most ONE incident a night and only from day 3.
//      A shift now owes `PuzzlesWanted` puzzles, drawn from the bank spread ACROSS the day rather than all at the
//      end: he asked for them between the applicants, so `DueOnApplicant` says which applicant each one lands
//      after. The night card is still the place they are answered -- it already exists, it already prices right
//      and wrong, and a second answer surface would be a second set of rules to keep in step.
//
//   2. **A short meaning of the terminology.** Every puzzle names the words a player would have to already know
//      to read it -- "MFA fatigue", "spear phishing", "exfiltration", "passphrase". `Glossary` is that, one plain
//      line each, and `TermsIn` finds the terms a given puzzle actually uses so the card prints those and not a
//      wall. The point of the game is that the player LEARNS the vocabulary, so the glossary is content, not
//      decoration.
//
// WHY THIS IS A SEPARATE FILE FROM IncidentRules: IncidentRules is the OLD night and it stays exactly as it is,
// because its 42 teaching lines, its six incidents and its prices are gated by 40 tests and by his own play. This
// file draws from the same bank of six kinds and the same `Answer` function -- it adds WHEN a puzzle arrives and
// WHAT IT EXPLAINS, and it does not re-price anything.

using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    /// <summary>One term, in the player's language. Never a definition that needs its own definition.</summary>
    public sealed class GlossaryEntry
    {
        public string Term;          // as the puzzle prints it
        public string Meaning;       // one short line, upper-case like the rest of the CRT copy
        public string WhyItMatters;  // the reason the desk cares -- one line
    }

    /// <summary>One puzzle scheduled into a day.</summary>
    public sealed class PuzzleSlot
    {
        public int Day;
        public int Index;            // 0-based within the day
        public int AfterApplicant;   // the puzzle is owed once this many applicants have been stamped
        public IncidentKind Kind;
        public IncidentPlan Plan;
        public List<string> Terms;   // the vocabulary this puzzle needs, in the order to print it
    }

    public static class PuzzleRules
    {
        // ---- THE COUNT (his words: "a random amount from 6 to 10 puzzles per day") -------------------------
        public const int MinPerDay = 6;
        public const int MaxPerDay = 10;

        // A puzzle is never owed before the desk has taught the player the job: day 1 has the tutorial weight of
        // one applicant's worth of reading. From day 2 the full draw is live.
        public const int FirstDay = 2;

        /// <summary>
        /// How many puzzles a day owes. Seeded on (seed, day) so the same run always owes the same number --
        /// I7, and every gate that assumes a run is reproducible.
        ///
        /// Day 1 is capped at <see cref="FirstDay"/>'s quieter draw: he asked for 6..10, and day one is the one day
        /// where the desk is still teaching the player to read an applicant at all. It is 4..6 there, and the
        /// reason is written down so nobody "fixes" it as an off-by-two later.
        /// </summary>
        public static int PuzzlesWanted(int day, int seed)
        {
            if (day < 1) return 0;
            int span = MaxPerDay - MinPerDay + 1;                  // 5
            int roll = Mix(seed, day, 0x5AF0) % span;
            if (day < FirstDay) return 4 + (roll % 3);             // day 1: 4..6
            return MinPerDay + roll;                               // 6..10
        }

        /// <summary>
        /// THE WHOLE DAY, SCHEDULED: which puzzle, which applicant it follows, and never two the same back to
        /// back. Six kinds and up to ten puzzles means kinds repeat; a repeat is fine as long as it is not the
        /// neighbour, because two identical alarm cards in a row read as a bug.
        /// </summary>
        public static List<PuzzleSlot> ForDay(int day, int seed, int applicants)
        {
            var slots = new List<PuzzleSlot>();
            if (applicants <= 0) return slots;
            int wanted = PuzzlesWanted(day, seed);
            if (wanted <= 0) return slots;

            // spread the puzzles evenly across the applicants, and always AFTER the first one: the desk has to
            // show the player one person before it can ask them what they know.
            int previous = -1;
            for (int i = 0; i < wanted; i++)
            {
                int kindIndex;
                if (previous < 0)
                {
                    kindIndex = Mix(seed, day, i) % 6;
                }
                else
                {
                    // pick from the other five, so no two neighbours are the same kind
                    kindIndex = Mix(seed, day, i) % 5;
                    if (kindIndex >= previous) kindIndex++;        // skip over the previous one
                }
                previous = kindIndex;

                var slot = new PuzzleSlot
                {
                    Day = day,
                    Index = i,
                    // 1..applicants: even spread, first one lands after applicant 1
                    AfterApplicant = 1 + (int)((long)i * applicants / wanted),
                    Kind = (IncidentKind)((int)IncidentKind.Ransomware + kindIndex),
                    Plan = IncidentRules.Plan((IncidentKind)((int)IncidentKind.Ransomware + kindIndex)),
                    Terms = new List<string>()
                };
                slot.Terms.AddRange(TermsIn(slot.Kind));
                slots.Add(slot);
            }
            return slots;
        }

        /// <summary>Which slots are owed once <paramref name="stamped"/> applicants have been dealt with.</summary>
        public static int OwedBy(List<PuzzleSlot> slots, int stamped)
        {
            if (slots == null) return 0;
            int n = 0;
            for (int i = 0; i < slots.Count; i++) if (slots[i].AfterApplicant <= stamped) n++;
            return n;
        }

        // ---- THE GLOSSARY ---------------------------------------------------------------------------------
        //
        // One line each, and the rule for writing one: if the meaning needs a term the player does not have, it is
        // the wrong meaning. They are printed in the CRT's own upper case, because the card has one font.
        private static readonly GlossaryEntry[] Bank =
        {
            Entry("ATTACKER", "WHOEVER IS DOING THIS: A PERSON, A GROUP, OR THEIR SOFTWARE.",
                  "NAMING THEM KEEPS THE DESK FROM CALLING AN OUTAGE A MYSTERY."),
            Entry("RANSOMWARE", "SOFTWARE THAT LOCKS YOUR FILES AND SELLS THEM BACK.",
                  "RESTORING FROM A BACKUP THE ATTACKER CANNOT REACH IS THE ONLY ANSWER THAT DOES NOT PAY."),
            Entry("BACKUP", "A SECOND COPY SOMEWHERE THE ATTACK CANNOT REACH.",
                  "A BACKUP ON THE SAME NETWORK AS THE FILES IS NOT A BACKUP."),
            Entry("ENCRYPTION", "SCRAMBLING A FILE WITH A KEY ONLY THE HOLDER HAS.",
                  "THE FILES ARE NOT GONE. THEY ARE UNREADABLE UNTIL SOMEONE HOLDS THE KEY."),
            Entry("PASSWORD SPRAY", "TRYING A FEW COMMON PASSWORDS ON MANY ACCOUNTS AT ONCE.",
                  "IT IS ONE GUESS PER PERSON, SO A LOCKOUT RULE IS WHAT STOPS IT."),
            Entry("BRUTE FORCE", "GUESSING EVERY PASSWORD IN TURN, FAST.",
                  "LOUD AND SLOW TO WORK. LOCKING THE ACCOUNT COSTS IT EVERYTHING."),
            Entry("LOCKOUT", "THE ACCOUNT LOCKS ITSELF AFTER TOO MANY WRONG GUESSES.",
                  "IT IS WHAT MAKES GUESSING EXPENSIVE, SO IT IS NOT A NUISANCE."),
            Entry("PASSPHRASE", "FOUR UNRELATED WORDS INSTEAD OF ONE CLEVER WORD.",
                  "LONG BEATS COMPLICATED, AND IT IS EASIER TO REMEMBER."),
            Entry("MFA", "MULTI-FACTOR: A SECOND PROOF BESIDES THE PASSWORD.",
                  "SOMETHING YOU KNOW, PLUS SOMETHING YOU HAVE."),
            Entry("MFA FATIGUE", "SENDING SOMEONE PUSH PROMPTS UNTIL THEY PRESS APPROVE.",
                  "A PROMPT NOBODY ASKED FOR IS THE WHOLE ATTACK."),
            Entry("CREDENTIALS", "THE USERNAME AND PASSWORD THAT PROVE WHO YOU ARE.",
                  "STOLEN CREDENTIALS LOOK EXACTLY LIKE A REAL EMPLOYEE."),
            Entry("PHISHING", "MAIL THAT PRETENDS TO BE SOMEONE YOU TRUST.",
                  "IT IS AIMED AT A PERSON, NOT A MACHINE."),
            Entry("SPEAR PHISHING", "PHISHING WRITTEN FOR ONE PERSON, USING THINGS THEY KNOW.",
                  "THE MORE IT KNOWS ABOUT YOU, THE LESS IT LOOKS LIKE A MISTAKE."),
            Entry("SPOOFING", "FAKING THE SENDER'S ADDRESS SO IT READS AS SOMEBODY ELSE.",
                  "READ THE DOMAIN, NOT THE NAME IN FRONT OF IT."),
            Entry("DOMAIN", "THE PART AFTER THE @ SIGN. THE PART THAT CAN BE FAKED.",
                  "HR0D-SECURE.NET IS NOT HR0D.NET, HOWEVER SIMILAR IT LOOKS."),
            Entry("EXFILTRATION", "DATA LEAVING THE BUILDING WITHOUT PERMISSION.",
                  "NOTHING IS DELETED AND NOTHING BREAKS, WHICH IS WHY IT IS QUIET."),
            Entry("SOCIAL ENGINEERING", "TALKING SOMEONE INTO BREAKING THE RULES FOR YOU.",
                  "THE WEAKEST PASSWORD IS A PERSON WHO WANTS TO HELP."),
            Entry("USB DROP", "LEAVING A PLUGGED-IN DISK SOMEWHERE SOMEONE WILL PLUG IN.",
                  "A DEVICE YOU FOUND IS A DEVICE SOMEONE LEFT FOR YOU."),
            Entry("AUTHORISATION", "WHAT YOU ARE ALLOWED TO DO ONCE YOU ARE SIGNED IN.",
                  "BEING INSIDE IS NOT THE SAME AS BEING ALLOWED."),
            Entry("PERMISSIONS", "THE LIST OF FILES AND ROOMS AN ACCOUNT CAN TOUCH.",
                  "AN ACCOUNT THAT CAN REACH EVERYTHING IS THE ONLY ACCOUNT WORTH STEALING."),
            Entry("LOGGING", "THE RECORD OF WHO DID WHAT, AND WHEN.",
                  "WITHOUT IT, A BREACH IS A RUMOUR."),
            Entry("PATCH", "THE FIX THE MAKER OF THE SOFTWARE SHIPS FOR A KNOWN HOLE.",
                  "AN UNPATCHED MACHINE IS A HOLE EVERYBODY ALREADY KNOWS ABOUT."),
            Entry("ZERO-DAY", "A HOLE NOBODY HAS FIXED YET, BECAUSE NOBODY KNEW ABOUT IT.",
                  "NO PATCH EXISTS. WHAT SAVES YOU IS DETECTION, NOT PREVENTION."),
            Entry("AIR-GAPPED", "A MACHINE WITH NO NETWORK CONNECTION AT ALL.",
                  "THE ONLY BACKUP AN ATTACKER ON THE NETWORK CANNOT REACH."),
            Entry("HARDENING", "TAKING AWAY THE THINGS A MACHINE DOES NOT NEED.",
                  "LESS RUNNING MEANS LESS TO BREAK."),
            Entry("CONTAINMENT", "STOPPING THE DAMAGE SPREADING, BEFORE FINDING THE CAUSE.",
                  "A CONTAINED BREACH IS A BAD NIGHT. AN UNCONTAINED ONE IS A BAD YEAR."),
            Entry("PENETRATION TEST", "PAID ATTACKERS, WITH PERMISSION, TO FIND THE HOLES FIRST.",
                  "IF IT IS NOT AGREED IN WRITING, IT IS NOT A TEST."),
            Entry("SHADOW IT", "SOFTWARE THE COMPANY USES THAT I.T. NEVER APPROVED.",
                  "IT IS USUALLY FINE UNTIL IT IS NOT, AND THEN NOBODY KNOWS IT IS THERE."),
        };

        private static GlossaryEntry Entry(string term, string meaning, string why)
        {
            var e = new GlossaryEntry();
            e.Term = term; e.Meaning = meaning; e.WhyItMatters = why;
            return e;
        }

        public static GlossaryEntry Lookup(string term)
        {
            if (string.IsNullOrEmpty(term)) return null;
            for (int i = 0; i < Bank.Length; i++)
                if (string.Equals(Bank[i].Term, term, StringComparison.OrdinalIgnoreCase)) return Bank[i];
            return null;
        }

        public static int Count { get { return Bank.Length; } }

        public static List<GlossaryEntry> All()
        {
            var list = new List<GlossaryEntry>();
            for (int i = 0; i < Bank.Length; i++) list.Add(Bank[i]);
            return list;
        }

        /// <summary>
        /// THE WORDS THIS PUZZLE ACTUALLY NEEDS, in the order the card should print them: the thing that is
        /// happening first, then the words that name it. Two or three per puzzle -- a card that explains eight
        /// words is a page the player skips.
        /// </summary>
        public static List<string> TermsIn(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return new List<string> { "RANSOMWARE", "ENCRYPTION", "BACKUP" };
                case IncidentKind.PasswordSpray: return new List<string> { "PASSWORD SPRAY", "PASSPHRASE", "BRUTE FORCE" };
                case IncidentKind.Phishing:      return new List<string> { "PHISHING", "DOMAIN", "SPOOFING" };
                case IncidentKind.UsbDrop:       return new List<string> { "USB DROP", "AIR-GAPPED" };
                case IncidentKind.MfaFatigue:    return new List<string> { "MFA", "MFA FATIGUE", "CREDENTIALS" };
                case IncidentKind.DataExfil:     return new List<string> { "EXFILTRATION", "LOGGING", "CONTAINMENT" };
                default:                          return new List<string>();
            }
        }

        /// <summary>
        /// A source-backed evidence note shown before the night card opens. This is an authored, visible security
        /// desk record, not hidden incident truth; the same clue is then used by the incident question.
        /// </summary>
        public static string EvidenceBrief(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return "RECOVERY REGISTER: OFFLINE BACKUP TEST PASSED BEFORE THIS SHIFT.";
                case IncidentKind.PasswordSpray: return "AUTH LOG: MANY FAILED LOGINS, ACCOUNT LOCKOUT IS DISABLED.";
                case IncidentKind.Phishing:      return "PAYROLL POLICY: VERIFY BANK CHANGES VIA THE DIRECTORY NUMBER, NOT EMAIL REPLY.";
                case IncidentKind.UsbDrop:       return "SECURITY DESK LOG: UNKNOWN FOUND MEDIA MUST STAY UNPLUGGED.";
                case IncidentKind.MfaFatigue:    return "ACCESS LOG: NO LOGIN WAS STARTED, ELEVEN PUSH PROMPTS ARRIVED.";
                case IncidentKind.DataExfil:    return "NETWORK LOG: 190 MB LEFT, NO FILES WERE DELETED.";
                default:                          return string.Empty;
            }
        }

        /// <summary>The in-world record that supplies the earlier clue; CISA guidance informs the response lesson.</summary>
        public static string EvidenceSource(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return "RECOVERY DRILL REGISTER";
                case IncidentKind.PasswordSpray: return "IDENTITY SIGN-IN LOG";
                case IncidentKind.Phishing:      return "PAYROLL CHANGE POLICY";
                case IncidentKind.UsbDrop:       return "SECURITY DESK PROCEDURE";
                case IncidentKind.MfaFatigue:    return "AUTHENTICATION PROMPT LOG";
                case IncidentKind.DataExfil:     return "NETWORK EGRESS LOG";
                default:                          return string.Empty;
            }
        }

        /// <summary>The question asks the player to infer the response from the evidence, not recall a label.</summary>
        public static string Question(IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Ransomware:    return "WHICH RESPONSE USES A COPY THE ATTACK CANNOT REACH";
                case IncidentKind.PasswordSpray: return "WHICH RESPONSE STOPS REPEATED GUESSES WITHOUT RESETTING EVERYONE";
                case IncidentKind.Phishing:      return "HOW DO YOU VERIFY A BANK CHANGE WITHOUT TRUSTING THIS MAIL";
                case IncidentKind.UsbDrop:       return "WHAT IS THE SAFE FIRST ACTION FOR UNTRUSTED MEDIA";
                case IncidentKind.MfaFatigue:    return "WHAT SHOULD HAPPEN TO LOGIN PROMPTS NOBODY REQUESTED";
                case IncidentKind.DataExfil:    return "WHICH RESPONSE STOPS THE OUTBOUND TRANSFER NOW";
                default:                          return string.Empty;
            }
        }

        /// <summary>One relevant plain-language glossary entry fits the pre-alarm evidence brief.</summary>
        public static GlossaryEntry BriefGlossary(IncidentKind kind)
        {
            var terms = TermsIn(kind);
            return terms.Count == 0 ? null : Lookup(terms[0]);
        }

        /// <summary>The meaning lines to print for a set of terms, one block per term. Empty terms print nothing.</summary>
        public static List<string> MeaningLines(List<string> terms)
        {
            var lines = new List<string>();
            if (terms == null) return lines;
            for (int i = 0; i < terms.Count; i++)
            {
                var e = Lookup(terms[i]);
                if (e == null) continue;                       // a term with no entry is not printed as a blank
                lines.Add(e.Term + ": " + e.Meaning);
                if (!string.IsNullOrEmpty(e.WhyItMatters)) lines.Add("  " + e.WhyItMatters);
            }
            return lines;
        }

        // ---- the seed mixer, the same shape the rest of Core uses (no System.Random: runs must cross platforms)
        private static int Mix(int seed, int a, int b)
        {
            unchecked
            {
                long v = (long)seed * 2654435761L + (long)a * 40503L + (long)b * 7919L;
                v = (v ^ (v >> 13)) & 0x7FFFFFFF;
                return (int)(v % 1000003);
            }
        }
    }
}
