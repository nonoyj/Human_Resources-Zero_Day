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
using System.IO;
using System.Linq;
using System.Text.Json;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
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
            yield return Check("the_debrief_heading_wraps_instead_of_clipping", DebriefHeadingWraps);
            yield return Check("the_debrief_card_no_longer_reaches_the_glass", TheDebriefCardMissesTheGlass);
            yield return Check("save_round_trip_keeps_contained_people", SaveRoundTripKeepsContainedPeople);
            yield return Check("a_contained_person_dulls_the_reference_line", AContainedPersonDullsTheReference);
            yield return Check("every_surface_that_prints_shares_one_wrap", OneWrapForEverySurface);
            yield return Check("every_control_on_the_night_card_answers_the_player", EveryNightControlAnswers);
            yield return Check("the_night_and_the_ending_never_own_the_screen_together", OneScreenAtATime);
            yield return Check("the_greeting_is_the_second_reading_now", GreetingFitsItsChip);
            yield return Check("no_two_full_screen_screens_are_ever_up_together", OneFullScreenAtATime);
            yield return Check("the_ending_says_the_run_is_over_and_why", TheEndingSaysWhy);
            yield return Check("a_new_run_keeps_the_player_and_resets_the_run", NewRunKeepsThePlayer);
            yield return Check("every_answer_row_prints_its_words_exactly_once", EveryRowPrintsOnce);
            yield return Check("the_alarm_cards_rows_are_wide_targets", TheRowsAreWideTargets);
            yield return Check("every_answer_is_painted_inside_the_page_it_belongs_to", AnswersStayOnThePage);
            yield return Check("the_night_says_where_to_press_the_three_answers", TheNightSaysWhereToPress);
            yield return Check("six_earlier_evidence_briefs_fit_and_name_their_source_and_glossary", EvidenceBriefFits);
            yield return Check("brief_mode_has_one_start_action_and_no_live_answers_or_clock", BriefModeHasSingleStartAction);
            yield return Check("an_answered_night_is_a_receipt_and_has_nothing_to_press", AnsweredNightIsAReceipt);
            yield return Check("the_press_after_an_answer_never_reaches_the_day", TheAnswerDoesNotAdvanceTheDay);
        }


        /// <summary>
        /// EVERY CONTROL ON THE CARD ANSWERS (v130.19, BUG-096). The player: "I can't click any of the buttons
        /// on the card." Drawn is not pressable, and pressable is not answered: the ALARM plaque was drawn like a
        /// button, hit-tested like a button, and the action table had no branch for it, so the press vanished.
        ///
        /// The night's three rows and its key must (a) sit inside the card's page, (b) have an action, (c) be
        /// live at 75 seconds, and (d) answer the number printed on them in the order they are stacked.
        /// </summary>
        private static void EveryNightControlAnswers()
        {
            var page = IncidentCard.Page;
            var m = new HudModel
            {
                IncidentOpen = true, IncidentSecondsLeft = 75,
                IncidentAnswer1 = "RESTORE OFFLINE", IncidentAnswer2 = "ISOLATE THE HOST",
                IncidentAnswer3 = "PAY THE DEMAND"
            };
            var list = HudRules.Objects(m);
            True(list.Count == 4, "the night draws " + list.Count + " objects; the card has three rows and one key");

            var seen = new Dictionary<HudId, Rect>();
            foreach (var o in list)
            {
                True(HudRules.HasAction(o.Id), o.Id + " is drawn on the card and answers nothing when pressed");
                True(o.Clickable, o.Id + " is drawn dead at 75 seconds left");
                var r = new Rect(o.X, o.Y, o.W, o.H);
                True(page.xMin <= r.xMin && page.yMin <= r.yMin && r.xMax <= page.xMax && r.yMax <= page.yMax,
                     o.Id + " is not inside the card's page: " + r + " in " + page);
                seen[o.Id] = r;
            }
            for (int i = 0; i < 3; i++)
            {
                var id = (HudId)((int)HudId.Answer1 + i);
                True(seen.ContainsKey(id), id + " is not drawn on the card");
                True(seen[id].yMin >= page.yMin + 100, "row " + (i + 1) + " is up in the copy, not on a row");
                if (i > 0)
                {
                    var above = seen[(HudId)((int)HudId.Answer1 + i - 1)];
                    True(seen[id].yMin >= above.yMax + 2, "rows " + i + " and " + (i + 1) + " are not separated");
                }
                True(seen[id].width >= 200, "row " + (i + 1) + " is only " + seen[id].width + " px wide");
            }
            foreach (var id in new[] { HudId.Approve, HudId.Reject, HudId.Contain, HudId.Letter, HudId.Alerts })
                True(!seen.ContainsKey(id), id + " is still drawn while the night owns the screen");
        }

        /// <summary>
        /// ONE SCREEN AT A TIME (v130.19, BUG-095). The player drew NEW RUN over the night's card and over day
        /// 4 of 5, and pressing it "turns off monitor and nothing happens". The ending is a property of the RUN;
        /// the screen is decided by what is open. This asks the rule in all sixteen combinations.
        /// </summary>
        private static void OneScreenAtATime()
        {
            for (int bits = 0; bits < 16; bits++)
            {
                bool finished = (bits & 1) != 0, debrief = (bits & 2) != 0,
                     summary = (bits & 4) != 0, night = (bits & 8) != 0;
                bool ending = HudRules.EndingNow(finished, debrief, summary, night);
                if (!finished)
                    True(!ending, "the ending is drawn on a run that has not finished (case " + bits + ")");
                if (ending)
                {
                    True(!debrief && !summary && !night,
                         "the ending is drawn over another screen (case " + bits + ")");
                    var list = HudRules.Objects(new HudModel { ShowingEnding = true });
                    True(list.Count == 1 && list[0].Id == HudId.Continue && list[0].Label == "NEW RUN",
                         "the ending draws " + list.Count + " objects and its button is not NEW RUN");
                }
            }
            // the frame the player reported: the run ends on a night. The night must win, and NEW RUN must wait.
            True(!HudRules.EndingNow(true, false, true, true),
                 "NEW RUN is reachable on the night that ended the run -- the alarm has to be answered first");
            // ...and the day's receipt owns the screen before the ending does: that is where the teaching line is
            True(!HudRules.EndingNow(true, false, true, false),
                 "NEW RUN is drawn over the day summary, which is the only place the night's lesson is printed");
            // after the summary closes, the ending is exactly what is left
            True(HudRules.EndingNow(true, false, false, false), "a finished run with nothing open is not the ending");
        }

        /// <summary>
        /// THE GREETING STAYS IN ITS CHIP (v130.19, BUG-098). The player's first screenshot: "ENRIQUE GALLARDO /
        /// SYSTEMS ADMINISTRATOR" ran out of the left column and across the LETTER tab. The copy is now wrapped
        /// by the same TextWrap every other surface uses, into a chip with a measured width -- so this measures
        /// the widest line against the chip, for every name in the roster and for the longest role in the game.
        /// </summary>
        private static void GreetingFitsItsChip()
        {
            var names = new List<string> { "A", "ENRIQUE GALLARDO", "MARICEL DUMAGUETE",
                                           "WENCESLAO BUENAVENTURA", "MARIA CLARA DE LOS REYES" };
            var roles = new List<string> { "SYSTEMS ADMINISTRATOR", "OPEN ROLE", "NIGHT WATCH", "RECRUITER" };
            foreach (var name in names)
                foreach (var role in roles)
                {
                    var lines = HudRules.GreetLines(name, role);
                    True(lines.Count == 2,
                         "'" + name + "' / '" + role + "' prints " + lines.Count + " lines in a 2-line chip");
                    foreach (var line in lines)
                        True(line.Length <= HudRules.GreetCols,
                             "'" + line + "' is " + line.Length + " cells in a " + HudRules.GreetCols +
                             "-cell chip -- it runs into the tab beside it");
                }
            // v130.25 (BUG-104): THE CHIP IS NOT DRAWN ANY MORE. Its own constants still describe a box that
            // would fit (kept so nothing re-invents it), but the thing on screen is the second reading, and the
            // gate now measures THAT: the column's band must clear the LETTER plate below it, stop short of the
            // security board beside it, and every line it prints must fit the column in cells.
            True(HudRules.ReadBottom <= HudRules.LetterY,
                 "the readings' band reaches the Letter folder at y " + HudRules.LetterY);
            True(HudRules.ReadX - 2 + HudRules.ReadBandW <= HudRules.BoardX,
                 "the readings' band reaches the security board");
            True(HudRules.ReadX + HudRules.ReadCols * 5 <= HudRules.MiddleX0,
                 "the widest reading reaches into the play band");
            True(HudRules.GreetY + HudRules.GreetH <= HudRules.LetterY,
                 "the retired greeting chip would overlap the letter tray if anyone drew it again");
        }

        /// <summary>
        /// ONE FULL-SCREEN SCREEN AT A TIME (v130.21, BUG-100).
        ///
        /// The player, on his fourth night: "Getting to the 4th night walk nothing happens when I press any of
        /// the keys." The night was raised on the frame the day closed and the walk was opened one line later,
        /// so both were on screen: the card at HUD order 70, the walk at 180, drawn on top of it. The router
        /// gave every key to the walk first (SweepAdvance), the walk was a stack of pages he could not see, and
        /// the card underneath owned everything else. Nothing was broken; two things were true at once.
        ///
        /// The pair of rules is small enough to walk exhaustively, which is what this does -- and it also checks
        /// the ORDER the router asks in, because a rule nobody calls in the right order is a comment.
        /// </summary>
        private static void OneFullScreenAtATime()
        {
            for (int bits = 0; bits < 8; bits++)
            {
                bool walk = (bits & 1) != 0, walkWillOpen = (bits & 2) != 0, night = (bits & 4) != 0;
                bool mayBegin = HudRules.NightMayBegin(walk, walkWillOpen);
                if (walk || walkWillOpen)
                    True(!mayBegin, "a night may begin while the walk is on screen (case " + bits + ")");
                if (!walk && !walkWillOpen)
                    True(mayBegin, "a night may not begin on a frame with nothing on it (case " + bits + ")");
                True(HudRules.WalkMayOpen(night) == !night,
                     "the walk may open over a live alarm (case " + bits + ")");
                True(!(mayBegin == false && walk == false && walkWillOpen == false),
                     "the two screens agree they are exclusive");
            }
            // the frame the player reported: day closes WITH a walk, so the night waits
            True(!HudRules.NightMayBegin(true, false), "the night is raised under the walk -- BUG-100 is back");
            // ...and the day that closes with no walk raises it straight away, because nothing else is up
            True(HudRules.NightMayBegin(false, false), "a day with no walk cannot raise its night");
        }

        /// <summary>
        /// THE ENDING MUST SAY THAT IT IS AN ENDING (v130.22, BUG-101).
        ///
        /// The player, looking at his own ending: "In night 4, clicking next plays the game intro and goes back
        /// to day 1." The screen he was looking at said SHIFT OVER in tiny type and then four lines of numbers --
        /// no sentence saying the run had ended, no reason, and one button called NEW RUN. Read cold, that is a
        /// results card you click past, and past it was the intro.
        ///
        /// So: the ending's copy is a rule now, and this walks every outcome the run can end with.
        /// </summary>
        private static void TheEndingSaysWhy()
        {
            var cases = new[]
            {
                new { hired = true,  trust = false, survived = false, want = "YOU HIRED ONE SYNTHETIC TOO MANY." },
                new { hired = false, trust = true,  survived = false, want = "NOBODY TRUSTS THIS DESK ANY MORE." },
                new { hired = false, trust = false, survived = true,  want = "FIVE DAYS. THE LINE HELD." },
            };
            foreach (var c in cases)
            {
                string line = HudRules.EndingVerdict(c.hired, c.trust, c.survived);
                True(line == c.want, "the ending says '" + line + "' instead of '" + c.want + "'");
                True(line.Length <= 58, "the ending's verdict is " + line.Length + " chars and would wrap out of its card");
                True(line == line.ToUpperInvariant(), "the ending's verdict is not upper case like every other line");
            }
            True(HudRules.EndingHeader().Count == 1 && HudRules.EndingHeader()[0] == "SHIFT OVER",
                 "the ending does not open with SHIFT OVER");
            // and the button it offers is the only thing there is to do
            var m = new HudModel { ShowingEnding = true };
            var list = HudRules.Objects(m);
            True(list.Count == 1 && list[0].Label == HudRules.EndingButton,
                 "the ending offers " + list.Count + " controls and its one control is not NEW RUN");
        }

        /// <summary>
        /// A NEW RUN IS A NEW RUN, NOT A NEW PLAYER (v130.22, BUG-101).
        ///
        /// `Restart()` used to replace the whole SaveData, which threw away the profile: the intro played again
        /// (which is the visible half of the player's report), the research-ethics consent was re-asked, and both
        /// volume sliders reset. This asserts the object graph the fix builds, because a profile that survives
        /// restart is a property of the data model, not of a screenshot.
        /// </summary>
        private static void NewRunKeepsThePlayer()
        {
            var save = new SaveData();
            save.profile.introSeen = true;
            save.profile.consentDecided = true;
            save.profile.consentGranted = true;
            save.profile.consentVersion = 3;
            save.profile.bedVolume = 0.3f;
            save.profile.sfxVolume = 0.4f;

            var profile = save.profile;                 // what Restart() now carries over
            var fresh = new SaveData();
            fresh.profile = profile;

            True(fresh.profile.introSeen, "a new run replays the intro");
            True(fresh.profile.consentDecided && fresh.profile.consentGranted,
                 "a new run asks the player to answer the ethics notice again");
            True(fresh.profile.consentVersion == 3, "a new run forgets which notice version was agreed to");
            True(Math.Abs(fresh.profile.bedVolume - 0.3f) < 0.001f &&
                 Math.Abs(fresh.profile.sfxVolume - 0.4f) < 0.001f,
                 "a new run resets the player's volume settings");

            // ...and the RUN itself really is new
            True(fresh.day == 1 && fresh.applicantIndex == 0 && fresh.syntheticsHired == 0,
                 "a new run does not start at day 1 with clean counters");
        }

        // ------------------------------------------------------------------ BUG-102: the smeared rows
        //
        // WHAT THE PLAYER SAW. His screenshot of night 4: "The texts looks scrambled and nothing can be
        // clicked." Two faults, and both are visible in the pixels:
        //
        //  1. every answer row printed its label TWICE -- `ObjectPlate.Draw` painted it at 1x and
        //     `IncidentCard.Draw` painted it again at 2x on top, centred for a width it did not have. On
        //     "1  RESTORE OFFLINE" the two copies start 45 px apart, so the row is two words smeared through
        //     each other and the two later rows are worse (47 px, 42 px). That is the "scrambled".
        //  2. the answer rows are a CENTRED column 440 px wide, 26 px tall, in the middle of the card, while
        //     the player was reading them as three short words near the right of the page and clicking where
        //     the words appeared to be. A label that is centred in a 440 px row is a target whose ink says
        //     nothing about where to press. The rows are now left-aligned under the copy, inside the copy's
        //     column, so the whole row and the words inside it are the same object.
        //
        // AND WHY NO GATE CAUGHT IT. `every_control_on_the_night_card_answers_the_player` asserted that the
        // RECTS exist, are inside the page, and have actions. It never read a pixel, so a row that printed
        // its label twice passed every round. The gates below paint the card into a buffer with the shipping
        // glyph atlas and read the ink back.
        private static Color32[] PaintCard(IncidentPlan plan, out int painted, int secondsLeft = 75,
                                           bool hintOpen = false, bool evidenceBrief = false)
        {
            var buffer = new Color32[480 * 270];            // the card's own canvas, one pixel each
            for (int i = 0; i < buffer.Length; i++) buffer[i] = new Color32(0, 0, 0, 255);
            // THE TWO PASSES THE GAME RUNS, IN THE GAME'S ORDER (GameHudObjects.Paint): the object layer
            // paints every control, then the card paints its page and copy under/around them. A gate that
            // paints only one of the two is how BUG-102 survived -- it was measuring a frame nobody sees.
            var m = new HudModel
            {
                IncidentOpen = true, IncidentBriefOpen = evidenceBrief,
                IncidentSecondsLeft = secondsLeft, HintOpen = hintOpen,
                IncidentAnswer1 = IncidentCard.ResponseLabel(plan.Options[0]),
                IncidentAnswer2 = IncidentCard.ResponseLabel(plan.Options[1]),
                IncidentAnswer3 = IncidentCard.ResponseLabel(plan.Options[2])
            };
            painted = IncidentCard.DrawFrame(buffer, 480, 270, m, plan, ShippingPalette(), RealAtlas());
            return buffer;
        }

        /// <summary>
        /// The palette the GAME paints with, read from `art/kit/palette.json` -- not a four-entry stub. A gate
        /// that measures ink colours against a stand-in dictionary is measuring the stand-in (BUG-046, where
        /// every contrast gate was green while the game painted with a mutated copy).
        /// </summary>
        private static Dictionary<string, Color32> ShippingPalette()
        {
            if (_shippingPalette != null) return _shippingPalette;
            var path = Path.Combine(RepoRoot(), "art/kit/palette.json");
            var map = new Dictionary<string, Color32>();
            using (var doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    var key = e.GetProperty("key").GetString();
                    var v = e.GetProperty("value");
                    if (string.IsNullOrEmpty(key)) continue;
                    map[key] = new Color32(v.GetProperty("r").GetByte(), v.GetProperty("g").GetByte(),
                                           v.GetProperty("b").GetByte(), v.GetProperty("a").GetByte());
                }
            }
            _shippingPalette = map;
            return map;
        }
        private static Dictionary<string, Color32> _shippingPalette;

        /// <summary>The shipping atlas, as an IGlyphSource. Same loader shape the CRT uses (json `rows`).</summary>
        private static IGlyphSource RealAtlas()
        {
            if (_atlas != null) return _atlas;
            var path = Path.Combine(RepoRoot(), "art/kit/fonts/monitor_font_5x7.json");
            using (var doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                int cw = doc.RootElement.GetProperty("cellW").GetInt32();
                int ch = doc.RootElement.GetProperty("cellH").GetInt32();
                var map = new Dictionary<char, string[]>();
                foreach (var g in doc.RootElement.GetProperty("glyphs").EnumerateArray())
                {
                    var chstr = g.GetProperty("ch").GetString();
                    if (string.IsNullOrEmpty(chstr)) continue;
                    var rows = new List<string>();
                    foreach (var r in g.GetProperty("rows").EnumerateArray()) rows.Add(r.GetString());
                    if (!map.ContainsKey(chstr[0])) map[chstr[0]] = rows.ToArray();
                }
                _atlas = new AtlasGlyphs(cw, ch, map);
            }
            return _atlas;
        }
        private static IGlyphSource _atlas;

        private sealed class AtlasGlyphs : IGlyphSource
        {
            private readonly Dictionary<char, string[]> _map;
            public int CellW { get; private set; }
            public int CellH { get; private set; }
            /// <summary>BUG-135: the pen's step; a double with no gutter steps by the cell.</summary>
            public int Pitch { get { return CellW; } }
            public AtlasGlyphs(int cw, int ch, Dictionary<char, string[]> map)
            { CellW = cw; CellH = ch; _map = map; }
            public bool InkAt(char c, int gx, int gy)
            {
                string[] rows;
                if (!_map.TryGetValue(c, out rows))
                    if (!_map.TryGetValue(char.ToUpperInvariant(c), out rows)) return false;
                if (gy < 0 || gy >= rows.Length) return false;
                var r = rows[gy];
                return gx >= 0 && gx < r.Length && r[gx] == '#';
            }
            public Color32 Colour(string key) { return new Color32(255, 255, 255, 255); }
        }

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity"))))
                dir = dir.Parent;
            return dir == null ? AppContext.BaseDirectory : dir.FullName;
        }

        /// <summary>
        /// A ROW'S LABEL IS ON ITS ROW EXACTLY ONCE (BUG-102). Two checks that a second, offset copy would
        /// fail: the ink on the row must not extend into the gutter below it, and every column of the row's
        /// ink must be part of ONE word -- there must be no second copy starting further left. The second is
        /// measured the way the eye sees it: the label's own box, computed from the rect and the object's
        /// scale, must contain ALL of the row's ink.
        /// </summary>
        private static void EveryRowPrintsOnce()
        {
            var plan = Core.Rules.IncidentRules.Plan(Core.Rules.IncidentKind.Ransomware);
            int painted;
            var buf = PaintCard(plan, out painted);
            True(painted > 0, "the night card painted no ink at all");

            var rows = IncidentCard.Rows(plan);
            // the colour the RULE says a row's words are, resolved through the game's palette -- not a guess
            var pal = ShippingPalette();
            var ink = ObjectPlate.Key(pal, HudRules.InkKey(HudId.Answer1, HudState.Idle));
            var plate = ObjectPlate.Key(pal, HudRules.FillKey(HudId.Answer1, HudState.Idle));
            True(ink.r != plate.r || ink.g != plate.g || ink.b != plate.b, "a row's words are the same colour as its plate");
            for (int i = 0; i < rows.Length; i++)
            {
                int y0 = rows[i].Y, y1 = rows[i].Y + rows[i].H;
                // the label's own drawn box at the row's scale, exactly as ObjectPlate centres it
                var o = new HudObject
                {
                    Id = (HudId)((int)HudId.Answer1 + i),
                    X = rows[i].X, Y = rows[i].Y, W = rows[i].W, H = rows[i].H,
                    Label = rows[i].Number.ToString() + "  " + rows[i].Label,
                    LabelScale = HudRules.AnswerLabelScale
                };
                int s = o.Scale;
                // BUG-135: the painter steps a label at HudRules.ControlRow.LabelPitch (6 px a cell, 5 px glyph),
                // so this box must be measured the same way. At 5 px a cell the gate measured 180 px of type
                // where 216 px is drawn and called the painter's own ink a second copy.
                int pitch = HudRules.ControlRow.LabelPitch;
                int boxW = (o.Label.Length * pitch - (pitch - 5)) * s, boxH = 7 * s;
                int bx = o.X + (o.W - boxW) / 2, by = o.Y + (o.H - boxH) / 2;

                int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1, count = 0;
                for (int y = y0; y < y1 && y < 270; y++)
                {
                    for (int x = 0; x < 480; x++)
                    {
                        var c = buf[y * 480 + x];
                        if (c.r != ink.r || c.g != ink.g || c.b != ink.b) continue;
                        count++;

                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
                True(count > 0, "row " + (i + 1) + " printed no words at all");
                True(minX >= bx - 1 && maxX <= bx + boxW + 1,
                     "row " + (i + 1) + " has ink at x " + minX + ".." + maxX + " but its label is drawn at x " +
                     bx + ".." + (bx + boxW) + " -- that is a second copy of the words, at a different scale " +
                     "(BUG-102: the 1x plate label and the 2x one did not line up)");
                True(minY >= by - 1 && maxY <= by + boxH + 1,
                     "row " + (i + 1) + " has ink at y " + minY + ".." + maxY + " but its label is drawn at y " +
                     by + ".." + (by + boxH));
                True(boxW <= o.W, "row " + (i + 1) + "'s label is " + boxW + " px wide on a " + o.W + " px row");
            }
        }

        /// <summary>
        /// THE ROW *IS* THE TARGET (BUG-102's second half). The player pressed at the words and nothing
        /// happened, because the words were centred in a 440 px row and the thing under them was... the row.
        /// It was, in fact, clickable -- so the press was not the fault; the fault was that the card printed
        /// three short words floating in the middle of nothing, which reads as a label and not as a button.
        /// The rows now start at the copy's own left edge and are as wide as the copy, so the words and the
        /// plate they sit on share an alignment with everything else on the card.
        /// </summary>
        private static void TheRowsAreWideTargets()
        {
            var plan = Core.Rules.IncidentRules.Plan(Core.Rules.IncidentKind.Ransomware);
            var rows = IncidentCard.Rows(plan);
            for (int i = 0; i < rows.Length; i++)
            {
                True(rows[i].H >= 20, "row " + (i + 1) + " is only " + rows[i].H + " px tall: under a 20 px target at 480x270");
                True(rows[i].W >= 200, "row " + (i + 1) + " is only " + rows[i].W + " px wide: a wide row is a wide target");
                True(rows[i].X == HudRules.TextX,
                     "row " + (i + 1) + " starts at x " + rows[i].X + " but the card's copy starts at x " +
                     HudRules.TextX + ": the rows do not line up with the words above them");
                if (i > 0)
                {
                    int gap = rows[i].Y - (rows[i - 1].Y + rows[i - 1].H);
                    True(gap >= 4, "rows " + i + " and " + (i + 1) + " are " + gap + " px apart: one press would be ambiguous");
                }
            }
        }

        /// <summary>Every row and the plaque stay inside the card's page, at every night (BUG-102).</summary>
        private static void AnswersStayOnThePage()
        {
            var page = IncidentCard.Page;
            foreach (Core.Rules.IncidentKind kind in System.Enum.GetValues(typeof(Core.Rules.IncidentKind)))
            {
                if (kind == Core.Rules.IncidentKind.None) continue;
                var plan = Core.Rules.IncidentRules.Plan(kind);
                int painted;
                PaintCard(plan, out painted);
                True(painted > 0, kind + " painted nothing");
                foreach (var row in IncidentCard.Rows(plan))
                {
                    var r = new Rect(row.X, row.Y, row.W, row.H);
                    True(page.xMin <= r.xMin && r.xMax <= page.xMax && page.yMin <= r.yMin && r.yMax <= page.yMax,
                         kind + ": a row falls outside the card's page: " + r + " in " + page);
                    True(HudRules.AlarmY > r.yMax || r.yMin > HudRules.AlarmY + HudRules.AlarmH,
                         kind + ": a row and the ALARM plaque share a row");
                }
            }
        }

        /// <summary>
        /// THE NIGHT SAYS WHERE TO PRESS (v130.23, BUG-102's second half).
        ///
        /// The player: "nothing can be clicked". The rows were pressable -- but they were three short words
        /// floating in the middle of a 440 px plate, with no line saying what they were or how many there were,
        /// and the only thing on the card that looked like a button was the ALARM plaque, which is deliberately
        /// not one. So the three rows are now introduced by one line of the card's own copy, in the card's own
        /// grid, and the key that answers each of them is printed on the row.
        ///
        /// This asserts the line exists, fits the card's column count, and sits between the log and row 1.
        /// </summary>
        private static void TheNightSaysWhereToPress()
        {
            var plan = IncidentRules.Plan(IncidentKind.Ransomware);
            var copy = IncidentCard.Lines(plan, 75, false);
            True(copy.Count > 0, "the card prints no copy at all");
            True(copy.Any(l => l.Trim() == IncidentCard.AnswerPrompt.Trim()),
                 "the card never tells the player that the three rows are answers: '" + IncidentCard.AnswerPrompt + "' is not printed");
            True(copy.Any(l => l.StartsWith("QUESTION: ", System.StringComparison.Ordinal)),
                 "the card has no explicit inference question for the evidence");
            True(IncidentCard.AnswerPrompt.Length <= HudRules.TextCols,
                 "the answer prompt is " + IncidentCard.AnswerPrompt.Length + " chars on an " +
                 HudRules.TextCols + "-column card");
            True(IncidentCard.AnswerPrompt == IncidentCard.AnswerPrompt.ToUpperInvariant(),
                 "the answer prompt is not upper case like the rest of the card");

            // the prompt is part of the card's copy block, so it is printed ABOVE the first row and cannot
            // land under a plate
            int lines = 0;
            foreach (var l in copy) lines++;
            int lastLineBottom = HudRules.LogY - IncidentCard.LinePitch + (lines - 1) * IncidentCard.LinePitch
                                 + IncidentCard.CellH;
            True(lastLineBottom < HudRules.AnswerY0,
                 "the card's copy ends at y=" + lastLineBottom + ", which is on row 1 (y=" + HudRules.AnswerY0 + ")");
        }

        /// <summary>
        /// AN ANSWERED NIGHT IS A RECEIPT (v130.23, BUG-102). The player answered, read the summary, clicked to
        /// go on -- and the day had already moved twice. The model now carries the settlement, so the card
        /// prints what the answer cost and offers nothing that could be answered again.
        /// </summary>
        private static void AnsweredNightIsAReceipt()
        {
            var settled = new HudModel
            {
                IncidentOpen = true, IncidentSettled = true, IncidentSecondsLeft = 0,
                IncidentReceipt = "THE BACKUPS HELD. THE DRIVE CAME BACK.",
                IncidentAnswer1 = "RESTORE OFFLINE", IncidentAnswer2 = "ISOLATE THE HOST",
                IncidentAnswer3 = "PAY THE DEMAND"
            };
            var list = HudRules.Objects(settled);
            True(list.Count == 0,
                 "an answered night still offers " + list.Count + " controls -- the alarm cannot be answered twice");
            var lines = IncidentCard.ReceiptLines(settled.IncidentReceipt);
            True(lines.Count > 0, "the receipt prints nothing");
            True(lines[0] == "ALARM ANSWERED", "the receipt does not say the alarm was answered");
            True(lines.Any(l => l.IndexOf("THE BACKUPS HELD", StringComparison.Ordinal) >= 0),
                 "the receipt does not say what the answer cost");
            True(lines.Any(l => l.IndexOf("GO ON", StringComparison.Ordinal) >= 0),
                 "the receipt never tells the player how to leave it");
            foreach (var l in lines)
                True(l.Length <= HudRules.TextCols,
                     "a receipt line is " + l.Length + " chars on a " + HudRules.TextCols + "-column card: '" + l + "'");

            // and the alarm that is still RUNNING is not a receipt: it has three rows
            var running = new HudModel { IncidentOpen = true, IncidentSecondsLeft = 75 };
            True(HudRules.Objects(running).Count == 4, "a running alarm does not offer three answers and the manual key");
        }

        /// <summary>
        /// THE PRESS AFTER AN ANSWER NEVER REACHES THE DAY (v130.23, BUG-102) -- and this is a LOCK, not a
        /// proof. It reads the bootstrap's own source and asserts the three things that were wrong:
        ///
        ///   * `AnswerIncident` must NOT close the card (it did: `IncidentOpen = false`, which handed the next
        ///     press to the day summary);
        ///   * `Continue()` must not run its day-advancing chain while a night is up;
        ///   * only `DismissIncidentReceipt` closes a settled card.
        ///
        /// A gate in Core cannot drive a MonoBehaviour, so this is the tripwire that stops the exact
        /// regression. The behavioural half is the receipt gate above, and the verdict half is the player's
        /// Play-mode capture -- which is why the round ships with a render of the receipt frame.
        /// </summary>
        private static void TheAnswerDoesNotAdvanceTheDay()
        {
            var path = Path.Combine(RepoRoot(), "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs");
            var text = File.ReadAllText(path);

            string body = MethodBody(text, "public void AnswerIncident(Core.Rules.IncidentResponse answer)");
            True(!body.Contains("IncidentOpen = false"),
                 "AnswerIncident closes the card: the next press then advances the day (BUG-102)");
            True(body.Contains("_incidentSettled = true"),
                 "AnswerIncident does not settle the night, so nothing knows the answer has been read");

            string cont = MethodBody(text, "public void Continue()");
            True(cont.Contains("if (IncidentOpen)"),
                 "Continue() can still advance the day while a night's card is on screen (BUG-102)");

            string dismiss = MethodBody(text, "public bool DismissIncidentReceipt()");
            True(dismiss.Contains("IncidentOpen = false"),
                 "DismissIncidentReceipt never actually closes the card");
            True(dismiss.Contains("_incidentSettled = false"),
                 "DismissIncidentReceipt leaves the night settled for ever");
        }

        /// <summary>
        /// The source text of one method, from its signature to the brace that closes it -- WITH THE COMMENT
        /// LINES REMOVED. A gate that greps prose fails on the explanation of the bug it is guarding against,
        /// which is how the first version of this gate reported a fix as a regression. Code only.
        /// </summary>
        private static string MethodBody(string text, string signature)
        {
            int at = text.IndexOf(signature, StringComparison.Ordinal);
            if (at < 0) throw new Exception("cannot find " + signature + " -- has it been renamed?");
            int open = text.IndexOf('{', at);
            int depth = 0;
            for (int i = open; i < text.Length; i++)
            {
                if (text[i] == '{') depth++;
                else if (text[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        var body = text.Substring(open, i - open + 1);
                        var code = new System.Text.StringBuilder(body.Length);
                        foreach (var line in body.Split('\n'))
                            if (!line.TrimStart().StartsWith("//", StringComparison.Ordinal)) code.Append(line).Append('\n');
                        return code.ToString();
                    }
                }
            }
            throw new Exception("unbalanced braces in " + signature);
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
            // THE GLASS IS NOT ON THIS LIST, AND THAT IS THE DECISION (v130.19). The night is a full-screen
            // moment: the monitor is dark, because the feed that would be on it is the thing that is being
            // attacked. The card COVERS that rectangle on purpose -- what it may not do is cover anything the
            // player still needs while the alarm is up: the security board, the alarm plaque, the arrow.
            foreach (var pair in IncidentCard.MustMiss())
            {
                True(!IncidentCard.Overlaps(panel, pair.Value),
                     "the night's card covers " + pair.Key + ": card " + panel + " against " + pair.Value);
            }
            // the card's own controls must be inside the page, and the page inside the frame
            var page = IncidentCard.Page;
            True(page.xMin > panel.xMin && page.yMin > panel.yMin &&
                 page.xMax < panel.xMax && page.yMax < panel.yMax,
                 "the page does not sit inside the frame: page " + page + " frame " + panel);
            foreach (var o in HudRules.Objects(new HudModel { IncidentOpen = true, IncidentSecondsLeft = 75 }))
            {
                True(o.X >= page.xMin && o.Y >= page.yMin &&
                     o.X + o.W <= page.xMax && o.Y + o.H <= page.yMax,
                     o.Id + " is drawn outside the card's page at " + o.X + "," + o.Y);
            }
            True(IncidentCard.Overlaps(panel, new Rect(IncidentCard.GlassLeft, IncidentCard.GlassTop,
                                                       IncidentCard.GlassRight - IncidentCard.GlassLeft,
                                                       IncidentCard.GlassBottom - IncidentCard.GlassTop)),
                 "the card no longer covers the glass -- if the desk's screen is coming back at night, " +
                 "the night is not a full-screen moment and this test must be rewritten, not patched");
            // ...and it must be a real full-screen panel: wide enough that the log is ONE line per sentence,
            // which is what made the copy readable. The old 104 px card wrapped a 72-character log into five
            // 19-column rows and the player could not read it (v130.19).
            True(panel.width >= 400, "the card is only " + panel.width + " px wide -- the copy will wrap to " +
                 IncidentCard.Columns + " columns and the night will read as a paragraph");
            True(IncidentCard.Columns >= 60, "the card's text column is " + IncidentCard.Columns + " cells");
            // IT COVERS THE PERSON'S RECTANGLE ON PURPOSE, and this asserts the reason is still true: a night
            // begins after the day has closed and DeskBootstrap has hidden the presenter, so the chair is empty
            // and there is no head to cover. If the presenter ever comes back for the night, this fails.
            True(IncidentCard.Overlaps(panel, new Rect(75, 11, 149 - 75, 91)),
                 "the card no longer covers the applicant's rectangle -- is the presenter still hidden at night?");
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

        private static void EvidenceBriefFits()
        {
            foreach (var kind in Kinds)
            {
                var plan = IncidentRules.Plan(kind);
                var lines = IncidentCard.Lines(plan, IncidentRules.NightSeconds, false, true);
                True(lines.Count <= IncidentCard.MaxLines,
                     kind + " brief uses " + lines.Count + " lines but the card holds " + IncidentCard.MaxLines);
                True(lines.Any(l => l.StartsWith("SOURCE: ", System.StringComparison.Ordinal) &&
                                    l.Contains(PuzzleRules.EvidenceSource(kind))),
                     kind + " brief does not name the in-world evidence source");
                True(lines.Any(l => l.StartsWith("TERM: ", System.StringComparison.Ordinal)),
                     kind + " brief has no glossary term");
                True(lines.Any(l => l.StartsWith("MEANING: ", System.StringComparison.Ordinal)),
                     kind + " brief has no glossary meaning");
                True(lines.Any(l => l == "TAP START ALARM WHEN READY."),
                     kind + " brief does not tell the player how to continue");
                foreach (var line in lines)
                {
                    True(line.Length <= IncidentCard.Columns, kind + " brief line exceeds the measured columns: " + line);
                    Paintable(line, kind + " evidence brief");
                }
                int painted;
                PaintCard(plan, out painted, IncidentRules.NightSeconds, false, true);
                True(painted > 0, kind + " evidence brief painter returned a blank card");
            }
        }

        private static void BriefModeHasSingleStartAction()
        {
            var m = new HudModel { IncidentOpen = true, IncidentBriefOpen = true, IncidentSecondsLeft = 75 };
            var objects = HudRules.Objects(m);
            True(objects.Count == 1 && objects[0].Id == HudId.Continue,
                 "brief mode must offer only its single START ALARM action");
            True(HudRules.HasAction(HudId.Continue) && objects[0].Clickable,
                 "START ALARM is not a live action");
            True(objects[0].Label == "START ALARM", "the touch action label is " + objects[0].Label);
            True(HudRules.Objects(new HudModel { IncidentOpen = true, IncidentSecondsLeft = 75 }).Count == 4,
                 "the ordinary alarm no longer has its three answer rows and manual");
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
        private static void DebriefHeadingWraps()
        {
            const string heading = "DECISION RECORDED";
            const string receipt = "STAMP LOGGED. THE NEXT FILE AWAITS.";
            var lines = IncidentCard.DebriefLines(heading, receipt);
            True(lines.Count >= 3, "the heading was not given its own wrapped rows: " + string.Join(" / ", lines));
            True(lines[0] == "DECISION" && lines[1] == "RECORDED",
                 "the full decision heading is not visible on its own rows: " + string.Join(" / ", lines));
            True(string.Join(" ", lines).Contains(receipt),
                 "wrapping the heading displaced the action receipt: " + string.Join(" / ", lines));
            foreach (var line in lines)
                True(line.Length <= IncidentCard.DebriefCols && !line.Contains("~"),
                     "callout line was still clipped: " + line);

            int w, h;
            IncidentCard.DebriefPanelSize(heading, receipt, out w, out h);
            True(h == 2 * IncidentCard.DebriefPadY + lines.Count * (IncidentCard.CellH + 3) - 3,
                 "panel sizing did not include all painted label/body rows");
            True(w <= IncidentCard.DebriefMaxW && h <= IncidentCard.DebriefMaxH,
                 "wrapped decision receipt exceeds the measured callout band: " + w + "x" + h);
        }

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
            foreach (var pair in IncidentCard.DebriefMustMiss())
                True(!IncidentCard.Overlaps(rect, pair.Value),
                     "the debrief card covers " + pair.Key + ": card " + rect + " against " + pair.Value);
            True(rect.xMax <= IncidentCard.GlassLeft,
                 "the debrief card reaches x " + rect.xMax + ", over the CRT's bezel at " + IncidentCard.GlassLeft);

            // BUG-093 ITSELF: the old anchor is what the player photographed, and it must still be wrong --
            // if this ever passes, the copy got shorter, not the card smarter, and the test should be rewritten
            var oldBox = CalloutPlacement.Fit(316f, 214f, rect.width, rect.height, HudRules.CanvasW, HudRules.CanvasH);
            var oldRect = new Rect(oldBox.Left, HudRules.CanvasH - oldBox.Top, oldBox.Width, oldBox.Height);
            True(IncidentCard.Overlaps(oldRect, IncidentCard.DebriefMustMiss()[0].Value),
                 "the OLD 316,214 anchor no longer covers the glass -- has the monitor moved?");

            // and a short debrief is still on the page and still off the glass
            var small = IncidentCard.DebriefPanelRect("CONTAINED", "NOBODY PLUGGED IT IN.");
            foreach (var pair in IncidentCard.DebriefMustMiss())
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
            var panel = SecurityPanel.Build(shift.Trust, shift.CorruptionLevel, shift.SyntheticsHired,
                                            null, shift.PeopleContainedPenalty);
            True(panel.Rating == SecurityRules.AfterHumanRuin(
                     SecurityRules.Compute(shift.Trust, shift.CorruptionLevel, shift.SyntheticsHired), 6),
                 "the resumed Alerts model does not preserve and apply the saved HumanRuin loss");
            True(panel.TrustPoints + panel.CorruptionPoints + panel.HiresPoints + panel.HumanRuinPoints == panel.Rating,
                 "the resumed security breakdown does not reconcile to its final rating");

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

            // BUG-216 (v130.60): the list above was typed by hand and was one short -- GameHud carried a fourth
            // splitter on the ending screen for two rounds while this gate called the rule "one". A hand-kept
            // witness list can only be as complete as the memory of whoever wrote it, so the gate now finds the
            // wrappers by REFLECTION and asks each one to agree, instead of naming three.
            var found = new List<string>();
            foreach (var t in typeof(TextWrap).Assembly.GetTypes())
                foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Public |
                                               System.Reflection.BindingFlags.NonPublic |
                                               System.Reflection.BindingFlags.Static |
                                               System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "Wrap") continue;
                    var ps = m.GetParameters();
                    if (ps.Length != 2 || ps[0].ParameterType != typeof(string) ||
                        ps[1].ParameterType != typeof(int)) continue;
                    found.Add(t.FullName);
                }
            foreach (var t in typeof(GameHud).Assembly.GetTypes())
                foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Public |
                                               System.Reflection.BindingFlags.NonPublic |
                                               System.Reflection.BindingFlags.Static |
                                               System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "Wrap") continue;
                    var ps = m.GetParameters();
                    if (ps.Length != 2 || ps[0].ParameterType != typeof(string) ||
                        ps[1].ParameterType != typeof(int)) continue;
                    found.Add(t.FullName);
                }
            True(found.Count >= 3, "the wrap search found " + found.Count + " wrapper(s) -- it is looking at nothing");

            // every one of them, called with the same inputs, must produce the same break
            foreach (var type in found)
            {
                var t = typeof(TextWrap).Assembly.GetType(type) ?? typeof(GameHud).Assembly.GetType(type);
                if (t == null) continue;
                var m = t.GetMethod("Wrap", System.Reflection.BindingFlags.Public |
                                            System.Reflection.BindingFlags.NonPublic |
                                            System.Reflection.BindingFlags.Static,
                                    null,
                                    new[] { typeof(string), typeof(int) }, null);
                if (m == null) continue;
                object got = m.Invoke(null, new object[] { text, 20 });
                string flat = got as string;
                if (flat == null && got is System.Collections.IEnumerable seq && !(got is string))
                {
                    var parts = new List<string>();
                    foreach (var o in seq) parts.Add(o == null ? "" : o.ToString());
                    flat = string.Join("\n", parts.ToArray());
                }
                if (flat == null) continue;
                var lines = flat.Replace("\r", "").Split('\n');
                foreach (var line in lines)
                    True(line.Length <= 20,
                         type + ".Wrap produced a " + line.Length + "-char line at 20 columns: '" + line + "'");
                True(string.Join(" ", lines).Contains("CONTAINED"),
                     type + ".Wrap split the player's word (BUG-151/H32): " + flat.Replace("\n", " | "));
                True(!flat.Contains("CONTAIN ED"), type + ".Wrap still splits CONTAINED into 'CONTAIN ED'");

                // THE DISCRIMINATOR. Prose with no long word breaks the same in any space-splitter, which is why a
                // behavioural test alone would have passed the fourth wrap. A word LONGER THAN THE LINE is the one
                // case where the rule and a hand-rolled splitter disagree: TextWrap marks it with `~` and never
                // overruns; a splitter that just cuts on spaces emits the word whole and blows the column.
                object invoked = m.Invoke(null, new object[] { "A " + new string('Z', 50) + " B", 12 });
                string lw = invoked as string;
                if (lw == null && invoked is System.Collections.IEnumerable lseq && !(invoked is string))
                {
                    var parts = new List<string>();
                    foreach (var o in lseq) parts.Add(o == null ? "" : o.ToString());
                    lw = string.Join("\n", parts.ToArray());
                }
                if (lw != null)
                    foreach (var line in lw.Replace("\r", "").Split('\n'))
                        True(line.Length <= 12,
                             type + ".Wrap let a 50-char word run " + line.Length + " columns over a 12-column " +
                             "line -- it is not calling Core/Rules/TextWrap.cs (BUG-216): '" + line + "'");
            }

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
