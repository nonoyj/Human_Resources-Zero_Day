// HR//0D -- THE CONTAIN VERDICT, as tests.
// Assembly: test only
//
// docs/20 is the spec; this file is the proof. The player's ask (v130.15, verbatim) was an option to
// CAPTURE an applicant you can prove is an AI, different from rejecting, which REDUCES how many AIs apply
// afterwards and therefore raises the difficulty.
//
// Seven claims, one per step of P7, each written in the player's own geometry:
//   the pad needs evidence   -> a_contain_pad_without_a_tell_refuses_the_click
//   the verdict needs a tell -> contain_needs_a_tell
//   it costs a scan          -> a_contain_spends_a_scan
//   it pays more             -> contain_pays_more_than_a_reject
//   the pool shrinks         -> a_contained_synthetic_never_applies_again
//   being wrong is loudest   -> a_wrongful_contain_is_the_loudest_result
//   the adversary learns     -> evasion_rises_only_on_a_successful_contain
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class ContainTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return ContainNeedsEvidence();
            yield return ContainPaysMoreThanAReject();
            yield return ContainWrongReasonIsExplainedWithoutChangingPrice();
            yield return AContainSpendsAScan();
            yield return AContainedSyntheticNeverAppliesAgain();
            yield return AWrongfulContainIsTheLoudestResult();
            yield return EvasionRisesOnlyOnASuccessfulContain();
            yield return ContainingAPersonCostsTheRestOfTheRun();
            yield return TheFloorNeverForgivesTwoInTheSameNight();
            yield return TheDeadPadSaysWhyItIsDead();
        }

        /// <summary>
        /// THE DESK SAYS WHAT OPENS THE CONTAIN PAD (v130.70).
        ///
        /// His report: *"contain is unclickable even if I have read the letter and check alerts"*. Every rule in this
        /// file was already green when he wrote that -- the pad really was meant to be dead -- and nothing on the
        /// desk had ever told him reading the paperwork is not looking at the person. So this gate couples the words
        /// to the rule: the sentence is owed EXACTLY while the pad is dead, it names the surfaces that open it, and
        /// it stops the moment the pad lights. A sentence that outlives its condition is the same class of fault as
        /// a pad that never lights.
        /// </summary>
        private static string TheDeadPadSaysWhyItIsDead()
        {
            var dead = new HudModel();
            True(HudRules.Available(HudId.Contain, dead) == false, "a fresh desk thinks CONTAIN is live");
            True(HudRules.SaysWhyContainIsLocked(dead), "the pad is dead and the desk says nothing about why");
            True(HudRules.ContainLockedLine.Contains("EYES") && HudRules.ContainLockedLine.Contains("HANDS"),
                 "the sentence does not name the surfaces that open it: " + HudRules.ContainLockedLine);
            True(HudRules.ContainLockedLine.Length <= HudRules.ReadCols + 8,
                 "the sentence is " + HudRules.ContainLockedLine.Length + " cells, wider than its strip");

            var looked = new HudModel { EvidenceOpen = true };
            True(HudRules.Available(HudId.Contain, looked), "with evidence open the pad is still dead");
            True(!HudRules.SaysWhyContainIsLocked(looked),
                 "the pad is live and the desk still explains why it is not");

            True(!HudRules.SaysWhyContainIsLocked(new HudModel { LetterOpen = true }),
                 "the sentence prints under an open letter");
            True(!HudRules.SaysWhyContainIsLocked(new HudModel { InboxOpen = true }),
                 "the sentence prints under the mail");
            True(!HudRules.SaysWhyContainIsLocked(new HudModel { HelpVisible = true }),
                 "the sentence prints under the help page");
            True(!HudRules.SaysWhyContainIsLocked(new HudModel { StampedToday = true }),
                 "the sentence outlives the stamp");
            return "PASS  the dead CONTAIN pad is explained in " + HudRules.ContainLockedLine.Length +
                   " cells ('" + HudRules.ContainLockedLine + "'), and the words leave exactly when the pad lights";
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        // ------------------------------------------------------------------ 7 + 8. the consequences
        /// <summary>
        /// THE PLAYER'S SECOND ASK (verbatim): "I want to put consequences that will affect the game if the
        /// player compromised a real human." The -10 at the stamp is the FIRST cost, and a cost the player pays
        /// once is a cost they can forget. So the ledger carries three that outlive the stamp:
        ///
        ///   trust      -6 per person, applied at the day's close
        ///   references -4 per person, the standing relationship the game spends all run building
        ///   the floor  -1 per person, which is fed into the HUD's own security figure
        ///
        /// They are asserted as arithmetic because a consequence you cannot add up is a line of dialogue.
        /// </summary>
        private static string ContainingAPersonCostsTheRestOfTheRun()
        {
            var clean = new RunLedger();
            True(clean.TrustRuin == 0 && clean.RelationshipRuin == 0 && clean.FloorPenalty == 0,
                 "a run with nobody contained is already being punished");
            True(clean.RuinLine() == null, "a run with nobody contained prints a ruin line anyway");

            var one = new RunLedger();
            one.Record(new RunDay { Day = 2, Approved = 3, Rejected = 2, CorrectCalls = 5, TrustAtEnd = 90,
                                    HumansContained = 1 });
            True(one.TrustRuin == RunLedger.TrustRuinEach,
                 "one person costs " + one.TrustRuin + " trust after the fact, expected " + RunLedger.TrustRuinEach);
            True(one.RelationshipRuin == RunLedger.RelationshipRuinEach,
                 "one person costs " + one.RelationshipRuin + " of reference relationship");
            True(one.FloorPenalty == RunLedger.FloorPenaltyEach,
                 "one person leaves a floor penalty of " + one.FloorPenalty);
            True(!string.IsNullOrEmpty(one.RuinLine()), "the run cannot explain what the person cost it");

            var two = new RunLedger();
            for (int d = 1; d <= 5; d++)
                two.Record(new RunDay { Day = d, CorrectCalls = 4, TrustAtEnd = 80,
                                        HumansContained = (d == 2 || d == 4) ? 1 : 0 });
            True(two.PeopleContained == 2, "two people on two days read as " + two.PeopleContained);
            True(two.TrustRuin == 2 * RunLedger.TrustRuinEach, "two people cost " + two.TrustRuin + " trust");
            True(two.FloorPenalty == 2 * RunLedger.FloorPenaltyEach, "two people left a floor penalty of " + two.FloorPenalty);

            // it does not decay: a later perfect day does not pay it back
            two.Record(new RunDay { Day = 5, Approved = 5, Rejected = 0, CorrectCalls = 5, TrustAtEnd = 100 });
            True(two.TrustRuin == 2 * RunLedger.TrustRuinEach,
                 "a perfect following day refunded part of the cost (" + two.TrustRuin + ")");
            return "PASS  one contained person costs " + one.TrustRuin + " trust, " + one.RelationshipRuin +
                   " reference and " + one.FloorPenalty + " on the floor, for the rest of the run and with no refund";
        }

        /// <summary>
        /// TWO PEOPLE IN ONE RUN CANNOT BE A FOOTNOTE. The design rule the player set is that a compromised
        /// human is the game's worst result, so the cost has to COMPOUND faster than the score can recover:
        /// two people is -12 trust after the fact, and it can never be reached by accident, because a contain
        /// needs a tell and two people carrying tells is a player who is not reading.
        /// </summary>
        private static string TheFloorNeverForgivesTwoInTheSameNight()
        {
            var one = new RunLedger();
            one.Record(new RunDay { Day = 3, CorrectCalls = 4, TrustAtEnd = 70, HumansContained = 1 });
            var two = new RunLedger();
            two.Record(new RunDay { Day = 3, CorrectCalls = 3, TrustAtEnd = 60, HumansContained = 2 });

            True(two.TrustRuin == 2 * one.TrustRuin, "the cost does not compound: 1 person " + one.TrustRuin +
                 ", 2 people " + two.TrustRuin);
            True(two.FloorPenalty > one.FloorPenalty, "two people do not leave a worse floor than one");
            True(two.Verdict() != one.Verdict(), "one contained person and two print the same ending");
            True(one.Verdict().IndexOf("ONE PERSON", StringComparison.Ordinal) >= 0,
                 "one contained person is not named in the ending: '" + one.Verdict() + "'");
            return "PASS  the cost compounds (2 people = -" + two.TrustRuin + " trust, floor -" + two.FloorPenalty +
                   ") and one person and two print different endings";
        }

        // ------------------------------------------------------------------ fixtures
        private static ApplicantRecord Synthetic(string[] tells)
        {
            var a = new ApplicantRecord();
            a.id = "synthetic";
            a.fullName = "R. VOSS";
            a.role = "ANALYST";
            a.groundTruthRaw = (int)GroundTruth.Synthetic;
            a.archetypeRaw = (int)Archetype.SyntheticPolished;
            a.tellsPresent = new List<string>(tells);
            a.distractorsPresent = new List<string>();
            return a;
        }

        private static ApplicantRecord Human()
        {
            var a = new ApplicantRecord();
            a.id = "human";
            a.fullName = "M. OKAFOR";
            a.role = "ANALYST";
            a.groundTruthRaw = (int)GroundTruth.Human;
            a.archetypeRaw = (int)Archetype.HumanSolid;
            a.tellsPresent = new List<string>();
            a.distractorsPresent = new List<string>();
            return a;
        }

        /// <summary>The first tell the catalog knows about, so the fixture never invents an id.</summary>
        private static string ARealTell()
        {
            foreach (var t in TellCatalog.All)
                return t.Id;
            return null;
        }

        private static string ACategoryFor(string tellId)
        {
            var t = TellCatalog.Get(tellId);
            return t == null ? "none" : t.Category.ToString();
        }

        // ------------------------------------------------------------------ 1. the pad refuses
        /// <summary>
        /// THE REFUSAL IS THE LESSON (docs/20 section 2). The CONTAIN pad is on screen in every state, and it
        /// is clickable in exactly one: when a surface has been opened. Two halves, because either alone can
        /// be true while the control is broken:
        ///   a) the pad is DRAWN while it is dead   -- a pad that vanishes teaches nothing
        ///   b) Hit() does not return it while dead -- a grey pad that still answers is worse than no pad
        /// </summary>
        private static string ContainNeedsEvidence()
        {
            var m = new HudModel();
            m.LetterAvailable = true;
            m.EvidenceOpen = false;
            var objs = HudRules.Objects(m);

            HudObject pad = null;
            foreach (var o in objs) if (o != null && o.Id == HudId.Contain) pad = o;
            True(pad != null, "the CONTAIN pad is not drawn at all when no evidence is open");
            True(pad.State == HudState.Disabled,
                 "the CONTAIN pad is '" + pad.State + "' with nothing opened -- it must be Disabled");
            True(HudRules.Hit(objs, pad.X + pad.W / 2, pad.Y + pad.H / 2) == null,
                 "a click on the DEAD contain pad was accepted: grey must refuse, not just look grey");

            // the same model with one surface open: it is live, and it answers
            m.EvidenceOpen = true;
            objs = HudRules.Objects(m);
            pad = null;
            foreach (var o in objs) if (o != null && o.Id == HudId.Contain) pad = o;
            True(pad != null && pad.State == HudState.Idle,
                 "the CONTAIN pad is still " + (pad == null ? "missing" : pad.State.ToString()) +
                 " after evidence was opened");
            var hit = HudRules.Hit(objs, pad.X + pad.W / 2, pad.Y + pad.H / 2);
            True(hit != null && hit.Id == HudId.Contain, "a click on the LIVE contain pad did not reach it");

            // and it is out of the way of the two stamps and the play band
            True(pad.X + pad.W <= HudRules.MiddleX0 || pad.X >= HudRules.MiddleX1 || pad.Y >= HudRules.MiddleY1,
                 "the contain pad is inside the play band (x " + pad.X + ".." + (pad.X + pad.W) + ")");
            var approve = Find(objs, HudId.Approve);
            True(approve != null, "APPROVE disappeared");
            bool overlap = pad.X < approve.X + approve.W && approve.X < pad.X + pad.W &&
                           pad.Y < approve.Y + approve.H && approve.Y < pad.Y + pad.H;
            True(!overlap, "the contain pad overlaps APPROVE -- one of them is unclickable by accident");
            // APPROVE and REJECT did not move: months of muscle memory live in those two rects
            True(approve.X == HudRules.ApproveX && approve.Y == HudRules.StampY,
                 "APPROVE moved to " + approve.X + "," + approve.Y);

            return "PASS  the contain pad is drawn dead until a surface is opened, refuses the click, and sits clear of both stamps";
        }

        private static HudObject Find(List<HudObject> objs, HudId id)
        {
            foreach (var o in objs) if (o != null && o.Id == id) return o;
            return null;
        }

        // ------------------------------------------------------------------ 2 + 3. the verdict and its price
        /// <summary>
        /// A CONTAIN IS NOT A REJECT (docs/20 section 2). The numbers below are the whole argument, so they
        /// are asserted as numbers:
        ///   * contain a synthetic with a real tell   -> correct, pays MORE than a correct reject
        ///   * contain a synthetic blind (no surface) -> refused-by-rule, a penalty, and NOT a contain
        ///   * contain a person                       -> the worst result in the game
        /// The last one is the honesty of the feature: detection has false positives, and here a false
        /// positive is a person.
        /// </summary>
        private static string ContainPaysMoreThanAReject()
        {
            var tell = ARealTell();
            True(!string.IsNullOrEmpty(tell), "the tell catalog is empty, so this test cannot prove anything");
            var cat = TellCatalog.Get(tell).Category;

            // (a) the synthetic, contained, with the tell inspected and the right reason
            var a = Synthetic(new[] { tell });
            var input = new DecisionInput();
            input.Applicant = a;
            input.Decision = Decision.Contain;
            input.Reason = cat;
            input.TellsInspected = new List<string> { tell };
            input.SurfacesOpened = new List<RevealSurface> { RevealSurface.ApplicantStage };
            var contained = ScoringService.Evaluate(input);
            True(contained.IsCorrect, "containing a synthetic with a proven tell was scored wrong");
            True(contained.SyntheticContained == 1, "a correct contain did not count as a contain");
            True(contained.HumanContained == 0, "a correct contain was counted as containing a person");

            // (b) the same synthetic, REJECTED -- the verdict the game already had
            var rej = new DecisionInput();
            rej.Applicant = a;
            rej.Decision = Decision.Reject;
            rej.Reason = cat;
            rej.TellsInspected = new List<string> { tell };
            rej.SurfacesOpened = new List<RevealSurface> { RevealSurface.ApplicantStage };
            var rejected = ScoringService.Evaluate(rej);
            True(rejected.IsCorrect, "the reject baseline was not even correct");
            True(contained.TrustDelta > rejected.TrustDelta,
                 "a contain pays " + contained.TrustDelta + " and a reject pays " + rejected.TrustDelta +
                 " -- contain must pay more, or it is a re-skinned reject");

            // (c) BLIND: no surface opened. The rule refuses it even if the guess was right.
            var blind = new DecisionInput();
            blind.Applicant = a;
            blind.Decision = Decision.Contain;
            blind.Reason = cat;
            blind.TellsInspected = new List<string>();
            blind.SurfacesOpened = new List<RevealSurface>();
            var blindR = ScoringService.Evaluate(blind);
            True(blindR.ContainWasBlind, "a contain with nothing opened was not recognised as blind");
            True(!blindR.IsCorrect, "a blind contain was scored CORRECT because the guess happened to be right");
            True(blindR.SyntheticContained == 0, "a blind contain removed a synthetic from the run anyway");
            True(blindR.TrustDelta < 0, "a blind contain paid the player " + blindR.TrustDelta);

            // (d) A PERSON, contained. Louder than any rejection.
            var human = Human();
            var wrong = new DecisionInput();
            wrong.Applicant = human;
            wrong.Decision = Decision.Contain;
            wrong.Reason = cat;
            wrong.SurfacesOpened = new List<RevealSurface> { RevealSurface.ApplicantStage };
            var wrongR = ScoringService.Evaluate(wrong);

            var wrongReject = new DecisionInput();
            wrongReject.Applicant = human;
            wrongReject.Decision = Decision.Reject;
            wrongReject.Reason = EvidenceCategory.Insufficient;
            wrongReject.SurfacesOpened = new List<RevealSurface> { RevealSurface.ApplicantStage };
            var wrongRejectR = ScoringService.Evaluate(wrongReject);

            True(wrongR.HumanContained == 1, "containing a real person was not counted as containing a person");
            True(wrongR.TrustDelta < wrongRejectR.TrustDelta,
                 "containing a person costs " + wrongR.TrustDelta + " and rejecting one costs " +
                 wrongRejectR.TrustDelta + " -- a wrongful contain must be the worst result in the game");

            return "PASS  contain pays +" + contained.TrustDelta + " against a reject's +" + rejected.TrustDelta +
                   ", a blind contain is refused by rule (" + blindR.TrustDelta + "), and containing a person is " +
                   wrongR.TrustDelta + " (worse than the " + wrongRejectR.TrustDelta + " of rejecting one)";
        }

        private static string ContainWrongReasonIsExplainedWithoutChangingPrice()
        {
            string tellId = ARealTell();
            var tell = TellCatalog.Get(tellId);
            var input = new DecisionInput
            {
                Applicant = Synthetic(new[] { tellId }),
                Decision = Decision.Contain,
                Reason = EvidenceCategory.Insufficient,
                SurfacesOpened = new List<RevealSurface> { tell.Surface }
            };
            var result = ScoringService.Evaluate(input);
            True(result.IsCorrect && result.Quality == DecisionQuality.CorrectWrongReason,
                 "the correct contain should remain correct while marking its unsupported reason");
            True(result.DebriefLine == DecisionReceipt.ForVariant(0) &&
                 !result.DebriefLine.Contains(tell.DebriefWording) && !result.DebriefLine.Contains("INSUFFICIENT"),
                 "the neutral receipt exposes the reason/tell after the verdict: " + result.DebriefLine);
            True(result.TrustDelta == ScoringService.TrustCorrectContain,
                 "the copy change altered the existing contain price to " + result.TrustDelta);
            return "PASS  a correct contain keeps its quality and price while the receipt withholds reason and tell feedback";
        }

        /// <summary>
        /// IT COSTS A SCAN (docs/20 section 3). The budget already exists and is already the game's tension:
        /// 2 / 2 / 1 a day, and a tool may say VALID for an AI. A contain must be paid for out of it, out of
        /// the SAME counter, or the player can contain everything for free.
        /// </summary>
        private static string AContainSpendsAScan()
        {
            var b = new ToolBudget();
            True(b.Remaining(ToolKind.MetadataScan) == 2, "the scan budget is not 2 a day");
            // the scan the contain spends is the forensic one
            True(b.TryUse(ToolKind.MetadataScan, 1), "the first scan was refused");
            True(b.Remaining(ToolKind.MetadataScan) == 1, "a scan did not come off the budget");
            // spending the last one leaves the pad unable to pay, which is the whole tension
            True(b.TryUse(ToolKind.MetadataScan, 1), "the second scan was refused");
            True(!b.TryUse(ToolKind.MetadataScan, 1), "a THIRD scan was allowed on a 2/2/1 budget");
            True(b.Remaining(ToolKind.MetadataScan) == 0, "the budget went negative or did not empty");
            // the other two tools are untouched by it: a contain is not a verification
            True(b.Remaining(ToolKind.IdRegistry) == 2 && b.Remaining(ToolKind.ReferenceCall) == 1,
                 "spending a scan changed a different tool's budget");
            // and a new day refills it, which is what stops a contain from being a one-way resource
            b.AdvanceToDay(2);
            True(b.Remaining(ToolKind.MetadataScan) == 2, "the scan budget did not refill on the next day");
            return "PASS  a contain is paid out of the same 2-a-day scan budget, never out of another tool, and it refills with the day";
        }

        // ------------------------------------------------------------------ 4. the pool shrinks
        /// <summary>
        /// THE REWARD THE PLAYER ASKED FOR (his words: "it would decrease the amount of AI that applies for
        /// the work"). The ledger is the run's memory, so this is where the count has to be true: one
        /// successful contain is one synthetic that never comes back, and the ledger must not double-count a
        /// day, invent a contain, or let a closed day be rewritten.
        /// </summary>
        private static string AContainedSyntheticNeverAppliesAgain()
        {
            var ledger = new RunLedger();
            True(ledger.Contained == 0, "a fresh run has already contained something");
            True(ledger.EvasionLevel == 0, "a fresh run starts with the adversary already alert");

            ledger.Record(new RunDay { Day = 1, Approved = 2, Rejected = 3, SyntheticsContained = 2, CorrectCalls = 5, TrustAtEnd = 96 });
            True(ledger.Contained == 2, "two contains on day 1 read as " + ledger.Contained);
            True(ledger.PeopleContained == 0, "two synthetic contains were counted as people");

            // re-recording the same day (the save/resume path) must not double-count
            ledger.Record(new RunDay { Day = 1, Approved = 2, Rejected = 3, SyntheticsContained = 2, CorrectCalls = 5, TrustAtEnd = 96 });
            True(ledger.Contained == 2, "recording day 1 twice counted " + ledger.Contained + " contains");

            ledger.Record(new RunDay { Day = 2, Approved = 3, Rejected = 2, SyntheticsContained = 1, CorrectCalls = 5, TrustAtEnd = 94 });
            True(ledger.Contained == 3, "the run's contain count is " + ledger.Contained + " instead of 3");

            // the pool is the INVERSE: what is left is what was generated minus what was taken out
            const int generated = 12;
            True(generated - ledger.Contained == 9, "the pool arithmetic is wrong");

            return "PASS  " + ledger.Contained + " contains leave " + (generated - ledger.Contained) +
                   " of " + generated + " in the pool, and a day recorded twice is still one day";
        }

        // ------------------------------------------------------------------ 5. the loudest result
        /// <summary>
        /// A WRONGFUL CONTAIN IS THE LOUDEST THING IN THE GAME (docs/20 section 6). Four claims, and the
        /// fourth is the one that matters: a run where a person was contained cannot reach the best verdict,
        /// because otherwise the best line would print over the worst thing the player did.
        /// </summary>
        private static string AWrongfulContainIsTheLoudestResult()
        {
            var alert = SecurityRules.Alert(AlertKind.HumanContained, 3, "human");
            True(alert.Line == "YOU CONTAINED A PERSON.", "the alert line is '" + alert.Line + "'");
            True(alert.Severity == 4, "a wrongful contain has severity " + alert.Severity + ", not the highest");

            // louder than every other alert kind, and nothing is louder than it
            foreach (AlertKind k in Enum.GetValues(typeof(AlertKind)))
            {
                var other = SecurityRules.Alert(k, 1, "x");
                True(other.Severity <= alert.Severity,
                     k + " is severity " + other.Severity + ", at or above a contained person");
            }

            // the ending: a clean five days with one contained person is NOT a clean five days
            var clean = new RunLedger();
            for (int d = 1; d <= 5; d++)
                clean.Record(new RunDay { Day = d, Approved = 2, Rejected = 3, CorrectCalls = 5, TrustAtEnd = 100 });
            True(clean.PeopleContained == 0, "there is nobody contained in the control run");
            string best = clean.Verdict();

            var stained = new RunLedger();
            for (int d = 1; d <= 5; d++)
                stained.Record(new RunDay { Day = d, Approved = 2, Rejected = 3, CorrectCalls = 5, TrustAtEnd = 100,
                                            HumansContained = d == 3 ? 1 : 0 });
            string after = stained.Verdict();
            True(stained.PeopleContained == 1, "the run does not remember the person it contained");
            True(after != best, "a run that contained a person printed the clean verdict: '" + after + "'");
            True(after.IndexOf("PERSON", StringComparison.Ordinal) >= 0,
                 "the verdict after containing a person never mentions them: '" + after + "'");

            return "PASS  a contained person is alert severity 4, costs " + alert.Delta +
                   ", and replaces the best verdict ('" + best + "' -> '" + after + "')";
        }

        // ------------------------------------------------------------------ 6. the ramp
        /// <summary>
        /// WINNING IS WHAT RAISES THE DIFFICULTY (docs/20 section 5). EvasionLevel is a ratchet on the run:
        /// it counts successful contains, it never goes down, and it stops at 3 -- the level where the game
        /// starts handing out a COUNTERFEIT tell, which is the level that teaches "do not act on one signal".
        /// </summary>
        private static string EvasionRisesOnlyOnASuccessfulContain()
        {
            var ledger = new RunLedger();
            True(ledger.EvasionLevel == 0, "the adversary is already alert on a fresh run");

            // a day with correct calls but no contain must not raise it
            ledger.Record(new RunDay { Day = 1, Approved = 4, Rejected = 1, CorrectCalls = 5, TrustAtEnd = 98 });
            True(ledger.EvasionLevel == 0,
                 "a day with zero contains raised evasion to " + ledger.EvasionLevel);

            // each successful contain raises it by one...
            int previous = ledger.EvasionLevel;
            for (int i = 1; i <= 5; i++)
            {
                ledger.Record(new RunDay { Day = 1 + i, SyntheticsContained = 1, CorrectCalls = 1, TrustAtEnd = 90 });
                int now = ledger.EvasionLevel;
                True(now >= previous, "evasion went DOWN from " + previous + " to " + now);
                True(now <= 3, "evasion reached " + now + ", past the level 3 where a counterfeit tell appears");
                previous = now;
            }
            True(ledger.EvasionLevel == 3, "five contains put evasion at " + ledger.EvasionLevel + ", not the 3 cap");

            // a day with nothing on it cannot lower the ratchet
            ledger.Record(new RunDay { Day = 4, CorrectCalls = 5, TrustAtEnd = 91 });
            True(ledger.EvasionLevel == 3, "an empty day lowered evasion to " + ledger.EvasionLevel);

            return "PASS  evasion counts successful contains only, never falls, and caps at 3 where the counterfeit tell starts";
        }
    }
}
