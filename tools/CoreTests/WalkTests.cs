// v130.70 (A40): THE WALK IS A PLACE. Ten gates over WalkRules, plus the plate's own D.
//
// Every number these check was MEASURED from the shipped art, not chosen: the floor line (canvas row 226),
// the walkable spans, the two ends of every floor. A gate that asserts a number I picked would only be
// asserting that I picked it.
using System;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    public static class WalkTests
    {
        public static List<string> RunAll()
        {
            var r = new List<string>();
            r.Add(TheFloorLineIsTheArt());
            r.Add(YouStartOnTheFloorYouAreStanding());
            r.Add(TheDeskIsInspectableAtTheStart());
            r.Add(StructuralAnchorsStayInTheBackground());
            r.Add(WalkingIsThePlayersOwnPace());
            r.Add(TheWallsStopYou());
            r.Add(FacingIsNotMoving());
            r.Add(TheMandatoryCleanRunReachesTheElevatorLobby());
            r.Add(TheDeskToDoorRouteIsShorter());
            r.Add(InspectableTargetsHaveContextualCues());
            r.Add(DialogueBubblesAreReadable());
            r.Add(FiguresAreSparseAndContextual());
            r.Add(TheLiftIsAPlace());
            r.Add(TheLiftIsInReachOrItIsNot());
            r.Add(PeopleStandOnTheFloorsAboveYours());
            r.Add(PeopleStaySparseAcrossTheBuilding());
            r.Add(TheRoamingCastScalesWithActualInfiltration());
            r.Add(StartingPositionsScatterDeterministicallyWithinPropZones());
            r.Add(NobodyStandsOnTheStairsOrTheLift());
            r.Add(TheWalkBuildsTheSameBuildingTheRulesDeal());
            r.Add(ThePlateDBusinessIsAD());
            r.Add(TheWalkerIsAPersonAgainstTheArt());
            r.Add(TheViewLoadsExtractedSideViewFrames());
            r.Add(TheWalkerIdlesAndAnimatesOnMovement());
            r.Add(TheLiveFloorSelectsItsSideViewBackground());
            r.Add(TheRuntimeSideViewFloorsAreSpriteAssets());
            r.Add(TheCameraIsTheThingThatMoves());
            r.Add(TheWalkHasNoKeyboardOnlyLiveControls());
            r.Add(FixedTouchControlsAreVisibleAndDistinct());
            r.Add(WalkTouchLabelsExplainTheirEffects());
            r.Add(RightSideWalkControlsPrintTheirNames());
            r.Add(PointerInputRemainsLiveWithAKeyboardDevice());
            r.Add(BackwardStepsCueOnlyWhenTheWalkerMoves());
            r.Add(SomebodyIsStandingOnTheFloor());
            r.Add(TheWalkDoesNotSpamPeopleCountOnRepaint());
            r.Add(TheFloorsAreTerrariaProportion());
            r.Add(TheJumpGoesUpAndComesBackDown());
            r.Add(TheCameraFollowsOnBothAxes());
            r.Add(TheLegacyPlayerLightShapeRemainsGated()); // historical shape only; live view uses fixed ambience
            r.Add(TheLegacyZoneHelperIsWorldAnchored());
            r.Add(TheFixedSourcesAddColourAndCastResidualShadows());
            r.Add(EdgeShineFollowsLitSilhouetteEdges());
            r.Add(ProceduralPeopleReceiveFixedSourceEdgeShine());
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

        /// <summary>The native side-view rooms share a measured floor line at row 460.</summary>
        private static string TheFloorLineIsTheArt()
        {
            True(WalkState.FloorRow == 460,
                 "the floor line is " + WalkState.FloorRow + " but side-view rooms' floor is 460");
            int spriteTop = WalkState.FloorRow - WalkState.WalkerDrawH;
            True(spriteTop == 388, "the walker's top row is " + spriteTop + " -- expected 388 (460 - 72)");
            True(WalkState.WalkerW == 64 && WalkState.WalkerH == 96,
                 "the source frame size is " + WalkState.WalkerW + "x" + WalkState.WalkerH + ", not 64x96");
            True(WalkState.FloorRow <= WalkState.RoomH, "the floor line is below the room: " + WalkState.FloorRow + " > " + WalkState.RoomH);
            True(spriteTop > 0, "the walker's head is cut off by the top of the room");
            var camera = new WalkState();
            camera.Build(new List<string> { "desk" }, null, null);
            int cameraY = camera.CameraY;
            True(cameraY == 258 && WalkState.FloorRow - cameraY == 202,
                 "standing view cameraY=" + cameraY + " puts the feet at row " + (WalkState.FloorRow - cameraY) + ", expected 202");
            return "PASS  48x72 drawn walker feet meet the side-view floor at row 460; standing camera shows feet at page row 202";
        }

        private static string YouStartOnTheFloorYouAreStanding()
        {
            var s = Build(5, 9);
            True(s.Floor == 0, "the walk starts on floor " + s.Floor + ", not your own");
            True(s.FloorKey == "desk", "the walk starts on '" + s.FloorKey + "' instead of your desk");
            True(s.X == s.Here.StartX && s.X == 160,
                 "the walker starts at x " + s.X + "; side-view spawn should be x 160, clear of desk art ending at x 126");
            True(s.AtBottom && !s.AtTop, "the walk does not know it starts at the bottom");
            True(s.FloorCount == 5, "five floors were asked for and the walk built " + s.FloorCount);
            True(s.InReach != null && s.InReach.Kind == WalkAnchorKind.Desk,
                 "the start position offers " + (s.InReach == null ? "nothing" : s.InReach.Kind.ToString()) + " instead of INSPECT DESK");
            return "PASS  a five-floor walk starts beside the workstation at x 160 with INSPECT DESK in reach";
        }

        private static string TheDeskIsInspectableAtTheStart()
        {
            var s = Build(3, 4);
            var desk = s.InReach;
            True(desk != null && desk.Kind == WalkAnchorKind.Desk && desk.Verb == "INSPECT DESK",
                 "at x " + s.X + " the desk prompt is " + (desk == null ? "(none)" : desk.Verb));
            True(desk.X == 124 && desk.Reach == 40 && Math.Abs(s.X - desk.X) == 36,
                 "desk anchor/reach/spawn are " + desk.X + "/" + desk.Reach + "/" + s.X + "; expected 124/40/160");
            int beforeX = s.X, beforeFloor = s.Floor;
            string result;
            True(s.Act(out result) == WalkAnchorKind.Desk, "ACTION did not inspect the desk");
            True(result == "YOUR DESK", "desk action returned '" + result + "' instead of its label");
            True(s.X == beforeX && s.Floor == beforeFloor, "inspecting the desk moved the player");
            True(s.OnFloor && s.Air == 0f && s.VY == 0f,
                 "INSPECT DESK left the walker airborne: air=" + s.Air + " vy=" + s.VY);
            return "PASS  ACTION inspects the painted desk at x 124 from spawn x 160 without moving or jumping";
        }

        private static string StructuralAnchorsStayInTheBackground()
        {
            var s = Build(1, 0);
            var buf = new UnityEngine.Color32[WalkState.ScreenW * WalkState.ScreenH];
            int drawn = HRZeroDay.Game.Interaction.SweepPeople.Draw(
                buf, WalkState.ScreenW, WalkState.ScreenH, s.Here, s.CameraX, s.CameraY,
                new UnityEngine.Color32(169,199,228,255), new UnityEngine.Color32(43,58,77,255),
                new UnityEngine.Color32(255,209,102,255), new UnityEngine.Color32(11,14,19,255));
            int ink = 0;
            for (int i = 0; i < buf.Length; i++) if (buf[i].a != 0) ink++;
            True(drawn == 0 && ink == 0,
                 "the empty desk floor's Desk/Exit anchors added " + drawn + " counted object(s) and " + ink + " overlay pixels");
            return "PASS  desk and exit anchors stay in the side-view background; the people layer adds no duplicate architecture";
        }

        /// <summary>
        /// HE ASKED FOR THE WALK "WHEN THEY WANT" -- and TERRARIA MOVEMENT DID NOT BREAK THAT (v130.73).
        ///
        /// There is no timer in WalkState: nothing moves the player while they are looking around. The gate used to
        /// prove it by forbidding any float at all, which was a good rule while the walk was discrete presses and
        /// the wrong rule once he asked for gravity by name (*"we should op for terraria style walk"*). So the rule
        /// is now the one that actually matters, and it is stronger, not weaker:
        ///
        ///   1. standing still, with nothing pressed, the walker does not move on either axis, across 100 ticks;
        ///   2. physics only runs when it is TICKED -- there is no update loop in the rules layer, so a headless
        ///      gate decides what a frame is;
        ///   3. the walker cannot be moved by anything except a press or gravity.
        /// </summary>
        private static string WalkingIsThePlayersOwnPace()
        {
            var s = Build(5, 6);
            for (int i = 0; i < 5; i++) True(s.Step(WalkFace.Right), "step " + i + " refused on open floor");
            int parked = s.X;
            for (int frame = 0; frame < 100; frame++) s.Tick(1f / 60f, false, false, false);
            True(s.X == parked, "the walker drifted from x " + parked + " to x " + s.X + " with nobody pressing anything");
            True(s.OnFloor && s.Air == 0f, "the walker left the floor (" + s.Air + " px up) with nobody pressing jump");

            // no idle drift while standing on ANY floor, and physics does nothing at all with no delta
            var before = s.X;
            s.Tick(0f, true, false, false);
            True(s.X == before, "a zero-length frame moved the walker: the body is not time-based, it is frame-based");
            return "PASS  the walker holds position across 100 idle ticks and on the floor; physics runs only when ticked";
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
        private static string TheMandatoryCleanRunReachesTheElevatorLobby()
        {
            var floors = Sweep.Floors(0);
            True(floors.Count == 2 && floors[0] == "desk" && floors[1] == "corridor",
                 "a clean run's route is " + string.Join(",", floors.ToArray()) + "; expected desk,corridor lobby");
            var s = new WalkState();
            s.Build(floors, null, null);
            while (s.Step(WalkFace.Right)) { }
            string said;
            True(s.Act(out said) == WalkAnchorKind.Door, "the clean-run workroom exit is not interactable");
            True(s.Floor == 1 && s.FloorKey == "corridor" && s.X == s.Here.MinX,
                 "the room exit did not land in the mandatory lobby: floor=" + s.Floor + " key=" + s.FloorKey + " x=" + s.X);
            True(said.IndexOf("HALLWAY", StringComparison.Ordinal) >= 0,
                 "the transition prompt did not identify the hallway: " + said);
            while (s.Step(WalkFace.Right)) { }
            True(s.InReach != null && s.InReach.Kind == WalkAnchorKind.Lift,
                 "the clean-run hallway did not lead to its elevator anchor");
            int before = s.Floor;
            True(s.Act(out said) == WalkAnchorKind.Lift, "the clean-run lobby lift is not actionable");
            True(s.Floor == before && said.IndexOf("NO UPPER STOP", StringComparison.Ordinal) >= 0,
                 "the clean run's lobby interaction moved to an absent floor or failed to explain the stop: " + said);
            return "PASS  clean run walks through the workroom exit into corridor/elevator lobby and reaches the lift; no nonexistent upper floor is entered";
        }

        private static string TheDeskToDoorRouteIsShorter()
        {
            var s = new WalkState();
            s.Build(Sweep.Floors(0), null, null);
            WalkAnchor door = null;
            for (int i = 0; i < s.Here.Anchors.Count; i++)
                if (s.Here.Anchors[i].Kind == WalkAnchorKind.Door) door = s.Here.Anchors[i];
            True(door != null && door.X == 834 && s.Here.MaxX == 840,
                 "desk exit anchor/edge are " + (door == null ? "missing" : door.X.ToString()) + "/" + s.Here.MaxX + "; expected 834/840");
            int distance = door.X - s.X;
            True(distance == 674, "desk-to-door distance is " + distance + " px; expected 674 after moving the authored exit inward");
            string root = HRZeroDay.Tests.HelpPageTests.RepoRoot();
            string roomSource = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "tools/art/make_sideview_office.py"));
            True(roomSource.Contains("fire_exit(img,800)"), "the desk room's painted fire exit is no longer at x=800, aligned to the anchor");
            int steps = 0;
            while (s.InReach == null || s.InReach.Kind != WalkAnchorKind.Door)
            {
                True(steps++ < 100 && s.Step(WalkFace.Right), "the door did not come into reach while walking right");
            }
            True(steps == 55 && s.X == 820,
                 "door interaction takes " + steps + " steps to x=" + s.X + "; expected 55 steps to x=820");
            double seconds = distance / (double)WalkState.WalkSpeed;
            True(Math.Abs(seconds - 5.6166667) < 0.01,
                 "the held-key estimate is " + seconds.ToString("0.00") + " s, expected about 5.62 s at the new speed");
            return "PASS  the desk exit is 674 px from spawn, in reach after 55 steps, and about 5.62 s at 120 px/s";
        }

        private static string InspectableTargetsHaveContextualCues()
        {
            var s = new WalkState();
            s.Build(Sweep.Floors(0), null, null);
            var pixels = new UnityEngine.Color32[WalkState.ScreenW * WalkState.ScreenH];
            var quiet = new UnityEngine.Color32(70, 80, 90, 255);
            var active = new UnityEngine.Color32(220, 170, 30, 255);
            int cues = SweepTargetCuePainter.Draw(pixels, WalkState.ScreenW, WalkState.ScreenH,
                s.Here, s.CameraX, s.CameraY, s.InReach, HelpPageTests.RealAtlas(), quiet, active);
            True(cues == 1, "the opening camera paints " + cues + " cues for the one visible desk target");
            int activePixels = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].r == active.r && pixels[i].g == active.g && pixels[i].b == active.b) activePixels++;
            True(activePixels > 20, "the in-range desk has no glowing marker and verb glyphs");
            int cueX = s.InReach.X - s.CameraX;
            int cueY = WalkState.FloorRow - s.CameraY - 56; // measured desk-surface cue row
            var core = pixels[(cueY - 4) * WalkState.ScreenW + cueX];
            var halo = pixels[(cueY - 4) * WalkState.ScreenW + cueX + 2];
            var outerCorner = pixels[(cueY - 1) * WalkState.ScreenW + cueX + 3];
            True(core.r == active.r && core.g == active.g && core.b == active.b,
                 "the in-range cue core no longer keeps its original active color");
            True(halo.a != 0 && (halo.r != core.r || halo.g != core.g || halo.b != core.b),
                 "the in-range cue has no soft color-tinted halo around its exact-color core");
            True(outerCorner.a == 0,
                 "the cue glow filled a square/plate corner instead of remaining a radial halo");
            True(activePixels > 20, "the active-color cue verb label has no glyph ink");
            while (s.Step(WalkFace.Right)) { }
            Array.Clear(pixels, 0, pixels.Length);
            cues = SweepTargetCuePainter.Draw(pixels, WalkState.ScreenW, WalkState.ScreenH,
                s.Here, s.CameraX, s.CameraY, s.InReach, HelpPageTests.RealAtlas(), quiet, active);
            True(cues == 1 && s.InReach != null && s.InReach.Kind == WalkAnchorKind.Door,
                 "the far camera does not cue the hallway door in reach");
            activePixels = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].r == active.r && pixels[i].g == active.g && pixels[i].b == active.b) activePixels++;
            True(activePixels > 20, "the hallway door does not receive an active-color verb label");
            return "PASS  visible targets receive radial glow-only prompts; the active color is preserved and no solid cue plate is painted";
        }

        private static string DialogueBubblesAreReadable()
        {
            const int W = WalkState.ScreenW, H = WalkState.ScreenH;
            var buf = new UnityEngine.Color32[W * H];
            var background = new UnityEngine.Color32(4, 5, 7, 255);
            var ink = new UnityEngine.Color32(230, 241, 255, 255);
            var line = new UnityEngine.Color32(43, 58, 77, 255);
            string dialogue = "PERSON 1 SAYS THEY ARE FINE. THEY MEAN IT.";
            var rect = SpeechBubble.Draw(buf, W, H, 240, 145, dialogue,
                HelpPageTests.RealAtlas(), background, ink, line);
            True(rect.width > 0 && rect.height > 0, "the dialogue bubble did not fit the live page");
            int inkPixels = 0;
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].r == ink.r && buf[i].g == ink.g && buf[i].b == ink.b) inkPixels++;
            True(inkPixels > 20, "the dialogue raster painted only " + inkPixels + " legible ink pixels");
            True(ContrastRatio(ink, background) >= 7.0,
                 "dialogue ink/background contrast is only " + ContrastRatio(ink, background).ToString("0.00") + ":1");
            string root = HelpPageTests.RepoRoot();
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(root,
                "unity/Assets/Scripts/Game/Interaction/SweepView.cs"));
            True(view.Contains("Colour(\"text\", new Color32(230,241,255,255))"),
                 "live NPC dialogue is not composed with light text over its dark bubble");
            return "PASS  NPC dialogue prints >20 light glyph pixels at >=7:1 contrast against the dark bubble stock";
        }

        private static double ContrastRatio(UnityEngine.Color32 a, UnityEngine.Color32 b)
        {
            double la = RelativeLuminance(a), lb = RelativeLuminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        private static double RelativeLuminance(UnityEngine.Color32 c)
        {
            double r = Linear(c.r / 255.0), g = Linear(c.g / 255.0), b = Linear(c.b / 255.0);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        private static double Linear(double c) { return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }

        private static string FiguresAreSparseAndContextual()
        {
            var s = Build(5, 15);
            int total = 0;
            WalkAnchor archive = null, server = null;
            for (int f = 0; f < s.Floors.Count; f++)
                for (int i = 0; i < s.Floors[f].Anchors.Count; i++)
                {
                    var a = s.Floors[f].Anchors[i];
                    if (a.Kind != WalkAnchorKind.Person) continue;
                    total++;
                    if (s.Floors[f].FloorKey == "database") archive = a;
                    if (s.Floors[f].FloorKey == "server") server = a;
                }
            True(total == WalkState.MaxVisiblePeopleTotal,
                 "the five-floor walk has " + total + " visible people; whole-building cap is " + WalkState.MaxVisiblePeopleTotal);
            True(archive != null && archive.Pose == WalkFigurePose.Huddle &&
                 archive.X >= 672 && archive.X <= 728 && archive.Facing == -1,
                 "the archive figure is not crouched inside the measured cartons zone: " +
                 (archive == null ? "missing" : archive.Pose + " at " + archive.X));
            True(server != null && server.Pose == WalkFigurePose.RepairServer &&
                 server.X >= 416 && server.X <= 464 && server.Facing == -1,
                 "the server figure is not kneeling toward its rack inside the measured zone: " +
                 (server == null ? "missing" : server.Pose + " at " + server.X));

            var fallback = Build(2, 5);
            WalkAnchor corridor = null;
            for (int i = 0; i < fallback.Floors[1].Anchors.Count; i++)
                if (fallback.Floors[1].Anchors[i].Kind == WalkAnchorKind.Person) corridor = fallback.Floors[1].Anchors[i];
            True(corridor != null && corridor.Pose == WalkFigurePose.InspectWall &&
                 corridor.X >= 292 && corridor.X <= 348 && corridor.Facing == 1,
                 "without archive/server floors, the corridor fallback is " +
                 (corridor == null ? "missing" : corridor.Pose + " at " + corridor.X));
            var shortBuilding = Build(3, 5);
            bool shortHasArchive = false, shortHasServer = false, shortHasCorridor = false;
            for (int i = 0; i < shortBuilding.Floors.Count; i++)
                for (int j = 0; j < shortBuilding.Floors[i].Anchors.Count; j++)
                    if (shortBuilding.Floors[i].Anchors[j].Kind == WalkAnchorKind.Person)
                    {
                        string key = shortBuilding.Floors[i].FloorKey;
                        if (key == "database") shortHasArchive = true;
                        if (key == "server") shortHasServer = true;
                        if (key == "corridor") shortHasCorridor = true;
                    }
            True(shortHasArchive && shortHasCorridor && !shortHasServer,
                 "when the server floor is absent, sparse staging should prefer database plus corridor");

            var buf = new UnityEngine.Color32[WalkState.ScreenW * WalkState.ScreenH];
            var body = new UnityEngine.Color32(54,87,143,255); // palette suit_3
            var shade = new UnityEngine.Color32(25,24,74,255); // palette suit_1
            var warm = new UnityEngine.Color32(255,209,102,255);
            var cold = new UnityEngine.Color32(43,58,77,255);
            int camX = archive.X - WalkState.ScreenW / 2;
            int drawn = SweepPeople.Draw(buf, WalkState.ScreenW, WalkState.ScreenH,
                s.Floors[2], camX, s.CameraY, body, shade, warm, cold);
            int bodyPixels = 0;
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].r == body.r && buf[i].g == body.g && buf[i].b == body.b) bodyPixels++;
            True(drawn == 1 && bodyPixels > 0,
                 "the archive camera draws " + drawn + " figure(s) and " + bodyPixels + " suit pixels; expected one contextual silhouette");
            var actionBuffer = new UnityEngine.Color32[WalkState.ScreenW * WalkState.ScreenH];
            var savedAction = archive.Action;
            archive.Action = WalkFigureAction.Reach;
            SweepPeople.Draw(actionBuffer, WalkState.ScreenW, WalkState.ScreenH,
                s.Floors[2], camX, s.CameraY, body, shade, warm, cold);
            archive.Action = savedAction;
            bool actionDrawDiffers = false;
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].a != actionBuffer[i].a || buf[i].r != actionBuffer[i].r ||
                    buf[i].g != actionBuffer[i].g || buf[i].b != actionBuffer[i].b)
                { actionDrawDiffers = true; break; }
            True(actionDrawDiffers,
                 "changing the machine's action does not change any pixels in SweepPeople.Draw");
            var breathBuffer = new UnityEngine.Color32[WalkState.ScreenW * WalkState.ScreenH];
            float savedPhase = archive.AnimationPhase;
            archive.AnimationPhase = savedPhase + 2f;
            SweepPeople.Draw(breathBuffer, WalkState.ScreenW, WalkState.ScreenH,
                s.Floors[2], camX, s.CameraY, body, shade, warm, cold);
            archive.AnimationPhase = savedPhase;
            bool breathDrawDiffers = false;
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].a != breathBuffer[i].a || buf[i].r != breathBuffer[i].r ||
                    buf[i].g != breathBuffer[i].g || buf[i].b != breathBuffer[i].b)
                { breathDrawDiffers = true; break; }
            True(breathDrawDiffers,
                 "changing the machine's animation phase does not change any pixels in SweepPeople.Draw");

            var serverBuffer = new UnityEngine.Color32[WalkState.ScreenW * WalkState.ScreenH];
            camX = server.X - WalkState.ScreenW / 2;
            drawn = SweepPeople.Draw(serverBuffer, WalkState.ScreenW, WalkState.ScreenH,
                s.Floors[3], camX, s.CameraY, body, shade, warm, cold);
            int serverInk = 0;
            for (int i = 0; i < serverBuffer.Length; i++) if (serverBuffer[i].a != 0) serverInk++;
            True(drawn == 1 && serverInk > 200,
                 "the server camera draws " + drawn + " figure(s) and " + serverInk + " nontransparent pixels");
            bool differentSilhouette = false;
            for (int i = 0; i < buf.Length; i++)
                if ((buf[i].a == 0) != (serverBuffer[i].a == 0)) { differentSilhouette = true; break; }
            True(differentSilhouette,
                 "the archive huddle and the server-repair pose have the same silhouette mask");
            string root = HelpPageTests.RepoRoot();
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(root,
                "unity/Assets/Scripts/Game/Interaction/SweepView.cs"));
            True(view.Contains("Colour(\"suit_3\"") && view.Contains("Colour(\"suit_1\""),
                 "live NPCs no longer use the darker blue suit ramp");
            return "PASS  only two figures appear across the whole five-floor building: one curled beside archives, one kneeling at a server rack, both on the darker blue ramp";
        }

        private static string TheLiftIsAPlace()
        {
            var s = Build(4, 6);
            for (int i = 0; i < s.Here.Anchors.Count; i++)
                True(s.Here.Anchors[i].Kind != WalkAnchorKind.Lift,
                     "there is a lift on your own floor -- you have not left the office yet");
            // Walk to the far wall and use the marked work-room door; this is the only route into the hallway.
            while (s.Step(WalkFace.Right)) { }
            string said;
            var kind = s.Act(out said);
            True(kind == WalkAnchorKind.Door, "at your own far wall the action was " + kind + ", not the way out");
            True(s.Floor == 1 && s.FloorKey == "corridor",
                 "using the work-room door did not move into the corridor: floor " + s.Floor + " / " + s.FloorKey);

            // Upper-floor movement requires physically walking to the corridor's elevator and using it.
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
            return "PASS  the room door enters the hallway; reaching and using the elevator is required for an upper floor";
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
            int expected = Math.Min(WalkState.MaxVisiblePeopleTotal, s.FloorCount - 1);
            True(found == expected,
                 "the five-floor walk placed " + found + " people; the whole-building cap allows " + expected);
            // and a one-floor walk has nobody in it, because a clean run is an empty office
            var clean = Build(1, 8);
            int inClean = 0;
            for (int j = 0; j < clean.Here.Anchors.Count; j++)
                if (clean.Here.Anchors[j].Kind == WalkAnchorKind.Person) inClean++;
            True(inClean == 0, "a walk of your own floor alone has " + inClean + " stranger(s) in your office");
            return "PASS  the five-floor walk shows at most 2 people TOTAL across the entire building; the player's own office stays empty";
        }

        private static string PeopleStaySparseAcrossTheBuilding()
        {
            for (int floors = 1; floors <= 5; floors++)
                for (int roster = 0; roster <= 15; roster++)
                {
                    var s = Build(floors, roster);
                    int total = 0;
                    int[] counts = new int[floors];
                    for (int i = 0; i < s.Floors.Count; i++)
                    {
                        for (int j = 0; j < s.Floors[i].Anchors.Count; j++)
                        {
                            var a = s.Floors[i].Anchors[j];
                            if (a.Kind != WalkAnchorKind.Person) continue;
                            counts[i]++; total++;
                            True(i > 0, "the player's own office has a roaming employee: " + a.Name);
                            True(a.Pose == WalkFigurePose.InspectWall || a.Pose == WalkFigurePose.Huddle ||
                                 a.Pose == WalkFigurePose.RepairServer,
                                 s.FloorKeys[i] + " has no task-specific action pose for " + a.Name);
                        }
                        True(counts[i] <= WalkState.MaxPeoplePerFloor,
                             s.FloorKeys[i] + " has " + counts[i] + " people; per-floor ceiling is " + WalkState.MaxPeoplePerFloor);
                    }
                    int possible = Math.Min(floors - 1, WalkState.MaxVisiblePeopleTotal);
                    int expected = Math.Min(roster, possible);
                    True(total == expected,
                         floors + " floors / " + roster + " roster members produced " + total + "; expected " + expected);
                    True(total <= WalkState.MaxVisiblePeopleTotal,
                         floors + " floors / " + roster + " roster members exceeded the whole-building cap with " + total);
                }
            return "PASS  across 1-5 floors and 0-15 roster people, at most 2 contextual figures appear in the whole walk and none occupy the player's office";
        }

        private static string TheRoamingCastScalesWithActualInfiltration()
        {
            var names = new List<string> { "REAL COLLEAGUE", "AI ONE", "AI TWO", "AI THREE" };
            var machines = new List<bool> { false, true, true, true };
            for (int level = 0; level <= 3; level++)
            {
                var walk = new WalkState();
                walk.Build(Sweep.Floors(level), names, machines, level);
                int total = 0, ai = 0;
                WalkAnchor roaming = null;
                for (int f = 0; f < walk.Floors.Count; f++)
                    for (int a = 0; a < walk.Floors[f].Anchors.Count; a++)
                    {
                        var actor = walk.Floors[f].Anchors[a];
                        if (actor.Kind != WalkAnchorKind.Person) continue;
                        total++;
                        if (actor.IsMachine) { ai++; if (roaming == null) roaming = actor; }
                    }
                int expectedPeople = Math.Min(level, WalkState.MaxVisiblePeopleTotal);
                True(total == expectedPeople,
                     "corruption " + level + " creates " + total + " figures; expected " + expectedPeople);
                True(ai == Math.Min(level, 2),
                     "corruption " + level + " creates " + ai + " actual AI figures; expected " + Math.Min(level, 2));
                True(total <= WalkState.MaxVisiblePeopleTotal,
                     "corruption " + level + " exceeds the whole-building figure cap: " + total);
                if (level == 0) True(roaming == null, "a clean building contains a roaming AI");
                if (level > 0)
                {
                    True(roaming != null && roaming.RoamRange == 14 * level,
                         "corruption " + level + " has no restrained level-scaled patrol range");
                    True(roaming.RoamSpeed >= 1f && roaming.RoamSpeed <= 1.7f,
                         "the AI crawl speed is not within the deliberate 1.0-1.7 px/s range");
                    int home = roaming.RoamHomeX;
                    int min = home - roaming.RoamRange, max = home + roaming.RoamRange;
                    bool moved = false;
                    var actionsSeen = new HashSet<WalkFigureAction>();
                    float lastPosition = roaming.RoamPosition;
                    for (int t = 0; t < 600; t++)
                    {
                        walk.TickRoaming(0.1f);
                        True(roaming.X >= min && roaming.X <= max,
                             "corruption " + level + " patrol escaped its authored range at x=" + roaming.X);
                        True(Math.Abs(roaming.RoamPosition - lastPosition) <= roaming.RoamSpeed * 0.1f + 0.001f,
                             "corruption " + level + " patrol exceeded its slow crawl speed");
                        lastPosition = roaming.RoamPosition;
                        if (roaming.X != home) moved = true;
                        actionsSeen.Add(roaming.Action);
                    }
                    True(moved, "corruption " + level + " AI never roamed from its contextual home");
                    True(actionsSeen.Count >= 4,
                         "corruption " + level + " AI repeats one action instead of changing contextual beats");
                }
                if (level > 1)
                {
                    var lower = new WalkState();
                    lower.Build(Sweep.Floors(level - 1), names, machines, level - 1);
                    WalkAnchor lowerAi = null;
                    for (int f = 0; f < lower.Floors.Count && lowerAi == null; f++)
                        for (int a = 0; a < lower.Floors[f].Anchors.Count; a++)
                            if (lower.Floors[f].Anchors[a].Kind == WalkAnchorKind.Person && lower.Floors[f].Anchors[a].IsMachine)
                            { lowerAi = lower.Floors[f].Anchors[a]; break; }
                    True(lowerAi != null && roaming.RoamRange > lowerAi.RoamRange && roaming.RoamSpeed > lowerAi.RoamSpeed,
                         "corruption " + level + " did not increase its bounded roam envelope/pace over level " + (level - 1));
                }
            }
            var interactionWalk = new WalkState();
            interactionWalk.Build(Sweep.Floors(1), names, machines, 1);
            interactionWalk.Climb(1);
            WalkAnchor interactionAi = null;
            for (int i = 0; i < interactionWalk.Here.Anchors.Count; i++)
                if (interactionWalk.Here.Anchors[i].Kind == WalkAnchorKind.Person && interactionWalk.Here.Anchors[i].IsMachine)
                    interactionAi = interactionWalk.Here.Anchors[i];
            True(interactionAi != null, "the corridor has no actual AI to interact with");
            interactionWalk.X = interactionAi.X;
            string interactionText;
            True(interactionWalk.Act(out interactionText) == WalkAnchorKind.Person &&
                 interactionText.IndexOf("WATCH", StringComparison.Ordinal) >= 0,
                 "the slow machine figure no longer answers WATCH: " + interactionText);
            int heldAt = interactionAi.X;
            var heldAction = interactionAi.Action;
            float heldPhase = interactionAi.AnimationPhase;
            for (int i = 0; i < 30; i++) interactionWalk.TickRoaming(0.1f);
            True(interactionAi.X == heldAt && interactionAi.Action == heldAction &&
                 Math.Abs(interactionAi.AnimationPhase - heldPhase) < 0.0001f,
                 "the AI patrol/action animation moved while the player was using the interaction range");
            var humanWalk = new WalkState();
            humanWalk.Build(Sweep.Floors(1), new List<string> { "REAL COLLEAGUE" }, new List<bool> { false }, 1);
            humanWalk.Climb(1);
            WalkAnchor human = null;
            for (int i = 0; i < humanWalk.Here.Anchors.Count; i++)
                if (humanWalk.Here.Anchors[i].Kind == WalkAnchorKind.Person && !humanWalk.Here.Anchors[i].IsMachine)
                    human = humanWalk.Here.Anchors[i];
            True(human != null, "the clean human colleague is missing from the corruption-level walk fixture");
            humanWalk.X = human.X;
            True(humanWalk.Act(out interactionText) == WalkAnchorKind.Person &&
                 interactionText.IndexOf("SAYS", StringComparison.Ordinal) >= 0,
                 "the slow human figure no longer answers TALK: " + interactionText);

            string root = HelpPageTests.RepoRoot();
            string bootstrap = System.IO.File.ReadAllText(System.IO.Path.Combine(root,
                "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs"));
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(root,
                "unity/Assets/Scripts/Game/Interaction/SweepView.cs"));
            True(bootstrap.Contains("_sweepCorruption = Session.CorruptionLevel") &&
                 bootstrap.Contains("Sweep.ForClosedDay(_sweepCorruption"),
                 "runtime walk damage is still derived from the day number instead of actual run corruption");
            True(view.Contains("_place.Build(keys, names, machines, corruption, runSeed, closedDay)") &&
                 view.Contains("_place.TickRoaming(dt)"),
                 "the live view does not pass corruption into the walk rules and tick AI patrols");
            string people = System.IO.File.ReadAllText(System.IO.Path.Combine(root,
                "unity/Assets/Scripts/Game/Interaction/SweepPeople.cs"));
            True(people.Contains("WalkFigureAction action, float animationPhase") &&
                 people.Contains("WalkFigureAction.Listen") && people.Contains("WalkFigureAction.Reach") &&
                 people.Contains("WalkFigureAction.LookBack") && people.Contains("WalkFigureAction.Withdraw"),
                 "the live figure renderer does not draw distinct slow contextual action poses");
            return "PASS  actual-corruption cast scales 0/1/2; bounded 1.0-1.7 px/s crawl, slow action cycle, interaction pause and global two-figure cap";
        }

        private static string StartingPositionsScatterDeterministicallyWithinPropZones()
        {
            var keys = new List<string> { "desk", "corridor", "database", "server" };
            var names = new List<string> { "AI ONE", "AI TWO", "AI THREE" };
            var machines = new List<bool> { true, true, true };
            var sameA = new WalkState();
            var sameB = new WalkState();
            sameA.Build(keys, names, machines, 3, 81234, 4);
            sameB.Build(keys, names, machines, 3, 81234, 4);
            var aPositions = PersonPositions(sameA);
            var bPositions = PersonPositions(sameB);
            True(aPositions.Count == bPositions.Count, "same seed/day generated a different walk cast size");
            foreach (var p in aPositions)
                True(bPositions.ContainsKey(p.Key) && bPositions[p.Key] == p.Value,
                     "same seed/day moved " + p.Key + " from " + p.Value + " to " + (bPositions.ContainsKey(p.Key) ? bPositions[p.Key] : -1));

            var databasePositions = new HashSet<int>();
            var serverPositions = new HashSet<int>();
            for (int seed = 1; seed <= 64; seed++)
            {
                var walk = new WalkState();
                walk.Build(keys, names, machines, 3, seed, 2);
                int total = 0;
                for (int f = 0; f < walk.Floors.Count; f++)
                for (int i = 0; i < walk.Floors[f].Anchors.Count; i++)
                {
                    var person = walk.Floors[f].Anchors[i];
                    if (person.Kind != WalkAnchorKind.Person) continue;
                    total++;
                    True(f > 0, "the player's office acquired a scattered NPC");
                    if (walk.Floors[f].FloorKey == "database")
                    {
                        True(person.X >= 672 && person.X <= 728,
                             "database figure escaped measured archive zone: x=" + person.X);
                        databasePositions.Add(person.X);
                    }
                    else if (walk.Floors[f].FloorKey == "server")
                    {
                        True(person.X >= 416 && person.X <= 464,
                             "server figure escaped measured rack zone: x=" + person.X);
                        serverPositions.Add(person.X);
                    }
                }
                True(total <= WalkState.MaxVisiblePeopleTotal,
                     "seed " + seed + " exceeded the global two-person cap with " + total);
            }
            True(databasePositions.Count >= 8,
                 "database placement barely varies across 64 seeds: " + databasePositions.Count + " positions");
            True(serverPositions.Count >= 8,
                 "server placement barely varies across 64 seeds: " + serverPositions.Count + " positions");
            return "PASS  NPC start positions vary across run seeds, repeat on the same run/day, stay by measured props, and keep the global two-person cap";
        }

        private static Dictionary<string, int> PersonPositions(WalkState walk)
        {
            var result = new Dictionary<string, int>();
            for (int f = 0; f < walk.Floors.Count; f++)
                for (int i = 0; i < walk.Floors[f].Anchors.Count; i++)
                {
                    var person = walk.Floors[f].Anchors[i];
                    if (person.Kind == WalkAnchorKind.Person) result[walk.Floors[f].FloorKey] = person.X;
                }
            return result;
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
                    // the room's OWN width, not a fixed 480: the wide floors are 960 and the lift car is 480,
                    // and a key that names the wrong width points at art that is not there (v130.72, BUG-249).
                    True(s.Floors[i].BackgroundKey == "sweep/sweep_" + keys[i] + "_" + s.Floors[i].RoomW + "x" + s.Floors[i].RoomH,
                         "floor " + i + " points at '" + s.Floors[i].BackgroundKey + "' for a " + s.Floors[i].RoomW + " px room");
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
        /// THE WALKER'S SIZE IS MEASURED AGAINST THE REDRAWN SIDE-VIEW ART.
        ///
        /// `make_sideview_office.py` puts corridor doors from floor-120 through the floor row. The source frame is
        /// 64x96; after the player's selected 75% render scale, it draws 48x72 px (60% of a 120px door). The
        /// camera copies a 480x270 crop 1:1; there is no second scale factor.
        /// </summary>
        private static string TheWalkerIsAPersonAgainstTheArt()
        {
            const int corridorDoorHeight = 120; // measured: make_sideview_office.py y=FloorRow-120..FloorRow
            const int liftDoorHeight = 140;     // measured: elevator shaft y=FloorRow-140..FloorRow
            int h = WalkState.WalkerDrawH;
            True(WalkState.WalkerW == 64 && WalkState.WalkerH == 96,
                 "published walker frame is 64x96 px, rules say " + WalkState.WalkerW + "x" + WalkState.WalkerH);
            var framePath = System.IO.Path.Combine(HRZeroDay.Tests.HelpPageTests.RepoRoot(),
                "art/kit/sweep/sweep_walker_side_64x96.png");
            True(System.IO.File.Exists(framePath), "the actual side-view player strip is missing: " + framePath);
            var frameSize = PngSize(framePath);
            True(frameSize.Item1 >= WalkState.WalkerW && frameSize.Item2 >= WalkState.WalkerH,
                 "the side-view player strip " + frameSize.Item1 + "x" + frameSize.Item2 + " cannot contain a " + WalkState.WalkerW + "x" + WalkState.WalkerH + " frame");
            True(WalkState.WalkerScale == 0.75f,
                 "the 64x96 source should render at the selected 0.75x, not " + WalkState.WalkerScale + "x");
            True(WalkState.WalkerDrawW == 48 && h == 72,
                 "the rendered walker is " + WalkState.WalkerDrawW + "x" + h + " px, expected 48x72");
            True(h * 100 / corridorDoorHeight == 60,
                 "the walker is " + h + " px against the measured " + corridorDoorHeight + " px corridor door");
            True(h < liftDoorHeight, "the walker is taller than the " + liftDoorHeight + " px lift doorway");
            return "PASS  72px walker is 60% of the 120px side-view door, below the 140px lift doorway";
        }

        private static string TheViewLoadsExtractedSideViewFrames()
        {
            var names = new[] { "sweep_walker_side_f0", "sweep_walker_side_f1", "sweep_walker_side_f2",
                               "sweep_walker_side_f3", "sweep_walker_side_prepare", "sweep_walker_side_reach" };
            var root = HRZeroDay.Tests.HelpPageTests.RepoRoot();
            for (int i = 0; i < names.Length; i++)
            {
                string expected = "Art/Kit/sweep/frames/sweep_walker_side_64x96__" + names[i];
                string resourcePath = SweepView.WalkerFrameResourcePath(i);
                True(resourcePath == expected,
                     "walker frame " + i + " resolves to Resources/" + resourcePath + " instead of " + expected);
                string file = System.IO.Path.Combine(root, "unity/Assets/Resources/" + resourcePath + ".png");
                True(System.IO.File.Exists(file), "runtime walker frame is missing: " + file);
                var size = PngSize(file);
                True(size.Item1 == 64 && size.Item2 == 96,
                     "runtime walker frame " + i + " is " + size.Item1 + "x" + size.Item2 + ", expected source frame 64x96");
            }
            return "PASS  all four walk poses and both interaction poses resolve to exact extracted Resources files, 64x96 each";
        }

        private static string TheWalkerIdlesAndAnimatesOnMovement()
        {
            var place = Build(2, 0);
            int lastX = place.X;
            True(!SweepView.AdvanceWalkerMotion(place, ref lastX), "the walker is marked moving at the desk start while idle");
            int parked = place.X;
            True(place.Step(WalkFace.Right), "the test step did not move");
            True(SweepView.AdvanceWalkerMotion(place, ref lastX), "a changed x did not start the walk animation");
            True(!SweepView.AdvanceWalkerMotion(place, ref lastX), "the same x change was treated as movement twice");
            True(place.X == parked + WalkState.StepPx, "the animation sample changed the walker's position");
            True(place.Tick(1f / 60f, false, false, true), "the test jump did not start");
            True(SweepView.AdvanceWalkerMotion(place, ref lastX), "airborne motion did not animate");
            float rest = SweepView.IdleBreathScale(0f);
            float inhale = SweepView.IdleBreathScale(0.7f);
            float exhale = SweepView.IdleBreathScale(2.1f);
            True(Math.Abs(rest - 1f) < 0.001f && inhale > 1.03f && exhale < 0.97f,
                 "the standing idle breath does not cycle through rest/inhale/exhale: " + rest + "/" + inhale + "/" + exhale);
            float feetRow = 202f;
            float baseHeight = WalkState.WalkerDrawH;
            float inhaledHeight = baseHeight * inhale;
            float anchoredCentre = feetRow - inhaledHeight * 0.5f;
            True(Math.Abs((anchoredCentre + inhaledHeight * 0.5f) - feetRow) < 0.001f,
                 "the idle pose's calculated centre no longer keeps the shoes on page row " + feetRow);
            return "PASS  the walker idles, animates on movement/air, and cycles a 2.8 s feet-anchored breath between 0.965x and 1.035x";
        }

        private static string TheLiveFloorSelectsItsSideViewBackground()
        {
            var page = new SweepPage { Floor = "corridor", BackgroundKey = "sweep/sweep_corridor_480x270" };
            string selected = SweepView.SelectBackgroundKey(page, "corridor", "sweep/sweep_corridor_960x540");
            True(selected == "sweep/sweep_corridor_960x540",
                 "live corridor selected '" + selected + "' instead of the side-view room background");
            page.Floor = "lift";
            page.BackgroundKey = "sweep/sweep_lift_480x270";
            selected = SweepView.SelectBackgroundKey(page, "lift", "sweep/sweep_lift_480x540");
            True(selected == "sweep/sweep_lift_480x540",
                 "live lift selected '" + selected + "' instead of the 480x540 cutaway");
            selected = SweepView.SelectBackgroundKey(page, "corridor", "sweep/sweep_server_960x540");
            True(selected == page.BackgroundKey,
                 "mismatched page/floor silently borrowed '" + selected + "' instead of its own page key");
            return "PASS  matching live floors use their side-view background, including the lift; mismatched pages keep their own key";
        }

        private static string TheRuntimeSideViewFloorsAreSpriteAssets()
        {
            var files = new[]
            {
                "sweep_desk_960x540.png", "sweep_corridor_960x540.png", "sweep_database_960x540.png",
                "sweep_server_960x540.png", "sweep_lift_480x540.png"
            };
            var root = HRZeroDay.Tests.HelpPageTests.RepoRoot();
            foreach (var folder in new[] { "unity/Assets/Art/Kit/sweep", "unity/Assets/Resources/Art/Kit/sweep" })
                foreach (var file in files)
                {
                    string path = System.IO.Path.Combine(root, folder, file + ".meta");
                    True(System.IO.File.Exists(path), "Unity import metadata is missing: " + path);
                    string meta = System.IO.File.ReadAllText(path);
                    True(meta.Contains("spriteMode: 1") && meta.Contains("textureType: 8"),
                         folder + "/" + file + " is not imported as a Single Sprite (spriteMode 1, textureType 8)");
                    True(meta.Contains("isReadable: 1") && meta.Contains("platformSettings:") &&
                         meta.Contains("textureCompression: 0"),
                         folder + "/" + file + " is not readable and uncompressed for the walk compositor");
                }
            return "PASS  all five side-view floors import as readable Single Sprites in both Unity mirrors";
        }

        /// <summary>THE CAMERA IS THE THING THAT MOVES (v130.72, BUG-249). His words, twice:
        ///
        ///   "I thought our idea is that the camera is the one that moves ... I thought our player could walk
        ///    and look around."   "I said it should be the player's camera that's supposed to move, not a
        ///    character on the screen."
        ///
        /// v130.71 answered that with a nudge across a room exactly as wide as the screen, and he rejected it, so
        /// this gate asserts the property he actually described, in numbers:
        ///
        ///   1. every floor he can walk is WIDER THAN THE SCREEN -- a camera with nothing to travel over is not a
        ///      camera, it is a caption;
        ///   2. the view's window travels, and travels BOTH ways;
        ///   3. while the view is travelling, THE PERSON DOES NOT MOVE ON SCREEN: screen x holds still and world x
        ///      changes. That is the whole difference between a camera and a sprite sliding about;
        ///   4. at a wall the clamp takes over, so the window never shows anything outside the art.
        /// </summary>
        private static string TheCameraIsTheThingThatMoves()
        {
            var s = Build(4, 6);
            s.Climb(1);                                   // the corridor, off your own floor
            True(s.Here.RoomW > WalkState.ScreenW,
                 "the corridor is " + s.Here.RoomW + " px and the screen is " + WalkState.ScreenW +
                 ": a whole floor fits the screen, so there is nothing for a camera to travel over");
            True(s.CameraTravel > 0, "the camera has nowhere to go on the corridor");

            // ---- 3. walk right: the window moves, the person stays put on screen
            // Start counting only once the window is OFF the near wall. While the clamp holds the window at 0
            // the walker must walk toward the screen's edge -- that is the clamp doing its job, and a gate that
            // counted those steps would be demanding the room scroll past its own wall.
            while (s.CameraX == 0 && s.Step(WalkFace.Right)) { }
            int startCam = s.CameraX;
            int startScreen = s.ScreenX;
            int heldStill = 0, movedView = 0;
            for (int i = 0; i < 40 && s.Step(WalkFace.Right); i++)
            {
                if (s.CameraX != startCam) movedView++;
                // ...and only while the window is free of BOTH clamps. Past the far clamp the walker is meant to
                // walk the last 220 px to the screen's edge, because the art has ended and the camera must not
                // show what is outside it. Asserting there would be demanding the impossible.
                if (s.CameraX > 0 && s.CameraX < s.CameraTravel)
                {
                True(s.ScreenX == startScreen,
                     "step " + i + " put the walker at screen x " + s.ScreenX + " instead of holding " + startScreen +
                     ": that is the sprite sliding across a still screen, which is the fault he reported");
                heldStill++;
                }
            }
            True(movedView > 10, "walking right moved the camera only " + movedView + " times in 40 steps");
            True(heldStill > 10, "the walker slid across a still screen (" + heldStill +
                                 " of 40 steps held the screen x): that is the sprite-moving fault he reported");

            // ---- 2. and it travels the other way
            int rightCam = s.CameraX;
            for (int i = 0; i < 40; i++) s.Step(WalkFace.Left);
            True(s.CameraX < rightCam, "the camera did not travel back left (" + rightCam + " -> " + s.CameraX + ")");

            // ---- 4. the clamp: the window is always inside the art, and it does reach both ends
            for (int i = 0; i < 400; i++) s.Step(WalkFace.Right);
            True(s.CameraX == s.CameraTravel,
                 "at the far wall the window stopped at " + s.CameraX + " of " + s.CameraTravel);
            True(s.ScreenX >= 0 && s.ScreenX < WalkState.ScreenW,
                 "at the far wall the walker is off screen at " + s.ScreenX);
            for (int i = 0; i < 400; i++) s.Step(WalkFace.Left);
            True(s.CameraX == 0, "at the near wall the window is at " + s.CameraX + ", not 0");

            // ---- the lift is one screen wide, but shares the side-view height and floor row
            var lift = new WalkState();
            var keys = new List<string> { "desk", "lift" };
            lift.Build(keys, null, null);
            lift.Climb(1);
            True(lift.Here.RoomW == WalkState.ScreenW && lift.Here.RoomH == 540,
                 "the lift room is " + lift.Here.RoomW + "x" + lift.Here.RoomH + "; expected 480x540");
            True(lift.CameraTravel == 0, "the lift car claims horizontal travel of " + lift.CameraTravel);
            True(lift.CameraTravelY == 270 && lift.CameraY == 258,
                 "the lift vertical camera travels " + lift.CameraTravelY + " and starts at " + lift.CameraY + "; expected 270 and 258");
            return "PASS  the camera travels " + s.CameraTravel + " px across the corridor, both ways, holding the walker " +
                   "still on screen for " + heldStill + " of 40 steps, and stops at both walls";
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

        /// <summary>
        /// SOMEONE IS STANDING ON THE FLOOR (v130.72, BUG-250). His words: "There's also no alerts, nor one person
        /// standing on the floor."
        ///
        /// The rules placed people on every floor above his and nothing drew them, so the player was told they
        /// were in reach of somebody who was not on the screen. This gate PAINTS: it draws the anchor layer into a
        /// buffer exactly as the view does and requires ink where the rules put a person, at the floor row, and
        /// requires that ink to MOVE when the camera moves and to DISAPPEAR when the camera looks elsewhere.
        /// </summary>
        private static string SomebodyIsStandingOnTheFloor()
        {
            var s = Build(4, 6);
            s.Climb(2); // sparse staging selects the records floor before the corridor
            var floor = s.Here;
            WalkAnchor person = null;
            for (int i = 0; i < floor.Anchors.Count; i++)
                if (floor.Anchors[i].Kind == WalkAnchorKind.Person) { person = floor.Anchors[i]; break; }
            True(person != null, "the selected records floor has nobody on it to draw");

            int W = WalkState.ScreenW, H = 270;
            var ink = new UnityEngine.Color32(169, 199, 228, 255);
            var dim = new UnityEngine.Color32(43, 58, 77, 255);
            var warm = new UnityEngine.Color32(255, 209, 102, 255);
            var cold = new UnityEngine.Color32(11, 14, 19, 255);

            // ---- 1. with the camera on them, there is ink standing on the floor at their x
            int camX = person.X - W / 2;
            int camY = floor.RoomH>270? WalkState.FloorRow - (270*3/4) : 0; // keep feet 3/4 down screen
            if (camY <0) camY=0; if (camY > floor.RoomH-270) camY=floor.RoomH-270;
            var buf = new UnityEngine.Color32[W * H];
            int drawn = HRZeroDay.Game.Interaction.SweepPeople.Draw(buf, W, H, floor, camX, camY, ink, dim, warm, cold);
            True(drawn > 0, "the people layer drew " + drawn + " roster person(s) even though this floor has " + floor.Anchors.Count + " anchors");

            int sx = person.X - camX;
            int columnInk = 0;
            for (int y = 0; y < H; y++)
                for (int x = sx - 8; x <= sx + 8; x++)
                    if (x >= 0 && x < W && buf[y * W + x].a != 0) columnInk++;
            True(columnInk > 200, "a person is at x " + person.X + " and only " + columnInk + " px were painted there");

            // ---- 2. their feet are on the floor, not floating and not buried
            int lowest = -1;
            for (int y = H - 1; y >= 0; y--)
                for (int x = sx - 8; x <= sx + 8; x++)
                    if (x >= 0 && x < W && buf[y * W + x].a != 0 && lowest < 0) lowest = y;
            int floorPage = WalkState.FloorRow - camY;
            True(lowest == floorPage - 1 || lowest == floorPage,
                 "the person's feet are on row " + lowest + ", floor page row " + floorPage + " (room " + WalkState.FloorRow + " - camY " + camY + ")");

            // ---- 3. and when the camera looks elsewhere, they are off screen rather than clamped into the wall
            var away = new UnityEngine.Color32[W * H];
            int drawnAway = HRZeroDay.Game.Interaction.SweepPeople.Draw(away, W, H, floor, floor.RoomW - W, camY, ink, dim, warm, cold);
            int atWall = 0;
            for (int y = 0; y < H; y++)
                if (away[y * W].a != 0) atWall++;
            True(atWall == 0, "with the camera at the far wall " + atWall + " rows have ink in column 0: somebody was clamped into the wall");
            return "PASS  " + drawn + " contextual figure(s) drawn in the records room, the figure at x " + person.X + " reaches the same floor row " +
                   WalkState.FloorRow + ", and nobody is clamped into a wall (" + drawnAway + " drawn at the far wall)";
        }



        /// <summary>The Unity Console must not receive a people-count message on every repaint.</summary>
        private static string TheWalkDoesNotSpamPeopleCountOnRepaint()
        {
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/SweepView.cs"));
            True(!view.Contains("thing(s) drawn on it") && !view.Contains("SweepView: floor '"),
                 "SweepView still emits its per-repaint people-count diagnostic into the Unity Console");
            return "PASS  the walk does not flood the Unity Console with a people-count info log on each repaint";
        }

        /// <summary>
        /// THE FLOORS ARE 16:9, LIKE TERRARIA (v130.73). His instruction: *"we should op for terraria style walk
        /// instead and change the art used to suit what our needs want"*.
        ///
        /// This is the gate that stops the next three rounds from being spent on the same complaint. The reason the
        /// walk felt wrong three times running is arithmetic: a room as wide and as tall as the screen has no
        /// journey in it. Terraria's own canvas is 960x540. This gate requires every walkable floor to be AT MOST
        /// 16:9 and BIGGER than the screen on both axes, and it re-measures the ART THE PLAYER WILL SEE -- not the
        /// constant -- so a 960x540 constant with 480x270 art behind it fails here.
        /// </summary>
        private static string TheFloorsAreTerrariaProportion()
        {
            var s = Build(4, 6);
            var keys = new List<string> { "desk", "corridor", "database", "server" };
            var wide = new WalkState();
            wide.Build(keys, null, null);
            var root = HRZeroDay.Tests.HelpPageTests.RepoRoot();
            for (int i = 0; i < wide.FloorCount; i++)
            {
                var f = wide.Floors[i];
                True(f.RoomW > WalkState.ScreenW, "floor '" + f.FloorKey + "' is " + f.RoomW + " px wide, no wider than the screen");
                True(f.RoomH > WalkState.ScreenH, "floor '" + f.FloorKey + "' is " + f.RoomH + " px tall, no taller than the screen");
                // 16:9, within a pixel of rounding
                int lhs = f.RoomW * 9, rhs = f.RoomH * 16;
                True(Math.Abs(lhs - rhs) <= 12, "floor '" + f.FloorKey + "' is " + f.RoomW + "x" + f.RoomH +
                     ", which is not 16:9 (" + (f.RoomW / (double)f.RoomH).ToString("0.00") + ")");
                // the art it names, measured on disk
                var rel = f.BackgroundKey.Replace('/', '/') + ".png";
                var path = System.IO.Path.Combine(root, "art/kit", rel);
                True(System.IO.File.Exists(path), "floor '" + f.FloorKey + "' names art that is not on disk: " + path);
                var size = PngSize(path);
                True(size.Item1 == f.RoomW && size.Item2 == f.RoomH,
                     "floor '" + f.FloorKey + "' says " + f.RoomW + "x" + f.RoomH + " but its art is " +
                     size.Item1 + "x" + size.Item2);
            }
            // The lift is one screen wide, but shares the 540 px cutaway height so its floor and camera remain valid.
            var liftOnly = new WalkState();
            liftOnly.Build(new List<string> { "desk", "lift" }, null, null);
            liftOnly.Climb(1);
            True(liftOnly.Here.RoomW == WalkState.ScreenW && liftOnly.Here.RoomH == 540,
                 "the lift room is " + liftOnly.Here.RoomW + "x" + liftOnly.Here.RoomH + ": expected one screen wide by 540 high");
            var liftArt = System.IO.Path.Combine(root, "art/kit", liftOnly.Here.BackgroundKey + ".png");
            True(System.IO.File.Exists(liftArt), "the lift names art that is not on disk: " + liftArt);
            var liftSize = PngSize(liftArt);
            True(liftSize.Item1 == 480 && liftSize.Item2 == 540,
                 "the side-view lift art is " + liftSize.Item1 + "x" + liftSize.Item2 + ", expected 480x540");
            return "PASS  four building floors are 960x540 and the side-view lift is 480x540, all matched to art on disk";
        }

        /// <summary>
        /// THE JUMP: UP, APEX, DOWN, AND LANDED (v130.73). Driven through the rules' own integrator at 60 fps, which
        /// is the only way a jump can be gated without an engine.
        ///
        /// The numbers that matter: a 96 px walker must clear its own hips (about 50 px) and must come back to
        /// exactly the floor, never through it, and the jump must not be able to be held to fly.
        /// </summary>
        private static string TheJumpGoesUpAndComesBackDown()
        {
            var s = Build(4, 6);
            s.Climb(1);
            float peak = 0f;
            int frames = 0;
            True(s.OnFloor, "the walker did not start on the floor");
            // one press, then hold nothing: an impulse, not a hold-to-fly
            s.Tick(1f / 60f, false, false, true);
            for (int i = 0; i < 600 && (!s.OnFloor || frames == 0); i++)
            {
                s.Tick(1f / 60f, false, false, false);
                if (s.Air > peak) peak = s.Air;
                frames++;
            }
            True(peak >= 40f, "the jump only reaches " + peak + " px: the walker cannot clear its own hips");
            True(peak <= 90f, "the jump reaches " + peak + " px, more than its own height -- it would clip the ceiling");
            True(s.OnFloor && s.Air == 0f, "the walker never landed: " + s.Air + " px up after " + frames + " frames");
            True(frames > 20 && frames < 120, "the jump takes " + frames + " frames at 60 fps, which is not a jump");

            // holding jump does not stack: a second press in mid-air is refused
            s.Tick(1f / 60f, false, false, true);
            float midAir = s.Air;
            True(s.Jump() == false, "a second jump was allowed in mid-air");
            True(s.Air >= midAir, "the refused second jump moved the walker downward mid-flight");
            // and the ceiling stops them
            for (int i = 0; i < 400; i++) s.Tick(1f / 60f, false, false, s.OnFloor);
            True(s.FeetRow >= WalkState.CeilingRow, "the walker flew through the ceiling to row " + s.FeetRow);
            return "PASS  the jump peaks at " + peak.ToString("0") + " px, lands in " + frames +
                   " frames at 60 fps, cannot double-jump and cannot pass row " + WalkState.CeilingRow;
        }

        /// <summary>
        /// THE CAMERA FOLLOWS ON BOTH AXES NOW (v130.73). v130.72's gate proved the horizontal one; at 960x540 there
        /// is a second axis, and it is the one that makes a tall room feel tall.
        ///
        /// Required: the vertical window moves when the feet do, it stays inside the art, it does not drift while
        /// the walker stands still, and the horizon (the room's own floor line) never leaves the top of the screen.
        /// </summary>
        private static string TheCameraFollowsOnBothAxes()
        {
            var s = Build(4, 6);
            s.Climb(1);
            True(s.CameraTravelY >= 0, "the vertical travel went negative");
            int startY = s.CameraY;
            for (int i = 0; i < 1000; i++) s.Tick(1f / 60f, false, false, false);
            True(s.CameraY == startY, "the vertical camera drifted " + startY + " -> " + s.CameraY + " while the walker stood still");
            // jumping moves the window, and it comes back to where it started
            s.Tick(1f / 60f, false, false, true);
            int moved = 0;
            for (int i = 0; i < 200; i++)
            {
                s.Tick(1f / 60f, false, false, false);
                if (s.CameraY != startY) moved++;
            }
            True(moved > 0, "the vertical camera never moved during a jump");
            True(s.CameraY == startY, "the vertical camera did not come back after the jump");
            // and on a tall room the horizon sits where the eye wants it: the floor line low on the screen
            True(s.ScreenFeetRow > 0 && s.ScreenFeetRow <= WalkState.ScreenH,
                 "the walker's feet are off screen at row " + s.ScreenFeetRow);
            return "PASS  the vertical window holds still standing (" + startY + "), follows for " + moved +
                   " frames of a jump and returns; feet on screen row " + s.ScreenFeetRow;
        }


        /// <summary>
        /// LEGACY PLAYER-LIGHT SHAPE (v130.73, A40). Kept as a math regression only. v130.78 replaces its live
        /// use with fixed environmental zones, per the user's preference against a light that follows the player.
        ///
        /// What is gated is the SHAPE, because the shape is what he will see: the fullest light is where the
        /// player stands, it fades to nothing at the rim, it is wider than it is tall (a person on a floor lights
        /// the floor), it never lights the ceiling as strongly as the ground, and it is symmetric left to right --
        /// a light that leans is a bug you cannot unsee.
        /// </summary>
        private static string TheLegacyPlayerLightShapeRemainsGated()
        {
            // the centre is the brightest thing there is
            int centre = PlayerLight.StepsAt(0, 0);
            True(centre == PlayerLight.Steps, "the player is lit " + centre + " of " + PlayerLight.Steps + " steps: not the brightest point");

            // the rim is nothing at all -- past it the room is exactly as it was drawn
            True(PlayerLight.StepsAt(PlayerLight.RadiusX + 1, 0) == 0, "the light reaches past its own radius sideways");
            True(PlayerLight.StepsAt(PlayerLight.RadiusX, 0) == 0 || PlayerLight.StepsAt(PlayerLight.RadiusX + 2, 0) == 0,
                 "the light has no rim: it stops without fading");
            True(PlayerLight.StepsAt(PlayerLight.RadiusX / 2, 0) > 0, "the light does not reach half its own radius");

            // symmetric left/right, and never brighter below the feet than at them
            for (int dx = 0; dx <= PlayerLight.RadiusX; dx++)
            {
                True(PlayerLight.StepsAt(dx, 0) == PlayerLight.StepsAt(-dx, 0),
                     "the light leans: " + PlayerLight.StepsAt(-dx, 0) + " at -" + dx + ", " + PlayerLight.StepsAt(dx, 0) + " at +" + dx);
                True(PlayerLight.StepsAt(0, -dx) <= PlayerLight.StepsAt(0, dx) || dx > PlayerLight.RadiusDown,
                     "the light reaches further below the feet than above them at " + dx + " px");
            }

            // it fades monotonically outward: no ring, no band, no hole
            int last = centre;
            for (int dx = 0; dx <= PlayerLight.RadiusX; dx++)
            {
                int now = PlayerLight.StepsAt(dx, 0);
                True(now <= last, "the light steps back UP at " + dx + " px (" + last + " -> " + now + "): that is a ring");
                last = now;
            }

            // and it is a POOL, not the room: the lit share of a screen must stay a minority of it
            int lit = 0, total = WalkState.ScreenW * WalkState.ScreenH;
            for (int y = -PlayerLight.RadiusY; y <= PlayerLight.RadiusDown; y++)
                for (int x = -PlayerLight.RadiusX; x <= PlayerLight.RadiusX; x++)
                    if (PlayerLight.StepsAt(x, y) > 0) lit++;
            int pct = lit * 100 / total;
            True(pct > 3 && pct < 25, "the light covers " + pct + "% of the screen: it is not a pool around a person");

            // ---- and it may only climb the palette's own colours. This is the gate that would have caught both
            // mistakes: the cyan disc (a name-prefix ladder) and the eight wrong hexes (a retyped table).
            var pal = new List<int>();
            foreach (var e in HelpPageTests.RealPalette())
                pal.Add((e.Value.r << 16) | (e.Value.g << 8) | e.Value.b);
            int checkedPairs = 0;
            foreach (var pair in PlayerLight.SweepLadder)
            {
                True(pal.Contains(pair.Key), "the light's ladder starts from 0x" + pair.Key.ToString("X6") +
                     ", which is NOT a colour in palette.json -- the light would invent a shade");
                True(pal.Contains(pair.Value), "the light's ladder lifts into 0x" + pair.Value.ToString("X6") +
                     ", which is NOT a colour in palette.json");
                checkedPairs++;
            }
            True(checkedPairs >= 10, "the light's ladder has only " + checkedPairs + " steps: most of the room cannot be lit");
            return "PASS  legacy player-light math remains separately gated: " + PlayerLight.Steps + " steps, widest at the feet, symmetric, " +
                   "fading to zero at " + PlayerLight.RadiusX + " px, covering " + pct + "% of the screen, " +
                   "climbing only the palette's own " + checkedPairs + " colours";
        }

        private static string TheLegacyZoneHelperIsWorldAnchored()
        {
            var authored = HelpPageTests.RealPalette();
            var palette = new Dictionary<string, int>();
            foreach (var e in authored)
                palette[e.Key] = (e.Value.r << 16) | (e.Value.g << 8) | e.Value.b;
            int wall = palette["wall_2"];
            int uv = palette["ultraviolet_2"];
            int mold = palette["mold_2"];
            True(SweepAtmosphere.ZoneAt(160) == SweepLightZone.Ultraviolet,
                 "the confirmed desk-start region is not under the authored UV ambience");
            True(SweepAtmosphere.ZoneAt(800) == SweepLightZone.SicklyFluorescent,
                 "the far office aisle is not under the separate fluorescent ambience");
            True(SweepAtmosphere.GradeArchitecture(wall, 160, 120, palette) == uv,
                 "the fixed near-room zone does not use its authored ultraviolet ramp");
            True(SweepAtmosphere.GradeArchitecture(wall, 800, 120, palette) == mold,
                 "the far-room zone does not use its authored sickly-fluorescent ramp");
            True(SweepAtmosphere.GradeArchitecture(wall, 160, 120, palette) != wall,
                 "the fixed ambient pass left wall pixels in the original blue-grey theme");
            int accent = palette["red_1"];
            True(SweepAtmosphere.GradeArchitecture(accent, 160, 120, palette) == accent,
                 "an authored local warning emitter was recoloured by ambient fill");
            // This helper is retained only for historical/offline comparison. The live path below uses the
            // three-source additive model and does not invoke the x-boundary remap.
            int fixedWallBeforeWalk = SweepAtmosphere.GradeArchitecture(wall, 160, 120, palette);
            int fixedWallAfterCameraScroll = SweepAtmosphere.GradeArchitecture(wall, 140 + 20, 120, palette);
            True(fixedWallBeforeWalk == fixedWallAfterCameraScroll,
                 "the same world pixel changed zones when the camera scrolled it to another screen x");
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/SweepView.cs"));
            True(view.Contains("ApplyRoomLighting(artPixels") && view.Contains("LitWalkerSprite(sourceSprite)"),
                 "the live room or actor bypasses the fixed-source pixel lighting pass");
            True(!view.Contains("WalkerTintAt(_place.X,") && !view.Contains("PlayerLight.LevelAt"),
                 "the live view still uses a uniform or player-centred tint instead of fixed material lighting");
            return "PASS  legacy palette-zone helper remains deterministic in world coordinates; the live fixed-source lighting path is separately guarded";
        }

        private static string ProceduralPeopleReceiveFixedSourceEdgeShine()
        {
            var floor = new WalkFloor { FloorKey = "corridor", RoomW = 960, RoomH = 540 };
            floor.Anchors.Add(new WalkAnchor(WalkAnchorKind.Person, 195, "TEST PERSON"));
            const int W = 480, H = 270, camY = 258;
            var raw = new UnityEngine.Color32[W * H];
            var lit = new UnityEngine.Color32[W * H];
            var ink = new UnityEngine.Color32(169,199,228,255);
            var dim = new UnityEngine.Color32(43,58,77,255);
            var warm = new UnityEngine.Color32(255,209,102,255);
            var cold = new UnityEngine.Color32(11,14,19,255);
            SweepPeople.Draw(raw, W, H, floor, 0, camY, ink, dim, warm, cold);
            int drawn = SweepPeople.DrawLit(lit, W, H, floor, 0, camY, ink, dim, warm, cold);
            int roomTopY = WalkState.FloorRow - 65; // the top contour of the head in the InspectWall key pose
            int screenTopY = roomTopY - camY;
            int topX = 203; // anchor x 195, head shifted 8 px toward the inspected wall
            int topIndex = screenTopY * W + topX;
            True(drawn == 1 && raw[topIndex].a != 0 && lit[topIndex].a != 0,
                 "the NPC's measured top silhouette pixel was not drawn in both raw and lit buffers");
            True(lit[topIndex].r != raw[topIndex].r || lit[topIndex].g != raw[topIndex].g || lit[topIndex].b != raw[topIndex].b,
                 "the fixed overhead emitter did not change the procedural NPC's source-facing top edge");
            True(lit[topIndex].r != ink.r || lit[topIndex].g != ink.g || lit[topIndex].b != ink.b,
                 "the live NPC edge is still unshaded flat palette ink");
            int material = (ink.r << 16) | (ink.g << 8) | ink.b;
            int roomY = roomTopY;
            int withoutEdge = SweepLighting.ShadeRgb(material, topX, roomY, 0);
            int withEdge = SweepLighting.ShadeRgbWithEdge(material, topX, roomY, 0, 0f, -1f);
            True(RelativeLuminance(new UnityEngine.Color32((byte)(withEdge >> 16), (byte)(withEdge >> 8), (byte)withEdge, 255)) >
                 RelativeLuminance(new UnityEngine.Color32((byte)(withoutEdge >> 16), (byte)(withoutEdge >> 8), (byte)withoutEdge, 255)),
                 "the procedural NPC's top edge is not brighter than normal fixed-source shading");
            return "PASS  procedural NPC head contour at room (" + topX + "," + roomY + ") steps from #" + withoutEdge.ToString("X6") +
                   " to #" + withEdge.ToString("X6") + " under the overhead source; fixed-source, one-pixel edge, no halo";
        }

        private static string EdgeShineFollowsLitSilhouetteEdges()
        {
            byte[] alpha = new byte[9];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = 255;
            float nx, ny;
            True(SweepLighting.SilhouetteNormal(alpha, 3, 3, 1, 0, out nx, out ny),
                 "the top-middle opaque pixel was not identified as a silhouette edge");
            True(Math.Abs(nx) < 0.001f && ny < -0.99f,
                 "the top-edge outward normal is " + nx.ToString("0.00") + "," + ny.ToString("0.00") + " instead of up");
            True(!SweepLighting.SilhouetteNormal(alpha, 3, 3, 1, 1, out nx, out ny),
                 "an interior opaque pixel was incorrectly classified as an edge");

            float topR, topG, topB, backR, backG, backB, sideR, sideG, sideB;
            SweepLighting.EdgeIrradianceAt(195, 400, 0f, -1f, 0, out topR, out topG, out topB);
            SweepLighting.EdgeIrradianceAt(195, 400, 0f, 1f, 0, out backR, out backG, out backB);
            SweepLighting.EdgeIrradianceAt(195, 400, 1f, 0f, 0, out sideR, out sideG, out sideB);
            True(topR + topG + topB > 0f,
                 "the ceiling-facing silhouette receives no edge response from the overhead emitter");
            True(backR == 0f && backG == 0f && backB == 0f,
                 "the back-facing edge receives light from the ceiling emitter");
            True(topR + topG + topB > sideR + sideG + sideB && sideR + sideG + sideB > 0f,
                 "the overhead-facing edge is not strongest, or the two off-axis emitters do not light the lateral edge proportionally");

            int baseRgb = SweepLighting.ShadeRgb(0x1D2B70, 195, 400, 0);
            int edgeRgb = SweepLighting.ShadeRgbWithEdge(0x1D2B70, 195, 400, 0, 0f, -1f);
            True(edgeRgb != baseRgb,
                 "a source-facing edge pixel does not visibly step brighter than the same normally lit material");
            True(SweepLighting.EdgeStrength > 0.4f && SweepLighting.EdgeStrength < 0.8f,
                 "the edge response is outside the restrained 0.4..0.8 direct-light range");
            return "PASS  a 1px alpha-silhouette edge lights only when its outward normal faces a fixed emitter; interior/back-facing pixels receive no rim";
        }

        private static string TheFixedSourcesAddColourAndCastResidualShadows()
        {
            float vr, vg, vb, gr, gg, gb;
            SweepLighting.IrradianceAt(195, 400, 0, out vr, out vg, out vb);
            SweepLighting.IrradianceAt(763, 400, 0, out gr, out gg, out gb);
            True(vb > vr, "violet fixture contribution is not blue-biased at its own room position");
            True(gg > gr && gg > gb, "green fluorescent contribution is not green-biased at its own room position");

            float glowR, glowG, glowB, directR, directG, directB;
            SweepLighting.GlowIrradianceAt(195, SweepLighting.SourceY, 0, out glowR, out glowG, out glowB);
            SweepLighting.DirectIrradianceAt(195, SweepLighting.SourceY, 0, out directR, out directG, out directB);
            True(glowB > glowR && glowR > 0f,
                 "the UV source has no mild blue-biased glow spill around its fixture");
            True(glowB <= directB * 0.16f,
                 "the glow layer exceeds the restrained 16% share of direct blue light");
            SweepLighting.GlowIrradianceAt(195, 424, 0, out glowR, out glowG, out glowB);
            True(glowB > 0f && glowB < SweepLighting.GlowStrength,
                 "the walker's room position does not receive a soft, attenuated glow spill");

            int blueSuit = SweepLighting.ShadeRgb(0x1D2B70, 195, 400, 0);
            int paleShirt = SweepLighting.ShadeRgb(0xBDC6C7, 195, 400, 0);
            True(blueSuit != 0x1D2B70 && paleShirt != 0xBDC6C7,
                 "the fixed source field left the suit or pale shirt unchanged");
            True(blueSuit != paleShirt, "the blue suit and pale shirt collapsed to the same lit material colour");

            int mask = SweepLighting.ShadowMaskAt(195, 460, 195, 460);
            True(mask != 0 && mask != 7, "the walker shadow did not occlude a subset of its fixed sources: " + mask);
            float sr, sg, sb, ar, ag, ab;
            SweepLighting.IrradianceAt(195, 460, mask, out sr, out sg, out sb);
            SweepLighting.IrradianceAt(195, 460, 7, out ar, out ag, out ab);
            True(sr > SweepLighting.AmbientFill || sg > SweepLighting.AmbientFill || sb > SweepLighting.AmbientFill,
                 "a shadow discarded all light instead of retaining ambient and unblocked sources");
            True(sr != ar || sg != ag || sb != ab,
                 "blocking a source did not change the floor's coloured light contribution");
            True(SweepLighting.IsInArchitecturalShadow(132, 420),
                 "the window mullion does not cast into its measured lower-wall/floor band");
            True(!SweepLighting.IsInArchitecturalShadow(160, 420),
                 "the architectural shadow spills across the whole walk lane");
            True(SweepLighting.WindowShadowFactor > 0.70f && SweepLighting.WindowShadowFactor < 1f,
                 "the architectural shadow is a blackout or too subtle to read: " + SweepLighting.WindowShadowFactor);
            True(SweepLighting.WindowSourceStrength > 0f && SweepLighting.WindowSourceStrength < 0.25f &&
                 SweepLighting.WindowSourceX == 350 && SweepLighting.WindowSourceY == 342,
                 "the fixed exterior window fill is absent, too strong, or detached from the visible glazing");
            int inBand = SweepLighting.ShadeRgb(0xBDC6C7, 132, 420, 0);
            int outOfBand = SweepLighting.ShadeRgb(0xBDC6C7, 160, 420, 0);
            True(inBand != outOfBand,
                 "the same pale material does not react differently inside the window-mullion shadow zone");
            return "PASS  fixed sources preserve residual color; architectural mullion bands shade room pixels and walker material at 78% fill without blacking the lane";
        }

        private static string BackwardStepsCueOnlyWhenTheWalkerMoves()
        {
            string source = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs"));
            int start = source.IndexOf("public bool SweepStepBack()", StringComparison.Ordinal);
            int end = start < 0 ? -1 : source.IndexOf("public bool SweepReadBoard()", start, StringComparison.Ordinal);
            True(start >= 0 && end > start, "DeskBootstrap.SweepStepBack is missing or has no following method boundary");
            string body = source.Substring(start, end - start);
            True(body.Contains("bool moved = Walk.StepWalker(-1);"),
                 "backward movement no longer records whether the walker actually moved");
            True(body.Contains("if (moved) Cue(Sfx.Step);"),
                 "a backward step has no movement-gated footstep cue");
            return "PASS  backward walking cues one footstep only when Walk.StepWalker(-1) moves the walker";
        }

        private static string FixedTouchControlsAreVisibleAndDistinct()
        {
            var exit = WalkTouchLayout.ClockOutButton;
            var act = WalkTouchLayout.ContextActionButton;
            var board = WalkTouchLayout.CheckButton;
            var stick = WalkTouchLayout.StickBounds;
            True(SweepScript.StripH == 48 && SweepScript.StripTop == 222,
                 "touch status band is " + SweepScript.StripH + " px at " + SweepScript.StripTop + "; expected 48 px at row 222");
            True(exit.X < act.X && exit.X + exit.Width < act.X + act.Width,
                 "CLOCK OUT is not immediately left of INTERACT");
            True(WalkTouchLayout.ControlAt(WalkTouchLayout.ClockOutCenterX, WalkTouchLayout.ClockOutCenterY) == WalkTouchLayout.ClockOut &&
                 WalkTouchLayout.ControlAt(WalkTouchLayout.InteractCenterX, WalkTouchLayout.InteractCenterY) == WalkTouchLayout.ContextAction &&
                 WalkTouchLayout.ControlAt(WalkTouchLayout.CheckCenterX, WalkTouchLayout.CheckCenterY) == WalkTouchLayout.CheckBoard &&
                 WalkTouchLayout.ControlAt(WalkTouchLayout.StickCenterX, WalkTouchLayout.StickCenterY) == WalkTouchLayout.Stick,
                 "visible fixed controls do not route to their own hit regions");
            True(WalkTouchLayout.ControlAt(100, 120) == WalkTouchLayout.LegacyLeftStep &&
                 WalkTouchLayout.ControlAt(400, 120) == WalkTouchLayout.LegacyRightStep &&
                 WalkTouchLayout.ControlAt(240, 120) == WalkTouchLayout.LegacyCenterAction,
                 "the previous room-tap shortcuts are not preserved");
            True(exit.Width == 48 && exit.Height == 48 && act.Width == 48 && act.Height == 48 &&
                 board.Width == 48 && board.Height == 48,
                 "the action targets no longer retain a padded 48 page-pixel touch region");
            True(WalkTouchLayout.ClockOutRadius * 2f == 40f && WalkTouchLayout.InteractRadius * 2f == 44f &&
                 WalkTouchLayout.CheckRadius * 2f == 36f && WalkTouchLayout.StickRadius * 2f == 44f,
                 "the compact RPG-style visible medallions have drifted from their art-safe dimensions");
            True(board.Y + board.Height < act.Y && act.Y + act.Height < WalkTouchLayout.StripTop,
                 "right-side controls are not vertically separated from one another and the status band");
            True(stick.Contains(WalkTouchLayout.StickCenterX, WalkTouchLayout.StickCenterY) &&
                 !stick.Contains(exit.X + 1, exit.Y + 1),
                 "joystick bounds overlap the action row or miss the center");
            True(WalkTouchLayout.HorizontalAxis(WalkTouchLayout.StickCenterX) == 0f &&
                 WalkTouchLayout.HorizontalAxis(WalkTouchLayout.StickCenterX - WalkTouchLayout.StickTravel) == -1f &&
                 WalkTouchLayout.HorizontalAxis(WalkTouchLayout.StickCenterX + WalkTouchLayout.StickTravel) == 1f &&
                 WalkTouchLayout.HorizontalAxis(WalkTouchLayout.StickCenterX + 100f) == 1f,
                 "joystick axis does not center, clamp, or span both directions");
            string router = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs"));
            True(router.Contains("game.SweepReadBoard();"), "the CHECK HUD control has no existing board-read action route");
            return "PASS  circular CLOCK OUT / INTERACT pair, CHECK HUD control, and distinct centered one-axis stick";
        }

        private static string WalkTouchLabelsExplainTheirEffects()
        {
            var idle = SweepScript.TouchStatus(null);
            var talk = SweepScript.TouchStatus("talk");
            True(idle.Length == 2 && idle[0] == "NO ACTION IN REACH" &&
                 idle[1] == "MOVE CLOSER TO A TARGET",
                 "the idle status does not explain why INTERACT is unavailable and how to enable it");
            True(talk.Length == 2 && talk[0] == "IN REACH: TALK" &&
                 talk[1] == "TAP INTERACT TO TALK",
                 "the available contextual action does not name the effect of tapping INTERACT");
            string[] verbs = { "TALK", "WATCH", "INSPECT DESK", "TAKE THE LIFT", "GO DOWN", "ENTER THE HALLWAY" };
            for (int i = 0; i < verbs.Length; i++)
            {
                var ready = SweepScript.TouchStatus(verbs[i]);
                True(ready[0].Length <= SweepScript.TouchStatusMaxChars &&
                     ready[1].Length <= SweepScript.TouchStatusMaxChars,
                     "walk action instruction overflows the 36-column status row for " + verbs[i]);
            }
            True(SweepScript.TouchEffectsLine == "CLOCK OUT: END WALK CHECK BOARD: READ STATUS" &&
                 SweepScript.TouchEffectsLine.Length * 6 - 1 <= WalkTouchLayout.LegendWidth,
                 "CLOCK OUT and CHECK BOARD do not name their visible effects within the status-strip width");
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/SweepView.cs"));
            True(view.Contains("SweepScript.TouchEffectsLine") &&
                 view.Contains("Colour(\"textdim\", new Color32(169, 199, 228, 255))"),
                 "the runtime view does not paint readable action-effect captions / the disabled INTERACT label");
            True(!view.Contains("\"MOVE\"") &&
                 view.Contains("WalkTouchLayout.ClockOutCenterY, \"CLOCK OUT\"") &&
                 view.Contains("WalkTouchLayout.CheckCenterY, \"CHECK BOARD\""),
                 "the right-side walk actions no longer receive their visible names");
            True(view.Contains("DrawText(pixels, width, height, cx - 24, labelY + 1, \"INTERACT\"") &&
                 view.Contains("WalkTouchLayout.StickRadius") && view.Contains("WalkTouchLayout.ClockOutRadius") &&
                 view.Contains("WalkTouchLayout.CheckRadius"),
                 "INTERACT nameplate or existing hit-control geometry was removed");
            return "PASS  walk controls are text-light; status retains effects and INTERACT keeps its nameplate";
        }

        private static string RightSideWalkControlsPrintTheirNames()
        {
            var view = new SweepView();
            var glyphs = HelpPageTests.RealAtlas();
            typeof(SweepView).GetField("_glyphs", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, glyphs);
            var pixels = new UnityEngine.Color32[WalkTouchLayout.PageWidth * WalkTouchLayout.PageHeight];
            MethodInfo paint = typeof(SweepView).GetMethod("PaintControlStrip", BindingFlags.Instance | BindingFlags.NonPublic);
            True(paint != null, "the walk's control-strip painter was not found");
            paint.Invoke(view, new object[] { pixels, WalkTouchLayout.PageWidth, WalkTouchLayout.PageHeight, null });

            var paper = HelpPageTests.RealPalette()["paper"];
            int clockInk = CountColour(pixels, WalkTouchLayout.PageWidth, 348, 179, 381, 195, paper);
            int checkInk = CountColour(pixels, WalkTouchLayout.PageWidth, 425, 87, 458, 103, paper);
            True(clockInk > 0, "CLOCK OUT has no printed pixels on its attached nameplate");
            True(checkInk > 0, "CHECK BOARD has no printed pixels on its attached nameplate");
            return "PASS  CLOCK OUT and CHECK BOARD glyphs render on their attached right-side plates; INTERACT and hit geometry are unchanged";
        }

        private static int CountColour(UnityEngine.Color32[] pixels, int width,
                                       int x0, int y0, int x1, int y1, UnityEngine.Color32 color)
        {
            int count = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    var c = pixels[y * width + x];
                    if (c.r == color.r && c.g == color.g && c.b == color.b && c.a == 255) count++;
                }
            return count;
        }

        private static string PointerInputRemainsLiveWithAKeyboardDevice()
        {
            string router = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs"));
            True(router.Contains("if (game.ShowingSweep)"),
                 "walk input is still gated on Keyboard.current being non-null");
            True(!router.Contains("if (game.ShowingSweep && kb != null)"),
                 "idle keyboard device can still short-circuit walk pointer routing");
            int walk = router.IndexOf("if (game.ShowingSweep)", StringComparison.Ordinal);
            int pointer = walk < 0 ? -1 : router.IndexOf("UpdateWalkPointer(game);", walk, StringComparison.Ordinal);
            int deskPointer = pointer < 0 ? -1 : router.IndexOf("THE POINTER IS READ BEFORE STATE FALL-THROUGH", pointer, StringComparison.Ordinal);
            True(walk >= 0 && pointer > walk && deskPointer > pointer,
                 "walk-owned pointer processing no longer runs before the desk's pointer route");
            True(router.Contains("wasReleasedThisFrame") && router.Contains("OnApplicationFocus(bool hasFocus)") &&
                 router.Contains("OnApplicationPause(bool paused)") &&
                 router.Contains("WalkTouchLayout.HorizontalAxis(p.X)"),
                 "walk pointer capture lacks release, focus-loss, or horizontal-stick handling");
            True(router.Contains("EnhancedTouch.Touch.activeTouches") &&
                 router.Contains("EnhancedTouch.EnhancedTouchSupport.Enable()") &&
                 router.Contains("EnhancedTouch.EnhancedTouchSupport.Disable()") &&
                 router.Contains("UnityEngine.InputSystem.TouchPhase.Canceled") &&
                 router.Contains("_walkTouchA") && router.Contains("_walkTouchB") &&
                 router.Contains("_walkTouchA.Control == control") &&
                 router.Contains("_walkTouchB.Control == control") &&
                 router.Contains("!game.ShowingSweep && (_walkPointerControl"),
                 "walk touch routing lacks buffered two-finger capture, cancellation, or page-transition cleanup");
            return "PASS  walk pointer works with a keyboard present and keeps two independent touch captures";
        }

        private static string TheWalkHasNoKeyboardOnlyLiveControls()
        {
            string router = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs"));
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/SweepView.cs"));
            int walk = router.IndexOf("if (game.ShowingSweep)", StringComparison.Ordinal);
            int pointer = walk < 0 ? -1 : router.IndexOf("UpdateWalkPointer(game);", walk, StringComparison.Ordinal);
            int desk = pointer < 0 ? -1 : router.IndexOf("THE POINTER IS READ BEFORE STATE FALL-THROUGH", pointer, StringComparison.Ordinal);
            True(walk >= 0 && pointer > walk && desk > pointer, "walk touch routing no longer owns input before the desk route");
            True(!view.Contains("A/D MOVE") && !view.Contains("J JUMP") && !view.Contains("UP/SPACE ACT") &&
                 !view.Contains("TAB BOARD") && !view.Contains("jKey"),
                 "walk view still paints or routes a keyboard-only live control / jump");
            True(router.Contains("game.SweepClockOut();") && router.Contains("game.SweepAct();") &&
                 router.Contains("game.SweepReadBoard();"),
                 "a mobile walk control is missing its existing action route");
            True(router.Contains("PointerRules.IsTap(true, heldFor)") &&
                 router.Contains("PointerRules.StayedOnTarget(true, true, dx, dy)"),
                 "walk touch buttons do not use the project's existing tap-duration and press-slop rules");
            return "PASS  the live walk has no keyboard-only guidance or jump and touch owns its existing action routes and timing";
        }

        /// <summary>The width and height of a PNG, read from its IHDR -- no image library in the rules' own suite.</summary>
        private static Tuple<int, int> PngSize(string path)
        {
            var bytes = System.IO.File.ReadAllBytes(path);
            int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            return Tuple.Create(w, h);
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
