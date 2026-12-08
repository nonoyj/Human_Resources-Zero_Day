// HR//0D -- MenuView: the front door, drawn as the room it belongs to.
// Assembly: HRZeroDay.Game  (UnityEngine)
//
// WHAT THE PLAYER ASKED FOR (v118, ADR-021), in their words and what each one became:
//   "too clean"                      -> every surface is painted from a MATERIAL RAMP (menu_palette.py):
//                                       3-5 steps, each rotated at least 6 degrees. No surface is one colour.
//   "the screen looks too retro"     -> the CRT's case is near-black with a thin bezel; the object is the tube.
//   "the colour is too bright; we    -> the palette gate now FAILS unless 66% of the material steps are dark
//    lost the cinematic dark"           and nothing but an emitter is above 0.62 value. The frame is low-key.
//   "turn it to 16 bit"              -> 11 ramps, 3-5 steps each, dithered seams, no smoothing, no noise.
//   "keep the cinematic cyan glows"  -> the tube is still the key light, and the lamp is a WARM second
//                                       source, which is what stops cyan being the only colour in the room.
//
// THE ONE THING THIS FILE MUST NOT DO
//   Rebuild the room every frame. The room is composed at boot and only rebuilt when an idle-qualified
//   day/dusk/night window is selected; what changes between rebuilds is a small number of live cells: the six
//   wall screens, their flicker, the breach flood, the motes, the
//   glass's scanline roll and the selection pulse. Paint() copies the composed room and stamps those on
//   top, which is why the menu can be animated at 60 Hz without allocating a texture per frame.
//
// THREE BUGS THIS REWRITE FIXES (all three were in the shipped v116)
//   BUG-071  the game kept playing behind the menu: DeskBootstrap.Update ticked the shift clock while the
//            front door was up. Fixed there (it now returns early), and the menu also parks the music.
//   BUG-072  the menu drew NOTHING: Paint() called FlipToTextureOrder and then RenderRows on the same
//            buffer. RenderRows inverts its y again, so every line landed off the top of the glass and
//            was clipped away. The flip is now the LAST thing that happens, and no raster call follows it.
//   BUG-082  the room itself never appeared: eight kit sprites are BLITTED with GetPixels32, all eight shipped
//            with Read/Write off, GetPixels32 threw, Blit() swallowed the throw, and the menu drew its text
//            into an empty buffer -- the player's "menu looks bugged". Fixed in write_unity_metas.py + the
//            importer; MenuView also COUNTS the failures now and draws a fallback cabinet rather than
//            failing silently, because a silent soft failure is what hid this for two rounds.
//   BUG-073  the title/subtitle tracking was hard-coded at the atlas's 2 px gap, so "thicker and closer"
//            was impossible. Tracking and bleed are now parameters of LineWidth/DrawScaled.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public sealed class MenuView : MonoBehaviour
    {
        public const string RootName = "MenuView";
        private const string AtlasResource = "fonts/monitor_font_5x7";
        private const string KitRoot = "Art/Kit/";
        private const string LastMenuClosedKey = "hr0d.menu.lastClosedUtcTicks";
        private const string LastAppInactiveKey = "hr0d.menu.lastAppInactiveUtcTicks";
        private const string WindowDaypartKey = "hr0d.menu.windowDaypart";
        private const float Ppu = 16f;

        private const int W = MenuLayout.W, H = MenuLayout.H;

        private DeskBootstrap _game;
        private MenuScreen _screen = MenuScreen.Root;
        private List<MenuItem> _items = new List<MenuItem>();
        private int _index;
        private int _manualPage;
        private bool _open;
        private bool _pauseMode;

        private GameObject _root;
        private SpriteRenderer _card;
        private Texture2D _tex;
        private IGlyphSource _glyphs;
        private bool _ready;
        // -1 keeps the approved default window; 0..2 select the dedicated day/dusk/night menu paintings.
        private int _windowDaypart = -1;
        private static readonly System.Random MenuDaypartRandom = new System.Random();

        // the composed room, built once; Paint() copies it and stamps the live cells on top
        private Color32[] _room;

        /// <summary>
        /// Where the LAMP is actually PAINTED, as canvas pixels (v130.10, BUG-089). Read from menu/lamp.png in
        /// BuildRoom, so the light pass knows which pixels belong to the fixture. A rectangle cannot answer
        /// this: the shade is 30 px, the pole is 2 px, and the base is 34 px, while the box between them is
        /// also where the paper stack is drawn -- skipping the box starved a third of the papers.
        /// </summary>
        private bool[] _lampInk;

        /// <summary>What the last Light() pass measured (v130.11, BUG-090): printed, and readable by the HUD.</summary>
        private int _lastLiftTried, _lastLiftMoved;
        private int _builtFrom;

        // HOW MANY room sprites Unity refused to hand over pixels for (BUG-082). Zero in a correct build.
        // Anything else means the room could not be composited and the fallback below is running.
        private int _roomMissing;
        private bool _roomWarned;

        // live state
        private Color32[] _frame;           // the buffer that is painted and uploaded
        private float _clock;
        private int _breachScreen = -1;
        private float _breachLeft;
        private float _breachNext;
        private readonly float[] _screenPhase = new float[6];

        private bool _hasSave;
        private bool _runInProgress;
        private bool _consentDecided;
        private bool _consentGranted;
        private float _roomVolume = 0.8f;
        private float _sfxVolume = 0.9f;
        private bool _muted;

        public bool IsOpen { get { return _open; } }
        public bool IsPauseMode { get { return _open && _pauseMode; } }
        public MenuScreen Screen { get { return _screen; } }
        public int Selected { get { return _index; } }

        /// <summary>How many rows the current screen has -- the pointer hit test needs it.</summary>
        public int Count { get { return _items == null ? 0 : _items.Count; } }

        /// <summary>
        /// Clicking the keyboard opens a small text window on the tube and types one more line into it
        /// (v119.5, the player's ask: "when the keyboard types ok, could we make it a text box pop out that
        /// fades after not being clicked for a while"). Every click appends; the window closes itself
        /// TypeWindowSeconds after the last click.
        ///
        /// It is still a joke, but it is now a JOKE WITH A PLACE: a box that appears where the typing goes,
        /// types a whole line at a time like a terminal, and then gives the tube back. Before this it was one
        /// line of text on the footer that the footer drew over on the next frame.
        /// </summary>
        public void TypeOnDesk()
        {
            _typeLine = Math.Min(_typeLine + 1, _typeLines.Length);
            _typeLeft = TypeWindowSeconds;
            Paint();
        }

        /// <summary>The box on the tube: how long a silent click leaves it up, and how much of it is drawn.</summary>
        public const float TypeWindowSeconds = 6f;
        private const float TypeFadeSeconds = 0.6f;

        private int _typeLine;
        private float _typeLeft;
        private float _typeReveal;          // 0..1, the typewriter: characters of the newest line that are on
        private static readonly string[] _typeLines =
        {
            "> OK",
            "> OK OK OK",
            "> WHY",
            "> IT IS 03:14",
            "> QUIET NIGHT",
            "> NOT THE SAME",
        };

        /// <summary>The box is up (or fading). The tests read this, and Paint() skips the work when false.</summary>
        public bool TypeWindowOpen { get { return _typeLine > 0 && (_typeLeft > 0f || _typeReveal > 0f); } }

        public static MenuView Attach(DeskBootstrap game)
        {
            var go = new GameObject(RootName);
            var view = go.AddComponent<MenuView>();
            view._game = game;
            return view;
        }

        public bool Build()
        {
            if (_ready) return true;
            _glyphs = MonitorScreenView.Load(AtlasResource, MonitorScreenView.PaletteReadOnly);
            if (_glyphs == null)
            {
                Debug.LogWarning("[HR//0D] menu skipped: no glyph atlas.");
                return false;
            }
            if (!BuildRoom()) return false;

            _root = new GameObject("MenuRoom");
            _root.transform.SetParent(transform, false);

            var go = new GameObject("Screen");
            go.transform.SetParent(_root.transform, false);
            _card = go.AddComponent<SpriteRenderer>();
            _card.sortingOrder = 240;              // above the intro card (230): the menu is the frontmost thing
            _card.transform.localPosition = PageTransform.CanvasToWorld(W * 0.5f, H * 0.5f, Ppu);

            _tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Point;
            _tex.wrapMode = TextureWrapMode.Clamp;
            _tex.name = "MenuRoom";
            _card.sprite = Sprite.Create(_tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), Ppu);

            _frame = new Color32[W * H];
            _root.SetActive(false);
            _ready = true;
            return true;
        }

        /// <summary>
        /// Composes the room once. Every sprite is optional: a missing one is skipped and logged, and the
        /// rest of the frame still draws, because a menu with no server is still a menu.
        /// </summary>
        private bool BuildRoom()
        {
            _room = new Color32[W * H];
            _roomMissing = 0;
            _builtFrom = 0;                                  // how many room sprites landed, this build
            // BACK TO FRONT. The order is the room's depth order, not the draw order of the concept:
            // wall, window (the cold key's source), the rail of screens, the lamp (the warm key), the
            // monitor, the server in the corner, and the desk in front of all of it.
            Blit("menu/shell", 0, 0);
            if (_windowDaypart < 0) Blit("menu/window", MenuLayout.WindowX, MenuLayout.WindowY);
            else Blit(WindowSpriteResource(_windowDaypart), MenuLayout.WindowX, MenuLayout.WindowY);
            Blit("menu/monitor_stack", MenuLayout.StackX, MenuLayout.StackY);
            Blit("menu/crt", MenuLayout.CrtX, MenuLayout.CrtY);
            Blit("menu/server", MenuLayout.ServerX, MenuLayout.ServerY);
            Blit("menu/desk", 0, MenuLayout.DeskY);
            Blit("menu/lamp", MenuLayout.LampX, MenuLayout.LampY);   // it stands ON the desk
            _lampInk = ReadInk("menu/lamp", MenuLayout.LampX, MenuLayout.LampY);   // and this is where it is drawn
            GlassMaterial();
            Light();
            Vignette();
            Glow();          // the glow is a SEPARATE layer, and it is LAST: light is added, never removed
            if (_roomMissing > 0)
            {
                Debug.LogError("[HR//0D] menu room: " + _roomMissing + " of 7 room textures could not be " +
                               "read (Read/Write is off in their .meta). Drawing the room UNCOMPOSITED " +
                               "so the menu is still readable. Run HR//0D > Import Art Kit, then " +
                               "python tools/art/write_unity_metas.py");
            }
            return true;
        }

        /// <summary>
        /// The fallback door: the CRT's case and its tube, drawn from MenuLayout alone, no textures. It is not
        /// the room -- there is no window, no desk, no wall -- but it puts the menu's text inside a monitor,
        /// which is the one thing that must never be in doubt.
        /// </summary>
        private void CabinetAndTube(Color32[] buf)
        {
            Color32 case1 = Ink("steel_1", new Color32(26, 31, 38, 255));
            Color32 case0 = Ink("steel_0", new Color32(13, 16, 20, 255));
            Color32 edge = Ink("void", new Color32(9, 11, 15, 255));
            Color32 paper = Ink("void", new Color32(9, 11, 15, 255));
            Color32 wash = Ink("teal_0", new Color32(5, 8, 10, 255));
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    // the wall behind the case: one flat step darker than the case, so the case has an edge
                    buf[y * W + x] = case0;
                }
            }
            for (int y = MenuLayout.CrtY; y < MenuLayout.CrtY + MenuLayout.CrtH && y < H; y++)
            {
                for (int x = MenuLayout.CrtX; x < MenuLayout.CrtX + MenuLayout.CrtW && x < W; x++)
                {
                    bool rim = x < MenuLayout.CrtX + 2 || x >= MenuLayout.CrtX + MenuLayout.CrtW - 2 ||
                               y < MenuLayout.CrtY + 2 || y >= MenuLayout.CrtY + MenuLayout.CrtH - 2;
                    buf[y * W + x] = rim ? edge : case1;
                }
            }
            int x0 = MenuLayout.GlassX, y0 = MenuLayout.GlassY;
            int x1 = x0 + MenuLayout.GlassW, y1 = y0 + MenuLayout.GlassH;
            for (int y = y0; y < y1 && y < H; y++)
            {
                bool bright = y < y0 + MenuLayout.GlassH / 3;
                for (int x = x0; x < x1 && x < W; x++)
                {
                    buf[y * W + x] = paper;
                    if ((y - y0) % 3 == 2) buf[y * W + x] = bright ? wash : case0;
                }
            }
        }

        /// <summary>
        /// The tube itself: an off-black phosphor with a scanline every three rows and a faint wash in its
        /// top third. Painted before the light pass (which skips the monitor entirely) and before the text.
        /// </summary>
        private void GlassMaterial()
        {
            int x0 = MenuLayout.GlassX, y0 = MenuLayout.GlassY;
            int x1 = x0 + MenuLayout.GlassW, y1 = y0 + MenuLayout.GlassH;
            Color32 paper = Ink("void", new Color32(9, 11, 15, 255));
            Color32 wash = Ink("teal_0", new Color32(5, 8, 10, 255));
            Color32 dim = Ink("steel_0", new Color32(13, 16, 20, 255));
            for (int y = y0; y < y1; y++)
            {
                bool bright = y < y0 + MenuLayout.GlassH / 3;
                for (int x = x0; x < x1; x++)
                {
                    int i = y * W + x;
                    _room[i] = paper;
                    if ((y - y0) % 3 == 2) _room[i] = bright ? wash : dim;
                }
            }
        }

        /// <summary>
        /// Paints the ambience. Each light raises the VALUE of the surfaces it reaches by ONE ramp step, in
        /// the surface's own ramp, and the step boundary is the only place a dither appears. A light never
        /// replaces a colour with its own -- that is what turned the v115 attempt into cyan blobs.
        /// </summary>
        private void Light()
        {
            var palette = MonitorScreenView.PaletteReadOnly;
            if (palette == null)
            {
                // SILENT FAILURE, FIXED (v130.11, BUG-090). This used to `return` without a word, so a palette
                // that did not load produced a room with no light in it and no complaint anywhere -- and the
                // only surviving effects were the LampFlare ring and the glow's emissive speculars, which is
                // precisely what the player described: "the lamp itself flickers, the desk does not".
                Debug.LogError("[HR//0D] menu room: NO PALETTE, so nothing can be lit. Every surface stays at " +
                               "the value it was drawn in. Check Assets/Resources/palette.json.");
                return;
            }

            // reverse lookup: a room pixel's colour -> the next step of its own material. One pass, then
            // it is arithmetic. Emitters (white, teal_4, scr_2, LEDs) are absent from this table and are
            // therefore never lifted.
            var up = UpTable();
            if (up == null || up.Count == 0)
            {
                Debug.LogError("[HR//0D] menu room: the palette loaded, but the LADDER is empty (" +
                               MenuLayout.Ramps.GetLength(0) + " rungs declared). No pixel can climb a step, " +
                               "so the lamp and the tube change nothing on the desk while their own rings " +
                               "still draw. This is BUG-090.");
                return;
            }
            int movedPx = 0, tried = 0;
            // per prop, counted in the pass itself: ink that belongs to a prop, and how much of it moved.
            // Counting it HERE is the point -- a report assembled after the fact from sample points is how
            // the previous line ended up naming the desk and a rubber stamp as the mouse and the papers.
            var famInk = new int[4];
            var famMoved = new int[4];
            int offPalette = 0;                          // room px whose RGB is not any palette step

            // the lamp can be switched off (v119): the room then keeps its two cold sources and loses the
            // only warm one, which is precisely the demonstration that the warm side is LIGHT
            var all = MenuLayout.Lights();
            var lights = all;
            if (!_lampOn)
            {
                var kept = new List<MenuLayout.LightSource>();
                foreach (var L in all) if (!MenuLayout.IsLampLight(L)) kept.Add(L);
                lights = kept.ToArray();
            }
            // ...and the tube likewise, now that it carries two sources (v130.7): the wash on the wood and
            // the glow on the bezel. Only adding a switch for the lamp and forgetting the tube would repeat
            // the v120 shape -- the picture and the rig disagreeing about what is switched on.
            if (!_tubeOn)
            {
                var kept = new List<MenuLayout.LightSource>();
                foreach (var L in lights) if (!MenuLayout.IsTubeLight(L)) kept.Add(L);
                lights = kept.ToArray();
            }
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int idx = y * W + x;
                    if (_room[idx].a == 0) continue;

                    // THE GLASS IS A SOURCE, NOT A SURFACE. Lighting the screen you are reading made the
                    // menu speckle and let a fade paint over the title. Nothing lights the tube.
                    //
                    // v130.10 (BUG-089): this test used the CRT's CASE (CrtX/CrtW/CrtH, the 260x186 sprite)
                    // where it meant its GLASS (GlassX/GlassY, 228x152). The case hangs from row 10 to row
                    // 196, so the skip also swallowed the 20 rows of DESK in front of the monitor AND the
                    // 64 px of keyboard at x300..363 -- the two places the lamp's pool lands. Measured: the
                    // lamp changed 0 of the mug's 443 px, 0 of the keyboard's 350, and 16% of everything
                    // else, because the only surface it could reach was the paper stack on the far right.
                    //
                    // BUG-091 (v130.12): AND THE RECTANGLE STILL EATS THE DESK. The glass spans
                    // y=GlassY..GlassY+GlassH, i.e. rows 22..174 -- but the DESK layer is blitted at y=150
                    // and drawn AFTER the CRT, so rows 150..174 of that rectangle are not glass at all,
                    // they are desk. Measured on the shipped art: 5,472 px, of which the mug's base and
                    // the keyboard's top row are inside it. A rectangle can only ever be an approximation
                    // of a sprite; the reveal is what the glass actually covers, so that is what is skipped.
                    if (AtGlassInk(x, y)) continue;

                    // ...AND SO IS THE LAMP (v130.10, BUG-089). "The menu lamp still lights up background
                    // instead of desk space / the lamp lights itself and the table side but not the objects."
                    // Measured as the difference the lamp alone makes, the fixture was taking 74..83% of its
                    // own light while the wood under it took 1%: the cone's core sat INSIDE the 56x132 fixture,
                    // and everything the fixture's silhouette already paints in its own dark ramp was being
                    // walked one step brighter -- so the most-lit thing in the room was the lamp, and the
                    // player read that, correctly, as "it lights itself". A fixture is where light LEAVES
                    // from. It is not a surface that light lands on, and it never has been: the tube's glass
                    // has been skipped for the same reason since v130.5. The lamp's own warmth comes from the
                    // amber steps already painted in its sprite and from LampFlare() at the shade's mouth.
                    if (AtLampInk(x, y)) continue;              // the fixture is a source, not a surface

                    Color32 lifted;
                    Color32 preLift = _room[idx];
                    if (ColourKey(preLift) == null) offPalette++;   // BUG-092: not a palette colour
                    if (!up.TryGetValue(preLift, out lifted)) continue;   // emitting: leave alone

                    double lift = 0;
                    for (int li = 0; li < lights.Length; li++)
                    {
                        var L = lights[li];
                        double dx = (x - L.X) / (double)L.Rx;
                        double dy = (y - L.Y) / (double)L.Ry;
                        double r = Math.Sqrt(dx * dx + dy * dy);
                        if (r >= 1.0) continue;
                        lift += Math.Pow(1.0 - r, L.Falloff) * L.Strength;
                    }

                    // the fractional part becomes the dither: a 2x2 ordered pattern splits the seam
                    int add = (int)Math.Floor(lift);
                    double frac = lift - add;
                    int pat = ((x & 1) + ((y & 1) << 1));
                    if (frac > 0.62) add += 1;
                    else if (frac > 0.30 && pat < 2) add += 1;
                    if (add <= 0) continue;
                    // MaxLift caps each SOURCE (checked when the source is built); MaxTotalLift caps the SUM,
                    // and it is 2 because where the tube's cold wash and the lamp's warm pool overlap -- the
                    // mug, the keyboard, the wood between them -- the two temperatures have to be able to add.
                    // Under a sum cap of 1 the lamp added nothing on any surface the tube already reached.
                    if (add > MenuLayout.MaxTotalLift) add = MenuLayout.MaxTotalLift;

                    // BUG-091 (v130.12): THIS MEASUREMENT WAS THE LIE, NOT THE LIGHT.
                    //
                    // `movedPx` used to be incremented when `once != lifted`, and `once` was ASSIGNED to
                    // `lifted` one line earlier and then, at most, turned into lifted's OWN next step. It
                    // could never differ from the value the pass had just overwritten. So the counter could
                    // only ever reach zero, and "0 of 2908 surface px moved" was produced by a line that was
                    // incapable of reporting anything else. The room was fine; the instrument was broken.
                    //
                    // Measure the WRITE: keep the colour the pixel had before this pass and compare the
                    // result to that. Also measure it per property, because "the desk moved" is not the
                    // claim the player made -- he named four objects.
                    Color32 before = _room[idx];
                    int fam = FamilyOf(before);
                    if (fam >= 0) famInk[fam]++;
                    // THE ROOM MUST BE MADE OF PALETTE COLOURS AT ALL (v130.13, BUG-092). If it is not, the
                    // ladder is being compared against pixels that only LOOK right, and no amount of light
                    // will move them. That is what texture compression does: a flat quad keeps its exact
                    // RGB, a dithered surface comes back a few units off, and the difference between "the
                    // keyboard brightens and the mug does not" is exactly which surfaces are flat.
                    var beforeKey = ColourKey(before);
                    if (beforeKey == null) offPalette++;
                    Color32 once = lifted;
                    for (int extra = 1; extra < add; extra++)
                    {
                        Color32 twice;
                        if (!up.TryGetValue(once, out twice)) break;   // the ramp tops out here
                        once = twice;
                    }
                    _room[idx] = once;
                    tried++;
                    if (!Same(once, before))
                    {
                        movedPx++;
                        if (fam >= 0) famMoved[fam]++;
                    }
                }
            }
            // THE ROOM SAYS WHAT IT DID (v130.11, BUG-090). Five rounds of "the lamp does nothing" ran with no
            // line in the console that could confirm or deny it from the player's side. The objects are what he
            // looks at, so the objects are what this names.
            _lastLiftTried = tried;
            _lastLiftMoved = movedPx;
            // BUG-091 (v130.12): THE FOUR PROBES WERE SAMPLING WOOD AND A STAMP.
            //
            // The old line asked for the colour at four hard-coded points. At the shipped art those points
            // are: the mug's cup_1 (right), steel/key_0 (a keyboard key that is SHARED with the steel ramp),
            // wood_1 (the DESK, 12 px above the mouse), and `stamp` -- the red REJECT stamp, an emitter that
            // has no rung above it and never could. So "mug NO, keyboard NO, mouse NO, papers NO" was
            // reporting the mouse as unlit because the desk behind it was unlit, and the papers as unlit
            // because a rubber stamp does not brighten.
            //
            // An object is its INK (BUG-089's lesson, third time). Measure every pixel of each prop's own
            // ramp and say what fraction of it moved. A prop that the eye cannot see change is a prop whose
            // own materials did not move, and that is now what this line reports.
            // ONCE PER MEASUREMENT, NOT ONCE PER FRAME (v130.40, BUG-154). If this line is ever reached from a
            // paint path it prints at up to 12 fps, and the console becomes unreadable -- which hides the
            // one line that names the real fault. Keyed on the numbers themselves: a new build prints.
            HrLog.WhenChanged("menu.light", movedPx + " of " + tried + " moved",
                "menu light: " + movedPx + " of " + tried + " surface px moved a step, " +
                      MenuLayout.Lights().Length + " sources, ladder " + up.Count + " of " +
                      MenuLayout.Ramps.GetLength(0) + " rungs resolve. Room rebuilt from " + _builtFrom +
                      " of 7 sprites" + (offPalette == 0 ? ", all ink palette-exact" :
                                         ", " + offPalette + " px NOT palette colours") +
                      ". Objects: " +
                      Family("mug", famInk, famMoved, 0) + ", " +
                      Family("keyboard", famInk, famMoved, 1) + ", " +
                      Family("mouse", famInk, famMoved, 2) + ", " +
                      Family("papers", famInk, famMoved, 3));
        }

        /// <summary>
        /// The ramp families that belong to one prop, as the player names them. A prop is the INK of its own
        /// materials -- never a bounding box, and never a single sample point.
        /// </summary>
        internal static class Movers
        {
            public static readonly string[] Cup = { "cup_0", "cup_1", "cup_2", "cup_3" };
            public static readonly string[] Key = { "key_0", "key_1", "key_2", "key_3" };
            public static readonly string[] MouseKey = { "mouse_0", "mouse_1", "mouse_2", "mouse_3" };
            public static readonly string[] Paper = { "paper_0", "paper_1", "paper_2", "paper_3" };
        }

        /// <summary>
        /// "mug 100% of 425 px". A prop whose materials are SHARED with another surface is reported as such:
        /// the mouse is drawn in steel_1/steel_2, which are the SAME COLOURS as key_1/key_2, so in the raster
        /// a mouse pixel and a key pixel cannot be told apart by colour at all. Saying that out loud is the
        /// difference between a measurement and another guess.
        /// </summary>
        private string Family(string name, int[] ink, int[] moved, int i)
        {
            if (ink[i] == 0) return name + " (no ink of its own reached)";
            string shared = SharedWith(i);
            return name + " " + (100 * moved[i] / ink[i]) + "% of " + ink[i] + " px" +
                   (shared == null ? "" : " [" + shared + "]");
        }

        /// <summary>The other prop this family's colours are indistinguishable from, or null.</summary>
        private string SharedWith(int i)
        {
            var pal = MonitorScreenView.PaletteReadOnly;
            if (pal == null) return null;
            var mine = new HashSet<Color32>();
            var fam = i == 0 ? Movers.Cup : i == 1 ? Movers.Key : i == 2 ? Movers.MouseKey : Movers.Paper;
            for (int k = 0; k < fam.Length; k++)
            {
                Color32 c;
                if (pal.TryGetValue(fam[k], out c)) mine.Add(c);
            }
            for (int j = 0; j < 4; j++)
            {
                if (j == i) continue;
                var other = j == 0 ? Movers.Cup : j == 1 ? Movers.Key : j == 2 ? Movers.MouseKey : Movers.Paper;
                for (int k = 0; k < other.Length; k++)
                {
                    Color32 c;
                    if (!pal.TryGetValue(other[k], out c)) continue;
                    if (!mine.Contains(c)) continue;
                    // only worth saying when the OTHER family owns most of the shared colour's ink
                    return "shared colours with " + (j == 0 ? "the mug" : j == 1 ? "the keyboard" :
                                                     j == 2 ? "the mouse" : "the papers");
                }
            }
            return null;
        }



        /// <summary>
        /// A colour as a palette key. The palette is keyed by NAME, and the light compares by VALUE, so this
        /// asks the one question the pass asks: is this pixel, exactly, one of the room's colours?
        /// </summary>
        private static string ColourKey(Color32 c)
        {
            var ci = (c.r << 16) | (c.g << 8) | c.b;
            if (_colourKeys != null)
            {
                string hit;
                if (_colourKeys.TryGetValue(ci, out hit)) return hit;
                return null;
            }
            var pal = MonitorScreenView.PaletteReadOnly;
            _colourKeys = new Dictionary<int, string>();
            if (pal != null)
            {
                foreach (var kv in pal)
                {
                    int key = (kv.Value.r << 16) | (kv.Value.g << 8) | kv.Value.b;
                    if (!_colourKeys.ContainsKey(key)) _colourKeys[key] = kv.Key;
                }
            }
            string h;
            return _colourKeys.TryGetValue(ci, out h) ? h : null;
        }

        private static Dictionary<int, string> _colourKeys;

        /// <summary>
        /// Which prop does this colour belong to? -1 for the desk, the wall, the steel of the monitor: taking a
        /// step on those is real light, but it is not what the player asked about.
        /// </summary>
        private int FamilyOf(Color32 c)
        {
            for (int f = 0; f < 4; f++)
            {
                var fam = f == 0 ? Movers.Cup : f == 1 ? Movers.Key : f == 2 ? Movers.MouseKey : Movers.Paper;
                for (int i = 0; i < fam.Length; i++)
                    if (MoverColour[f, i].Equals(c)) return f;
            }
            return -1;
        }

        private Color32[,] _moverColours;

        private Color32[,] MoverColour
        {
            get
            {
                if (_moverColours != null) return _moverColours;
                var pal = MonitorScreenView.PaletteReadOnly;
                _moverColours = new Color32[4, 4];
                for (int f = 0; f < 4; f++)
                {
                    var fam = f == 0 ? Movers.Cup : f == 1 ? Movers.Key : f == 2 ? Movers.MouseKey : Movers.Paper;
                    for (int i = 0; i < fam.Length; i++)
                    {
                        Color32 c;
                        if (pal != null && pal.TryGetValue(fam[i], out c)) _moverColours[f, i] = c;
                    }
                }
                return _moverColours;
            }
        }

        /// <summary>Did the light move the pixel at this canvas point? Asked of the room after the pass ran.</summary>
        private bool MovedAt(Dictionary<Color32, Color32> up, MenuLayout.LightSource[] lights, int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return false;
            var c = _room[y * W + x];
            if (c.a == 0) return false;
            Color32 next;
            return up.TryGetValue(c, out next);   // the value present IS the lifted one if a rung exists here
        }

        private static bool Same(Color32 a, Color32 b)
        {
            return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        }

        /// <summary>
        /// The glow layer (v119). The player's note was "the darkness is good enough, only glow is missing",
        /// so this pass only ever ADDS light: three pre-dithered halo sprites, overlaid additively by taking
        /// the brighter of the two palette steps. It runs after the vignette so a corner cannot eat a halo,
        /// and it skips the tube's own glass so the text you are reading never gets a wash over it.
        ///
        /// The halos are sprites and not arithmetic on purpose: the falloff is ordered-dithered in the art,
        /// where it can be seen and tuned, and the runtime does one lookup per pixel.
        /// </summary>
        private void Glow()
        {
            var up = UpTable();
            var palette = MonitorScreenView.PaletteReadOnly;
            if (up == null || palette == null) return;

            // colour -> strength, for the ten glow keys. Two ramps of five: cold 0-4, warm 5-9, and the top
            // of each is the emissive core of a bloom.
            var strength = new Dictionary<Color32, int>();
            for (int i = 0; i < MenuLayout.GlowRamp.Length; i++)
            {
                Color32 c;
                if (palette.TryGetValue(MenuLayout.GlowRamp[i], out c) && !strength.ContainsKey(c))
                    strength[c] = i;
            }

            for (int i = 0; i < MenuLayout.GlowSprites.Length; i++)
            {
                // THE LAMP'S HALO SWITCHES (v130.11, BUG-090). MenuLayout lists the lamp's cast LAST; it is the
                // only glow layer that belongs to a fixture the player can turn off, and until this round the
                // two were one baked sprite, so pressing K left a warm halo on the wall and the wood with no
                // light under it. That is what "it lights itself and the table side" meant.
                bool isLampGlow = i == MenuLayout.GlowSprites.Length - 1;
                if (isLampGlow && !_lampOn) continue;
                var tex = Resources.Load<Texture2D>(KitRoot + MenuLayout.GlowSprites[i]);
                if (tex == null) continue;                       // a missing glow is a soft failure
                Color32[] px;
                try { px = tex.GetPixels32(); }
                catch (Exception) { continue; }
                int tw = tex.width, th = tex.height;
                int ox = MenuLayout.GlowPos[i][0], oy = MenuLayout.GlowPos[i][1];
                for (int y = 0; y < th; y++)
                {
                    int dy = oy + y;
                    if (dy < 0 || dy >= H) continue;
                    for (int x = 0; x < tw; x++)
                    {
                        var c = px[(th - 1 - y) * tw + x];
                        if (c.a == 0) continue;
                        int dx = ox + x;
                        if (dx < 0 || dx >= W) continue;
                        // never wash the tube: it is the thing being read
                        if (dx >= MenuLayout.CrtX && dx < MenuLayout.CrtX + MenuLayout.CrtW &&
                            dy >= MenuLayout.CrtY && dy < MenuLayout.CrtY + MenuLayout.CrtH) continue;

                        int idx = dy * W + dx;
                        if (_room[idx].a == 0) continue;
                        int s;
                        if (!strength.TryGetValue(c, out s)) continue;

                        Color32 now = _room[idx];
                        if (s >= MenuLayout.GlowEmissive)
                        {
                            // a specular: painted, always
                            _room[idx] = c;
                            continue;
                        }
                        // ONE or TWO steps, and NOTHING when the surface has no headroom left. The wall
                        // around the window is already at the top of its ramp, and v119.0's fallback
                        // "dithered tint" is what put cyan speckles on it. A glow pixel adds light or it
                        // adds nothing; it never paints its own colour onto a surface.
                        int steps = (s == 0 || s == MenuLayout.GlowHotLen) ? 1 : 2;
                        for (int step = 0; step < steps; step++)
                        {
                            Color32 next;
                            if (!up.TryGetValue(now, out next)) break;
                            now = next;
                        }
                        _room[idx] = now;
                    }
                }
            }
        }

        /// <summary>The room's colour -> next-step-up table, shared by the light pass and the glow pass.</summary>
        private Dictionary<Color32, Color32> UpTable()
        {
            var palette = MonitorScreenView.PaletteReadOnly;
            if (palette == null) return null;
            // ONE LADDER, ONE PLACE (v130.11, BUG-090). The rung list lives in MenuLayout.Ladder() so that the
            // tests can walk the same rungs the painter walks; this method only turns the resulting KEY ladder
            // into the colour -> colour lookup the pixel loop needs.
            var keys = MenuLayout.Ladder(palette.ContainsKey);
            var up = new Dictionary<Color32, Color32>(keys.Count);
            foreach (var kv in keys)
            {
                Color32 from, to;
                if (!palette.TryGetValue(kv.Key, out from)) continue;
                if (!palette.TryGetValue(kv.Value, out to)) continue;
                if (!up.ContainsKey(from)) up[from] = to;
            }
            return up;
        }

        /// <summary>
        /// The vignette: the outer corners fall to `void`, and nothing else. No half-dither ring across the
        /// whole frame -- at this size a checker boundary draws a visible dome over the room.
        /// </summary>
        private void Vignette()
        {
            Color32 dark = Ink("void", new Color32(9, 11, 15, 255));
            int rx = W / 2, ry = H / 2;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (_room[i].a == 0) continue;
                    if (x >= MenuLayout.CrtX && x < MenuLayout.CrtX + MenuLayout.CrtW &&
                        y >= MenuLayout.CrtY && y < MenuLayout.CrtY + MenuLayout.CrtH) continue;
                    double dx = (x - rx) / (double)rx;
                    double dy = (y - ry) / (double)ry;
                    double r = Math.Sqrt(dx * dx + dy * dy);
                    if (r > 1.24) _room[i] = dark;
                    else if (r > 1.12 && MenuLayout.Bayer4[((y & 3) << 2) | (x & 3)] < 5) _room[i] = dark;
                }
            }
        }

        /// <summary>Copies one kit sprite into the room buffer at canvas (x0, y0). Alpha 0 is skipped.</summary>
        private bool Blit(string resource, int x0, int y0)
        {
            var tex = Resources.Load<Texture2D>(KitRoot + resource);
            if (tex == null)
            {
                Debug.LogWarning("[HR//0D] menu room: Resources/" + KitRoot + resource + " missing.");
                _roomMissing++;
                return false;
            }
            Color32[] px;
            try { px = tex.GetPixels32(); }
            catch (Exception)
            {
                // READ/WRITE IS OFF ON THIS TEXTURE (BUG-082). Skipping it is not a soft failure -- it is
                // the whole room failing, because every piece of the room is composited this way. Counted
                // and reported by Paint(), and the .meta files now ship isReadable: 1 so it cannot happen.
                _roomMissing++;
                return false;
            }

            int tw = tex.width, th = tex.height;
            bool laid = false;
            for (int y = 0; y < th; y++)
            {
                int dy = y0 + y;
                if (dy < 0 || dy >= H) continue;
                for (int x = 0; x < tw; x++)
                {
                    int dx = x0 + x;
                    if (dx < 0 || dx >= W) continue;
                    var c = px[(th - 1 - y) * tw + x];   // GetPixels32 is bottom-up; the buffer is top-down
                    if (c.a == 0) continue;
                    _room[dy * W + dx] = c;
                    laid = true;
                }
            }
            if (laid) _builtFrom++;
            return true;
        }

        /// <summary>
        /// The painted pixels of a room sprite, as a canvas-sized mask (v130.10, BUG-089). Used for the lamp:
        /// the light pass must skip the fixture, and "the fixture" is its INK, not its bounding box.
        /// </summary>
        private bool[] ReadInk(string resource, int x0, int y0)
        {
            var tex = Resources.Load<Texture2D>(KitRoot + resource);
            if (tex == null) return null;                       // visible loss, counted by _roomMissing above
            Color32[] px;
            try { px = tex.GetPixels32(); }
            catch (Exception) { return null; }
            int tw = tex.width, th = tex.height;
            var ink = new bool[W * H];
            for (int y = 0; y < th; y++)
            {
                int dy = y0 + y;
                if (dy < 0 || dy >= H) continue;
                for (int x = 0; x < tw; x++)
                {
                    int dx = x0 + x;
                    if (dx < 0 || dx >= W) continue;
                    if (px[(th - 1 - y) * tw + x].a != 0) ink[dy * W + dx] = true;
                }
            }
            return ink;
        }

        /// <summary>Is this canvas pixel part of the lamp's own painted body?</summary>
        /// <summary>
        /// Is this canvas pixel the tube's GLASS -- the thing that emits, and therefore must never be a
        /// surface? Read from menu/crt.png's own reveal, not from a rectangle over it (BUG-091). Where the
        /// sprite cannot be read the rectangle is still the fallback, so the behaviour degrades to the old
        /// one instead of lighting the screen.
        /// </summary>
        private bool AtGlassInk(int x, int y)
        {
            if (_glassInk == null)
            {
                var g = new bool[W * H];
                var tex = Resources.Load<Texture2D>(KitRoot + "menu/crt");
                bool read = false;
                if (tex != null)
                {
                    try
                    {
                        var px = tex.GetPixels32();
                        int tw = tex.width, th = tex.height;
                        for (int yy = 0; yy < th; yy++)
                        {
                            int dy = MenuLayout.CrtY + yy;
                            if (dy < MenuLayout.GlassY || dy >= MenuLayout.GlassY + MenuLayout.GlassH) continue;
                            for (int xx = 0; xx < tw; xx++)
                            {
                                int dx = MenuLayout.CrtX + xx;
                                if (dx < MenuLayout.GlassX || dx >= MenuLayout.GlassX + MenuLayout.GlassW) continue;
                                if (px[(th - 1 - yy) * tw + xx].a == 0) continue;   // the sprite is not here
                                g[dy * W + dx] = true;
                                read = true;
                            }
                        }
                    }
                    catch (Exception) { read = false; }
                }
                if (read) _glassInk = g;
                else
                {
                    // no sprite: fall back to the rectangle, but tell the truth about it
                    for (int yy = MenuLayout.GlassY; yy < MenuLayout.GlassY + MenuLayout.GlassH; yy++)
                        for (int xx = MenuLayout.GlassX; xx < MenuLayout.GlassX + MenuLayout.GlassW; xx++)
                            g[yy * W + xx] = true;
                    _glassInk = g;
                    Debug.LogWarning("[HR//0D] menu light: could not read menu/crt, so the glass is skipped " +
                                     "as its RECTANGLE. That rectangle also covers desk rows " +
                                     MenuLayout.DeskY + ".." + (MenuLayout.GlassY + MenuLayout.GlassH) +
                                     ", so those will not take light until the sprite is readable.");
                }
            }
            return _glassInk[y * W + x];
        }

        private bool[] _glassInk;

        private bool AtLampInk(int x, int y)
        {
            if (_lampInk == null) return MenuLayout.InLamp(x, y);   // no sprite: fall back to the click box
            return _lampInk[y * W + x];
        }

        // ------------------------------------------------------------------ open / close

        private static long ReadUtcTicks(string key)
        {
            long ticks;
            return long.TryParse(PlayerPrefs.GetString(key, string.Empty),
                                 System.Globalization.NumberStyles.Integer,
                                 System.Globalization.CultureInfo.InvariantCulture, out ticks) ? ticks : 0L;
        }

        private static void SaveUtcTicks(string key)
        {
            PlayerPrefs.SetString(key, DateTime.UtcNow.Ticks.ToString(
                System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        /// <summary>Called by DeskBootstrap when the app backgrounds or quits.</summary>
        public static void MarkApplicationInactive()
        {
            SaveUtcTicks(LastAppInactiveKey);
        }

        private void LoadSavedWindowDaypart()
        {
            if (_windowDaypart >= 0) return;
            int saved;
            if (int.TryParse(PlayerPrefs.GetString(WindowDaypartKey, string.Empty),
                             System.Globalization.NumberStyles.Integer,
                             System.Globalization.CultureInfo.InvariantCulture, out saved) &&
                saved >= 0 && saved <= 2)
                _windowDaypart = saved;
        }

        private void RerollWindow()
        {
            _windowDaypart = MenuDaypartRandom.Next(0, 3);
            PlayerPrefs.SetString(WindowDaypartKey, _windowDaypart.ToString(
                System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            if (_ready)
            {
                BuildRoom();
                Paint();
            }
        }

        private bool ConsiderIdleReroll(bool includeTimeOutsideMenu)
        {
            long now = DateTime.UtcNow.Ticks;
            long lastClosed = includeTimeOutsideMenu ? ReadUtcTicks(LastMenuClosedKey) : 0L;
            long lastInactive = ReadUtcTicks(LastAppInactiveKey);
            bool due = includeTimeOutsideMenu
                ? MenuAppearanceRules.ShouldReroll(now, lastClosed, lastInactive)
                : MenuAppearanceRules.AppWasInactiveLongEnough(now, lastInactive);
            // An app-background interval is single-use. Time since leaving the menu remains independently
            // tracked by LastMenuClosedKey, so a later eligible return still rerolls.
            PlayerPrefs.DeleteKey(LastAppInactiveKey);
            if (due) RerollWindow();
            return due;
        }

        /// <summary>On resume from a long background interval, refresh immediately only if the menu is visible.</summary>
        public void ApplicationReturned()
        {
            ConsiderIdleReroll(false);
        }

        private static string WindowSpriteResource(int daypart)
        {
            switch (daypart)
            {
                case 0: return "menu/window_day";
                case 1: return "menu/window_dusk";
                default: return "menu/window_night";
            }
        }

        public bool Open(bool hasSave, bool runInProgress, bool consentDecided, bool consentGranted,
                         float roomVolume, float sfxVolume, bool muted)
        {
            LoadSavedWindowDaypart();
            ConsiderIdleReroll(true);
            if (!Build()) return false;
            _hasSave = hasSave;
            _runInProgress = runInProgress;
            _consentDecided = consentDecided;
            _consentGranted = consentGranted;
            _roomVolume = roomVolume;
            _sfxVolume = sfxVolume;
            _muted = muted;
            _pauseMode = false;
            _screen = MenuScreen.Root;
            _items = MenuRules.Root(_hasSave, _runInProgress);
            _index = 0;
            _open = true;
            _root.SetActive(true);
            // the six screens start at six different points in their cycles, or they blink in unison
            for (int i = 0; i < _screenPhase.Length; i++)
                _screenPhase[i] = (float)((MenuLayout.DustHash(i, 7) & 0xFFFF) / 65535.0 * MenuLayout.StackCycle);
            _breachNext = UnityEngine.Random.Range((float)MenuLayout.BreachMin, (float)MenuLayout.BreachMax);
            _breachScreen = -1;
            _breachLeft = 0f;
            // the tube is cold for a beat, then the rows type themselves in (see Text())
            _bootReveal = 0f;
            _clock = 0f;
            Paint();
            return true;
        }

        /// <summary>Opens the existing menu art as a live-shift pause screen.</summary>
        public bool OpenPause(bool consentDecided, bool consentGranted, float roomVolume, float sfxVolume, bool muted)
        {
            if (!Open(true, true, consentDecided, consentGranted, roomVolume, sfxVolume, muted)) return false;
            _pauseMode = true;
            _screen = MenuScreen.Pause;
            _items = MenuRules.Pause();
            _index = 0;
            Paint();
            return true;
        }

        private void ShowParentScreen()
        {
            if (_pauseMode)
            {
                _screen = MenuScreen.Pause;
                _items = MenuRules.Pause();
            }
            else
            {
                _screen = MenuScreen.Root;
                _items = MenuRules.Root(_hasSave, _runInProgress);
            }
            _index = 0;
            Paint();
        }

        public void OpenSettings()
        {
            if (!_open) return;
            _screen = MenuScreen.Settings;
            _items = MenuRules.Settings(_muted);
            _index = 0;
            Paint();
        }

        public void Close()
        {
            _open = false;
            SaveUtcTicks(LastMenuClosedKey);
            if (_root != null) _root.SetActive(false);
        }

        /// <summary>
        /// THE ANIMATION. Everything that moves in the front door moves here: the six wall screens cycle
        /// their readouts, one of them can flood red for the breach, and the dust falls. Nothing else
        /// moves -- a menu where the furniture drifts is a menu nobody can read.
        /// </summary>
        // ---- v119 interactivity -------------------------------------------------------------------
        // What the pointer is over, in canvas px: the row it is on, the tube of the cluster, and whether it
        // is on a prop that reacts. Recorded by DeskBootstrap (which owns the pointer) and drawn by the
        // renderer, so hover is a STATE of the menu and not a separate overlay that can disagree with it.
        private int _hoverRow = -1;
        private int _hoverCell = -1;
        private bool _hoverLamp, _hoverKeyboard, _hoverTube;

        /// <summary>The pointer, in canvas px, or (-1,-1) when there is no pointer (keyboard-only play).</summary>
        public void SetPointer(int x, int y, int rowCount)
        {
            if (!_open) return;
            int rowTop = RowTop_();
            int row = MenuLayout.RowAt(x, y, rowCount, rowTop);
            // A printed manual note is information, not a row-shaped control. Disabled rows neither select nor
            // catch a tap, so the description cannot accidentally choose the previously armed action.
            if (row >= 0 && row < _items.Count && !_items[row].Enabled) row = -1;
            int cell = MenuLayout.StackCellAt(x, y);
            bool lamp = MenuLayout.InLamp(x, y);
            bool kb = MenuLayout.InKeyboard(x, y);
            // the main monitor itself (v130.7): the one prop whose light the player asked to see landing on
            // the desk. It is the glass, not the whole case, so the bezel glow still reads as the screen's.
            // ...but NOT the part of the glass the rows are drawn on: those pixels are the door, and the
            // four pills must keep winning there. The glass is a switch only where it is not a row.
            bool tube = MenuLayout.InGlass(x, y) && !MenuLayout.InRowBlock(x, y, rowCount, rowTop);
            if (row == _hoverRow && cell == _hoverCell && lamp == _hoverLamp && kb == _hoverKeyboard &&
                tube == _hoverTube) return;
            _hoverRow = row; _hoverCell = cell; _hoverLamp = lamp; _hoverKeyboard = kb; _hoverTube = tube;
            if (row >= 0 && row != _index) _index = row;
            Paint();
        }

        /// <summary>Clears the pointer state (the mouse left the window, or a controller took over).</summary>
        public void ClearPointer()
        {
            if (_hoverLamp) _hoverWarmLeft = 0.18f;      // one breath of warmth as the pointer leaves
            if (_hoverRow < 0 && _hoverCell < 0 && !_hoverLamp && !_hoverKeyboard && !_hoverTube) return;
            _hoverRow = -1; _hoverCell = -1; _hoverLamp = false; _hoverKeyboard = false; _hoverTube = false;
            Paint();
        }

        public int HoverRow { get { return _hoverRow; } }
        public int HoverCell { get { return _hoverCell; } }
        public bool HoverLamp { get { return _hoverLamp; } }
        /// <summary>v130.7: the pointer is on the main monitor's glass.</summary>
        public bool HoverMainMonitor { get { return _hoverTube; } }
        public bool HoverKeyboard { get { return _hoverKeyboard; } }

        /// <summary>
        /// The keyboard's reveal: when the player moves with a key or a stick, the rows show their own keys
        /// (UP/DOWN/ENTER) in place of the footer's one-line hint. Switches itself off again after a few
        /// seconds of pointer silence, because a permanent cheat-sheet is clutter.
        /// </summary>
        public void NoteKeyboardUse()
        {
            _keyboardHint = 1f;
        }

        private float _keyboardHint;
        private float _hoverWarmLeft;      // how long the lamp hover's warmth lingers after the pointer leaves
        // the touch confirm: the row a first tap armed, and how long it stays armed (v120)
        private int _armedRow = -1;
        private float _armedLeft;
        /// <summary>True while a touch tap is waiting for its confirming second tap.</summary>
        public bool ConfirmArmed { get { return _armedRow >= 0 && _armedLeft > 0f; } }
        public int ArmedRow { get { return _armedRow; } }
        private bool _lampOn = true;
        private float _bootReveal;

        private void Update()
        {
            if (!_open || _tex == null) return;
            float dt = Time.unscaledDeltaTime;
            _clock += dt;
            if (_keyboardHint > 0f) _keyboardHint = Math.Max(0f, _keyboardHint - dt * 0.35f);
            if (_armedRow >= 0)
            {
                _armedLeft -= dt;
                if (_armedLeft <= 0f) { _armedRow = -1; Paint(); }     // it went stale: un-arm, visibly
            }
            if (_hoverWarmLeft > 0f)
            {
                _hoverWarmLeft = Math.Max(0f, _hoverWarmLeft - dt);
                if (_hoverWarmLeft <= 0f) Paint();       // the last repaint is the one that clears it
            }
            if (_lampFlare > 0f)
            {
                _lampFlare = Math.Max(0f, _lampFlare - dt / FlareSeconds);
                Paint();                                  // the flare is a frame-by-frame decay, so repaint
            }
            if (_stackFlare > 0f) _stackFlare = Math.Max(0f, _stackFlare - dt);

            // ---- THE TUBES ARE LIVE (v130.6). The cluster's flicker is a function of `_clock`, which only
            // advances here; without this line the picture on the front door was painted once and frozen, so
            // six CRTs that are supposed to be running looked like clip art -- and a switch on them would have
            // looked like it did nothing. 12 fps is enough for a 3-step flicker and cheap for a 480x270 bake.
            // THE MAIN MONITOR'S LIGHT IS DRAWN, NOT ONLY COMPUTED (v130.7). The front door's painter lights
            // `_room` once, at BuildRoom; the tube's wash on the wood was measured in the rig and then never
            // baked into the picture, so the player could not see it while the tests said it was there. While
            // the tube is on, the room is re-lit at 6 fps -- enough for a wash, cheap for a 480x270 bake.
            if (_tubeOn)
            {
                _roomDirty += dt;
                if (_roomDirty >= 1f / 6f) { _roomDirty = 0f; Paint(); }
            }
            if (_stackOn || _stackFlare > 0f)
            {
                _stackDirty += dt;
                if (_stackDirty >= 1f / 12f)
                {
                    _stackDirty = 0f;
                    Paint();
                }
            }

            // the keyboard's text window: types itself in, sits, then fades out TypeWindowSeconds after the
            // last click on the keyboard. It repaints only while it is doing something, and the last repaint
            // is the one that clears it (BUG-078: an overlay that stops being painted keeps its last frame).
            if (_typeLine > 0)
            {
                bool live = _typeLeft > 0f || _typeReveal > 0f;
                if (_typeLeft > 0f)
                {
                    _typeLeft -= dt;
                    float want = Math.Min(1f, _typeReveal + dt * 6f);
                    if (want != _typeReveal) { _typeReveal = want; Paint(); }
                }
                else if (_typeReveal > 0f)
                {
                    _typeReveal = Math.Max(0f, _typeReveal - dt / TypeFadeSeconds);
                    Paint();
                }
                if (_typeLeft <= 0f && _typeReveal <= 0f && live)
                {
                    _typeLine = 0;                 // window closed: the next click starts a fresh box
                    Paint();
                }
            }

            // the breach: a random screen, rationed to one every 14-26 s
            if (_breachLeft > 0f)
            {
                _breachLeft -= dt;
                if (_breachLeft <= 0f) _breachScreen = -1;
            }
            else
            {
                _breachNext -= dt;
                if (_breachNext <= 0f)
                {
                    _breachScreen = UnityEngine.Random.Range(0, 6);
                    _breachLeft = (float)MenuLayout.BreachHold;
                    _breachNext = UnityEngine.Random.Range((float)MenuLayout.BreachMin, (float)MenuLayout.BreachMax);
                }
            }
            Paint();
        }

        // ------------------------------------------------------------------ input (called by the router)

        public void Move(int delta)
        {
            if (!_open) return;
            _index = MenuRules.MoveSkipping(_items, _index, delta);
            Paint();
        }

        public bool Step(int delta)
        {
            if (!_open) return false;
            if (_screen == MenuScreen.Manual)
            {
                if (delta != 0) SetManualPage(_manualPage + (delta < 0 ? -1 : 1));
                return true;
            }
            if (_screen != MenuScreen.Settings) return false;
            if (_index == 0) _roomVolume = MenuRules.StepVolume(_roomVolume, delta);
            else if (_index == 1) _sfxVolume = MenuRules.StepVolume(_sfxVolume, delta);
            else if (_index == 2) { if (delta != 0) _muted = !_muted; }
            else return false;              // DATA & CONSENT and BACK are chosen, not stepped

            if (_game != null) _game.ApplyAudioSettings(_roomVolume, _sfxVolume, _muted);
            _items = MenuRules.Settings(_muted);
            Paint();
            return true;
        }

        private void SetManualPage(int page)
        {
            _manualPage = ManualRules.ClampPage(page);
            _items = MenuScreenText.ManualRows(_manualPage);
            _index = _manualPage > 0 ? 2 : 3; // select an available navigation action, never an observation
            Paint();
        }

        public bool Choose()
        {
            if (!_open || _index < 0 || _index >= _items.Count) return false;
            var item = _items[_index];
            if (!item.Enabled) return false;

            switch (item.Action)
            {
                case MenuAction.OpenSettings:
                    _screen = MenuScreen.Settings;
                    _items = MenuRules.Settings(_muted);
                    _index = 0;
                    Paint();
                    return false;

                case MenuAction.OpenConsent:
                    _screen = MenuScreen.Consent;
                    _items = MenuRules.Consent(_consentGranted, _consentDecided);
                    _index = 0;
                    Paint();
                    return false;

                case MenuAction.OpenCredits:
                    _screen = MenuScreen.Credits;
                    _items = new List<MenuItem> { new MenuItem(MenuAction.Back, "BACK", true) };
                    _index = 0;
                    Paint();
                    return false;

                case MenuAction.OpenManual:
                    _screen = MenuScreen.Manual;
                    _manualPage = 0;
                    _items = MenuScreenText.ManualRows(_manualPage);
                    _index = 3; // NEXT PAGE is the first available navigation row
                    Paint();
                    return false;

                case MenuAction.ManualPrev:
                    if (_screen == MenuScreen.Manual) SetManualPage(_manualPage - 1);
                    return false;

                case MenuAction.ManualNext:
                    if (_screen == MenuScreen.Manual) SetManualPage(_manualPage + 1);
                    return false;

                case MenuAction.ReplayTutorial:
                    return true;         // bootstrap closes the door and opens isolated guided practice

                case MenuAction.Back:
                    ShowParentScreen();
                    return false;

                case MenuAction.SaveNow:
                    bool saved = _game != null && _game.PersistSave();
                    item.Label = saved ? "RUN SAVED" : "SAVE FAILED";
                    Paint();
                    return false;

                case MenuAction.SaveAndFrontDoor:
                    if (_game == null || !_game.PersistSave())
                    {
                        item.Label = "SAVE FAILED";
                        Paint();
                        return false;
                    }
                    _pauseMode = false;
                    _screen = MenuScreen.Root;
                    _items = MenuRules.Root(true, true);
                    _index = 0;
                    Paint();
                    return false;

                case MenuAction.OpenSurrenderConfirm:
                    _screen = MenuScreen.SurrenderConfirm;
                    _items = MenuRules.SurrenderConfirm();
                    _index = 1; // default to the safe exit, not the destructive confirmation
                    Paint();
                    return false;

                case MenuAction.ConfirmSurrender:
                    return true; // bootstrap commits the existing loss outcome after closing the confirmation

                case MenuAction.None:
                    ApplySettingRow();
                    return false;

                default:
                    return true;         // Continue / NewRun: the bootstrap decides what that means
            }
        }

        public bool Back()
        {
            if (!_open) return false;
            if (_screen != MenuScreen.Root && _screen != MenuScreen.Pause)
            {
                ShowParentScreen();
                return false;
            }
            return true;                  // close the menu and return to the live shift (or start screen)
        }

        private void ApplySettingRow()
        {
            if (_screen == MenuScreen.Settings)
            {
                Step(1);                       // SPACE on a volume is "up"; LEFT/RIGHT is how you go down
                return;
            }
            if (_screen == MenuScreen.Consent && _index == 0)
            {
                // BUG-065: the row that LOOKS like the decision is the decision. One key, one toggle, saved.
                _consentDecided = true;
                _consentGranted = !_consentGranted;
                if (_game != null) _game.ApplyConsent(_consentGranted);
                _items = MenuRules.Consent(_consentGranted, _consentDecided);
                Paint();
            }
        }

        public MenuAction SelectedAction()
        {
            if (_index < 0 || _index >= _items.Count) return MenuAction.None;
            return _items[_index].Action;
        }

        // ------------------------------------------------------------------ paint

        /// <summary>
        /// One frame. Order matters and is asserted by the tests:
        ///   room -> live wall screens -> dust -> text -> flip -> upload
        /// The flip is LAST. Calling any raster helper after it inverts the y again and clips every line
        /// off the top of the glass (BUG-072: the shipped menu drew nothing at all).
        /// </summary>
        private void Paint()
        {
            if (_tex == null || _glyphs == null || _room == null) return;
            if (_frame == null || _frame.Length != W * H) _frame = new Color32[W * H];

            Array.Copy(_room, _frame, _frame.Length);

            // THE UNCOMPOSITED ROOM (v119.4, BUG-082). If Unity would not give up the room's pixels, the
            // buffer is empty and the menu would draw its text onto whatever is behind it -- which is what
            // the player photographed. Paint a flat cabinet and a tube instead: ugly is recoverable, text
            // over a desk scene is a bug report with no diagnosis in it.
            if (_roomMissing > 0)
            {
                if (!_roomWarned)
                {
                    _roomWarned = true;
                    // BUG-154: this sat inside Paint(), so a fallback room printed an ERROR every frame. Once.
                    HrLog.ErrorOnce("menu.fallback.door",
                        "menu is drawing the FALLBACK door: the room could not be read. The front door will " +
                        "look like a flat cabinet until HR//0D > Import Art Kit is run and its .meta files are " +
                        "readable (isReadable: 1).");
                }
                CabinetAndTube(_frame);
            }
            else
            {
                StackScreens(_frame);
            }
            Dust(_frame);
            Props();          // v119: the lamp and the keyboard answer the pointer
            Text(_frame);

            MonitorScreenRaster.FlipToTextureOrder(_frame, W, H);
            _tex.SetPixels32(_frame);
            _tex.Apply(false);
        }

        /// <summary>
        /// The rail of screens. Each one cycles a cybersecurity readout; a random one floods red for the
        /// breach. The tubes are the room's only other light, so they are drawn at full brightness and the
        /// wall behind them is left alone -- the screens are small enough not to need their own light pass.
        /// </summary>
        private void StackScreens(Color32[] buf)
        {
            // the six readouts cycle in this order; the table lives in MenuLayout so the twin renderer
            // (tools/art/make_menu_composite.py) paints exactly what the game paints
            var readouts = MenuLayout.StackReadouts;
            Color32 on = Ink("teal_1", new Color32(9, 20, 26, 255));
            Color32 hot = Ink("white", new Color32(232, 242, 244, 255));
            Color32 dim = Ink("teal_0", new Color32(5, 9, 13, 255));
            Color32 off = Ink("void", new Color32(9, 11, 15, 255));
            Color32 red = Ink("red_2", new Color32(194, 58, 81, 255));
            Color32 beam = Ink("cyan_2", new Color32(101, 194, 194, 255));
            Color32 beam_dither = Ink("cyan_1", new Color32(42, 113, 122, 255));
            Color32 line_colour = Ink("cyan_2", new Color32(101, 194, 194, 255));
            Color32 led = Ink("cyan_2", new Color32(101, 194, 194, 255));
            Color32 white = Ink("white", new Color32(232, 242, 244, 255));

            // the tube of cell n, in canvas px -- the case's bevel, then the chin. Same numbers as the
            // generator (make_menu_room.py::_screen), so the paint lands inside the case that was drawn.
            for (int n = 0; n < MenuLayout.StackCells.Length; n++)
            {
                int[] cell = MenuLayout.StackCells[n];
                int bx = MenuLayout.StackBezel, chin = MenuLayout.StackChin;
                int sx = cell[0] + bx;
                int sy = cell[1] + bx;
                int sw = cell[2] - bx * 2;
                int sh = cell[3] - bx - chin;
                if (sw <= 0 || sh <= 0) continue;
                bool breached = (_breachScreen == n && _breachLeft > 0f) && _stackOn;
                if (!_stackOn)
                {
                    // a dead tube: the case stays, the glass goes to its darkest step, one cold reflection
                    for (int y = sy; y < sy + sh; y++)
                        for (int x = sx; x < sx + sw; x++)
                            if (x >= 0 && y >= 0 && x < W && y < H) buf[y * W + x] = off;
                    for (int x = sx; x < sx + sw; x++)
                        if (sy + 2 < H && x < W) buf[(sy + 2) * W + x] = dim;
                    continue;
                }

                // the flicker: a 3-step brightness on a fast, non-periodic beat. A CRT that is CAPTURED
                // by a camera flickers; this is the whole reason the cluster reads as live hardware.
                float phase = _clock * 2.2f + _screenPhase[n] + (n % 3) * 1.7f;
                int flick = (int)(phase * 3f) % 5;
                Color32 glass = breached ? red : (flick == 4 ? dim : (flick == 3 ? off : on));

                for (int y = sy; y < sy + sh; y++)
                {
                    for (int x = sx; x < sx + sw; x++)
                    {
                        if (x < 0 || y < 0 || x >= W || y >= H) continue;
                        // the beam: the top of the tube is always brighter, the bottom falls into teal
                        int t = y - sy;
                        Color32 c = glass;
                        if (t == 0) c = breached ? hot : beam;
                        else if (t == 1 && (x + y) % 3 != 0) c = beam_dither;
                        else if (t >= sh - 2) c = dim;
                        buf[y * W + x] = c;
                    }
                }

                // HOVER (v119): the tube under the pointer brightens a step -- the cluster is six machines,
                // and pointing at one should make it feel looked-at. This runs BEFORE the readout so the
                // text stays on top of it.
                //
                // Unity has NO `==` on Color32. v119 wrote `if (glass == on)` and it compiled only because
                // this project's headless stub had invented the operator; the player's editor rejected it
                // with CS0019. Compare channels, and only when the tube is actually lit.
                if (n == _hoverCell && !breached && flick < 3)
                {
                    for (int y = sy; y < sy + sh; y++)
                        for (int x = sx; x < sx + sw; x++)
                            if (x >= 0 && x < W && y >= 0 && y < H) buf[y * W + x] = beam_dither;
                }

                var lines = readouts[n % readouts.Length];
                for (int line = 0; line < lines.Length && line < 3; line++)
                {
                    int ly = sy + 2 + line * 3;
                    if (ly >= sy + sh - 1) break;
                    int lw = Math.Min(lines[line].Length, sw - 2);
                    for (int i = 0; i < lw; i++)
                    {
                        int x = sx + 1 + i;
                        if (x < 0 || x >= W || ly < 0 || ly >= H) continue;
                        buf[ly * W + x] = breached ? white : line_colour;
                    }
                }

                // the power LED in the corner of the chin, mirrored from the art
                int led_x = sx + sw - 1, led_y = cell[1] + cell[3] - 3;
                if (led_x >= 0 && led_x < W && led_y >= 0 && led_y < H)
                    buf[led_y * W + led_x] = breached ? white : led;
            }
        }

        /// <summary>
        /// Dust that FALLS. Each mote is a 1 px dot with a hash-derived start position, speed and phase; it
        /// wraps around the frame as it falls, drifting left with the room's draught. Nothing about it is
        /// random per frame, so the motes travel instead of sparkling.
        /// </summary>
        private void Dust(Color32[] buf)
        {
            if (buf == null || buf.Length < W * H || MenuLayout.DustCount <= 0) return;
            Color32 grain = Ink("steel_1", new Color32(26, 31, 38, 255));
            Color32 faint = Ink("wall_2", new Color32(24, 28, 32, 255));
            for (int i = 0; i < MenuLayout.DustCount; i++)
            {
                uint h1 = MenuLayout.DustHash(i, 3);
                uint h2 = MenuLayout.DustHash(i, 11);
                double speed = MenuLayout.DustFallSpeed * (0.55 + (h2 & 0xFF) / 255.0 * 0.9);
                double x0 = (h1 & 0xFFFF) / 65535.0 * W;
                double y0 = ((h1 >> 16) & 0xFFFF) / 65535.0 * H;
                double y = (y0 + _clock * speed) % H;
                double x = (x0 - _clock * MenuLayout.DustDriftSpeed * (0.6 + ((h2 >> 8) & 0xFF) / 255.0)
                            + Math.Sin(_clock * 0.7 + i) * 1.6) % W;
                if (x < 0) x += W;
                int xi = (int)x, yi = (int)y;
                if (xi < 0 || yi < 0 || xi >= W || yi >= H) continue;
                int p = yi * W + xi;
                if (buf[p].a == 0) continue;
                // never on the glass: a mote on the screen you are reading is a dead pixel
                if (xi >= MenuLayout.GlassX && xi < MenuLayout.GlassX + MenuLayout.GlassW &&
                    yi >= MenuLayout.GlassY && yi < MenuLayout.GlassY + MenuLayout.GlassH) continue;
                buf[p] = (i % 3 == 0) ? grain : faint;
                if (i % 7 == 0 && xi + 1 < W) buf[yi * W + xi + 1] = faint;
            }
        }

        /// <summary>Every line the door paints. Nothing here may touch the buffer after the flip.</summary>
        private void Text(Color32[] buf)
        {
            // the title block: 2x, tight tracking, glyphs bled 1 px for weight; ZERO DAY 4 px under it
            Title(buf, Title_(), MenuLayout.TitleTop, "white", MenuLayout.TitleScale);
            string sub = Subtitle_();
            if (!string.IsNullOrEmpty(sub))
                Title(buf, sub, MenuLayout.SubtitleTop, "red_2", MenuLayout.TitleScale);
            string tag = Tagline_();
            int taglineTop = _screen == MenuScreen.Pause ? MenuLayout.PauseTaglineTop : MenuLayout.TaglineTop;
            if (!string.IsNullOrEmpty(tag)) Centre(buf, tag, taglineTop, "amber_3", 1);

            // Credits uses four authored name lines between its tagline and the existing BACK control.
            // The source copy remains exact; the monitor atlas deliberately renders its established all-caps face.
            if (_screen == MenuScreen.Credits)
            {
                for (int i = 0; i < MenuScreenText.CreditsNames.Length; i++)
                    Centre(buf, MenuScreenText.CreditsNames[i],
                           MenuLayout.CreditsNamesTop + i * MenuLayout.CreditsNameStep, "paper_2", 1);
            }

            // a rule between the title block and the rows: the concept has one and it is what stops the
            // header reading as a fourth row. Credits needs a lower divider to make room for all four names.
            Rule(buf, _screen == MenuScreen.Pause ? MenuLayout.PauseRuleTop :
                    _screen == MenuScreen.Credits ? MenuLayout.CreditsRuleTop : MenuLayout.RuleTop);

            // THE BOOT REVEAL (v119). The rows do not pop in: the tube warms up, then each row types itself
            // in 90 ms apart. It is 0.5 s of ceremony that makes the front door feel like a machine waking
            // up rather than a pause screen -- and it is skipped entirely once the player has moved a key,
            // because a player who is already playing should never be made to wait for an animation.
            _bootReveal = Math.Min(1f, _bootReveal + Time.unscaledDeltaTime * 3.2f);
            bool revealing = _bootReveal < 1f && _keyboardHint <= 0f;
            var rows = BuildRows();
            float revealRows = _bootReveal * (rows.Count + 1.5f);
            for (int i = 0; i < rows.Count; i++)
            {
                if (revealing && i >= revealRows) break;
                bool hovered = i == _hoverRow && !rows[i].Selected;
                bool armed = i == _armedRow && _armedLeft > 0f;
                // THE SELECTION (v119.4, BUG-083). It was a near-white fill (paper_2 on cyan_1), which read
                // as "this row is disabled" -- grey text on a white bar, the most muted thing on the screen,
                // chosen for the most likely next action. The selection is now the tube's own CYAN at its
                // mid step, the label cut out in `void`: a lit readout, which is what the console language
                // in this room already says. Colour carries the meaning; brightness carries the emphasis.
                // ---- THE THREE STATES (v120). ARMED is the row the player is pointing at (a cyan frame and a
                // glowing label); CONFIRMED is the row a touch has pressed once (a hot fill with the label cut
                // out). The two contrasts are deliberately opposite: one is light AROUND dark text, the other
                // is dark text IN light -- which is how a player tells "aiming" from "pressed" at a glance.
                // ---- THE FILL AND THE INK ARE ONE DECISION (v126).
                // v120 left the SELECTED row painting `void` on `void` -- a black label on a black bar, so the
                // most important row on the screen was invisible and all the player could see of it was the
                // glow halo around nothing. It read as "the text is distorted", and honestly it looked like
                // static. The three states are now stated once, here:
                //   ARMED     cyan fill, `void` label          (light AROUND dark text = "pressed")
                //   SELECTED  void fill, `white` label + halo   (dark text lit from inside = "this one")
                //   IDLE      void fill, `paper_2`; hovered adds a 1 px cyan edge and a `white` label
                string fill;
                string ink;
                if (armed) { fill = "cyan_2"; ink = "void"; }
                else if (rows[i].Selected) { fill = "void"; ink = "white"; }
                else { fill = "void"; ink = hovered ? "white" : "paper_2"; }
                var pill = MenuLayout.Row(i, fill, ink, rows.Count, RowTop_());
                DrawPill(buf, pill, rows[i].Selected || armed);
                // the hover case: draw the row's edge in the tube's cyan, one pixel, no fill. A hovered row
                // is a PREVIEW of the selection, so it gets the selection's colour and none of its weight.
                if (hovered && !armed) HoverEdge(buf, pill);
                CentreIn(buf, rows[i].Label, pill, ink);
                if (Screen == MenuScreen.Settings && i < 2) DrawVolumeAdjusters(buf, pill, ink);
                // THE SELECTION GLOWS (v120): the selected row's own label steps UP its ink ramp and is
                // dithered at the glyph edges, so the words read as lit from inside the bar rather than cut
                // out of it. The bar steps DOWN at the same time (void), which is what gives the glow somewhere
                // to go -- two light things next to each other is not contrast.
                if (rows[i].Selected && !armed) GlowLabel(buf, rows[i].Label, pill);
            }

            if (_lampFlare > 0f) LampFlare(buf);

            // the keyboard's text window, over the tube, above the footer
            if (TypeWindowOpen) TextWindow(buf);

            if (Screen == MenuScreen.Settings)
                Centre(buf, Footer_(), MenuLayout.SettingsFooterTop, "paper_2", 1);
            else
                Centre(buf, Footer_(), MenuLayout.FooterTop, "paper_2", 1);
        }

        /// <summary>
        /// THE KEYBOARD'S TEXT WINDOW (v119.5). A small terminal box that pops out over the tube when the
        /// keyboard is clicked, types the line on a caret, and DISSOLVES in an ordered dither once it has
        /// been left alone for TypeWindowSeconds -- the same dither the light falls off with, so the box
        /// belongs to the room instead of floating over it.
        ///
        /// Everything is drawn from the atlas at 1x, inside the tube's picture area, and the box is clipped
        /// to the glass the same way the title is, so it can never spill onto the bezel.
        /// </summary>
        private void TextWindow(Color32[] buf)
        {
            // THE WINDOW'S PLACE (v119.5). It is NOT on the tube: the tube is the menu, and a box over it
            // covers the rows the player is choosing between -- the first version did exactly that, and the
            // screenshot of it was enough to move it. It hangs off the KEYBOARD instead, on the front face
            // of the desk, which is where a pop-up from a physical keyboard would appear, and it is drawn
            // after the room but before the text so it can never cover a row.
            int x0 = MenuLayout.TypeWindowX, x1 = x0 + MenuLayout.TypeWindowW;
            int lineH = 9;
            int y1 = MenuLayout.TypeWindowY + MenuLayout.TypeWindowH;
            int y0 = MenuLayout.TypeWindowY;

            // how visible it is: solid while it is live, then a dissolve over TypeFadeSeconds
            float vis = _typeLeft > 0f ? 1f : _typeReveal;

            Color32 fill = Ink("void", new Color32(9, 11, 15, 255));
            Color32 dark = Ink("steel_0", new Color32(14, 17, 19, 255));
            Color32 edge = Ink("cyan_1", new Color32(42, 113, 122, 255));
            Color32 head = Ink("cyan_2", new Color32(101, 194, 194, 255));

            for (int y = y0; y < y1; y++)
            {
                if (y < 0 || y >= H) continue;
                for (int x = x0; x < x1; x++)
                {
                    if (x < 0 || x >= W) continue;
                    bool border = (y == y0) || (y == y1 - 1) || (x == x0) || (x == x1 - 1);
                    // the ordered dissolve: a stable per-pixel rank, so the box thins evenly instead of
                    // flickering. 4x4 Bayer is enough at this size and costs no table lookup.
                    if (vis < 1f && !border)
                    {
                        int bx = x & 3, by = y & 3;
                        int rank = (int)((Bayer4[by * 4 + bx]) * 16f);       // 0..15
                        if (rank >= (int)Math.Round(vis * 16f)) continue;
                    }
                    else if (vis < 1f)
                    {
                        // the frame dissolves LAST: at half-fade the box still reads as a box
                        if (((x + y) & 1) != 0) continue;
                    }
                    buf[y * W + x] = border ? edge : fill;
                }
            }
            // the header strip: one row of steel under the top edge, the box's own title in it
            for (int x = x0 + 1; x < x1 - 1 && x < W; x++)
            {
                if (y0 + 1 < 0 || y0 + 1 >= H) continue;
                buf[(y0 + 1) * W + x] = dark;
            }
            DrawScaledClipped(buf, "TERMINAL", x0 + 4, y0 + 2, "cyan_2", 1, MenuLayout.LetterGap, 0, false);

            // the two body lines: the previous line greyed, the newest typing itself in on a caret
            int ly = y0 + lineH + 4;
            if (_typeLine >= 2)
                DrawScaledClipped(buf, _typeLines[_typeLine - 2], x0 + 4, ly, "paper_2", 1,
                                  MenuLayout.LetterGap, 0, false);
            string newest = _typeLines[Math.Max(0, _typeLine - 1)];
            int shown = Math.Min(newest.Length, (int)(_typeReveal * newest.Length + 0.001f));
            if (shown > 0)
                DrawScaledClipped(buf, newest.Substring(0, shown), x0 + 4, ly + lineH, "white", 1,
                                  MenuLayout.LetterGap, 0, false);
            // the caret: a 4x7 block that blinks at 2 Hz, only while the window is live
            if (_typeLeft > 0f && Math.Sin(_clock * 6.3) > -0.2 && shown < newest.Length + 1)
            {
                int cx = x0 + 4 + shown * (MenuLayout.GlyphW + MenuLayout.LetterGap);
                int cy = ly + lineH;
                for (int y = cy; y < cy + MenuLayout.GlyphH; y++)
                    for (int x = cx; x < cx + 4; x++)
                        if (x >= 0 && x < W && y >= 0 && y < H && x < x1 - 2) buf[y * W + x] = head;
            }
        }

        /// <summary>A 4x4 ordered-dither matrix, 0..1. The glow and the box's dissolve share the language.</summary>
        private static readonly float[] Bayer4 =
        {
             0f,  8f,  2f, 10f,
            12f,  4f, 14f,  6f,
             3f, 11f,  1f,  9f,
            15f,  7f, 13f,  5f,
        };

        /// <summary>
        /// PROPS THAT ANSWER (v119). Two of the room's objects are interactive, and both react in the same
        /// language as the rows: a hover warms them, a click does something small and harmless.
        ///
        ///   the lamp     -- hover lifts the shade's mouth a step; click toggles the warm key off and on.
        ///                   Turning the light off is the fastest way to show a player that the glow is
        ///                   LIGHT and not paint, and it reads as "this room is object, not backdrop".
        ///   the keyboard -- hover lights the keycaps; click types a line onto the tube's footer. A joke,
        ///                   but it is the cheapest proof that the desk is part of the interface.
        /// </summary>
        private void Props()
        {
            if (_hoverLamp)
            {
                // ---- THE WHOLE FIXTURE ANSWERS (v120). The player: "the lamp hover lights up only the bottom
                // part, could we make the whole lamp and everything near it lit up as well". It used to paint
                // three rows under the shade's mouth. Now the hover walks every pixel of the lamp's own
                // bounding box UP ITS OWN RAMP (shade, pole, base), and separately warms the desk inside the
                // lamp's pool -- so hovering says "this is one object that lights that surface", which is the
                // truth, instead of "there is a bright line here".
                if (_lampOn) HoverWarm(MenuLayout.LampX - 6, MenuLayout.LampY - 4,
                                       MenuLayout.LampW + 12, MenuLayout.LampH + 8, 1);
                else HoverWarm(MenuLayout.LampX - 6, MenuLayout.LampY - 4,
                               MenuLayout.LampW + 12, MenuLayout.LampH + 8, 0);

                // its pool: everything standing in the light gets the same treatment, dithered at the edge so
                // the pool has no hard rim (a rim reads as paint -- rule 2)
                var pool = MenuLayout.LampLight();
                for (int y = MenuLayout.DeskY; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        double dx = (x - pool.X) / (double)pool.Rx;
                        double dy = (y - pool.Y) / (double)pool.Ry;
                        double r = Math.Sqrt(dx * dx + dy * dy);
                        if (r >= 1.0) continue;
                        if (r > 0.72 && ((x + y) & 1) != 0) continue;      // the soft edge
                        int i = y * W + x;
                        var up = UpTable();
                        Color32 lifted;
                        if (up != null && up.TryGetValue(_frame[i], out lifted)) _frame[i] = lifted;
                    }
                }
            } else if (_hoverWarmLeft > 0f)
            {
                // the hover fades: repaint so the room goes back to how it was, not stay warm under the mouse
                Paint();
            }
            if (_hoverKeyboard)
            {
                Color32 lit = Ink("cyan_2", new Color32(101, 194, 194, 255));
                // the keycaps are at (305 + col*7, 190 + row*4), 5x2 each -- see make_menu_room.py
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 11; col++)
                    {
                        int x = 305 + col * 7, y = 190 + row * 4;
                        if (x < 0 || x + 5 > W || y < 0 || y + 2 > H) continue;
                        for (int yy = y; yy < y + 2; yy++)
                            for (int xx = x; xx < x + 5; xx++)
                                if (((xx + yy) & 1) == 0) _frame[yy * W + xx] = lit;
                    }
            }
        }

        /// <summary>
        /// Lifts a rectangle one step up each pixel's own ramp. The honest version of "highlight": it cannot
        /// invent a colour, only walk a material toward the light it is already under.
        /// </summary>
        private void HoverWarm(int x0, int y0, int w, int h, int steps)
        {
            if (steps <= 0) return;
            var up = UpTable();
            if (up == null) return;
            for (int y = Math.Max(0, y0); y < Math.Min(H, y0 + h); y++)
            {
                for (int x = Math.Max(0, x0); x < Math.Min(W, x0 + w); x++)
                {
                    int i = y * W + x;
                    Color32 lifted;
                    if (!up.TryGetValue(_frame[i], out lifted)) continue;   // an emitter stays an emitter
                    _frame[i] = lifted;
                }
            }
        }

        /// <summary>
        /// A TAP, as opposed to a click (v120). Touch has no hover: the first tap ARMS the row under the
        /// finger, the second one (within MenuLayout.TouchConfirmSeconds) confirms it. Returns true when the
        /// tap should be treated as a decision -- so the caller does not need to know the rule.
        ///
        /// Mouse and keyboard never come through here; DeskBootstrap calls ArmOrConfirm only for touch.
        /// </summary>
        public bool ArmOrConfirm(int row)
        {
            if (row < 0) { _armedRow = -1; _armedLeft = 0f; Paint(); return false; }
            if (_armedRow == row && _armedLeft > 0f)
            {
                _armedRow = -1; _armedLeft = 0f;
                _index = row;
                Paint();
                return true;                       // the second tap: this IS the decision
            }
            _armedRow = row;
            _armedLeft = MenuLayout.TouchConfirmSeconds;
            _index = row;
            Paint();
            return false;                          // the first tap only arms it
        }

        /// <summary>Drops an armed row (the pointer moved elsewhere, or the window lost focus).</summary>
        public void CancelArm()
        {
            if (_armedRow < 0) return;
            _armedRow = -1; _armedLeft = 0f;
            Paint();
        }

        // ---- THE MONITOR CLUSTER'S SWITCH (v130.6, BUG-043).
        /// <summary>
        /// The six tubes are ON. A click on any of them, or M, switches the whole cluster.
        ///
        /// The player, twice: "menu monitor still does not change or turn on". The cluster was already painted
        /// with a per-tube flicker and a breach cycle, so the honest answer was "it is on" -- and he could not
        /// tell, because (a) `Update` only called `Paint()` when a transient (armed row, hover warmth, typed
        /// line, breach) was moving, so the cluster's picture was frozen between those events and (b) there was
        /// no way to SWITCH it, so there was nothing to compare it against. A screen the player cannot switch
        /// is a screen they cannot verify: that is the same rule as the desk lamp.
        ///
        /// OFF is drawn, not hidden: a dark bezel with the tube's dead glass and a single cold reflection line.
        /// </summary>
        public bool StackOn { get { return _stackOn; } }
        private bool _stackOn = true;

        public void ToggleMonitorStack()
        {
            _stackOn = !_stackOn;
            _stackFlare = 0.28f;        // a short acknowledgement on the tubes, same language as the lamp
            Paint();
        }
        private float _stackFlare;
        private float _stackDirty;
        /// <summary>The monitor's own switch (v130.7): the room's light is only baked while this is on.</summary>
        private bool _tubeOn = true;
        private float _roomDirty;

        /// <summary>Click the lamp: the warm key goes off, and the glow layer is told (see BuildRoom).</summary>
        public void ToggleLamp()
        {
            _lampOn = !_lampOn;
            // ---- THE FLASH (v130.5, BUG-039). The player: "nothing pops out when the lamp is clicked".
            // The switch DID work -- the room rebuilt and the warm pool went out -- and he could not see it,
            // because the only thing that changed was a lighter room and the fixture's own 56x132 sprite. A
            // control with no acknowledgement reads as a dead control. This is the acknowledgement: a short
            // warm ring at the shade's mouth that the player can see from any state, so "I clicked it" and
            // "it did something" are the same event on screen.
            _lampFlare = 1f;
            BuildRoom();
            Paint();
        }

        /// <summary>
        /// Click the MAIN monitor (v130.7): the tube's wash on the wood and its glow on the bezel go out
        /// together, and the room is re-lit immediately so the desk is seen to change under the same click.
        /// The lamp keeps its own switch -- they are two fixtures and the player asked for both to be visible.
        /// </summary>
        public void ToggleTube()
        {
            _tubeOn = !_tubeOn;
            Paint();            // same frame: the desk darkens under the finger that switched it
            _roomDirty = 0f;
        }

        public bool TubeOn { get { return _tubeOn; } }

        /// <summary>0..1, decays over FLARE_SECONDS. Non-zero = the lamp was just switched.</summary>
        private float _lampFlare;

        /// <summary>How long the lamp's acknowledgement lasts. Long enough to notice while looking elsewhere.</summary>
        public const float FlareSeconds = 0.55f;

        public bool LampOn { get { return _lampOn; } }

        /// <summary>
        /// THE SELECTED LABEL GLOWS (v120). The bar is `void`, the label is `white`, and this lays a one-pixel
        /// dithered halo of `cyan_2` AROUND each glyph -- the same ordered dither the light uses, so the glow
        /// is part of the room's lighting language and not a web-style text-shadow. It reads as phosphor: the
        /// words are the thing emitting, which is what the player asked for ("make the screen text glow when
        /// they are selected").
        /// </summary>
        private void GlowLabel(Color32[] buf, string text, MenuLayout.Pill pill)
        {
            Color32 halo = Ink("cyan_2", new Color32(101, 194, 194, 255));
            int width = text.Length * (MenuLayout.GlyphW + MenuLayout.LetterGap) - MenuLayout.LetterGap;
            int left = pill.X + (pill.W - width) / 2;
            int top = pill.Y + (pill.H - MenuLayout.GlyphH) / 2;
            for (int ci = 0; ci < text.Length; ci++)
            {
                char ch = text[ci];
                if (ch == ' ') continue;
                int penX = left + ci * (MenuLayout.GlyphW + MenuLayout.LetterGap);
                for (int gy = -1; gy <= MenuLayout.GlyphH; gy++)
                {
                    for (int gx = -1; gx <= MenuLayout.GlyphW; gx++)
                    {
                        // only the ring: a cell that is itself inked is drawn by the label, not by the halo
                        bool inside = gx >= 0 && gx < MenuLayout.GlyphW && gy >= 0 && gy < MenuLayout.GlyphH;
                        if (inside && InkTopDown(ch, gx, gy)) continue;
                        if (!inside && !AdjacentInk(ch, gx, gy)) continue;
                        int x = penX + gx, y = top + gy;
                        if (x < pill.X + 1 || x >= pill.X + pill.W - 1) continue;
                        if (y < pill.Y + 1 || y >= pill.Y + pill.H - 1) continue;
                        if (((x + y) & 1) != 0) continue;              // ordered dither, no solid shadow
                        buf[y * W + x] = halo;
                    }
                }
            }
        }

        /// <summary>Is a neighbouring cell inside the glyph box inked? Used to draw a 1 px ring only.</summary>
        private bool AdjacentInk(char ch, int gx, int gy)
        {
            if (gx >= 0 && gx < MenuLayout.GlyphW && gy >= 0 && gy < MenuLayout.GlyphH) return InkTopDown(ch, gx, gy);
            int x0 = gx < 0 ? 0 : (gx >= MenuLayout.GlyphW ? MenuLayout.GlyphW - 1 : gx);
            int y0 = gy < 0 ? 0 : (gy >= MenuLayout.GlyphH ? MenuLayout.GlyphH - 1 : gy);
            // a corner of the ring only counts if the diagonal's two neighbours are both in the box
            return InkTopDown(ch, x0, y0);
        }

        /// <summary>
        /// THE LAMP'S ACKNOWLEDGEMENT (v130.5). A ring of the warm ramp around the shade's mouth, expanding
        /// and thinning as `_lampFlare` falls -- the same ordered dither the room's light uses, so it reads as
        /// light leaving the fixture rather than as a UI sticker. When the lamp was switched OFF the ring is
        /// cold, because the last thing a dead lamp emits is nothing warm.
        /// </summary>
        private void LampFlare(Color32[] buf)
        {
            Color32 warm = Ink(_lampOn ? "amber_3" : "cyan_1", new Color32(224, 168, 92, 255));
            int cx = MenuLayout.LampX + 28;
            int cy = MenuLayout.LampY + 26;            // the shade's mouth
            float grow = 1.6f - _lampFlare;            // the ring travels outward as it fades
            int r = (int)(6f + 22f * grow);
            float fade = _lampFlare;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int d = (int)Math.Sqrt(dx * dx + dy * dy);
                    if (d > r - 2 || d < r - 4) continue;
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    if (fade * 16f <= MenuLayout.Bayer4[(x & 3) + 4 * (y & 3)]) continue;
                    buf[y * W + x] = warm;
                }
            }
        }

        /// <summary>One pixel of the tube's cyan around a hovered row: the preview of the selection.</summary>
        private void HoverEdge(Color32[] buf, MenuLayout.Pill p)
        {
            Color32 c = Ink("cyan_1", new Color32(42, 113, 122, 255));
            for (int x = p.X + 1; x < p.X + p.W - 1; x++)
            {
                if (x < MenuLayout.GlassX || x >= MenuLayout.GlassX + MenuLayout.GlassW) continue;
                if (p.Y >= MenuLayout.GlassY && p.Y < MenuLayout.GlassY + MenuLayout.GlassH) buf[p.Y * W + x] = c;
                int b = p.Y + p.H - 1;
                if (b >= MenuLayout.GlassY && b < MenuLayout.GlassY + MenuLayout.GlassH) buf[b * W + x] = c;
            }
            for (int y = p.Y + 1; y < p.Y + p.H - 1; y++)
            {
                if (y < MenuLayout.GlassY || y >= MenuLayout.GlassY + MenuLayout.GlassH) continue;
                int x0 = p.X, x1 = p.X + p.W - 1;
                if (x0 >= MenuLayout.GlassX && x0 < MenuLayout.GlassX + MenuLayout.GlassW) buf[y * W + x0] = c;
                if (x1 >= MenuLayout.GlassX && x1 < MenuLayout.GlassX + MenuLayout.GlassW) buf[y * W + x1] = c;
            }
        }

        private void Rule(Color32[] buf, int y)
        {
            Color32 c = Ink("steel_1", new Color32(26, 31, 38, 255));
            int x0 = MenuLayout.TextX + 14, x1 = MenuLayout.TextX + MenuLayout.TextW - 14;
            if (y < 0 || y >= H) return;
            for (int x = x0; x < x1; x++)
            {
                // the rule fades at both ends: a solid line across the tube reads as a divider, a fading
                // one reads as a highlight
                int d = Math.Min(x - x0, x1 - x);
                if (d < 10 && ((x + y) & 1) == 0) continue;
                if (d < 4 && ((x & 1) == 1)) continue;
                buf[y * W + x] = c;
            }
        }

        private void DrawPill(Color32[] buf, MenuLayout.Pill p, bool selected)
        {
            Color32 fill = Ink(p.Fill, new Color32(9, 11, 15, 255));
            Color32 edge = Ink(selected ? "cyan_2" : "steel_1", new Color32(26, 31, 38, 255));
            for (int y = p.Y; y < p.Y + p.H; y++)
            {
                if (y < MenuLayout.GlassY || y >= MenuLayout.GlassY + MenuLayout.GlassH) continue;
                for (int x = p.X; x < p.X + p.W; x++)
                {
                    if (x < MenuLayout.GlassX || x >= MenuLayout.GlassX + MenuLayout.GlassW) continue;
                    bool border = y == p.Y || y == p.Y + p.H - 1;
                    if (!selected && (x == p.X || x == p.X + p.W - 1)) border = true;
                    buf[y * W + x] = border ? edge : fill;
                }
            }
            // the selection breathes: one row of the pill's cap is one step brighter at 1 Hz
            if (selected && Math.Sin(_clock * 3.1) > 0.55)
            {
                Color32 pulse = Ink("cyan_2", new Color32(101, 222, 224, 255));
                int y = p.Y + p.H - 1;
                if (y >= 0 && y < H)
                    for (int x = p.X + 2; x < p.X + p.W - 2 && x < W; x++) buf[y * W + x] = pulse;
            }
        }

        /// <summary>
        /// Draws `text` centred on the TUBE at `top`, with the title's tracking and bleed. Scaling has to be
        /// done by the caller that knows the cell size: MonitorScreenRaster steps the pen by the ATLAS cell
        /// regardless of the source, so a 2x title drawn through it comes out as rubble (BUG-067).
        /// </summary>
        private void Title(Color32[] buf, string text, int top, string ink, int scale)
        {
            int width = MenuLayout.LineWidth(text, scale);
            int left = MenuLayout.TextX + (MenuLayout.TextW - width) / 2;
            // ---- AND IT HAS TO FIT THE GLASS (v130.5, BUG-044).
            // The player's v130.4 screenshot: "HUMAN RESOURCES" is cut in half by the top edge of the tube.
            // At 2x the glyph cell is 14 px tall and the painter inks from `top - 1`, so a title at row 31
            // needs row 30 and the glass starts at row 22 -- that part fits. What did NOT fit was the whole
            // BLOCK: title row 31..44, "ZERO DAY" 47..61 and the tagline 73..81 run to row 81, while the rows
            // begin at 92. It fits by 10 px on paper, and it does not fit on his screen, which means something
            // above the rows is drawn lower than the paper says. Rather than guess which, the block is packed
            // to the top of the glass and given ROOM: the title's top and the 2x lines' tops are clamped, so
            // no combination of the three constants can push a line out of the tube again.
            top = ClampIntoGlass(top, MenuLayout.GlyphH * scale);
            // v126: the title no longer bled a column to fake weight. At 2x a bleed is a 2 px shear on ONE
            // side of every letter -- that is the "distorted" the player could see but not name. Weight comes
            // from the scale and the tight gap; anything else is a dent.
            DrawScaled(buf, text, left, top, ink, scale, MenuLayout.TitleGap, 0);
        }

        private void Centre(Color32[] buf, string text, int top, string ink, int scale)
        {
            int width = MenuLayout.BodyLineWidth(text, scale);
            int left = MenuLayout.TextX + (MenuLayout.TextW - width) / 2;
            top = ClampIntoGlass(top, MenuLayout.GlyphH * scale);
            DrawScaled(buf, text, left, top, ink, scale, MenuLayout.LetterGap, 0);
        }

        /// <summary>
        /// No line of text may start above the tube's glass or end below it (v130.5, BUG-044). One function,
        /// used by every block that is positioned by a constant, so a constant that is wrong is a line that
        /// moves instead of a word that is cut in half.
        /// </summary>
        private static int ClampIntoGlass(int top, int lineHeight)
        {
            // the painter inks from top-1, so the first legal row is GlassY+1
            int min = MenuLayout.GlassY + 1;
            int max = MenuLayout.GlassY + MenuLayout.GlassH - lineHeight - 1;
            if (top < min) return min;
            if (top > max) return max;
            return top;
        }

        private void CentreIn(Color32[] buf, string text, MenuLayout.Pill pill, string ink)
        {
            int width = text.Length * (MenuLayout.GlyphW + MenuLayout.LetterGap) - MenuLayout.LetterGap;
            int left = pill.X + (pill.W - width) / 2;
            int top = pill.Y + (pill.H - MenuLayout.GlyphH) / 2;
            DrawScaled(buf, text, left, top, ink, 1, MenuLayout.LetterGap, 0);
        }

        /// <summary>Paints the two visibly tappable volume-step zones at the ends of each settings slider.</summary>
        private void DrawVolumeAdjusters(Color32[] buf, MenuLayout.Pill pill, string ink)
        {
            int top = pill.Y + (pill.H - MenuLayout.GlyphH) / 2;
            DrawScaled(buf, "-", pill.X + 5, top, ink, 1, MenuLayout.LetterGap, 0);
            DrawScaled(buf, "+", pill.X + pill.W - 10, top, ink, 1, MenuLayout.LetterGap, 0);
        }

        /// <summary>
        /// One string, one scale, one pen step. `gap` and `bleed` are the tracking controls: the title uses
        /// (1, 1) so it is tighter and heavier than every other line (v118's type change), the rows use the
        /// atlas's own (2, 0).
        /// </summary>
        private void DrawScaled(Color32[] buf, string text, int left, int top, string ink, int scale,
                                int gap, int bleed)
        {
            DrawScaledClipped(buf, text, left, top, ink, scale, gap, bleed, true);
        }

        /// <summary>
        /// The pen, with the tube's clip optional. Everything inside the glass uses the clip (a glyph that
        /// fits the rect can still hang off the tube's cut corner -- "the text is offscreen"); the keyboard's
        /// text window is drawn BELOW the tube, on the desk, so it must not be clipped by it.
        /// </summary>
        private void DrawScaledClipped(Color32[] buf, string text, int left, int top, string ink, int scale,
                                       int gap, int bleed, bool clipToTube)
        {
            Color32 colour = Ink(ink, new Color32(230, 241, 255, 255));
            int cellW = MenuLayout.GlyphW + gap;
            int penX = left;
            for (int ci = 0; ci < text.Length; ci++)
            {
                char ch = text[ci];
                // THE GAP BELONGS IN THE PEN, NOT IN THE ADVANCE (v126). The old line was
                //     penX = left + ci * (GlyphW + gap) * scale
                // which spaces glyphs correctly at 1x and WRONGLY at 2x: the gap was multiplied by the scale
                // while the glyph was rounded down, so a 2 px gap became 4 and a 5 px glyph stayed 10 -- the
                // title came out with visible rivers between letters and its last letter landed off the tube,
                // which is the "text is distorted" report. The pen now advances by the glyph's real width and
                // adds the gap AFTER, unscaled, which is the only reading that survives both scales.
                if (ch == ' ')
                {
                    penX += cellW * scale;
                    continue;
                }
                for (int gy = 0; gy < MenuLayout.GlyphH * scale; gy++)
                {
                    int ty = top + gy;
                    if (ty < 0 || ty >= H) continue;
                    for (int gx = 0; gx < MenuLayout.GlyphW * scale + bleed; gx++)
                    {
                        int tx = penX + gx;
                        if (tx < 0 || tx >= W) continue;
                        if (clipToTube && !InGlass(tx, ty)) continue;
                        // the bleed column repeats the glyph's rightmost ink column, which thickens it
                        int srcX = gx / scale;
                        if (srcX >= MenuLayout.GlyphW) srcX = MenuLayout.GlyphW - 1;
                        // THE ATLAS IS INDEXED FROM THE TOP. A glyph source that answers bottom-up draws every
                        // letter upside down -- and a mirrored glyph at 1x still reads as "a letter", which is
                        // why this survived: at 2x it reads as noise. One place decides, so nobody else has to.
                        // The shipped monitor atlas is uppercase. Normalize for its established face while
                        // preserving the canonical mixed-case source strings for exact-copy tests.
                        if (!InkTopDown(char.ToUpperInvariant(ch), srcX, gy / scale)) continue;
                        buf[ty * W + tx] = colour;
                    }
                }
                penX += MenuLayout.GlyphW * scale + gap * scale;
            }
        }

        /// <summary>
        /// True when the glyph has ink at (gx, gy) with gy counted DOWN from the glyph's top, whichever way
        /// round the underlying source stores its rows. `_glyphs` is allowed to be either: the atlas is a PNG
        /// (top-down) but a source that was built from a Texture2D is bottom-up, and getting this wrong is a
        /// silent upside-down title rather than an exception.
        /// </summary>
        private bool InkTopDown(char ch, int gx, int gy)
        {
            if (_glyphs == null) return false;
            if (!_glyphFlipped.HasValue)
            {
                // probe: the top-left cell of 'L' is inked top-down and empty bottom-up, for every font
                bool top = _glyphs.InkAt('L', 0, 0);
                bool bottom = _glyphs.InkAt('L', 0, _glyphs.CellH - 1);
                _glyphFlipped = bottom && !top;
            }
            return _glyphs.InkAt(ch, gx, _glyphFlipped.Value ? _glyphs.CellH - 1 - gy : gy);
        }
        private bool? _glyphFlipped;

        /// <summary>
        /// The tube's picture area, not the flat glass rect. A CRT's corners are cut, so a glyph that fits
        /// the rect can still hang off the tube -- which is what the player saw as "the text is offscreen".
        /// </summary>
        private static bool InGlass(int x, int y)
        {
            int x0 = MenuLayout.TextX, y0 = MenuLayout.TextY;
            return x >= x0 && x < x0 + MenuLayout.TextW && y >= y0 && y < y0 + MenuLayout.TextH;
        }

        private string Title_()
        {
            if (_screen == MenuScreen.Settings) return "SETTINGS";
            if (_screen == MenuScreen.Consent) return "DATA AND CONSENT";
            if (_screen == MenuScreen.Credits) return "CREDITS";
            if (_screen == MenuScreen.Manual) return "FIELD MANUAL";
            if (_screen == MenuScreen.Pause) return "SHIFT OPTIONS";
            if (_screen == MenuScreen.SurrenderConfirm) return "END THIS SHIFT?";
            return MenuScreenText.Title;
        }

        private string Subtitle_()
        {
            if (_screen == MenuScreen.Root) return MenuScreenText.Subtitle;
            return "";
        }

        private int RowTop_()
        {
            if (_screen == MenuScreen.Pause) return MenuLayout.PausePillTop;
            if (_screen == MenuScreen.Credits) return MenuLayout.CreditsPillTop;
            return MenuLayout.PillTop;
        }

        private string Tagline_()
        {
            if (_screen == MenuScreen.Root) return MenuScreenText.Tagline;
            if (_screen == MenuScreen.Consent) return "RECORDS DECISIONS, NEVER YOUR NAME";
            if (_screen == MenuScreen.Manual) return "ONE DETAIL NEVER DECIDES";
            if (_screen == MenuScreen.Pause) return "SAVE BEFORE LEAVING THE DESK";
            if (_screen == MenuScreen.SurrenderConfirm) return "THE RUN ENDS AS A LOSS";
            if (_screen == MenuScreen.Credits) return MenuScreenText.CreditsTagline;
            return "";
        }

        private string Footer_()
        {
            if (_screen == MenuScreen.Manual)
                return "PAGE " + (_manualPage + 1).ToString() + "/" + ManualRules.PageCount.ToString() + "  TAP PREV / NEXT TWICE";
            if (_screen == MenuScreen.Settings) return "TAP -/+ ONCE; OTHER ROWS TWICE";
            if (_screen == MenuScreen.Pause) return "TAP ROW TWICE / ESC TO RETURN";
            if (_screen == MenuScreen.SurrenderConfirm) return "NO EXTRA TRUST OR SCORE COST";
            if (_screen == MenuScreen.Consent)
                return "TAP SHARE DATA TWICE / " + MenuRules.ConsentState(_consentGranted, _consentDecided);
            return _muted ? "TAP ROW TWICE / SOUND OFF" : "TAP ROW TWICE / SOUND ON";
        }

        private List<MenuRow> BuildRows()
        {
            switch (_screen)
            {
                case MenuScreen.Manual:
                    var man = new List<MenuRow>();
                    for (int i = 0; i < _items.Count; i++)
                        man.Add(new MenuRow(_items[i].Action, _items[i].Label,
                                            _index == i ? "cyan_2" : "paper_2", _index == i));
                    return man;
                case MenuScreen.Credits:
                    return new List<MenuRow> { new MenuRow(MenuAction.Back, "BACK", "cyan_2", true) };
                case MenuScreen.Settings:
                    return MenuScreenText.Settings(_muted, _roomVolume, _sfxVolume, _index);
                case MenuScreen.Consent:
                    return MenuScreenText.Consent(_consentGranted, _consentDecided, _index);
                case MenuScreen.Pause:
                    return MenuScreenText.Pause(_index);
                case MenuScreen.SurrenderConfirm:
                    return MenuScreenText.SurrenderConfirm(_index);
                default:
                    return MenuScreenText.Root(_hasSave, _runInProgress, _index);
            }
        }

        private static Color32 Ink(string key, Color32 fallback)
        {
            Color32 value;
            var palette = MonitorScreenView.PaletteReadOnly;
            return palette != null && palette.TryGetValue(key, out value) ? value : fallback;
        }

        private void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
        }
    }
}
