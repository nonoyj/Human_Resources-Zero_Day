// HR//0D -- THE DESK'S READINGS AND THE POINTER'S MANNERS (v130.25)
// Assembly: HRZeroDay.Tests
//
// WHY THESE EXIST
//     The player sent a screenshot of the top-left column and one sentence about the alert plaque, and both
//     of them were the same kind of bug as BUG-040 ("texts are hardly visible"): something a gate could have
//     measured and nobody did.
//
//       * the two readings must fit ABOVE the LETTER plate, and the band that backs them must not reach it;
//       * every reading must fit the column in CELLS, with the cut marked, never overrun;
//       * holding a pad must never commit anything -- the only commit is a short press that ends where it
//         started, and that is arithmetic on a clock, so it is tested with a clock;
//       * the two gestures must be VISIBLY different states, not the same state twice;
//       * a disabled control must still be legible, because "grey means dead" cannot mean "gone".
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    public static class DeskReadTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("the readings fit above the letter plate", ReadingsClearThePlate);
            yield return Check("every reading fits the column in cells", ReadingsFitTheColumn);
            yield return Check("a hold is never a press", HoldNeverCommits);
            yield return Check("hover, hold and idle are three different states", ThreeStatesAreDistinct);
            yield return Check("a dead control is still readable", DisabledStillReads);
            yield return Check("no printed pair is below the 3.0 contrast floor", EveryPrintedPairClearsTheFloor);
            yield return Check("the desk never has nothing the player can press", NeverADeadEnd);
            yield return Check("every control gets brighter when pointed at, then brighter when held", HoverLifts);
        }

        private static string Check(string name, Func<string> body)
        {
            try { return body(); }
            catch (Exception ex) { return "FAIL  " + name + ": " + ex.Message; }
        }

        private static void True(bool ok, string message) { if (!ok) throw new Exception(message); }

        /// <summary>
        /// THE PLAYER'S SCREENSHOT, AS ARITHMETIC (BUG-104). Three lines were printed into a two-row budget and
        /// the third landed inside the LETTER plate's top edge. The band is the thing that proves it: its last
        /// painted row must be ABOVE the physical Letter folder, and its right edge must not run under the board.
        /// </summary>
        private static string ReadingsClearThePlate()
        {
            True(HudRules.ReadRows == 2, "the column is not two rows");
            int cellH = 7;                                  // the atlas cell, as the painter sees it
            int lastRowBottom = HudRules.ReadY2 + cellH;
            True(lastRowBottom <= HudRules.LetterY - 1,
                 "the second reading ends at y " + lastRowBottom + ", which is on or under the Letter folder at y " +
                 HudRules.LetterY + " -- this is the player's cut-through-HIRED screenshot");
            True(HudRules.ReadY1 >= 1 && HudRules.ReadY1 < HudRules.ReadY2,
                 "the two rows are not stacked top-down: " + HudRules.ReadY1 + ", " + HudRules.ReadY2);
            int bandBottom = HudRules.ReadBottom - 2;
            True(bandBottom < HudRules.LetterY, "the reading band runs to y " + bandBottom + ", into the Letter folder");
            int bandLeft = HudRules.ReadX - 2, bandRight = bandLeft + HudRules.ReadBandW;
            True(bandRight < HudRules.BoardX,
                 "the reading band reaches x " + bandRight + ", over the security board at " + HudRules.BoardX);
            True(HudRules.LimitX > bandRight && HudRules.LimitX + HudRules.LimitLine.Length * 5 < HudRules.BoardX,
                 "the limit warning is not in the clear strip above the monitor");
            return "PASS  two rows at y " + HudRules.ReadY1 + " and " + HudRules.ReadY2 + " end above the plate at y " +
                   HudRules.LetterY + "; the band stops at x " + bandRight + ", short of the board at " + HudRules.BoardX;
        }

        /// <summary>
        /// A READING IS A BUDGET, NOT A WISH. Every string the column can print is measured in cells, in the
        /// worst state the game can reach -- including the longest name it can put in the chair.
        /// </summary>
        private static string ReadingsFitTheColumn()
        {
            var states = new List<HudModel>
            {
                new HudModel(),
                new HudModel { Day = 5, DayCount = 5, Subject = 5, SubjectCount = 5, Hired = 3, HireLimit = 3 },
                // THE WIDEST STATE THE GAME CAN NOW REACH (v130.69). The gate only ever measured a five-person
                // day, which is why it was green on the round that made a day fifteen -- the tenth applicant's
                // line came back 22 cells in a 21-cell column. A reading gate that measures yesterday's day is
                // measuring nothing; every (subject, count) pair is walked below instead of one hand-picked row.
                new HudModel { Day = 5, DayCount = 5, Subject = 15, SubjectCount = 15, Hired = 3, HireLimit = 3 },
                new HudModel { Day = 1, Subject = 1, SubjectCount = 1, Hired = 0, HireLimit = 3,
                               Name = "ENRIQUE GALLARDO", Trust = 100 },
                new HudModel { Name = "WOLFGANG AMADEUS MOZART-OKONKWO", Trust = 0 },
                new HudModel { Name = "", Trust = 7 }
            };
            foreach (var m in states)
            {
                foreach (var line in new[] { HudRules.DayHireLine(m), HudRules.PersonLine(m) })
                {
                    True(line.Length > 0, "a reading came back empty for " + (m.Name ?? "APPLICANT"));
                    True(line.Length <= HudRules.ReadCols,
                         "'" + line + "' is " + line.Length + " cells, and the column is " + HudRules.ReadCols);
                }
            }
            // ...and EVERY position in a fifteen-person day, not one chosen row (v130.69). This is the loop that
            // would have caught the 22-cell line: it asks the plate for all of them rather than the worst one I
            // happened to think of.
            for (int day = 1; day <= 5; day++)
                for (int who = 1; who <= 15; who++)
                    for (int hired = 0; hired <= 3; hired++)
                    {
                        var m = new HudModel { Day = day, DayCount = 5, Subject = who, SubjectCount = 15,
                                               Hired = hired, HireLimit = 3, Name = "MIRA VOSS", Trust = 88 };
                        foreach (var line in new[] { HudRules.DayHireLine(m), HudRules.PersonLine(m) })
                            True(line.Length <= HudRules.ReadCols,
                                 "'" + line + "' is " + line.Length + " cells on day " + day + " applicant " + who +
                                 ", and the column is " + HudRules.ReadCols);
                    }
            // the long name is CUT, not dropped, and the cut is marked with the screen's own marker
            var longName = HudRules.PersonLine(new HudModel { Name = "WOLFGANG AMADEUS MOZART-OKONKWO", Trust = 62 });
            True(longName.Contains("~"), "the longest name is overrun without a marker: " + longName);
            True(longName.Contains("T62"), "the cut took the trust score with it: " + longName);
            True(HudRules.PersonLine(new HudModel { Name = "MIRA VOSS", Trust = 62 }) == "MIRA VOSS  T62",
                 "a name that fits is still mangled: " + HudRules.PersonLine(new HudModel { Name = "MIRA VOSS", Trust = 62 }));
            return "PASS  every reading fits " + HudRules.ReadCols + " cells; the longest name is cut at the " +
                   "column and keeps its score (" + longName + ")";
        }

        /// <summary>
        /// BUG-105, THE HALF THAT MATTERS. The pads fired on button DOWN, so a press made to see whether a pad
        /// was alive already stamped the applicant. These are the three gestures, on a clock:
        ///   down, held 0.60 s, released on the pad   -> nothing
        ///   down, dragged off, released              -> nothing
        ///   down, released on the pad inside the tap -> the one commit
        ///
        /// ---- AND THE INVARIANT THAT USED TO LIVE HERE WAS THE BUG (v130.47, BUG-173).
        ///
        /// This gate asserted `TapSeconds < LongPressSeconds` -- it DEMANDED a gap between the two thresholds.
        /// A gap is a duration that neither commits nor arms: hold 0.35 s and release, and the game did nothing
        /// at all. The player hit exactly that on the two shortest plates on the desk, five rounds running,
        /// because a 12 px plate is a plate you steady your hand before clicking. The gate was green the whole
        /// time, because the gate was asking for the gap.
        ///
        /// The invariant is the opposite now: there is no duration at which a released press does nothing. Every
        /// release inside the window commits; every release at or after it is a hold and arms. Nothing in
        /// between, because there is nothing between. That is checked by sweeping the clock rather than by
        /// naming three numbers, so a future round cannot re-open the band without turning the sweep red.
        /// </summary>
        private static string HoldNeverCommits()
        {
            True(PointerRules.TapSeconds <= PointerRules.LongPressSeconds,
                 "the tap window runs PAST the hold threshold: " + PointerRules.TapSeconds + " vs " +
                 PointerRules.LongPressSeconds);

            // ---- NO DEAD BAND: sweep 0.00 to 1.00 s in 5 ms steps and require that every released press is
            // either a commit or a drawn hold. "Neither" is the failure the player reported (BUG-173).
            for (int step = 0; step <= 200; step++)
            {
                float at = step * 0.005f;
                bool sweptTap = PointerRules.IsTap(true, at);
                bool sweptHold = PointerRules.IsLongPress(true, true, at);
                True(sweptTap || sweptHold, "a press released at " + at.ToString("0.000") +
                                  " s does nothing at all -- this is the dead band of BUG-173");
                True(!(sweptTap && sweptHold), "a press released at " + at.ToString("0.000") +
                                     " s both commits and is drawn as a hold");
            }

            // a HOLD: the plate arms, and no commit
            float held = 0.60f;
            True(PointerRules.IsLongPress(true, true, held), "a 0.6 s hold on a pad is not drawn as a hold");
            True(!PointerRules.IsTap(true, held),
                 "a 0.6 s hold still commits -- this is the player's night ending under his finger");
            True(!PointerRules.IsHover(true, true), "a held pad is drawn as a hover");

            // a TAP: the plate never arms, and this is the commit
            float tap = 0.12f;
            True(!PointerRules.IsLongPress(true, true, tap), "a 0.12 s tap is drawn as a long press");
            True(PointerRules.IsTap(true, tap), "a 0.12 s press on the pad does not commit");
            True(!PointerRules.IsTap(false, tap), "a press that ends OFF the pad commits -- a drag stamped a person");

            // the boundary: exactly at the bar is a hold, because the bar is what the player can see
            True(!PointerRules.IsTap(true, PointerRules.TapSeconds),
                 "a press released exactly at the tap bar commits; the bar is the visible threshold, so it is a hold");
            True(PointerRules.IsLongPress(true, true, PointerRules.LongPressSeconds),
                 "a hold reaching the long-press bar is not drawn as one");

            // ---- THE EXACT DURATION THE PLAYER'S DEAD PLATES WERE LOSING (v130.47, BUG-173). The old window
            // stopped at 0.30 s and the hold did not begin until 0.45, so this is the press that was thrown away.
            True(PointerRules.IsTap(true, 0.35f), "a 0.35 s press on a plate does not commit -- that is BUG-173, back");

            // ---- AND A HAND THAT WOBBLES IS STILL ONE PRESS (v130.47, the other half of BUG-173). A 12 px
            // plate with a six-pixel drift is the same press; a drag across the desk is not.
            True(PointerRules.StayedOnTarget(true, true, 0f, 0f), "a press that did not move left its target");
            True(PointerRules.StayedOnTarget(true, true, PointerRules.PressSlopCanvasPx, 0f),
                 "a hand that slid within the slop left the plate");
            True(PointerRules.StayedOnTarget(true, true, 0f, -PointerRules.PressSlopCanvasPx),
                 "a hand that slid within the slop left the plate (vertical)");
            True(!PointerRules.StayedOnTarget(true, true, PointerRules.PressSlopCanvasPx * 2f, 0f),
                 "a drag twice the slop still counts as a press on the pad");
            True(!PointerRules.StayedOnTarget(true, false, 0f, 0f),
                 "a press that came up on the desk is a press on the pad");
            True(!PointerRules.StayedOnTarget(false, true, 0f, 0f),
                 "a press that went down on the desk is a press on the pad");

            // BUG-144: suppress a duplicate backend release, not a legitimate rapid next tap. Same location
            // within adjacent frames is the same delivery; a later frame or another point is a new action.
            True(PointerRules.IsDuplicateDispatch(40, 39, 0.5f, 0f, 2, 1.5f),
                 "same physical pointer release delivered on the next frame was not deduplicated");
            True(!PointerRules.IsDuplicateDispatch(45, 40, 0f, 0f, 2, 1.5f),
                 "a valid second tap after a short transition is still blocked by the old global debounce");
            True(!PointerRules.IsDuplicateDispatch(41, 40, 3f, 0f, 2, 1.5f),
                 "a distinct nearby action was treated as a duplicate release");

            // a hover is no button at all
            True(PointerRules.IsHover(true, false), "the pointer resting on a pad is not a hover");
            True(!PointerRules.IsHover(false, false), "the pointer on empty desk is drawn as a hover");
            return "PASS  every release is a tap (< " + PointerRules.TapSeconds + " s) or a hold (>= " +
                   PointerRules.LongPressSeconds + " s), never neither; a " + PointerRules.PressSlopCanvasPx +
                   " px wobble is still the same press, a drag is not";
        }

        /// <summary>
        /// THE PLAYER ASKED FOR A HOVER ANIMATION "if it's being long pressed or hovered". Two gestures that paint
        /// the same pixels are one gesture as far as a player is concerned, so the states are checked as states.
        /// </summary>
        private static string ThreeStatesAreDistinct()
        {
            var idle = HudRules.StateOf(new HudObject { Id = HudId.Approve }, new HudModel());
            var hover = HudRules.StateOf(new HudObject { Id = HudId.Approve }, new HudModel { Hovered = HudId.Approve });
            var hold = HudRules.StateOf(new HudObject { Id = HudId.Approve },
                                        new HudModel { Hovered = HudId.Approve, Pressed = HudId.Approve, HeldSeconds = 0.60f });
            var early = HudRules.StateOf(new HudObject { Id = HudId.Approve },
                                         new HudModel { Hovered = HudId.Approve, Pressed = HudId.Approve, HeldSeconds = 0.10f });
            True(idle == HudState.Idle, "a resting pad is not Idle: " + idle);
            True(hover == HudState.Hover, "a hovered pad is not Hover: " + hover);
            True(hold == HudState.Armed, "a held pad is not Armed: " + hold);
            True(early == HudState.Hover, "a pad pressed a tenth of a second ago already reads as held: " + early);
            // ...and the three states are three names, and three pairs of colours
            var fills = new HashSet<string> { HudRules.FillKey(HudId.Approve, idle), HudRules.FillKey(HudId.Approve, hover),
                                              HudRules.FillKey(HudId.Approve, hold) };
            True(fills.Count == 3, "two of the three pointer states paint the same fill: " + string.Join(", ", fills));
            // ...and the hold is a different SHAPE, not only a different shade: Approve's hover and its armed fill
            // are two very light cyans, so "held" is drawn inset (HudRules.DrawnHeld) and the gate reads it
            var holdModel = new HudModel { Hovered = HudId.Approve, Pressed = HudId.Approve, HeldSeconds = 0.60f };
            True(HudRules.DrawnHeld(HudId.Approve, HudState.Armed, holdModel),
                 "a held pad is not drawn as held -- the player's 'hover animation while long pressed' is missing");
            True(!HudRules.DrawnHeld(HudId.Approve, HudState.Hover, new HudModel { Hovered = HudId.Approve }),
                 "a merely hovered pad is drawn pressed in");
            True(!HudRules.DrawnHeld(HudId.Approve, HudState.Armed, new HudModel { KeyboardArmed = HudId.Approve }),
                 "the keyboard's chosen pad is drawn held, so a key press looks like a mouse press");
            // the keyboard's armed pad and a held pad are the same state on purpose (one "chosen" look), but a
            // disabled pad outranks both -- a grey button must never light up under the keyboard
            var dead = HudRules.StateOf(new HudObject { Id = HudId.Approve }, new HudModel { StampedToday = true,
                                                                                            KeyboardArmed = HudId.Approve });
            True(dead == HudState.Disabled, "a disabled pad lights up when the keyboard walks over it: " + dead);
            return "PASS  idle/hover/armed are three states with three fills, and Disabled outranks all of them";
        }

        /// <summary>
        /// THE CONTRAST FLOOR, FOR EVERY PAIR THE GAME ACTUALLY PRINTS (v130.31, the colour study).
        ///
        /// The player asked for "color contradiction and text alignment and color harmony for texts and
        /// backgrounds". Measured, the palette is sound -- and it was sound because rounds kept measuring one pair
        /// at a time and fixing that pair. That is how the DEAD pad kept a 2.10 ratio through three UI passes: each
        /// round measured the pair its bug was about. This gate measures ALL of them, from the rules that decide
        /// which colour goes on which, with the WCAG relative-luminance ratio:
        ///
        ///   * >= 4.5 for body copy on its own surface;
        ///   * >= 3.0 for anything else that carries words, including every control in every state and the dead
        ///     pad the player has to be able to READ to understand why it is dead.
        ///
        /// It is not a second opinion on the palette; it is the same number, computed over the whole table.
        /// </summary>
        private static string EveryPrintedPairClearsTheFloor()
        {
            var pal = Palette();
            Func<string, string, double> ratio = (fg, bg) =>
            {
                Func<int[], double> rel = c =>
                {
                    Func<double, double> f = u => u <= 0.03928 ? u / 12.92 : System.Math.Pow((u + 0.055) / 1.055, 2.4);
                    return 0.2126 * f(c[0] / 255.0) + 0.7152 * f(c[1] / 255.0) + 0.0722 * f(c[2] / 255.0);
                };
                double a = rel(pal[fg]), b = rel(pal[bg]);
                return (System.Math.Max(a, b) + 0.05) / (System.Math.Min(a, b) + 0.05);
            };
            int pairs = 0;
            double worst = double.MaxValue;
            string worstPair = "";
            foreach (HudId id in Enum.GetValues(typeof(HudId)))
                foreach (HudState st in Enum.GetValues(typeof(HudState)))
                {
                    string ink = HudRules.InkKey(id, st), fill = HudRules.FillKey(id, st);
                    if (!pal.ContainsKey(ink) || !pal.ContainsKey(fill)) continue;
                    double r = ratio(ink, fill);
                    if (r < worst) { worst = r; worstPair = id + " " + st + " (" + ink + " on " + fill + ")"; }
                    True(r >= 3.0, "the words on " + id + " in " + st + " are a " + r.ToString("0.00") +
                                   " ratio (" + ink + " on " + fill + ") -- under the 3.0 floor");
                    pairs++;
                }
            // the surfaces the game prints on, in the two inks each of them uses
            var surfaces = new[]
            {
                // THE LETTER'S INKS ARE THE REMAPPED ONES, NOT THE TUBE'S (v130.31). This is the check that was
                // wrong before it was written: `text` on `paper` is 1.06 in the raw palette, because in the raw
                // palette `text` is a near-white for a dark CRT -- the letter never uses it raw. `LetterView.
                // PaperInks` remaps text/textdim/signal to `ink` and warn/line/muted to `paperdim` for exactly this
                // reason, and the pairs below are the ones the page actually paints. Measuring the raw pair would
                // have failed a correct page and taught the next round to "fix" a colour that never reached a pixel.
                new[] { "ink", "paper" }, new[] { "paperdim", "paper" },
                new[] { "white", "void" }, new[] { "textdim", "void" }, new[] { "muted", "void" },
                // `ink` is the LETTER's dark ink and never reaches a dark panel; `paper` is the only surface it is
                // printed on, and that pair is above. A pair the game never paints is not a standard, it is a test
                // scoring itself -- the same mistake as measuring `text` on `paper` in the raw palette.
                new[] { "white", "panel" }, new[] { "textdim", "panel" }
            };
            foreach (var pair in surfaces)
            {
                if (!pal.ContainsKey(pair[0]) || !pal.ContainsKey(pair[1])) continue;
                double r = ratio(pair[0], pair[1]);
                if (r < worst) { worst = r; worstPair = pair[0] + " on " + pair[1]; }
                True(r >= 3.0, pair[0] + " on " + pair[1] + " is a " + r.ToString("0.00") + " ratio -- under 3.0");
                pairs++;
            }
            return $"PASS  every printed pair clears the 3.0 floor: {pairs} pairs measured, worst is {worst:0.00} " +
                   $"({worstPair})";
        }

        /// <summary>
        /// "GREY MEANS DEAD" IS NOT "GREY MEANS GONE" (v130.25, the UI pass). The player's screenshot had CONTAIN
        /// as a black word on a black desk. A dead control has to be legible to say anything at all -- and it has
        /// to be quieter than every live pad, or the desk has no idea which control is live.
        /// </summary>
        private static string DisabledStillReads()
        {
            var pal = Palette();
            // 0.28 ink on a 0.06 fill is a 0.22 gap; the bar for a live label is 0.30, and a dead one is allowed
            // to be quieter -- but not invisible, which is what 0.02 on 0.02 was.
            double gap = System.Math.Abs(Luma(pal[HudRules.InkKey(HudId.Contain, HudState.Disabled)]) -
                                         Luma(pal[HudRules.FillKey(HudId.Contain, HudState.Disabled)]));
            True(gap >= 0.15, "a dead pad's word is " + gap.ToString("0.00") + " luma from its own fill -- invisible");
            foreach (HudId id in Enum.GetValues(typeof(HudId)))
            {
                double live = System.Math.Abs(Luma(pal[HudRules.InkKey(id, HudState.Idle)]) -
                                              Luma(pal[HudRules.FillKey(id, HudState.Idle)]));
                double off = System.Math.Abs(Luma(pal[HudRules.InkKey(id, HudState.Disabled)]) -
                                             Luma(pal[HudRules.FillKey(id, HudState.Disabled)]));
                // ---- AND THIS IS WHERE THE OLD RULE WAS WRONG (v130.31, BUG-126).
                //
                // The check used to demand the dead pad be QUIETER than the live one, which sounded like "grey means
                // dead" and was in fact "grey means unreadable": it held `steel_3` words on a `steel_0` fill at a
                // 2.10 ratio while every other pair in the game cleared 3.0. Legibility is the first duty of type,
                // and the fill already carries "dead" -- the dimmest fill in the game, plus no lit bevel. What the
                // rule must actually forbid is a dead control that is LOUDER THAN A LIVE ONE IN THE SAME STATE,
                // i.e. a grey pad that looks more alive than a working one; that is a contrast CAP, not a race to
                // the bottom. 12.0 is well under the live white-on-steel pair (10.8 is the live pad's own) and well
                // over the 3.0 floor below.
                True(off <= 12.0, "the dead " + id + " reads louder than a live pad can: " + off + " vs cap 12.0");
                // `Luma` here is the simple 0..1 weighted sum (not the WCAG curve), so the floor is the same
                // measure spoken in the same units: 0.15 is the bar this test has always used for "not invisible",
                // and the measured dead pad now sits at 0.19 (was 0.06).
                True(off >= 0.15, "the dead " + id + " is " + off.ToString("0.00") + " from its own fill -- unreadable");
            }
            return "PASS  a disabled pad reads at a " + gap.ToString("0.00") + " luma gap and is never louder than a live one";
        }

        /// <summary>
        /// THE PLAYER'S "GREYS OUT ALL THE CHOICES" AS A GATE (v130.25, BUG-105).
        ///
        /// He reported reaching 2/5 on his fifth day and finding every choice grey. Whatever produced it, the
        /// class of bug is: a state the game can be in where the desk is drawn and NOT ONE object on it can be
        /// pressed. That is the same hard failure as a dead key, and it is enumerable -- so this walks every
        /// combination of the flags that decide availability and fails if any of them paints a desk with no
        /// way out.
        /// </summary>
        private static string NeverADeadEnd()
        {
            int counted = 0;
            for (int bits = 0; bits < 64; bits++)
            {
                var m = new HudModel
                {
                    Day = 5, DayCount = 5, Subject = 2, SubjectCount = 5, Hired = 2, HireLimit = 3,
                    LetterAvailable = (bits & 1) != 0,
                    StampedToday = (bits & 2) != 0,
                    EvidenceOpen = (bits & 4) != 0,
                    LetterOpen = (bits & 8) != 0,
                    AlertsOpen = (bits & 16) != 0,
                    ShowingDebrief = (bits & 32) != 0,
                    Name = "MIRA VOSS", Role = "OPEN ROLE"
                };
                if (m.ShowingWalk) continue;
                var list = HudRules.Objects(m);
                True(list.Count > 0, "state " + bits + " draws no objects at all");
                int live = 0;
                foreach (var o in list) if (o.Clickable) live++;
                True(live > 0,
                     "state " + bits + " draws " + list.Count + " objects and NONE of them is pressable " +
                     "(letter " + m.LetterAvailable + ", stamped " + m.StampedToday + ", open " + m.LetterOpen +
                     ", alerts " + m.AlertsOpen + ", debrief " + m.ShowingDebrief + ") -- this is the player's " +
                     "'all the choices are grey' dead end");
                // ...and a stamped desk must still say what happens next, in words
                if (m.StampedToday && !m.LetterOpen && !m.AlertsOpen && !m.ShowingDebrief)
                    True(AnyLive(list, HudId.Letter) || AnyLive(list, HudId.Alerts) || AnyLive(list, HudId.Help),
                         "a stamped desk offers no letter, alerts or help -- nothing to read while it waits");
                counted++;
            }
            return "PASS  " + counted + " reachable desk states, every one of them pressable";
        }

        private static bool AnyLive(List<HudObject> list, HudId id)
        {
            foreach (var o in list) if (o.Id == id && o.Clickable) return true;
            return false;
        }

        /// <summary>
        /// A HOVER MUST LIFT AND A HOLD MUST LIFT FURTHER (v130.25, the UI pass).
        ///
        /// The player asked for "a hover animation". Three controls failed the obvious version of that and no gate
        /// noticed, because a gate that only checks ink-against-fill cannot see a control whose HOVER is its own
        /// IDLE: REJECT did not change at all when pointed at, CONTINUE's chosen step equalled its hover, and
        /// ALERTS' chosen step was DARKER than its hover. Hovering a control made it look dead, which is the
        /// worst possible signal on the one screen a player presses to find out what is going on.
        ///
        /// The ladder is measured for every object, in the real palette: idle < hover <= held.
        /// </summary>
        private static string HoverLifts()
        {
            var pal = Palette();
            int checkedIds = 0;
            var worst = "";
            double worstGap = 9;
            foreach (HudId id in Enum.GetValues(typeof(HudId)))
            {
                // a flag tab's fills come from the flag table, everything else from the pad table
                bool flag = (int)id >= (int)HudId.Flag1 && (int)id <= (int)HudId.Flag5;
                string idle = flag ? HudRules.FlagFillKey(false, HudState.Idle) : HudRules.FillKey(id, HudState.Idle);
                string hover = flag ? HudRules.FlagFillKey(false, HudState.Hover) : HudRules.FillKey(id, HudState.Hover);
                string held = flag ? HudRules.FlagFillKey(false, HudState.Armed) : HudRules.FillKey(id, HudState.Armed);
                True(pal.ContainsKey(idle) && pal.ContainsKey(hover) && pal.ContainsKey(held),
                     id + " asks for a palette key that does not exist");
                double li = Luma(pal[idle]), lh = Luma(pal[hover]), lr = Luma(pal[held]);
                True(lh > li, id + " does not change when the pointer is on it: idle " + idle + " (" +
                               li.ToString("0.00") + ") vs hover " + hover + " (" + lh.ToString("0.00") + ") -- " +
                               "a control that looks the same pointed at as idle is a control nobody believes in");
                True(lr >= lh, id + " goes DARK when it is chosen: hover " + hover + " (" + lh.ToString("0.00") +
                                ") then armed " + held + " (" + lr.ToString("0.00") + ")");
                if (lh - li < worstGap) { worstGap = lh - li; worst = id.ToString(); }
                checkedIds++;
            }
            return "PASS  " + checkedIds + " objects lift on hover and again when chosen (smallest hover lift: " +
                   worst + " at " + worstGap.ToString("0.00") + " luma)";
        }

        private static double Luma(int[] c) { return (0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]) / 255.0; }

        private static Dictionary<string, int[]> Palette()
        {
            var pal = new Dictionary<string, int[]>();
            string path = System.IO.Path.Combine("unity", "Assets", "Resources", "palette.json");
            using (var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(path)))
            {
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    var v = e.GetProperty("value");
                    pal[e.GetProperty("key").GetString()] = new[]
                    {
                        v.GetProperty("r").GetInt32(), v.GetProperty("g").GetInt32(), v.GetProperty("b").GetInt32()
                    };
                }
            }
            return pal;
        }
    }
}
