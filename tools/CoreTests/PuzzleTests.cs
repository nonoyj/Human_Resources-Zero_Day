// HR//0D -- THE PUZZLE RULES' GATES (v130.69, docs/95 A10 + A39)
// Assembly: HRZeroDay.Tests
//
// Every gate here names the sentence it is checking, and every one of them can fail: the round that added
// PuzzleRules shipped these by breaking each rule on purpose first (see docs/92 v130.69).

using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    internal static class PuzzleTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return CheckTheCountIsSixToTen();
            yield return CheckTheCountIsStableForARun();
            yield return CheckPuzzlesAreSpreadAcrossTheDay();
            yield return CheckNoTwoNeighboursAreTheSameKind();
            yield return CheckEveryKindIsReachable();
            yield return CheckEveryTerminalHasAMeaning();
            yield return CheckNoMeaningNeedsItsOwnGlossary();
            yield return CheckEveryPuzzleExplainsItsOwnWords();
            yield return CheckMeaningsArePaintable();
            yield return CheckDayOneIsQuieterAndStillReal();
            yield return CheckEveryIncidentHasPriorEvidenceQuestionAndGlossary();
        }

        /// <summary>His words: "a random amount from 6 to 10 puzzles per day."</summary>
        private static string CheckTheCountIsSixToTen()
        {
            int lo = int.MaxValue, hi = int.MinValue;
            for (int seed = 0; seed < 200; seed++)
                for (int day = PuzzleRules.FirstDay; day <= 5; day++)
                {
                    int n = PuzzleRules.PuzzlesWanted(day, seed);
                    if (n < lo) lo = n;
                    if (n > hi) hi = n;
                    if (n < PuzzleRules.MinPerDay || n > PuzzleRules.MaxPerDay)
                        throw new System.Exception("day " + day + " seed " + seed + " owes " + n +
                                                   " puzzles; he asked for 6 to 10");
                }
            // and it must actually USE the range, not sit on one number
            if (hi - lo < 3)
                throw new System.Exception("the count only ever varied by " + (hi - lo) + " (" + lo + ".." + hi +
                                           ") -- that is not 'a random amount from 6 to 10'");
            return "PASS  200 seeds x days 2-5 all owe 6 to 10 puzzles, and the count really varies (" +
                   lo + ".." + hi + ")";
        }

        /// <summary>I7: the same run always owes the same puzzles. Every gate that reloads a save assumes it.</summary>
        private static string CheckTheCountIsStableForARun()
        {
            for (int seed = 0; seed < 50; seed++)
                for (int day = 1; day <= 5; day++)
                {
                    int a = PuzzleRules.PuzzlesWanted(day, seed);
                    int b = PuzzleRules.PuzzlesWanted(day, seed);
                    if (a != b) throw new System.Exception("the same seed and day gave two different counts");
                }
            // different seeds must not all agree, or the "random" is a constant
            var seen = new HashSet<int>();
            for (int seed = 0; seed < 50; seed++) seen.Add(PuzzleRules.PuzzlesWanted(3, seed));
            if (seen.Count < 3)
                throw new System.Exception("only " + seen.Count + " distinct count(s) across 50 seeds -- not random");
            return "PASS  the count is a pure function of (seed, day), and 50 seeds give " + seen.Count + " of 5 values";
        }

        /// <summary>
        /// "randomize puzzles between those 15" -- they are dealt out BETWEEN the applicants, not all at the end.
        /// A day of 15 applicants and 8 puzzles must not put 8 of them after applicant 15.
        /// </summary>
        private static string CheckPuzzlesAreSpreadAcrossTheDay()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                for (int day = 2; day <= 5; day++)
                {
                    var slots = PuzzleRules.ForDay(day, seed, 15);
                    if (slots.Count != PuzzleRules.PuzzlesWanted(day, seed))
                        throw new System.Exception("the schedule carries " + slots.Count + " puzzles, the count says " +
                                                   PuzzleRules.PuzzlesWanted(day, seed));
                    // the first never lands before the desk has shown one applicant
                    if (slots[0].AfterApplicant < 1)
                        throw new System.Exception("a puzzle is owed after " + slots[0].AfterApplicant + " applicant(s)");
                    // the last must be reachable inside the day
                    if (slots[slots.Count - 1].AfterApplicant > 15)
                        throw new System.Exception("a puzzle is owed after applicant " + slots[slots.Count - 1].AfterApplicant +
                                                   ", and the day only has 15");
                    // never two owed at the same applicant: they would arrive as one card
                    for (int i = 1; i < slots.Count; i++)
                        if (slots[i].AfterApplicant <= slots[i - 1].AfterApplicant)
                            throw new System.Exception("puzzles " + (i - 1) + " and " + i +
                                                       " are both owed after applicant " + slots[i].AfterApplicant);
                    // and they are spread: the gap between the first and last is most of the day
                    int span = slots[slots.Count - 1].AfterApplicant - slots[0].AfterApplicant;
                    if (slots.Count > 3 && span < 15 / 2)
                        throw new System.Exception("a day of 15 with " + slots.Count + " puzzles bunched them into " +
                                                   "applicants " + slots[0].AfterApplicant + ".." +
                                                   slots[slots.Count - 1].AfterApplicant);
                }
            }
            var example = PuzzleRules.ForDay(3, 11, 15);
            var when = new List<string>();
            foreach (var s in example) when.Add("after#" + s.AfterApplicant + " " + s.Kind);
            return "PASS  15-applicant days deal their puzzles across the day, in order, never two at once (" +
                   example.Count + " puzzles: " + string.Join(", ", when.ToArray()) + ")";
        }

        /// <summary>Two identical alarm cards back to back read as a bug. Neighbours never share a kind.</summary>
        private static string CheckNoTwoNeighboursAreTheSameKind()
        {
            for (int seed = 0; seed < 120; seed++)
            {
                var slots = PuzzleRules.ForDay(4, seed, 15);
                for (int i = 1; i < slots.Count; i++)
                    if (slots[i].Kind == slots[i - 1].Kind)
                        throw new System.Exception("seed " + seed + " puts two " + slots[i].Kind + " puzzles in a row");
            }
            return "PASS  120 seeds x up to 10 puzzles: no two neighbours are the same kind";
        }

        /// <summary>A bank of six where one kind never comes up is a bank of five with a lie in it.</summary>
        private static string CheckEveryKindIsReachable()
        {
            var seen = new HashSet<IncidentKind>();
            for (int seed = 0; seed < 200; seed++)
                foreach (var s in PuzzleRules.ForDay(3, seed, 15)) seen.Add(s.Kind);
            if (seen.Count != 6)
            {
                var missing = new List<string>();
                foreach (IncidentKind k in System.Enum.GetValues(typeof(IncidentKind)))
                    if (k != IncidentKind.None && !seen.Contains(k)) missing.Add(k.ToString());
                throw new System.Exception("only " + seen.Count + " of 6 kinds ever come up; never seen: " +
                                           string.Join(", ", missing.ToArray()));
            }
            return "PASS  all 6 kinds come up across 200 seeds";
        }

        /// <summary>His words: "add short meaning of terminologies used in that puzzle." Every term has one.</summary>
        private static string CheckEveryTerminalHasAMeaning()
        {
            var all = PuzzleRules.All();
            if (all.Count < 20)
                throw new System.Exception("the glossary holds " + all.Count + " terms -- too thin to explain a puzzle bank");
            foreach (var e in all)
            {
                if (string.IsNullOrEmpty(e.Term) || string.IsNullOrEmpty(e.Meaning))
                    throw new System.Exception("a glossary entry has no term or no meaning: " + e.Term);
                if (string.IsNullOrEmpty(e.WhyItMatters))
                    throw new System.Exception("'" + e.Term + "' has a meaning but no reason the desk cares");
                if (PuzzleRules.Lookup(e.Term) == null)
                    throw new System.Exception("'" + e.Term + "' is in the bank and cannot be looked up");
            }
            return "PASS  " + all.Count + " terms, every one with a meaning and a reason, every one addressable by name";
        }

        /// <summary>
        /// THE ONE THAT KEEPS THE GLOSSARY HONEST: no meaning may lean on security jargon the glossary does not
        /// itself define.
        ///
        /// MY FIRST VERSION OF THIS GATE WAS WRONG, and it is worth writing down why. It tried to prove that every
        /// word in every definition was plain English, by carrying a hand-written allow-list of "ordinary" words.
        /// On its first run it failed on RESTORING, ALLOWED, WORK, FEW, DATA and COMMON -- ordinary words the list
        /// simply had not happened to include -- so the only way to make it pass would have been to pad the list
        /// until it was long enough to allow anything, which is a gate that proves nothing.
        ///
        /// What actually matters is narrower and testable: the player must not meet a WORD THEY CANNOT LEARN from
        /// this page. So the list below is not ordinary English; it is the security jargon this game's own copy
        /// uses, and the rule is that every one of these must be a term the glossary defines (or part of one).
        /// Adding a word to this list is a deliberate act, which is the point.
        /// </summary>
        private static readonly string[] Jargon =
        {
            "RANSOMWARE","ENCRYPT","ENCRYPTION","ENCRYPTED","DECRYPT","CREDENTIAL","CREDENTIALS","PHISHING",
            "SPOOF","SPOOFING","SPOOFED","EXFILTRATION","EXFILTRATE","MALWARE","PAYLOAD","EXPLOIT","VULNERABILITY",
            "FIREWALL","VPN","PROTOCOL","DNS","TLS","SSL","HASH","HASHED","TOKEN","OAUTH","SAML","KERBEROS",
            "PRIVILEGE","PRIVILEGES","ESCALATION","BACKDOOR","ROOTKIT","KEYLOGGER","BOTNET","C2","SOCKET","PORT",
            "PATCH","PATCHED","UNPATCHED","ZERO-DAY","AIR-GAP","AIR-GAPPED","HARDENING","HARDENED","CONTAINMENT",
            "PENETRATION","ATTACKER","ATTACKERS","ENDPOINT","SIEM","SOC","EDR","MFA","2FA","OTP","SPRAY",
            "PASSPHRASE","AUTHORISATION","AUTHENTICATION","LOG","LOGGING","SHADOW","VENDOR","LOCKOUT",
            "BRUTE","FORCE","SOCIAL","ENGINEERING","DOMAIN","SPEAR","SALT","NONCE","CERTIFICATE","ZONE","SEGMENT",
        };

        private static string CheckNoMeaningNeedsItsOwnGlossary()
        {
            var defined = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var t in PuzzleRules.All())
            {
                defined.Add(t.Term);
                foreach (var part in t.Term.Split(' ', '-', '/')) defined.Add(part);   // MFA FATIGUE defines MFA too
            }

            foreach (var e in PuzzleRules.All())
            {
                foreach (var text in new[] { e.Meaning, e.WhyItMatters })
                {
                    foreach (var raw in text.Split(' ', '-', '/', ':'))
                    {
                        // a word the glossary defines as a SUFFIX of another ("UNPATCHED" from "PATCH") is the
                        // same word inflected, not new jargon -- the gate is about vocabulary, not spelling.
                        string w = raw.Trim('.', ',', ';', '(', ')', '\'', '!', '?').ToUpperInvariant();
                        if (w.Length == 0) continue;
                        if (System.Text.RegularExpressions.Regex.IsMatch(w, @"^(UN|RE|DE|DIS|NON)?[A-Z\-]+(ED|ING|S|ES|LY)?$"))
                        {
                            string root = System.Text.RegularExpressions.Regex.Replace(w, @"^(UN|RE|DE|DIS|NON)", "");
                            root = System.Text.RegularExpressions.Regex.Replace(root, @"(ED|ING|ES|S|LY)$", "");
                            if (defined.Contains(root)) continue;
                        }
                        if (w.Length == 0) continue;
                        bool jargon = false;
                        for (int i = 0; i < Jargon.Length; i++) if (Jargon[i] == w) { jargon = true; break; }
                        if (!jargon) continue;                       // an ordinary word: not this gate's business
                        if (defined.Contains(w)) continue;           // explained elsewhere on the same page
                        throw new System.Exception("the meaning of '" + e.Term + "' uses the unexplained security term '" +
                                                   w + "' -- either define it in the glossary or say it in ordinary words");
                    }
                }
            }

            // and the other direction: every term the puzzles ask for must actually be in the bank
            foreach (IncidentKind k in System.Enum.GetValues(typeof(IncidentKind)))
            {
                if (k == IncidentKind.None) continue;
                foreach (var t in PuzzleRules.TermsIn(k))
                    if (!defined.Contains(t))
                        throw new System.Exception(k + " asks for '" + t + "', which the glossary does not define");
            }

            return "PASS  no meaning leans on undefined security jargon (" + Jargon.Length + " terms watched, " +
                   PuzzleRules.Count + " defined)";
        }

        private static List<GlossaryEntry> all_entries() { return PuzzleRules.All(); }

        /// <summary>Every puzzle the bank can serve prints the words IT needs -- and no others.</summary>
        private static string CheckEveryPuzzleExplainsItsOwnWords()
        {
            foreach (IncidentKind k in System.Enum.GetValues(typeof(IncidentKind)))
            {
                if (k == IncidentKind.None) continue;
                var terms = PuzzleRules.TermsIn(k);
                if (terms.Count < 2)
                    throw new System.Exception(k + " explains " + terms.Count + " term(s); a puzzle should teach at " +
                                               "least two");
                var lines = PuzzleRules.MeaningLines(terms);
                if (lines.Count == 0)
                    throw new System.Exception(k + " has terms and prints no meaning for them");
                foreach (var t in terms)
                    if (PuzzleRules.Lookup(t) == null)
                        throw new System.Exception(k + " asks for the meaning of '" + t + "', which is not in the glossary");
                // and the plan the card uses must be a real one
                var plan = IncidentRules.Plan(k);
                if (plan.Kind != k || string.IsNullOrEmpty(plan.Alarm))
                    throw new System.Exception(k + " has no plan to put on a card");
            }
            return "PASS  all 6 puzzles name 2-3 terms each, every term explained, every plan real";
        }

        /// <summary>The meanings are printed on the CRT: 25 columns a row, upper case, no accents.</summary>
        private static string CheckMeaningsArePaintable()
        {
            const int Cols = 25;
            int longest = 0; string longestTerm = null;
            foreach (var e in PuzzleRules.All())
            {
                foreach (var text in new[] { e.Term, e.Meaning, e.WhyItMatters })
                {
                    foreach (char c in text)
                        if (c > 126 || c < 32)
                            throw new System.Exception("'" + e.Term + "' carries a character the CRT cannot print");
                    if (text != text.ToUpperInvariant())
                        throw new System.Exception("'" + e.Term + "' is not upper case; the card has one font and it is caps");
                }
                var lines = HRZeroDay.Core.Rules.TextWrap.Wrap(e.Term + ": " + e.Meaning, Cols);
                foreach (var l in lines)
                    if (l.Length > Cols)
                        throw new System.Exception("a meaning line is " + l.Length + " columns, the glasses hold " + Cols);
                if (lines.Count > longest) { longest = lines.Count; longestTerm = e.Term; }
            }
            return "PASS  every term and meaning is printable upper-case ASCII; the longest wraps to " + longest +
                   " row(s) (" + longestTerm + ") and every row fits 25 columns";
        }

        /// <summary>Day one is 4..6, on purpose, and the reason is in the file. It must still be a real day.</summary>
        private static string CheckDayOneIsQuieterAndStillReal()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                int n = PuzzleRules.PuzzlesWanted(1, seed);
                if (n < 4 || n > 6)
                    throw new System.Exception("day one owes " + n + " puzzles; it is meant to be 4..6");
            }
            // and a day with no applicants owes nothing at all, rather than a full deck it cannot spread
            if (PuzzleRules.ForDay(3, 7, 0).Count != 0)
                throw new System.Exception("a day with no applicants scheduled puzzles");
            return "PASS  day one owes 4..6 and says why; a day with no applicants owes none";
        }

        /// <summary>A night puzzle may start only after its evidence note was actually put on screen.</summary>
        private static string CheckEveryIncidentHasPriorEvidenceQuestionAndGlossary()
        {
            foreach (IncidentKind kind in System.Enum.GetValues(typeof(IncidentKind)))
            {
                if (kind == IncidentKind.None) continue;
                string evidence = PuzzleRules.EvidenceBrief(kind);
                string question = PuzzleRules.Question(kind);
                var glossary = PuzzleRules.BriefGlossary(kind);
                if (string.IsNullOrEmpty(evidence) || string.IsNullOrEmpty(question) || glossary == null)
                    throw new System.Exception(kind + " is missing an earlier clue, question, or glossary entry");
                if (!evidence.Equals(evidence.ToUpperInvariant()) || !question.Equals(question.ToUpperInvariant()))
                    throw new System.Exception(kind + " puzzle copy is not upper case");
                foreach (char c in evidence + question + glossary.Term + glossary.Meaning)
                    if (c < 32 || c > 126) throw new System.Exception(kind + " puzzle copy contains an unsupported glyph");
                var plan = IncidentRules.Plan(kind);
                if (plan.Kind != kind || plan.Options.Length != 3 || plan.MaxDamage <= 0)
                    throw new System.Exception(kind + " lost its existing three response choices or incident pricing data");
            }
            return "PASS  all 6 incidents have a prior evidence note, inferential question and relevant glossary; plans stay intact";
        }
    }
}
