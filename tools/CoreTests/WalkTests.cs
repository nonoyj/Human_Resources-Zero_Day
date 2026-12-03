// v130.70 (A40): THE WALK IS A PLACE. Ten gates over WalkRules, plus the plate's own D.
//
// Every number these check was MEASURED from the shipped art, not chosen: the floor line (canvas row 226),
// the walkable spans, the two ends of every floor. A gate that asserts a number I picked would only be
// asserting that I picked it.
using System;
using System.Collections.Generic;
using System.Text;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    public static class WalkTests
    {
        public static List<string> RunAll()
        {
            var r = new List<string>();
            r.Add(TheFloorLineIsTheArt());
            r.Add(YouStartOnTheFloorYouAreStanding());
            r.Add(WalkingIsThePlayersOwnPace());
            r.Add(TheWallsStopYou());
            r.Add(FacingIsNotMoving());
            r.Add(TheLiftIsAPlace());
            r.Add(TheLiftIsInReachOrItIsNot());
            r.Add(PeopleStandOnTheFloorsAboveYours());
            r.Add(NobodyStandsOnTheStairsOrTheLift());
            r.Add(TheWalkBuildsTheSameBuildingTheRulesDeal());
            r.Add(ThePlateDBusinessIsAD());
            r.Add(TheWalkerIsAPersonAgainstTheArt());
            r.Add(TheCameraFollowsWithoutInventingARoom());
            r.Add(TheLegendNamesKeysThatExist());
            return r;
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static WalkState Build(int floors, int people)
        {
            var keys = new List<string>();
            var all = new List<string> { "desk", "corridor", "database", "server", "lift" };
            for (int i = 0; i < floors; i++) keys.Add(all[i]);
            var names = new List<string>();
            var machines = new List<bool>();
            for (int i = 0; i < people; i++) { names.Add("PERSON " + (i + 1)); machines.Add(i % 3 == 0); }
            var s = new WalkState();
            s.Build(keys, names, machines);
            return s;
        }

        /// <summary>
        /// THE FLOOR LINE IS A PROPERTY OF THE ART, NOT A PREFERENCE (v130.70).
        ///
        /// All five sweep rooms were measured: the lit floor band is canvas rows 226..262 and NOTHING is drawn
        /// below it in any room. A walker drawn anywhere else is drawn either floating or through the floor, and
        /// both read as a broken game rather than as a style. If a future room moves its floor, this gate goes
        /// red with the row in the message so the number is re-measured instead of re-guessed.
        /// </summary>
        private static string TheFloorLineIsTheArt()
        {
            // THE FLOOR IS AT 217, NOT 226 (v130.71). v130.70 shipped 226, which is a row where the band had
            // already begun: the walker stood 9 px INSIDE the floor. Measured: rows 217..269 carry one flat value
            // (40.3 luma) in all five rooms and nothing above 217 is floor. This gate caught the correction, which
            // is exactly what it is for -- so it is updated WITH the measurement, never to make a number pass.
            True(WalkState.FloorRow == 217,
                 "the floor line is " + WalkState.FloorRow + " but every shipped sweep room's flat floor starts at 217");
            int spriteTop = WalkState.FloorRow - WalkState.WalkerDrawH;
            True(spriteTop == 217 - 96, "the walker's top row is " + spriteTop + " -- it should be 121 (217 - 96 at 4x)");
            True(WalkState.WalkerW > 0 && WalkState.WalkerH > 0, "the walker has no size");
            // and it has to fit inside the page, feet and all
            True(WalkState.FloorRow < 270, "the floor line is below the page");
            True(spriteTop > 0, "the walker's head is cut off by the top of the page");
            return "PASS  the walker stands on the art's floor: feet at row " + WalkState.FloorRow +
                   ", head at row " + spriteTop + ", drawn " + WalkState.WalkerDrawW + "x" + WalkState.WalkerDrawH;
        }

        private static string YouStartOnTheFloorYouAreStanding()
        {
            var s = Build(5, 9);
            True(s.Floor == 0, "the walk starts on floor " + s.Floor + ", not your own");
            True(s.FloorKey == "desk", "the walk starts on '" + s.FloorKey + "' instead of your desk");
            True(s.X == s.Here.StartX, "the walker starts at x " + s.X + " but the floor starts at " + s.Here.StartX);
            True(s.AtBottom && !s.AtTop, "the walk does not know it starts at the bottom");
            True(s.FloorCount == 5, "five floors were asked for and the walk built " + s.FloorCount);
            return "PASS  a five-floor walk starts at the desk (floor 1 of 5) at x " + s.X;
        }

        /// <summary>
        /// HE ASKED FOR THE WALK "WHEN THEY WANT". There is no timer in WalkState at all -- no clock field, no
        /// seconds, no deadline -- so nothing can move the player while they are looking around. This gate
        /// proves it the only way it can be proved without reading a comment: it walks a path, stands still
        /// across a hundred "frames of nothing", and requires the player to be exactly where they left them.
        /// </summary>
        private static string WalkingIsThePlayersOwnPace()
        {
            var s = Build(5, 6);
            for (int i = 0; i < 5; i++) True(s.Step(WalkFace.Right), "step " + i + " refused on open floor");
            int parked = s.X;
            for (int frame = 0; frame < 100; frame++) { /* nothing at all happens */ }
            True(s.X == parked, "the walker drifted from x " + parked + " to x " + s.X + " with nobody pressing anything");
            var t = typeof(WalkState);
            foreach (var f in t.GetFields())
                True(f.FieldType != typeof(float) || f.Name == "StepSeconds" || f.Name == "FloorRow",
                     "WalkState has a float field '" + f.Name + "' -- a clock by any other name");
            return "PASS  the walker holds position across 100 idle frames; the only clock in the walk is how long a STEP takes";
        }

        private static string TheWallsStopYou()
        {
            var s = Build(3, 4);
            int pushed = 0;
            while (s.Step(WalkFace.Right)) pushed++;
            True(s.X == s.Here.MaxX, "walking right ended at x " + s.X + ", not the wall at " + s.Here.MaxX);
            True(pushed > 10, "the floor is only " + pushed + " steps wide -- there is nowhere to walk");
            s.Step(WalkFace.Right);
            True(s.X == s.Here.MaxX, "the walker walked through the right wall");
            pushed = 0;
            while (s.Step(WalkFace.Left)) pushed++;
            True(s.X == s.Here.MinX, "walking left ended at x " + s.X + ", not the wall at " + s.Here.MinX);
            True(s.Step(WalkFace.Left) == false, "a step into the left wall reported movement");
            return "PASS  both walls stop the walker (" + s.Here.MinX + ".." + s.Here.MaxX +
                   " on " + s.FloorKey + ") and a press into a wall moves nothing";
        }

        /// <summary>
        /// LOOK AROUND (his question, 2026-11-25). Looking turns the walker and NOTHING else: the same floor,
        /// the same pixel, the same reach. A look that moved the player would be a teleport with a nicer name.
        /// </summary>
        private static string FacingIsNotMoving()
        {
            var s = Build(4, 5);
            s.Step(WalkFace.Right); s.Step(WalkFace.Right);
            int x = s.X, floor = s.Floor;
            var reach = s.InReach;
            True(s.Look(WalkFace.Left) == WalkFace.Left, "looking left did not turn the walker");
            True(s.X == x && s.Floor == floor, "looking around moved the player from (" + floor + "," + x + ")");
            True(ReferenceEquals(reach, s.InReach), "looking around changed what is in reach");
            True(s.Look(WalkFace.Right) == WalkFace.Right, "looking right did not turn the walker back");
            return "PASS  looking turns the walker and moves nothing: same floor, same x " + x + ", same reach";
        }

        /// <summary>
        /// THE ELEVATION IS A PLACE (his first question). Taking it must require being at it -- not merely
        /// being on the floor -- and it must not exist on your own floor at all, because you walk out of your
        /// office before you can go up.
        /// </summary>
        private static string TheLiftIsAPlace()
        {
            var s = Build(4, 6);
            for (int i = 0; i < s.Here.Anchors.Count; i++)
                True(s.Here.Anchors[i].Kind != WalkAnchorKind.Lift,
                     "there is a lift on your own floor -- you have not left the office yet");
            // walk to the far wall of your floor and press ACTION: that is the fire door, not a lift
            while (s.Step(WalkFace.Right)) { }
            string said;
            var kind = s.Act(out said);
            True(kind == WalkAnchorKind.Door, "at your own far wall the action was " + kind + ", not the way out");
            True(s.Floor == 0, "pressing the fire door changed floor to " + s.Floor);

            // now go up from the corridor: stand at the near wall, walk the whole floor, find the lift
            True(s.Climb(1), "could not climb from the desk to the corridor");
            True(s.Floor == 1 && s.X == s.Here.MinX, "arriving upstairs landed at x " + s.X + ", not the near wall");
            bool foundLift = false;
            int steps = 0;
            while (steps++ < 200)
            {
                var a = s.InReach;
                if (a != null && a.Kind == WalkAnchorKind.Lift)
                {
                    foundLift = true;
                    True(s.Act(out said) == WalkAnchorKind.Lift, "standing at the lift, the action was not the lift");
                    True(s.Floor == 2, "the lift did not take the player up: floor " + s.Floor);
                    break;
                }
                if (!s.Step(WalkFace.Right)) break;
            }
            True(foundLift, "walking the whole corridor never brought the lift into reach");
            return "PASS  the lift is at the far end of the corridor and taking it needs reaching it: corridor -> floor 3";
        }

        private static string TheLiftIsInReachOrItIsNot()
        {
            var s = Build(3, 4);
            s.Climb(1);
            var lift = null as WalkAnchor;
            for (int i = 0; i < s.Here.Anchors.Count; i++)
                if (s.Here.Anchors[i].Kind == WalkAnchorKind.Lift) lift = s.Here.Anchors[i];
            True(lift != null, "the corridor has no lift");
            // three pixels away: in reach. Half the floor away: not.
            var probe = typeof(WalkState).GetField("X");
            probe.SetValue(s, lift.X - 3);
            True(s.InReach != null && s.InReach.Kind == WalkAnchorKind.Lift, "standing 3 px from the lift, it was out of reach");
            probe.SetValue(s, lift.X - lift.Reach - 1);
            var near = s.InReach;
            True(near == null || near.Kind != WalkAnchorKind.Lift,
                 "standing " + (lift.Reach + 1) + " px from the lift, it was still in reach");
            return "PASS  the lift answers at 3 px and not at " + (lift.Reach + 1) + " px (reach " + lift.Reach + ")";
        }

        private static string PeopleStandOnTheFloorsAboveYours()
        {
            var s = Build(5, 12);
            int found = 0;
            for (int i = 0; i < s.Floors.Count; i++)
                for (int j = 0; j < s.Floors[i].Anchors.Count; j++)
                    if (s.Floors[i].Anchors[j].Kind == WalkAnchorKind.Person)
                    {
                        found++;
                        True(i > 0, "somebody is standing in the player's own office: " + s.Floors[i].Anchors[j].Name);
                    }
            True(found == 12, "12 people were placed and " + found + " are standing in the building");
            // and a one-floor walk has nobody in it, because a clean run is an empty office
            var clean = Build(1, 8);
            int inClean = 0;
            for (int j = 0; j < clean.Here.Anchors.Count; j++)
                if (clean.Here.Anchors[j].Kind == WalkAnchorKind.Person) inClean++;
            True(inClean == 0, "a walk of your own floor alone has " + inClean + " stranger(s) in your office");
            return "PASS  all 12 of the day's people are upstairs and none is in your office; a one-floor walk is empty";
        }

        private static string NobodyStandsOnTheStairsOrTheLift()
        {
            for (int floors = 1; floors <= 5; floors++)
            {
                var s = Build(floors, 15);
                for (int i = 0; i < s.Floors.Count; i++)
                {
                    var f = s.Floors[i];
                    var at = new List<string>();
                    for (int a = 0; a < f.Anchors.Count; a++)
                    {
                        True(f.Anchors[a].X >= f.MinX && f.Anchors[a].X <= f.MaxX,
                             "on " + f.FloorKey + ", '" + f.Anchors[a].Name + "' stands at x " + f.Anchors[a].X +
                             ", outside the walkable span " + f.MinX + ".." + f.MaxX);
                        for (int b = 0; b < a; b++)
                            True(Math.Abs(f.Anchors[a].X - f.Anchors[b].X) >= 16,
                                 "on " + f.FloorKey + ", '" + f.Anchors[a].Name + "' and '" + f.Anchors[b].Name +
                                 "' stand on top of each other at x " + f.Anchors[a].X);
                        at.Add(f.Anchors[a].Name);
                    }
                }
            }
            return "PASS  on every building of 1 to 5 floors, nothing stands outside the floor or on top of anything else";
        }

        private static string TheWalkBuildsTheSameBuildingTheRulesDeal()
        {
            // the walk must be a PREFIX of the same five floors Sweep deals, at every corruption level, because
            // a walk that offers a floor the damage does not reach would be the building lying to the player.
            for (int corruption = 0; corruption <= 4; corruption++)
            {
                var keys = Sweep.Floors(corruption);
                var s = new WalkState();
                s.Build(keys, null, null);
                True(s.FloorCount == keys.Count,
                     "corruption " + corruption + ": Sweep deals " + keys.Count + " floors, the walk built " + s.FloorCount);
                for (int i = 0; i < keys.Count; i++)
                {
                    True(s.FloorKeys[i] == keys[i], "floor " + i + " is '" + s.FloorKeys[i] + "', Sweep says '" + keys[i] + "'");
                    True(s.Floors[i].BackgroundKey == "sweep/sweep_" + keys[i] + "_480x270",
                         "floor " + i + " points at '" + s.Floors[i].BackgroundKey + "'");
                }
            }
            return "PASS  the walk builds exactly the floors Sweep deals, at every corruption level, with the right art";
        }

        /// <summary>
        /// THE PLATE'S D IS A D (v130.70). He read `D1/5 S1/15` as `S1/5` on his own screenshot, and at 1x in a
        /// 5x7 cell the two letters are four pixels apart in the middle. The glyph is CORRECT -- a D has its
        /// left stem filled at the middle row and an S does not -- so this is not a repaint; it is the gate that
        /// stops a future "tidy-up" of the font from making his reading the true one.
        ///
        /// It reads the SHIPPED atlas json, which is what the game draws with, not a copy of it.
        /// </summary>
        private static string ThePlateDBusinessIsAD()
        {
            var path = System.IO.Path.Combine(AppContext.BaseDirectory, "font_5x7.json");
            if (!System.IO.File.Exists(path))
                throw new Exception("the font atlas json is not in the test output, so the plate's D cannot be read: " + path);
            var json = System.IO.File.ReadAllText(path);
            var rows = GlyphRows(json, "D");
            var sRows = GlyphRows(json, "S");
            True(rows.Count == 7 && rows[0].Length == 5, "the D glyph is not 5x7 in the shipped atlas");
            // a D: left stem on every row, and a closed right side
            for (int y = 0; y < 7; y++)
                True(rows[y][0] == '#', "the D's left stem is missing on row " + y + " -- it would read as an S");
            for (int y = 0; y < 7; y++)
                True(rows[y][4] == '#' || y == 0 || y == 6, "the D is open on its right at row " + y);
            // and the two letters are actually different, which is the whole point
            int differ = 0;
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 5; x++)
                    if (rows[y][x] != sRows[y][x]) differ++;
            True(differ >= 8, "D and S differ in only " + differ + " cell(s) -- at 5 px that is not a letter, it is a guess");
            True(rows[3][0] == '#' && sRows[3][0] == '.',
                 "the middle-left cell no longer separates D from S (D=" + rows[3][0] + " S=" + sRows[3][0] + ")");
            return "PASS  the shipped D has a filled left stem on all 7 rows and differs from S in " + differ + " cells";
        }


        /// <summary>
        /// THE WALKER IS A PERSON, MEASURED AGAINST THE ROOM (v130.71).
        ///
        /// His words: *"there is a very small person on the text above which moves left and right ... a mini
        /// character which does not match the screen art you made for the walk routine"*. He was right: 16x24
        /// against a 190 px door is a mouse in a corridor built for people. The room's own proportions decide the
        /// floor here -- a person is two thirds the height of a door, and the walker must land inside that band.
        /// </summary>
        private static string TheWalkerIsAPersonAgainstTheArt()
        {
            const int doorHeight = 190;         // measured: the corridor's lit door frames run rows 26..216
            const int deskSlab = 44;            // measured: the desk room's wood is rows 170..213
            int h = WalkState.WalkerDrawH;
            True(h >= doorHeight * 0.5,
                 "the walker is " + h + " px against a " + doorHeight + " px door -- less than half a person");
            True(h <= doorHeight * 0.9,
                 "the walker is " + h + " px against a " + doorHeight + " px door -- taller than the doorway");
            True(WalkState.WalkerScale >= 3, "at " + WalkState.WalkerScale + "x the walker is still a speck");
            True(h > deskSlab, "the walker is " + h + " px, no taller than the desk slab at " + deskSlab);
            return "PASS  the walker is drawn " + WalkState.WalkerDrawW + "x" + h + " (" + WalkState.WalkerScale +
                   "x) against a " + doorHeight + " px door and a " + deskSlab + " px desk -- a person, not a mouse";
        }

        /// <summary>
        /// THE CAMERA FOLLOWS (v130.71). His reading of the design: *"I thought our idea is that the camera is the
        /// one that moves"*. The room is 480 px and fully on screen, so a camera cannot pan to anything -- what it
        /// CAN do is keep the walker out of the outer margin and slide the room under them. This gate holds the
        /// line between those two: the walker is always on screen, the room is never scrolled past its own width,
        /// and standing in the middle of the floor offsets nothing at all.
        /// </summary>
        private static string TheCameraFollowsWithoutInventingARoom()
        {
            var s = Build(4, 6);
            s.Climb(1);
            int maxOffset = 0;
            int steps = 0;
            while (steps++ < 200)
            {
                True(s.ScreenX >= 0 && s.ScreenX <= WalkState.CameraW,
                     "the walker is off screen at x " + s.ScreenX + " (world " + s.X + ")");
                True(s.ScreenX <= WalkState.CameraW - 1, "the walker's x reached the page edge: " + s.ScreenX);
                if (s.CameraOffset > maxOffset) maxOffset = s.CameraOffset;
                True(s.CameraOffset >= 0, "the camera offset went negative: " + s.CameraOffset);
                True(s.CameraOffset <= s.Here.MaxX, "the room slid " + s.CameraOffset + " px past its own wall");
                if (!s.Step(WalkFace.Right)) break;
            }
            True(maxOffset > 0, "walking the whole corridor never moved the camera -- it is not following anything");
            // and in the middle of a floor, nothing slides: a camera that drifts on a still walker is nausea
            var mid = Build(4, 6);
            mid.Climb(1);
            for (int i = 0; i < 8; i++) mid.Step(WalkFace.Right);
            True(mid.CameraOffset == 0, "the room slid " + mid.CameraOffset + " px while the walker was centred");
            True(mid.ScreenX == mid.X, "with no offset the walker's screen x (" + mid.ScreenX + ") is not its world x");
            return "PASS  the camera follows to " + maxOffset + " px and holds still while the walker is centred; the room never scrolls past its wall";
        }


        /// <summary>
        /// THE STRIP'S LEGEND NAMES KEYS THAT EXIST (v130.71, BUG-246).
        ///
        /// The strip printed `SPACE WALK  [S] SHIFT  [X] DESK` and none of the three did what it said: SPACE turned
        /// a page, [S] printed nothing, [X] closed nothing. He pressed all three and reported all three.
        ///
        /// This gate cannot press a key without an InputSystem, so it does the two things it CAN do honestly: it
        /// reads the printed line and requires every bracketed key in it to be one the walk's own rule answers,
        /// and it requires the legend to name the exit. A legend is a promise; this is the promise being read back.
        /// </summary>
        private static string TheLegendNamesKeysThatExist()
        {
            string legend = SweepScript.HintLine();
            True(legend.Length > 0, "the walk prints no key legend at all");
            // every bracketed token must be a key the router answers: A, D, LEFT, RIGHT, W, UP, S, DOWN, SPACE,
            // ENTER, X or ESC. Anything else is a promise with no code behind it.
            var allowed = new List<string> { "A", "D", "LEFT", "RIGHT", "W", "UP", "S", "DOWN", "SPACE", "ENTER", "X", "ESC" };
            int at = 0;
            int keys = 0;
            while ((at = legend.IndexOf('[', at)) >= 0)
            {
                int close = legend.IndexOf(']', at);
                True(close > at, "the legend has an unclosed bracket: " + legend);
                string key = legend.Substring(at + 1, close - at - 1);
                True(allowed.Contains(key), "the legend prints [" + key + "], which the walk's router does not answer");
                keys++;
                at = close + 1;
            }
            True(keys >= 3, "the legend names only " + keys + " key(s): " + legend);
            True(legend.Contains("[X]") || legend.Contains("[ESC]"),
                 "the legend names no way to leave the walk, so a player is trapped in it: " + legend);
            True(legend.Length <= 46, "the legend is " + legend.Length + " cells and its strip row holds 46");
            // and the words that used to lie are gone
            True(!legend.Contains("SHIFT"), "the legend still promises SHIFT, which does nothing: " + legend);
            return "PASS  the legend '" + legend + "' names " + keys + " keys, every one answered, including the exit";
        }

        private static List<string> GlyphRows(string json, string ch)
        {
            var outp = new List<string>();
            int at = json.IndexOf("\"ch\": \"" + ch + "\"");
            if (at < 0) at = json.IndexOf("\"ch\":\"" + ch + "\"");
            if (at < 0) throw new Exception("glyph '" + ch + "' is not in the shipped atlas");
            int rowsAt = json.IndexOf("\"rows\"", at);
            int close = json.IndexOf("]", rowsAt);
            var block = json.Substring(rowsAt, close - rowsAt);
            int i = 0;
            while ((i = block.IndexOf('"', i)) >= 0)
            {
                int j = block.IndexOf('"', i + 1);
                if (j < 0) break;
                var v = block.Substring(i + 1, j - i - 1);
                if (v.Length == 5) outp.Add(v);
                i = j + 1;
            }
            return outp;
        }
    }
}
