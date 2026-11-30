// HR//0D -- the two plates in the corner, pressed the way a player presses them (v130.47, BUG-173).
//
// WHY THIS FILE EXISTS. LETTER and HELP were reported dead FIVE TIMES across five rounds. Every round looked
// for a geometry fault and every round found the geometry correct, because the geometry WAS correct: a probe
// this round drew the real `HudRules.Objects` at his own desk state, converted the plate's centre through the
// router's own functions at his own window shape (881x382, letterboxed), and got the plate back. The rules, the
// conversion and the painter all agreed with each other and disagreed only with the player.
//
// What was wrong was the CLOCK and the SLOP: a press released between 0.30 s and 0.45 s did nothing at all, and
// a press that drifted six pixels was discarded as a drag. This file presses the plates the way a person does --
// through the router's conversion, on a real plate rect, at durations a hand actually produces -- and it would
// have failed on every build from v130.25 to v130.46.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class CornerPlateTests
    {
        /// <summary>The window his own state dump reported (v130.45 dump: 881x382).</summary>
        private const int ScreenW = 881, ScreenH = 382;
        // the canvas's drawn rect on that window, measured from his screenshot: integer scale 1, canvas fills
        // the height, 480 canvas px of it, centred with slack each side.
        private static readonly PixelRect Drawn = new PixelRect(101.2f, 0f, 678.6f, 382f);

        public static IEnumerable<string> RunAll()
        {
            yield return EveryPlateSurvivesAHandThatSettles();
            yield return EveryPlateSurvivesASixPixelWobble();
            yield return TheCornerPlatesAreHitWhereTheyAreDrawn();
        }

        /// <summary>
        /// THE FIVE-ROUND BUG, AS A TEST. For every desk object, at every duration a hand produces between a
        /// deliberate click and a pause, the press must either COMMIT or ARM. It must never be neither: that is
        /// the dead band, and it is what the player was pressing into.
        /// </summary>
        private static string EveryPlateSurvivesAHandThatSettles()
        {
            var objects = DeskState();
            float[] durations = { 0.08f, 0.15f, 0.22f, 0.30f, 0.35f, 0.40f, 0.44f, 0.45f, 0.60f };
            int checkedPresses = 0;
            foreach (var o in objects)
            {
                if (!o.Clickable) continue;
                // the plate's own centre, converted out to the screen and back the way the router does it
                int cx = o.X + o.W / 2, cy = o.Y + o.H / 2;
                var screen = GameInputRouter.CanvasToScreenForTest(cx, cy, ScreenW, ScreenH, Drawn);
                var back = GameInputRouter.ScreenToCanvasTopDown(
                    new UnityEngine.Vector2(screen.x, screen.y), ScreenW, ScreenH, Drawn);
                True(Math.Abs(back.X - cx) < 1.01f && Math.Abs(back.Y - cy) < 1.01f,
                     o.Id + ": the pointer round trip moved the press from (" + cx + "," + cy + ") to (" +
                     back.X.ToString("0.0") + "," + back.Y.ToString("0.0") + ")");

                foreach (float held in durations)
                {
                    bool tap = PointerRules.IsTap(true, held);
                    bool hold = PointerRules.IsLongPress(true, true, held);
                    True(tap || hold,
                         o.Id + ": a " + held.ToString("0.00") + " s press commits nothing and is drawn as nothing" +
                         " -- this is BUG-173, and it is why the corner plates were reported dead five times");
                    checkedPresses++;
                }
            }
            return "PASS  " + checkedPresses + " presses across " + objects.Count + " desk objects: every one " +
                   "either commits or arms, none is dropped (no dead band between 0.30 s and 0.45 s)";
        }

        /// <summary>
        /// The second half of the same report: a hand is not a pixel. A press that wobbles within the slop is
        /// still a press -- and one that crosses the desk is still a drag, because that rule must not be lost
        /// while fixing the first one.
        /// </summary>
        private static string EveryPlateSurvivesASixPixelWobble()
        {
            var objects = DeskState();
            foreach (var o in objects)
            {
                if (!o.Clickable) continue;
                float slop = PointerRules.PressSlopCanvasPx;

                // a wobble inside the slop, in the worst direction: the plate is 12 px tall, the slop is 6
                True(PointerRules.StayedOnTarget(true, true, 0f, slop * 0.9f),
                     o.Id + ": a " + (slop * 0.9f).ToString("0.0") + " px wobble on a " + o.H + " px plate was " +
                     "thrown away as a drag -- a player aiming at the plate is not a drag");
                True(PointerRules.StayedOnTarget(true, true, slop * 0.9f, 0f),
                     o.Id + ": a sideways wobble inside the slop was thrown away");

                // and the rule that must survive: coming up somewhere else IS a drag
                True(!PointerRules.StayedOnTarget(true, true, slop * 3f, slop * 3f),
                     o.Id + ": a drag across the plate still counts as a press");
            }
            return "PASS  a hand that wobbles " + (PointerRules.PressSlopCanvasPx * 0.9f).ToString("0.0") +
                   " px still presses the plate it started on; a real drag never does";
        }

        /// <summary>
        /// The plates are drawn where the rules put them, in the state the player is actually in. This is the
        /// claim every previous round reasoned about and none measured, so it is a test now instead of a hope.
        /// </summary>
        private static string TheCornerPlatesAreHitWhereTheyAreDrawn()
        {
            var objects = DeskState();
            var letter = Find(objects, HudId.Letter);
            var help = Find(objects, HudId.Help);
            True(letter != null && help != null, "the desk does not draw LETTER or HELP at all");
            True(letter.Clickable, "LETTER is drawn DEAD on a fresh applicant -- grey means dead, so it refuses");
            True(help.Clickable, "HELP is drawn DEAD on a fresh applicant");

            var atLetter = HudRules.Hit(objects, letter.X + letter.W / 2, letter.Y + letter.H / 2);
            True(atLetter != null && atLetter.Id == HudId.Letter,
                 "a press on the middle of the LETTER plate does not answer LETTER");
            var atHelp = HudRules.Hit(objects, help.X + help.W / 2, help.Y + help.H / 2);
            True(atHelp != null && atHelp.Id == HudId.Help,
                 "a press on the middle of the HELP plate does not answer HELP");

            // ...and every corner of both plates, because a plate you can only hit in the middle is not a plate
            foreach (var o in new[] { letter, help })
            {
                int[] xs = { o.X + 1, o.X + o.W / 2, o.X + o.W - 2 };
                int[] ys = { o.Y + 1, o.Y + o.H / 2, o.Y + o.H - 2 };
                foreach (int x in xs)
                    foreach (int y in ys)
                    {
                        var hit = HudRules.Hit(objects, x, y);
                        True(hit != null && hit.Id == o.Id,
                             o.Id + " is not answerable at (" + x + "," + y + "), inside its own " + o.W + "x" +
                             o.H + " rect");
                    }
            }
            return "PASS  LETTER " + letter.W + "x" + letter.H + " and HELP " + help.W + "x" + help.H +
                   " answer at every corner of their own rect, not just the middle";
        }

        /// <summary>
        /// The desk state from the player's own screenshot (image-9.png, v130.46): day 1 of 5, applicant 1 of 4,
        /// nothing hired, the letter still unread. A test that invents its own state is a test that cannot
        /// reproduce the report.
        /// </summary>
        private static List<HudObject> DeskState()
        {
            var m = new HudModel
            {
                Day = 1, DayCount = 5, Subject = 1, SubjectCount = 4,
                Name = "IMELDA SALAZAR", Role = "COMPLIANCE OFFICER",
                Trust = 100, Security = 100, Hired = 0, HireLimit = 3,
                LetterAvailable = true, LetterOpen = false
            };
            return HudRules.Objects(m);
        }

        private static HudObject Find(List<HudObject> list, HudId id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return list[i];
            return null;
        }

        private static void True(bool ok, string what) { if (!ok) throw new Exception(what); }
    }
}
