// HR//0D -- THE WALK IS A PLACE (v130.70, A40). Pure C#: no UnityEngine references.
// Owner: Agent (rules layer). Every number here is measured from the shipped art, not chosen to look tidy.
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    /// <summary>
    /// WHERE THE FEET ARE. The after-shift walk used to be a slideshow: SPACE turned a page, and the player's
    /// only motion was from one caption to the next. His words, 2026-11-25: *"during routine walk, can we allow
    /// the player to walk or to use the elevation when they want?"* and then *"can the player look around?"*
    ///
    /// This class is the answer, and it is deliberately PURE: the view reads it, the arrow keys write it, and a
    /// headless gate can drive a whole building through it without an engine. It holds no clock -- walking is
    /// the player's own pace, which is the whole point of the request.
    ///
    /// COORDINATES. `X` is the walker's feet in canvas pixels, left to right, 0..479, the same space the floor
    /// art is drawn in. The floor line is a constant here because it is a property of the ART: every room's
    /// floor band was measured at canvas rows 226..262, with nothing drawn below it in any room.
    /// </summary>
    public enum WalkFace
    {
        Left = -1,
        Right = 1
    }

    /// <summary>What is at a place on the floor. Nothing here is drawn yet -- it is where the rule says a thing IS.</summary>
    public enum WalkAnchorKind
    {
        Person,     // somebody to talk to: a real employee, or one of the machines wearing a face
        Desk,       // inspect your own workstation at the start; the room art paints it
        Lift,       // the elevation: stands at the right end of every floor but your own
        Stairs,     // the way back down, from any floor that is not the ground
        Door        // work-room exit into the required hallway/elevator lobby
    }

    /// <summary>One authored environmental-action silhouette for a sparse after-hours scene.</summary>
    public enum WalkFigurePose
    {
        InspectWall = 0,
        Huddle = 1,
        RepairServer = 2
    }

    /// <summary>A slow, deliberately interrupted action cycle for a machine impersonating a coworker.</summary>
    public enum WalkFigureAction
    {
        Work = 0,
        Listen = 1,
        LookBack = 2,
        Reach = 3,
        Withdraw = 4,
        Freeze = 5
    }

    /// <summary>
    /// ONE THING STANDING ON A FLOOR. `X` is where its feet are; `Reach` is how close the walker has to be
    /// before it can be used, in canvas px. Talking and using the lift are the same interaction with a
    /// different word on the strip, so they share one type. People also carry a visible pose, facing and
    /// contextual action so the room can stage them against a real affordance rather than painting an idle crowd.
    /// </summary>
    public sealed class WalkAnchor
    {
        public WalkAnchorKind Kind;
        public int X;
        public int Reach = 18;
        public string Name;      // a person's name, or the floor's label for a door/lift
        public bool IsMachine;   // only ever true for a Person
        public WalkFigurePose Pose;
        public WalkFigureAction Action = WalkFigureAction.Work;
        public int Facing = 1;   // -1 = left, +1 = right
        public int RoamHomeX;
        public int RoamRange;
        public float RoamSpeed;  // maximum intentional crawl speed, in room pixels per second
        public float RoamPosition;
        public float RoamOffsetSeconds;
        public float ActionOffsetSeconds;
        public float AnimationPhase;
        public float RoamPausedTime;
        public float ActionPausedTime;

        public WalkAnchor(WalkAnchorKind kind, int x, string name)
        {
            Kind = kind; X = x; Name = name;
            Pose = WalkFigurePose.InspectWall;
        }

        public string Verb
        {
            get
            {
                switch (Kind)
                {
                    case WalkAnchorKind.Person: return IsMachine ? "WATCH" : "TALK";
                    case WalkAnchorKind.Desk: return "INSPECT DESK";
                    case WalkAnchorKind.Lift: return "TAKE THE LIFT";
                    case WalkAnchorKind.Stairs: return "GO DOWN";
                    default: return "ENTER THE HALLWAY";
                }
            }
        }
    }

    /// <summary>ONE FLOOR, as a place: where you start, where you may go, and what is standing there.</summary>
    public sealed class WalkFloor
    {
        public string FloorKey;              // desk / corridor / database / server / lift
        public string BackgroundKey;         // Resources/Art/Kit/sweep/sweep_<key>_<RoomW>x270
        /// <summary>
        /// HOW WIDE THIS FLOOR IS IN PIXELS -- and it is WIDER THAN THE SCREEN (v130.72, BUG-249).
        ///
        /// This is the number that was missing, and its absence is why he said the walk "has a character on the
        /// screen" instead of a camera: every room was 480 px and the screen is 480 px, so a whole floor fitted
        /// and a camera had nothing to travel over. The floors are 960 now -- two screens -- and the screen is a
        /// WINDOW into them. The lift is the one exception in width: 480 px across, but it still uses the same
        /// 540 px side-view height and floor datum so the player can stand on the same floor row.
        /// </summary>
        public int RoomW = 480;   // one screen by default; the wide floors set 960 in Build()
        /// <summary>The room's height in pixels. Walkable side-view rooms share the 540 px height.</summary>
        public int RoomH = 540;
        public int StartX;
        public int MinX, MaxX;               // the walkable span: the wall to the wall, measured in the art
        public readonly List<WalkAnchor> Anchors = new List<WalkAnchor>();

        public WalkAnchor Nearest(int x)
        {
            WalkAnchor best = null;
            int bestD = int.MaxValue;
            for (int i = 0; i < Anchors.Count; i++)
            {
                int d = Math.Abs(Anchors[i].X - x);
                if (d <= Anchors[i].Reach && d < bestD) { bestD = d; best = Anchors[i]; }
            }
            return best;
        }
    }

    /// <summary>
    /// THE PLAYER'S PLACE IN THE BUILDING, and the only class that moves them.
    ///
    /// It is a stack-free, saveable description of "where am I": floor index, X, which way I am facing. Every
    /// verb returns what happened so the caller can cue a sound or leave the strip alone, and NOTHING moves the
    /// player except a call into this class -- there is no teleport, no timer and no page turn that quietly
    /// relocates them, because a player who was never moved cannot be lost.
    /// </summary>
    public sealed class WalkState
    {
        /// <summary>
        /// THE FLOOR LINE: every fully reworked side-view room meets the floor at canvas row 460. This replaces
        /// the old 217/226 front-view row; the actor's drawn 72 px height places its feet exactly on that line.
        /// </summary>
        public const int FloorRow = 460;          // side-view: floor near bottom of 540h room (was 217 top-third front-view)
        /// <summary>
        /// WALKER SPRITE SOURCE IS 64x96; draw at 75% after the player's scale comparison. The art/camera crop
        /// is 1:1, so this explicitly yields a 48x72 room-pixel figure. Keep source dimensions for sprite slicing
        /// and use draw dimensions for feet placement and room-space sizing.
        /// </summary>
        public const float WalkerScale = 0.75f;
        public const int WalkerW = 64, WalkerH = 96;
        public const int WalkerDrawW = (int)(WalkerW * WalkerScale), WalkerDrawH = (int)(WalkerH * WalkerScale);
        /// <summary>How far one press moves the walker. 12 px is one and a half of the walker's own widths.</summary>
        public const int StepPx = 12;

        /// <summary>
        /// THE SCREEN IS A WINDOW INTO THE FLOOR (v130.72, BUG-249). This is the fix for the thing he asked for
        /// three times and that v130.71 answered with a nudge:
        ///
        ///   "I thought our idea is that the camera is the one that moves ... I thought our player could walk
        ///    and look around."   "I said it should be the player's camera that's supposed to move, not a
        ///    character on the screen."
        ///
        /// A camera needs somewhere to travel. The old floors were 480 px and the screen is 480 px, so there was
        /// nowhere -- and no amount of code can pan a painting that is exactly as wide as its own frame. The
        /// floors are 960 px now (`make_sweep_wide.py`), so:
        ///
        ///     CameraX  = clamp(X - ScreenW/2, 0, RoomW - ScreenW)
        ///     ScreenX  = X - CameraX
        ///
        /// The camera CENTRES the player and is clamped to the room, which is the standard follow used by every
        /// side-on game since the genre existed [1]. While the player is away from both walls, X changes and
        /// ScreenX stays put: the room moves under them, exactly as he described. At a wall the clamp takes over
        /// and the player walks toward the edge of the screen instead, which is what stops a camera showing the
        /// black outside the art.
        ///
        /// Deliberately NOT eased. A walk in this game is discrete steps on a repaint-per-step view, and a
        /// smooth camera that lands between pixels makes pixel art shimmer [2]. Whole-pixel snapping is the
        /// correct choice here, not a compromise.
        ///
        /// [1] dead zone / follow / clamp: the three-part rig in every 2D camera reference.
        /// [2] pixel-art cameras must snap to the pixel grid or render at native resolution.
        /// </summary>
        public const int ScreenW = 480;
        /// <summary>THE SCREEN IS 480x270 AND THE ROOM IS 960x540 (v130.73). The window is the phone; the room is
        /// the building. Both axes travel now, which is the whole of the difference between the postcard the walk
        /// used to be and a side-on platform view.</summary>
        public const int ScreenH = 270;
        public const int RoomH = 540;

        // ---- TERRARIA MOVEMENT (v130.73). His instruction, in his words: *"we should op for terraria style walk
        // instead and change the art used to suit what our needs want"*. Terraria's feel is three things and no
        // more: you accelerate rather than teleport, gravity is constant, and the jump is a fixed impulse you can
        // steer. Numbers below are in canvas px and px/s, chosen against the art: a 72 px drawn walker should clear its
        // own height with a little to spare, and the corridor's 44 px chairs are the smallest ledge a jump must
        // not get stuck on.
        public const float WalkSpeed = 120f;       // px/s; 25% faster after the desk-to-door route felt too long
        public const float Gravity = 900f;         // px/s^2
        public const float JumpSpeed = 300f;       // px/s upward impulse -> apex ~50 px, ~1 walker leg

        /// <summary>THE WALKER'S Y, measured UP from the floor: 0 means standing on it. `FeetRow` is the row the
        /// feet are on, which is `FloorRow` minus however high the jump is.</summary>
        public const int CeilingRow = 54;          // the lowest a jump can reach: under the room's beams

        /// <summary>
        /// THE VERTICAL WINDOW (v130.73). Same clamp as the horizontal one, in room rows: the window follows the
        /// feet, keeping them 3/4 of the way down the screen so there is more room revealed ABOVE than below --
        /// which is the whole point of standing on a floor in a tall room.
        ///
        /// While standing still the window does not move at all: `Air` is 0, the target row is constant, and a
        /// camera that drifts on a still player is nausea. A jump moves it only once the feet leave the
        /// dead band.
        /// </summary>
        public int CameraY
        {
            get
            {
                var f = Here;
                if (f == null) return 0;
                int travel = f.RoomH - ScreenH;
                if (travel <= 0) return 0;
                int want = FeetRow - (ScreenH * 3) / 4;
                if (want < 0) want = 0;
                if (want > travel) want = travel;
                return want;
            }
        }

        /// <summary>How far the window can travel vertically: 270 px on every 540 px side-view room.</summary>
        public int CameraTravelY { get { var f = Here; return f == null ? 0 : Math.Max(0, f.RoomH - ScreenH); } }

        /// <summary>The walker's feet as the player sees them, after the camera took its window.</summary>
        public int ScreenFeetRow { get { return FeetRow - CameraY; } }

        /// <summary>How far this floor's window has travelled from its left wall. 0 at the left end.</summary>
        public int CameraX
        {
            get
            {
                var f = Here;
                if (f == null) return 0;
                int travel = f.RoomW - ScreenW;
                if (travel <= 0) return 0;                       // a one-screen room (the lift) never pans
                int want = X - ScreenW / 2;
                if (want < 0) want = 0;
                if (want > travel) want = travel;
                return want;
            }
        }

        /// <summary>How far the camera CAN travel on this floor: 0 on the lift, 480 in the corridor.</summary>
        public int CameraTravel { get { var f = Here; return f == null ? 0 : Math.Max(0, f.RoomW - ScreenW); } }

        /// <summary>The walker's x as the player sees it, after the camera has taken its window.</summary>
        public int ScreenX { get { return X - CameraX; } }

        /// <summary>
        /// WHERE THE WINDOW IS, for a painter that needs to know before it draws: the camera's x on this floor,
        /// clamped so the window is always inside the art. Same number as `CameraX`; named for the view.
        /// </summary>
        public int CameraOrigin { get { return CameraX; } }

        /// <summary>Hard whole-building cap: the after-hours walk has at most two visible roster figures total.</summary>
        public const int MaxVisiblePeopleTotal = 2;
        /// <summary>Only one staged figure may occupy a floor; this is a per-room ceiling, not the whole cap.</summary>
        public const int MaxPeoplePerFloor = 1;

        /// <summary>How long a walked step takes to animate. Walking is the player's pace, not the game's clock.</summary>
        public const float StepSeconds = 0.09f;

        public int Floor;
        public int X;
        public WalkFace Face;

        /// <summary>Vertical speed, px/s, POSITIVE IS UP (v130.73). Zero while standing.</summary>
        public float VY;
        /// <summary>How far above the floor the walker is, in px, >= 0. Grows on a jump, falls under gravity.</summary>
        public float Air;

        /// <summary>The row the feet are on, in room pixels, top-down. Standing: FloorRow.</summary>
        public int FeetRow { get { return FloorRow - (int)System.Math.Round(Air); } }
        public bool OnFloor { get { return Air <= 0.01f; } }

        /// <summary>
        /// ONE TICK OF PHYSICS (v130.73). Called every frame by the view with the frame's delta; the rules own the
        /// integration so a headless gate can drive a whole jump without an engine -- which is the only way a jump
        /// can be gated at all.
        ///
        /// Returns true when the walker's POSITION changed, so the caller repaints only when there is something to
        /// repaint and never plays a footstep for a frame that did not move.
        /// </summary>
        public bool Tick(float dt, bool holdingLeft, bool holdingRight, bool jumpPressed)
        {
            if (dt <= 0f) return false;
            if (dt > 0.1f) dt = 0.1f;                 // a stalled frame must not teleport anybody through the floor
            bool moved = false;

            // horizontal: constant speed while held, no inertia. Terraria has inertia; a walk through an office
            // at 3 a.m. does not, and a slide would make the step sound a lie.
            var f = Here;
            if (f != null && (holdingLeft ^ holdingRight))
            {
                int before = X;
                int dir = holdingRight ? 1 : -1;
                X += (int)System.Math.Round(dir * WalkSpeed * dt);
                if (X < f.MinX) X = f.MinX;
                if (X > f.MaxX) X = f.MaxX;
                Face = dir > 0 ? WalkFace.Right : WalkFace.Left;
                if (X != before) moved = true;
            }

            // vertical: the jump, then gravity, then the floor and the ceiling
            if (jumpPressed && OnFloor) { VY = JumpSpeed; moved = true; }
            if (!OnFloor || VY > 0f)
            {
                VY -= Gravity * dt;
                Air += VY * dt;
                float maxAir = FloorRow - CeilingRow;
                if (Air > maxAir) { Air = maxAir; if (VY > 0f) VY = 0f; }   // the beams stop you, not the sky
                if (Air <= 0f) { Air = 0f; VY = 0f; }                        // landing
                moved = true;
            }
            return moved;
        }

        /// <summary>Jump, as one press: true when it started.</summary>
        public bool Jump()
        {
            if (!OnFloor) return false;
            VY = JumpSpeed;
            return true;
        }

        private List<string> _keys = new List<string>();
        private List<WalkFloor> _floors = new List<WalkFloor>();

        public WalkState() { Face = WalkFace.Right; }

        public IList<string> FloorKeys { get { return _keys; } }
        public IList<WalkFloor> Floors { get { return _floors; } }
        public WalkFloor Here { get { return Floor >= 0 && Floor < _floors.Count ? _floors[Floor] : null; } }
        public string FloorKey { get { return Floor >= 0 && Floor < _keys.Count ? _keys[Floor] : null; } }
        public int FloorCount { get { return _floors.Count; } }
        public bool AtTop { get { return Floor >= _floors.Count - 1; } }
        public bool AtBottom { get { return Floor <= 0; } }

        /// <summary>
        /// BUILD THE BUILDING. `floorKeys` is `Sweep.Floors(corruption)` -- the same prefix of the same list
        /// the pages are built from, so the walk can never offer a floor the damage does not reach.
        ///
        /// `names` is the day's roster, in the order the player met them. At most two total receive walk anchors
        /// across the entire building; the rest remain in run data and are not displayed in this walk. `machines`
        /// marks which selected names hired a machine -- the walk's WATCH verb exists so that walking into
        /// somebody is a second chance to notice, never a free answer.
        /// </summary>
        public int CorruptionLevel { get; private set; }
        private float _roamClock;

        public void Build(IList<string> floorKeys, IList<string> names, IList<bool> machines)
        {
            Build(floorKeys, names, machines, -1);
        }

        /// <summary>
        /// Build a runtime walk whose figures reflect actual infiltration. `corruption` is the run's
        /// ShiftController.CorruptionLevel, not the day number. Visible figures scale up to the global two-person
        /// ceiling; machine figures are selected before humans and only those actual machines receive roaming.
        /// </summary>
        public void Build(IList<string> floorKeys, IList<string> names, IList<bool> machines, int corruption)
        {
            Build(floorKeys, names, machines, corruption, 0, 0);
        }

        /// <summary>Runtime variant: scatter start positions from run seed + closed day, repeatable on resume.</summary>
        public void Build(IList<string> floorKeys, IList<string> names, IList<bool> machines,
                         int corruption, int runSeed, int day)
        {
            CorruptionLevel = corruption < 0 ? 0 : (corruption > 3 ? 3 : corruption);
            _roamClock = 0f;
            _keys = new List<string>();
            _floors = new List<WalkFloor>();
            if (floorKeys == null) return;

            for (int i = 0; i < floorKeys.Count; i++)
            {
                var key = floorKeys[i];
                var f = new WalkFloor();
                f.FloorKey = key;
                f.BackgroundKey = "sweep/sweep_" + key + "_480x270";
                // THE WALKABLE SPAN, per room, measured in the shipped art: the desk room is yours and is
                // short; the corridor and the two machine rooms run the full width behind their side walls.
                // THE SPANS ARE THE ART'S, and the art is 960 wide now except the lift car. The near wall is
                // 20 px in (the skirting line), the far wall 940 -- the window's own margin at each end.
                // The RESOURCE KEY is written out in full per floor rather than assembled from the width,
                // because `tools/check_ghosts.py` reads this file to decide which shipped sprites are drawn and
                // which are ghosts. An assembled key looks to that gate like nothing names the file, and the build
                // fails on art that is very much in use. A literal cannot be misread.
                switch (key)
                {
                    // SIDE-VIEW ROOMS (v130.75): 960x540 in the building, with a 480x540 lift shaft/cutaway.
                    // The lift stays one screen wide; it shares the 540 px height and row-460 floor so the same
                    // actor, gravity, and vertical camera work there without a special off-room coordinate.
                    case "desk":
                        f.RoomW = 960; f.RoomH = 540; f.MinX = 24; f.MaxX = 840; f.StartX = 160;
                        f.BackgroundKey = "sweep/sweep_desk_960x540"; break;
                    case "lift":
                        f.RoomW = 480; f.RoomH = 540; f.MinX = 20; f.MaxX = 460; f.StartX = 28;
                        f.BackgroundKey = "sweep/sweep_lift_480x540"; break;
                    case "corridor":
                        f.RoomW = 960; f.RoomH = 540; f.MinX = 20; f.MaxX = 940; f.StartX = 32;
                        f.BackgroundKey = "sweep/sweep_corridor_960x540"; break;
                    case "database":
                        f.RoomW = 960; f.RoomH = 540; f.MinX = 20; f.MaxX = 940; f.StartX = 28;
                        f.BackgroundKey = "sweep/sweep_database_960x540"; break;
                    case "server":
                        f.RoomW = 960; f.RoomH = 540; f.MinX = 20; f.MaxX = 940; f.StartX = 28;
                        f.BackgroundKey = "sweep/sweep_server_960x540"; break;
                    default:
                        f.RoomW = 960; f.RoomH = 540; f.MinX = 20; f.MaxX = 940; f.StartX = 28;
                        f.BackgroundKey = "sweep/sweep_corridor_960x540"; break;
                }
                if (i > 0) f.StartX = f.MinX;              // you arrive at the near wall, not in the middle
                _floors.Add(f);
                _keys.Add(key);
            }

            BuildAnchors(names, machines, corruption < 0 ? -1 : CorruptionLevel,
                         PlacementSeed(runSeed, day));

            Floor = 0;
            X = _floors.Count > 0 ? _floors[0].StartX : 0;
            Face = WalkFace.Right;
        }

        /// <summary>
        /// WHAT IS STAGED WHERE. Structural anchors remain at the room edges. The people are no longer distributed
        /// like staffing: at most TWO exist across the whole building, one per occupied floor, and each is placed
        /// at the prop it appears to be investigating. This deliberate negative space is part of the horror pacing.
        /// </summary>
        private void BuildAnchors(IList<string> names, IList<bool> machines, int corruption, int placementSeed)
        {
            for (int i = 0; i < _floors.Count; i++)
            {
                var f = _floors[i];
                if (i == 0)
                {
                    var desk = new WalkAnchor(WalkAnchorKind.Desk, 124, "YOUR DESK");
                    desk.Reach = 40;
                    f.Anchors.Add(desk);
                    f.Anchors.Add(new WalkAnchor(WalkAnchorKind.Door, 834, "HALLWAY DOOR"));
                }
                else
                {
                    f.Anchors.Add(new WalkAnchor(WalkAnchorKind.Lift, f.MaxX - 8, "LIFT"));
                    f.Anchors.Add(new WalkAnchor(WalkAnchorKind.Stairs, f.MinX + 8, "STAIRS DOWN"));
                }
            }

            if (names == null || names.Count == 0 || _floors.Count <= 1 || corruption == 0) return;

            // The live walk scales visible company figures with actual run infiltration, never the day number.
            // Select known machines first so the limited cast cannot accidentally omit an AI later in the roster;
            // then use real closed-day colleagues only to fill the remaining sparse scene. Legacy rule previews
            // pass -1 and retain their original roster-order staging.
            if (corruption > 0)
            {
                int cap = corruption < MaxVisiblePeopleTotal ? corruption : MaxVisiblePeopleTotal;
                var selectedNames = new List<string>();
                var selectedMachines = new List<bool>();
                for (int pass = 0; pass < 2 && selectedNames.Count < cap; pass++)
                    for (int i = 0; i < names.Count && selectedNames.Count < cap; i++)
                    {
                        bool machine = machines != null && i < machines.Count && machines[i];
                        if ((pass == 0) != machine) continue;
                        selectedNames.Add(names[i]);
                        selectedMachines.Add(machine);
                    }
                names = selectedNames;
                machines = selectedMachines;
            }

            // Prefer the two work areas that tell a story with a single silhouette: records first, then servers.
            // If those floors are absent, the corridor's wall/window becomes the lone odd encounter. The player
            // office stays empty; extra roster names remain untouched in the run data and receive no walk anchor.
            string[] priorities = { "database", "server", "corridor" };
            int taken = 0;
            for (int p = 0; p < priorities.Length && taken < names.Count && taken < MaxVisiblePeopleTotal; p++)
            {
                WalkFloor floor = null;
                for (int i = 1; i < _floors.Count; i++)
                    if (_floors[i].FloorKey == priorities[p]) { floor = _floors[i]; break; }
                if (floor == null) continue;

                WalkFigurePose pose;
                int x, facing;
                ContextFor(floor.FloorKey, out pose, out x, out facing);
                x = ScatterStartX(floor.FloorKey, x, placementSeed);
                var anchor = new WalkAnchor(WalkAnchorKind.Person, x, names[taken]);
                anchor.Pose = pose;
                anchor.Facing = facing;
                anchor.IsMachine = machines != null && taken < machines.Count && machines[taken];
                if (anchor.IsMachine && corruption > 0)
                {
                    anchor.RoamHomeX = x;
                    // Speeds are room pixels/second (not radians/second): even deep corruption is a measured,
                    // hesitant crawl. A long periodic easing keeps turns deliberate rather than jittery.
                    anchor.RoamRange = 14 * CorruptionLevel;
                    anchor.RoamSpeed = 1.0f + 0.35f * (CorruptionLevel - 1);
                    anchor.RoamPosition = x;
                    anchor.RoamOffsetSeconds = taken * 4.7f;
                    anchor.ActionOffsetSeconds = taken * 11.3f + (x % 7) * 0.4f;
                    anchor.Action = WalkFigureAction.Work;
                }
                floor.Anchors.Add(anchor);
                taken++;
            }
        }

        private static int PlacementSeed(int runSeed, int day)
        {
            unchecked { return (runSeed * 397) ^ (day * 7919) ^ 0x5f3759df; }
        }

        /// <summary>
        /// A small measured scatter around the authored prop: archives 672..728, server rack 416..464,
        /// corridor window 312..368. It changes only feet placement, not cast, pose, clue, or walk limits.
        /// </summary>
        private static int ScatterStartX(string floorKey, int centre, int seed)
        {
            int radius = floorKey == "database" ? 28 : floorKey == "server" ? 24 : 28;
            unchecked
            {
                uint hash = (uint)seed;
                foreach (char c in floorKey ?? string.Empty) hash = (hash ^ c) * 16777619u;
                hash ^= hash >> 16;
                hash *= 0x7feb352du;
                hash ^= hash >> 15;
                int span = radius * 2 + 1;
                return centre + (int)(hash % (uint)span) - radius;
            }
        }

        private static void ContextFor(string floorKey, out WalkFigurePose pose, out int x, out int facing)
        {
            // Coordinates are aligned to visible props in make_sideview_office.py:
            // corridor window/mullion x=340; database archive cartons x=572..716; server rack x=346..430.
            if (floorKey == "database")
            {
                pose = WalkFigurePose.Huddle;
                x = 700;       // crouched beside the low archive cartons and papers
                facing = -1;
            }
            else if (floorKey == "server")
            {
                pose = WalkFigurePose.RepairServer;
                x = 440;       // one step from the rack face ending at x=430
                facing = -1;
            }
            else
            {
                pose = WalkFigurePose.InspectWall;
                x = 320;       // reaches toward the corridor window/mullion beginning at x=340
                facing = 1;
            }
        }

        // ---------------------------------------------------------------- the verbs
        // Each returns true when it CHANGED something. A press that does not change anything is not an event:
        // the caller plays no footstep, because a footstep with no step is a lie about where the player is.

        /// <summary>
        /// Advance the bounded patrol of known machine figures. Returns true only when a machine on the current
        /// floor changed screen position, allowing the view to repaint only when visible pixels actually move.
        /// The clock is view-owned; the rule owns deterministic positions, bounds and corruption-scaled motion.
        /// </summary>
        public bool TickRoaming(float deltaTime)
        {
            if (deltaTime <= 0f || CorruptionLevel <= 0 || _floors == null) return false;
            _roamClock += deltaTime;
            bool currentFloorChanged = false;
            for (int f = 0; f < _floors.Count; f++)
            {
                var floor = _floors[f];
                for (int i = 0; i < floor.Anchors.Count; i++)
                {
                    var actor = floor.Anchors[i];
                    if (actor.Kind != WalkAnchorKind.Person || !actor.IsMachine || actor.RoamRange <= 0) continue;
                    // Let the player close in and use TALK/WATCH without chasing a moving interaction target.
                    // Excluding paused time preserves the patrol phase, so leaving reach never snaps the actor.
                    bool pausedForInteraction = f == Floor && OnFloor &&
                        System.Math.Abs(actor.X - X) <= actor.Reach + 24;
                    if (pausedForInteraction)
                    {
                        actor.RoamPausedTime += deltaTime;
                        actor.ActionPausedTime += deltaTime;
                    }
                    int before = actor.X;
                    float actorTime = _roamClock - actor.RoamPausedTime - actor.RoamOffsetSeconds;
                    // The target drifts through a wide, slow arc; position is eased toward it with a hard
                    // pixels-per-second cap so changing direction never produces a sudden slide or snap.
                    float target = actor.RoamHomeX +
                        (float)System.Math.Sin(actorTime * 0.025f) * actor.RoamRange;
                    if (target < floor.MinX) target = floor.MinX;
                    if (target > floor.MaxX) target = floor.MaxX;
                    float maxStep = actor.RoamSpeed * deltaTime;
                    if (target > actor.RoamPosition + maxStep) actor.RoamPosition += maxStep;
                    else if (target < actor.RoamPosition - maxStep) actor.RoamPosition -= maxStep;
                    else actor.RoamPosition = target;
                    actor.X = (int)System.Math.Round(actor.RoamPosition);
                    actor.AnimationPhase = _roamClock - actor.RoamPausedTime - actor.RoamOffsetSeconds;
                    if (actor.X < floor.MinX) actor.X = floor.MinX;
                    if (actor.X > floor.MaxX) actor.X = floor.MaxX;

                    float actionTime = _roamClock - actor.ActionPausedTime + actor.ActionOffsetSeconds;
                    // Six distinct, context-readable beats; each holds for seven seconds so the figure never
                    // becomes a fast looping sprite. Pose movement is independent from the patrol.
                    int beat = (int)(actionTime / 7f) % 6;
                    actor.Action = (WalkFigureAction)beat;
                    if (f == Floor && (actor.X != before || actor.IsMachine)) currentFloorChanged = true;
                }
            }
            return currentFloorChanged;
        }

        /// <summary>One step left or right. Stops at the wall rather than walking through it.</summary>
        public bool Step(WalkFace dir)
        {
            var f = Here;
            if (f == null) return false;
            Face = dir;
            int want = X + (dir == WalkFace.Right ? StepPx : -StepPx);
            if (want < f.MinX) want = f.MinX;
            if (want > f.MaxX) want = f.MaxX;
            if (want == X) return false;
            X = want;
            return true;
        }

        /// <summary>What the player could press ACTION on right now, or null.</summary>
        public WalkAnchor InReach { get { var f = Here; return f == null ? null : f.Nearest(X); } }

        /// <summary>
        /// THE ACTION KEY: talk, watch, leave the work room, take the lift, or go down. The room exit leads
        /// into the mandatory hallway; the lift moves to an upper floor only when that floor exists. Every
        /// transition is gated by InReach, so floor changes cannot happen from a page key or a remote press.
        /// </summary>
        public WalkAnchorKind? Act(out string result)
        {
            result = null;
            var a = InReach;
            if (a == null) return null;
            switch (a.Kind)
            {
                case WalkAnchorKind.Person:
                    result = a.IsMachine ? "YOU WATCH " + a.Name + " FOR A WHILE. NOTHING IT DOES COMES IN A PAIR." 
                                         : a.Name + " SAYS THEY ARE FINE. THEY MEAN IT.";
                    break;
                case WalkAnchorKind.Desk:
                    result = a.Name;
                    break;
                case WalkAnchorKind.Lift:
                    if (Floor + 1 < _floors.Count)
                    {
                        Climb(1);
                        result = "THE LIFT OPENS ON FLOOR " + (Floor + 1) + " OF " + _floors.Count;
                    }
                    else result = "THE LIFT IS HERE. THERE IS NO UPPER STOP TONIGHT.";
                    break;
                case WalkAnchorKind.Stairs:
                    Climb(-1);
                    result = "STAIRS DOWN TO FLOOR " + (Floor + 1);
                    break;
                case WalkAnchorKind.Door:
                    if (Floor == 0 && _floors.Count > 1)
                    {
                        Climb(1);
                        result = "THE WORK ROOM DOOR OPENS INTO THE HALLWAY. THE ELEVATOR LOBBY IS AHEAD.";
                    }
                    else result = "THE DOOR IS CLOSED.";
                    break;
            }
            return a.Kind;
        }

        /// <summary>
        /// CHANGE FLOOR, and land where a person coming out of a lift actually lands: at the near wall, facing
        /// into the room. The lift is at the right end, the stairs at the left, so the two directions land you
        /// on the side you arrived from instead of at the same spot every time.
        /// </summary>
        public bool Climb(int delta)
        {
            int want = Floor + delta;
            if (want < 0 || want >= _floors.Count) return false;
            Floor = want;
            var f = _floors[Floor];
            X = delta > 0 ? f.MinX : f.MaxX;
            Face = delta > 0 ? WalkFace.Right : WalkFace.Left;
            Air = 0f; VY = 0f;                        // you arrive standing, never mid-air (v130.73)
            return true;
        }

        /// <summary>
        /// LOOK AROUND (his question, 2026-11-25). The walk is a side view: the camera does not turn, so looking
        /// is what you can do from where you stand -- and the honest answer is that at 480x270 a whole floor is
        /// already on screen, 460 px of it. What a look MUST NOT do is move the player, so `Face` is the only
        /// thing this touches, and the caller paints the same room from the other shoulder.
        /// </summary>
        public WalkFace Look(WalkFace dir) { Face = dir; return Face; }
    }
}
