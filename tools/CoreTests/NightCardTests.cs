// HR//0D -- THE NIGHT ON SCREEN, as tests.
// Assembly: test only
//
// docs/22 is the spec, IncidentRules is the rule and Game/Desk/IncidentCard.cs is the view. This file is the
// proof that the view cannot lie about the rule -- and that it cannot cover the two things the player must keep
// seeing while a building is on fire: the person in the chair and the screen they are reading.
//
// The claims, each named for what it defends:
//   the card never covers the glass or the person   -> the_night_card_covers_neither_the_glass_nor_the_person
//   three rows, three different answers, on 1/2/3   -> three_rows_three_answers_and_one_key_each
//   every label fits its own row                    -> every_answer_label_fits_its_row_and_is_paintable
//   the copy fits the card at every night           -> every_nights_copy_fits_the_card
//   the clock reads 0:00 only when it is out        -> the_clock_only_reads_zero_when_it_is_out
//   the manual costs 8 s and closing it is free     -> the_manual_costs_time_to_open_and_nothing_to_close
//   wrapping never splits a word (H32, BUG-093's cousin) -> wrapping_never_splits_a_word
//   the debrief card now hangs in the column (BUG-093)   -> the_debrief_card_no_longer_reaches_the_glass
//   the run's human cost survives a save/resume     -> save_round_trip_keeps_contained_people
using System;
using System.Collections.Generic;
using System.Text.Json;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Tests
{
    internal static class NightCardTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("the_night_card_covers_neither_the_glass_nor_the_person", CardCoversNothing);
            yield return Check("three_rows_three_answers_and_one_key_each", ThreeRowsThreeAnswers);
            yield return Check("every_answer_label_fits_its_row_and_is_paintable", EveryLabelFitsItsRow);
            yield return Check("every_nights_copy_fits_the_card", EveryNightsCopyFits);
            yield return Check("the_clock_only_reads_zero_when_it_is_out", TheClockReadsZeroOnlyWhenOut);
            yield return Check("the_manual_costs_time_to_open_and_nothing_to_close", TheManualCostsTime);
            yield return Check("wrapping_never_splits_a_word", WrappingNeverSplitsAWord);
            yield return Check("the_debrief_card_no_longer_reaches_the_glass", TheDebriefCardMissesTheGlass);
            yield return Check("save_round_trip_keeps_contained_people", SaveRoundTripKeepsContainedPeople);
            yield return Check("a_contained_person_dulls_the_reference_line", AContainedPersonDullsTheReference);
            yield return Check("every_surface_that_prints_shares_one_wrap", OneWrapForEverySurface);
        }

        private static string Check(string name, Action test)
        {
            try { test(); return "PASS  " + name; }
            catch (Exception e) { return "FAIL  " + name + ": " + e.Message; }
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static readonly IncidentKind[] Kinds =
        {
            IncidentKind.Ransomware, IncidentKind.PasswordSpray, IncidentKind.Phishing,
            IncidentKind.UsbDrop, IncidentKind.MfaFatigue, IncidentKind.DataExfil
        };

        // ------------------------------------------------------------------ 1. the card's place on the desk
        /// <summary>
        /// THE PLAYER'S OWN SCREENSHOT IS THE REASON FOR THIS TEST (BUG-093). The debrief card was drawn across
        /// the monitor's glass and the applicant's record. Hand-placed panels are how that happens, so the
        /// night's card is a rect and this asserts it against everything on the desk that must stay readable --
        /// at every clock value, with the manual open and shut, for every night the game can raise.
        /// </summary>
        private static void CardCoversNothing()
        {
            var panel = IncidentCard.Panel;
            True(panel.width > 60 && panel.height > 60, "the card is " + panel.width + "x" + panel.height + ", too small to read");
            True(panel.xMin >= 0 && panel.yMin >= 0 && panel.xMax <= 480 && panel.yMax <= 270,
                 "the card leaves the page: " + panel);
            foreach (var pair in IncidentCard.MustMiss())
            {
                True(!IncidentCard.Overlaps(panel, pair.Value),
                     "the night's card covers " + pair.Key + ": card " + panel + " against " + pair.Value);
            }
            // ...and it must stay clear of the CRT's bezel on the right: the glass is the screen the player
            // reads, and the card is what they read DURING the alarm. It may use the middle band, because at
            // night the chair is empty -- but never the glass.
            True(panel.xMax <= IncidentCard.GlassLeft,
                 "the card reaches x " + panel.xMax + ", over the CRT's bezel at " + IncidentCard.GlassLeft);
            // the band it must keep out of is the ink of the person, for the record: measured off the art
            True(!IncidentCard.Overlaps(panel, new Rect(75, 11, 149 - 75, 91)),
                 "the card lands on where the applicant's head is drawn");
        }

        // ------------------------------------------------------------------ 2. the three rows
        /// <summary>
        /// THREE ROWS, THREE DIFFERENT ANSWERS, ONE KEY EACH. A row is a promise that pressing 1 does what row 1
        /// says. So: the keys are 1, 2, 3 in that order, each row carries the plan's own response for that slot,
        /// the labels differ, and every row sits inside the card and inside the page.
        /// </summary>
        private static void ThreeRowsThreeAnswers()
        {
            var panel = IncidentCard.Panel;
            foreach (var k in Kinds)
            {
                var plan = IncidentRules.Plan(k);
                var rows = IncidentCard.Rows(plan);
                True(rows.Length == 3, k + " has " + rows.Length + " rows");
                var seen = new List<string>();
                for (int i = 0; i < 3; i++)
                {
                    True(rows[i].Number == i + 1, k + " row " + i + " answers to key " + rows[i].Number);
                    True(rows[i].Response == plan.Options[i],
                         k + " row " + (i + 1) + " shows " + rows[i].Response + " but the plan's slot is " + plan.Options[i]);
                    True(rows[i].X >= panel.xMin && rows[i].X + rows[i].W <= panel.xMax,
                         k + " row " + (i + 1) + " is outside the card horizontally");
                    True(rows[i].Y >= panel.yMin && rows[i].Y + rows[i].H <= panel.yMax,
                         k + " row " + (i + 1) + " is outside the card vertically");
                    True(!string.IsNullOrEmpty(rows[i].Label), k + " row " + (i + 1) + " has no words on it");
                    True(!seen.Contains(rows[i].Label), k + " offers '" + rows[i].Label + "' twice");
                    seen.Add(rows[i].Label);
                }
                // the rows must not touch each other: a 1 px gutter is a mis-click waiting to happen
                for (int i = 1; i < 3; i++)
                    True(rows[i].Y > rows[i - 1].Y + rows[i - 1].H,
                         k + " rows " + i + " and " + (i + 1) + " share an edge");
            }
            // the same for the manual's key, which must not sit on row 1
            var r0 = IncidentCard.Rows(IncidentRules.Plan(IncidentKind.Ransomware))[0];
            True(HudRules.HintY + HudRules.HintH <= r0.Y, "the manual key overlaps the first answer row");
        }

        // ------------------------------------------------------------------ 3. the labels
        /// <summary>
        /// A LABEL THAT DOES NOT FIT IS A LIE: it either runs off the row (unreadable) or wraps into the row
        /// below (two answers in one place). Every response the game can offer must fit the row's own cells and
        /// be paintable with the monitor's atlas, which has no lowercase and no exotic punctuation.
        /// </summary>
        private static void EveryLabelFitsItsRow()
        {
            var values = (IncidentResponse[])Enum.GetValues(typeof(IncidentResponse));
            int cells = HudRules.AnswerW / IncidentCard.CellW - 2;      // "N " takes two cells
            int seen = 0;
            foreach (var r in values)
            {
                if (r == IncidentResponse.None) continue;
                string label = IncidentCard.ResponseLabel(r);
                True(!string.IsNullOrEmpty(label), r + " has no label");
                True(label.Length <= cells,
                     r + ": '" + label + "' is " + label.Length + " chars, the row holds " + cells);
                Paintable(label, r.ToString());
                seen++;
            }
            True(seen >= 18, "only " + seen + " responses were labelled -- the set shrinks silently?");
        }

        // ------------------------------------------------------------------ 4. the copy, at every night
        /// <summary>
        /// THE COPY MUST FIT THE CARD, at every clock value and with the manual open. This is the other half of
        /// the mid-word-break bug: the card cannot grow, so the copy has to be wrapped to its own column count
        /// and asserted against its own line capacity. If a longer alarm is ever written, this fails here rather
        /// than on the player's screenshot.
        /// </summary>
        private static void EveryNightsCopyFits()
        {
            int cap = IncidentCard.MaxLines;
            True(cap >= 8, "the card holds only " + cap + " lines -- the night needs a clock, an alarm and a detail");
            foreach (var k in Kinds)
            {
                var plan = IncidentRules.Plan(k);
                foreach (bool hint in new[] { false, true })
                {
                    foreach (int seconds in new[] { 75, 60, 9, 0 })
                    {
                        var lines = IncidentCard.Lines(plan, seconds, hint);
                        True(lines.Count <= cap,
                             k + " prints " + lines.Count + " lines into a card that holds " + cap +
                             " (hint " + hint + ", " + seconds + " s)");
                        foreach (var line in lines)
                        {
                            True(line.Length <= IncidentCard.Columns,
                                 k + ": '" + line + "' is " + line.Length + " chars, the card is " +
                                 IncidentCard.Columns + " wide");
                            Paintable(line, k + " line");
                        }
                    }
                }
            }
        }

        // ------------------------------------------------------------------ 5. the clock
        /// <summary>
        /// 0:00 MEANS OUT. The applicant clock already learned this the hard way (orders/09): a clock that says
        /// 0:00 with a second left is the game lying about the only resource it charges for. It prints M:SS and
        /// it never prints a negative.
        /// </summary>
        private static void TheClockReadsZeroOnlyWhenOut()
        {
            True(IncidentCard.ClockLine(75) == "ALARM 1:15", "75 s printed as " + IncidentCard.ClockLine(75));
            True(IncidentCard.ClockLine(60) == "ALARM 1:00", "60 s printed as " + IncidentCard.ClockLine(60));
            True(IncidentCard.ClockLine(9) == "ALARM 0:09", "9 s printed as " + IncidentCard.ClockLine(9));
            True(IncidentCard.ClockLine(1) == "ALARM 0:01", "1 s printed as " + IncidentCard.ClockLine(1));
            True(IncidentCard.ClockLine(0) == "ALARM 0:00", "0 s printed as " + IncidentCard.ClockLine(0));
            True(IncidentCard.ClockLine(-4) == "ALARM 0:00", "a negative clock printed " + IncidentCard.ClockLine(-4));
            True(IncidentRules.NightSeconds == 75, "the night is " + IncidentRules.NightSeconds + " s, not 75");
        }

        // ------------------------------------------------------------------ 6. the manual's price
        /// <summary>
        /// THE HINT COSTS TIME, AND ONLY WHEN IT IS OPENED. The player asked to be guided and to be given
        /// puzzles; a hint that is free is not a puzzle, and a hint that costs time to CLOSE is a trap. So the
        /// cost is 8 s, opening is what spends it, closing spends nothing, and the RULE that decides whether the
        /// key can be pressed at all is the same 8 s -- a key drawn live that then refuses is the bug class
        /// orders/09 calls "grey means dead".
        /// </summary>
        private static void TheManualCostsTime()
        {
            True(IncidentCard.HintCostSeconds == 8, "the manual costs " + IncidentCard.HintCostSeconds + " s, not 8");
            True(IncidentCard.HintCost(false) == 8, "opening the manual was free");
            True(IncidentCard.HintCost(true) == 0, "closing the manual charged " + IncidentCard.HintCost(true) + " s");
            True(IncidentCard.HintCostSeconds < IncidentRules.NightSeconds,
                 "the manual costs more than the night lasts");

            // the rule: the key is dead when the clock cannot pay for it
            var m = new HudModel { IncidentOpen = true, IncidentSecondsLeft = 75 };
            True(HudRules.Available(HudId.Hint, m), "the manual is dead with a full clock");
            m.IncidentSecondsLeft = IncidentCard.HintCostSeconds;
            True(!HudRules.Available(HudId.Hint, m),
                 "the manual is still pressable at exactly its own cost -- it would leave 0:00 and an unpaid death");
            m.IncidentSecondsLeft = 74;
            True(HudRules.Available(HudId.Hint, m), "the manual is dead with 74 s on the clock");

            // and the manual is a page, not a source of free answers: it prints the TEACHING, never the answer
            var plan = IncidentRules.Plan(IncidentKind.Ransomware);
            var closed = string.Join(" ", IncidentCard.Lines(plan, 75, false).ToArray());
            var open = string.Join(" ", IncidentCard.Lines(plan, 75, true).ToArray());
            True(closed.Contains("SHARED DRIVE"), "the shut card does not show the log detail that decides it");
            True(!open.Contains("SHARED DRIVE"), "the manual did not replace the log with the page");
            True(open.Contains("BACKUPS"), "the manual does not print the teaching line");
            foreach (var row in IncidentCard.Rows(plan))
                True(!open.Contains(row.Label), "the manual prints the answer itself: " + row.Label);
        }

        // ------------------------------------------------------------------ 7. wrapping (H32)
        /// <summary>
        /// WRAPPING NEVER SPLITS A WORD. The player saw "CONTAINED" arrive on the CRT as "CONTAIN / ED", and a
        /// hard split on an alarm reads as two words. This walks every line the night can print at the card's
        /// own width, plus a deliberate 40-character word, and asserts that every word survives whole (or is
        /// marked with '~' as too long for the line) and that nothing is dropped.
        /// </summary>
        private static void WrappingNeverSplitsAWord()
        {
            int cols = IncidentCard.Columns;
            foreach (var k in Kinds)
            {
                var plan = IncidentRules.Plan(k);
                foreach (var text in new[] { plan.Alarm, plan.Detail, IncidentRules.TeachingOf(k) })
                {
                    var lines = IncidentCard.Wrap(text, cols);
                    var rejoined = string.Join(" ", lines.ToArray());
                    foreach (var word in text.Split(' '))
                    {
                        if (word.Length == 0) continue;
                        if (word.Length > cols) continue;                     // too long for any line: '~' is allowed
                        True(rejoined.Contains(word), k + ": the word '" + word + "' vanished when wrapping");
                    }
                    foreach (var line in lines)
                        True(line.Length <= cols, k + ": '" + line + "' overruns " + cols + " columns");
                }
            }
            // a word longer than the line is marked, never cut in half and never lost
            var longWord = new List<string>(IncidentCard.Wrap(new string('A', 40), 21));
            True(longWord.Count == 1 && longWord[0].EndsWith("~"),
                 "a 40-character word was not marked as truncated: " + string.Join("|", longWord.ToArray()));
            True(!longWord[0].Contains("AA A"), "a long word was split at a space that was never there");
        }

        // ------------------------------------------------------------------ 8. BUG-093
        /// <summary>
        /// THE DEBRIEF CARD MUST NOT REACH THE GLASS (BUG-093). The card is placed by CalloutPlacement.Fit, which
        /// hangs it LEFT of and DOWN from a y-UP corner. The corner used to be the middle of the desk; it is now
        /// the left column's right edge. This runs the REAL placement function with the LONGEST copy the debrief
        /// can produce (96 characters, the one in the player's screenshot) and asserts the result misses the
        /// glass, the person and the security board.
        /// </summary>
        private static void TheDebriefCardMissesTheGlass()
        {
            // the longest debrief line IncidentRules can emit, for real
            string worst = "";
            foreach (var k in Kinds)
            {
                var plan = IncidentRules.Plan(k);
                foreach (var r in plan.Options)
                {
                    var o = IncidentRules.Answer(plan, r, r.ToString());
                    if (o.DebriefLine.Length > worst.Length) worst = o.DebriefLine;
                }
                var ignored = IncidentRules.Answer(plan, IncidentResponse.None, null);
                if (ignored.DebriefLine.Length > worst.Length) worst = ignored.DebriefLine;
            }
            True(worst.Length >= 60, "the longest debrief is only " + worst.Length + " chars -- has the copy been cut?");

            // the panel the overlay actually builds for that copy, through the ONE function it places with
            var rect = IncidentCard.DebriefPanelRect("DECISION RECORDED", worst);
            True(rect.width <= IncidentCard.DebriefMaxW && rect.height <= IncidentCard.DebriefMaxH,
                 "the debrief panel is " + rect.width + "x" + rect.height + ", over the band's " +
                 IncidentCard.DebriefMaxW + "x" + IncidentCard.DebriefMaxH);
            True(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= HudRules.CanvasW && rect.yMax <= HudRules.CanvasH,
                 "the debrief card leaves the page: " + rect);
            foreach (var pair in IncidentCard.MustMiss())
                True(!IncidentCard.Overlaps(rect, pair.Value),
                     "the debrief card covers " + pair.Key + ": card " + rect + " against " + pair.Value);
            True(rect.xMax <= IncidentCard.GlassLeft,
                 "the debrief card reaches x " + rect.xMax + ", over the CRT's bezel at " + IncidentCard.GlassLeft);

            // BUG-093 ITSELF: the old anchor is what the player photographed, and it must still be wrong --
            // if this ever passes, the copy got shorter, not the card smarter, and the test should be rewritten
            var oldBox = CalloutPlacement.Fit(316f, 214f, rect.width, rect.height, HudRules.CanvasW, HudRules.CanvasH);
            var oldRect = new Rect(oldBox.Left, HudRules.CanvasH - oldBox.Top, oldBox.Width, oldBox.Height);
            True(IncidentCard.Overlaps(oldRect, IncidentCard.MustMiss()[0].Value),
                 "the OLD 316,214 anchor no longer covers the glass -- has the monitor moved?");

            // and a short debrief is still on the page and still off the glass
            var small = IncidentCard.DebriefPanelRect("CONTAINED", "NOBODY PLUGGED IT IN.");
            foreach (var pair in IncidentCard.MustMiss())
                True(!IncidentCard.Overlaps(small, pair.Value),
                     "a short debrief covers " + pair.Key + ": " + small);
        }

        // ------------------------------------------------------------------ 9. the save
        /// <summary>
        /// THE RUN'S HUMAN COST SURVIVES A RESUME. If it did not, the player could close the game after
        /// containing two people and come back to a clean floor -- which would make the whole punishment
        /// optional, and the player's ask ("consequences that will affect the game") unmet.
        /// </summary>
        private static void SaveRoundTripKeepsContainedPeople()
        {
            var save = new SaveData { runSeed = 424242 };
            save.peopleContained = 2;
            save.incidentCorruption = 1;
            var json = JsonSerializer.Serialize(save, JsonOpts);
            var back = JsonSerializer.Deserialize<SaveData>(json, JsonOpts);
            True(back != null, "the save did not come back at all");
            True(back.peopleContained == 2, "2 contained people came back as " + back.peopleContained);
            True(back.incidentCorruption == 1, "the night's corruption came back as " + back.incidentCorruption);

            // and the run rebuilt from that save must charge for them
            var shift = ShiftController.FromSave(back);
            True(shift.PeopleContained == 2, "the rebuilt shift forgot the contained people");
            True(shift.PeopleContainedPenalty == 6, "the rebuilt shift's floor penalty is " + shift.PeopleContainedPenalty + ", not 6");
            True(shift.IncidentCorruption == 1, "the rebuilt shift forgot the night's corruption");
            True(shift.CorruptionLevel >= 1, "a saved corruption of 1 rebuilt as level " + shift.CorruptionLevel);

            // a save with nothing in it must not invent a cost
            var clean = ShiftController.FromSave(new SaveData());
            True(clean.PeopleContained == 0 && clean.IncidentCorruption == 0,
                 "a clean save rebuilt with " + clean.PeopleContained + " people and corruption " + clean.IncidentCorruption);

            // an absurd save must clamp rather than trust
            var silly = new SaveData { peopleContained = -5, incidentCorruption = 99 };
            var clamped = ShiftController.FromSave(silly);
            True(clamped.PeopleContained == 0, "a negative count survived as " + clamped.PeopleContained);
            True(clamped.IncidentCorruption == 3, "corruption was not clamped: " + clamped.IncidentCorruption);
        }

        // ------------------------------------------------------------------ 10. the reference line (P8.8)
        /// <summary>
        /// THE -4 HAS TO BE FELT, NOT PRINTED. The player asked for consequences that "affect the game if the
        /// player compromised a real human". A number on a summary is not that. So the reference tool -- the
        /// best check the desk owns -- stops answering for some applicants once the player has contained
        /// somebody, and the applicant it goes quiet for is a FUNCTION OF THE RUN, not of a clock, so a resume
        /// cannot reroll it. It also never goes fully dead: a tool nobody can use is a tool nobody learns.
        /// </summary>
        private static void AContainedPersonDullsTheReference()
        {
            // a desk with a clean record answers everybody
            var clean = DeskFor(seed: 202, contained: 0);
            int answered = 0;
            foreach (var rec in clean.Shift.Today)
            {
                clean.Ledger.Begin(rec);
                True(!clean.Ledger.ReferenceIsSilent(0), "a clean desk refused a reference call for " + rec.id);
                answered++;
            }
            True(answered >= 4, "the clean day only had " + answered + " applicants to check");

            // four people contained: some calls ring out, never all of them
            int silent = 0, total = 0;
            var ruined = DeskFor(seed: 202, contained: 4);
            var trace = new System.Text.StringBuilder();
            foreach (var rec in ruined.Shift.Today)
            {
                ruined.Ledger.Begin(rec);
                bool quiet = ruined.Ledger.ReferenceIsSilent(ruined.RelationshipRuin);
                trace.Append(rec.id).Append(quiet ? "=QUIET " : "=ok ");
                if (quiet) silent++;
                total++;
            }
            True(ruined.RelationshipRuin == 4 * 4, "four people produced a ruin of " + ruined.RelationshipRuin + ", not 16");
            True(silent > 0, "containing four people silenced nobody, so the -4 does not exist in play: " + trace);
            True(silent < total, "containing four people silenced the whole line, so the tool is dead: " + trace);

            // and the answer is the SAME every time it is asked: no reroll, on any day
            var again = DeskFor(seed: 202, contained: 4);
            foreach (var rec in again.Shift.Today)
            {
                again.Ledger.Begin(rec);
                bool first = again.Ledger.ReferenceIsSilent(again.RelationshipRuin);
                for (int i = 0; i < 5; i++)
                    True(again.Ledger.ReferenceIsSilent(again.RelationshipRuin) == first,
                         "the reference line changed its mind about " + rec.id + " -- that is a reroll, not a cost");
            }
        }

        // ------------------------------------------------------------------ 11. one wrap (H32)
        /// <summary>
        /// ONE WRAP RULE, FOUR SURFACES (v130.18, orders/09 H32). The player read "CONTAIN / ED" on the monitor
        /// because three different wraps in this project cut a word in half and one moved it. They all call
        /// TextWrap now, so this asserts the rule where it lives and then asserts that the three surfaces agree
        /// with it on the same input -- if anyone re-implements a wrap locally, this fails.
        /// </summary>
        private static void OneWrapForEverySurface()
        {
            const string text = "CONTAINED. BUT YOUR STATED REASON WAS NOT THE ONE THE RECORD SUPPORTS.";
            var canonical = TextWrap.Wrap(text, 20);

            // the rule itself: no line over the width, no word cut in half, every word present
            foreach (var line in canonical)
                True(line.Length <= 20, "a wrapped line is " + line.Length + " chars, over 20: '" + line + "'");
            string joined = string.Join(" ", canonical.ToArray());
            foreach (var word in text.Split(' '))
                True(joined.Contains(word), "the word '" + word + "' vanished from the wrap: " + joined);
            True(!joined.Contains("CONTAIN ED"), "the wrap split CONTAINED into 'CONTAIN ED' -- the player's bug");

            // and the surfaces share it
            var sweep = HRZeroDay.Core.Rules.SweepScript.Wrap(text, 20);
            var intro = HRZeroDay.Core.Rules.IntroScriptRules.Wrap(text, 20);
            var card = IncidentCard.Wrap(text, 20);
            True(string.Join("|", sweep.ToArray()) == string.Join("|", canonical.ToArray()),
                 "the walk wraps differently from the rule: " + string.Join("|", sweep.ToArray()));
            True(string.Join("|", intro.ToArray()) == string.Join("|", canonical.ToArray()),
                 "the intro wraps differently from the rule: " + string.Join("|", intro.ToArray()));
            True(string.Join("|", card.ToArray()) == string.Join("|", canonical.ToArray()),
                 "the night card wraps differently from the rule: " + string.Join("|", card.ToArray()));

            // a word no line can hold is marked, never carried to the next line as if it were a word
            var longWord = TextWrap.Wrap("A " + new string('Z', 50) + " B", 12);
            var last = longWord[longWord.Count - 1];
            True(longWord.Count >= 3, "a 50-char word at 12 columns produced only " + longWord.Count + " lines");
            foreach (var line in longWord)
                True(line.Length <= 12, "the marked word ran over the line: '" + line + "'");
            True(last.EndsWith("B"), "the word after the long one was dropped: '" + last + "'");
            True(TextWrap.WouldCut(new string('Z', 50), 12), "WouldCut did not notice a word too long for the line");
            True(!TextWrap.WouldCut(text, 20), "WouldCut claimed a normal line would be cut");
        }

        /// <summary>A desk at day 1 with `contained` people on its record, built the way the game builds one.</summary>
        private static DeskSession DeskFor(int seed, int contained)
        {
            var save = new SaveData { runSeed = seed, day = 1 };
            save.peopleContained = contained;
            var session = new DeskSession(save);
            return session;
        }

        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            IncludeFields = true
        };

        private static void Paintable(string s, string what)
        {
            if (string.IsNullOrEmpty(s)) return;                 // blank lines are allowed
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool ok = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ||
                          c == ' ' || c == '.' || c == ',' || c == '-' || c == '/' || c == ':' ||
                          c == '\'' || c == '(' || c == ')' || c == '#' || c == '*' || c == '>' ||
                          c == '%' || c == '~';
                True(ok, what + " has an unpaintable character '" + c + "' in: " + s);
            }
        }
    }
}
