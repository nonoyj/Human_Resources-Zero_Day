// HR//0D -- SweepView: the after-hours walk, drawn on the game's own page.
// Assembly: HRZeroDay.Game  (UnityEngine)
//
// WHAT THIS IS
//   After a day where a synthetic got through, the player walks the office once. This view owns that
//   walk: one 480x270 page per floor (desk -> corridor -> lift), the traces rendered with the SAME 5x7
//   atlas the paperwork uses, and a tactile instrument-control cluster along the bottom -- the one piece of non-diegetic UI
//   in the game, and the reason the walk reads as "not the interview".
//
// WHAT THIS IS NOT
//   Not a timer or fail state. The touch-first walk is horizontal with no jump action. The rule (which traces exist)
//   lives in Core/Rules/Sweep.cs and the page layout in
//   Core/Rules/SweepScript.cs; both are tested headlessly. This file only draws and listens.
//
// WHY THE TEXT GETS ITS OWN BAND
//   The first draft drew the words straight onto the room art. It was unreadable wherever the
//   background had detail (seen in tools/comp/preview_sweep.py before it ever reached Unity). So the
//   words sit on a solid 'void' bar with a 1 px 'line' border, sized to the rows actually used, and the
//   band is part of the same texture as the text -- one sprite, one draw call, no second layer that can
//   fall out of sync with the words on it.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public sealed class SweepView : MonoBehaviour
    {
        public const string RootName = "SweepView";

        private const string AtlasResource = "fonts/monitor_font_5x7";
        private const float Ppu = 16f;                       // the project's pixels per unit, everywhere
        private const int MaxRows = SweepScript.MaxRows;     // fits the band inside the page with the strip

        private DeskBootstrap _game;
        private List<SweepPage> _pages;
        private int _index;

        // ---- v130.70 (A40): THE WALK IS A PLACE, NOT A DECK OF PAGES ----------------------------------
        // `_place` is where the player is; `_said` is the last thing their own press answered, which is printed on
        // the strip in place of the hint line for a few seconds. A press that says nothing is a press a player
        // reports as broken, so every verb writes here.
        private Core.Rules.WalkState _place;
        private string _said;
        private float _saidFor = -1f;
        private const float SaidSeconds = 2.4f;
        private string _bubbleText;
        private float _bubbleFor = -1f;
        private int _bubbleAnchorX;
        private const float BubbleSeconds = 3.2f;

        /// <summary>Where the player is standing. Never null once a walk has opened.</summary>
        public Core.Rules.WalkState Place { get { return _place; } }

        private GameObject _root;
        private SpriteRenderer _background;
        private SpriteRenderer _walkerLayer;
        private SpriteRenderer _fade;
        private float _interactionT = -1f; // <0 idle; brief two-pose, interruptible interaction cue
        private float _shadowCueCooldown;
        private bool _wasInArchitecturalShadow;
        private const float ShadowCueCooldownSeconds = 3.2f;
        private IGlyphSource _glyphs;
        private int _cols;

        private Texture2D _pageTex;       // the whole page: room art + caption band + strip
        // Runtime CPU lighting is limited to the readable room raster and one 64x96 actor. It runs only when
        // the walk repaints, keeps the imported source art intact, and leaves the caption/controls unlit.
        private Texture2D _litWalkerTexture;
        private Sprite _litWalkerSprite;
        private Sprite _litWalkerSource;
        private int _litWalkerX = int.MinValue, _litWalkerFeet = int.MinValue;
        private int _litWalkerFace = int.MinValue;
        private int _litWalkerSourceId;
        private bool _warnedUnreadableWalker;
        private static HashSet<int> _emissiveRgb;
        // NOTE (v98): there is no strip texture any more. The strip used to be painted into a Texture2D and
        // then read BACK with GetPixels32 to be composited into the page -- and GetPixels32 returns rows
        // bottom-up while the composer treats every buffer as PNG order (top-down). The strip was flipped
        // on the way in and again on the way out, so the walk's only UI rendered upside down (player
        // screenshot, "bottom 32 px is upside down"). The strip is now painted straight into the page
        // buffer, in the same pass, in the same coordinate space as the art and the caption.

        public bool IsOpen { get { return _root != null && _root.activeSelf; } }
        public int PageIndex { get { return _index; } }
        public int PageCount { get { return _pages == null ? 0 : _pages.Count; } }

        public static SweepView Attach(DeskBootstrap game)
        {
            var go = new GameObject(RootName);
            var view = go.AddComponent<SweepView>();
            view._game = game;
            return view;
        }

        // ---------------------------------------------------------------- build
        public bool Build(CanvasSpec canvas)
        {
            if (!LoadText()) return false;

            _root = new GameObject("SweepPage");
            _root.transform.SetParent(transform, false);

            // ONE layer draws the whole walk: the room art, the caption band and the strip, composited
            // into a single 480x270 texture per page. Before this, three sprites had to agree with each
            // other about position and sort order, and on 2026-11-27 they did not: the strip sorted over
            // the room like a dropped shutter and the caption sat in the wrong half of its bar. A page is
            // a page: one texture, one draw, nothing to misalign.
            _background = NewLayer("Page", 180);
            // THE WALKER (v130.70, A40): its own layer above the page and below the fade, so a step repaints one
            // small sprite instead of compositing the whole room. Feet on the floor line; the rule owns the x.
            _walkerLayer = NewLayer("Walker", 190);
            _fade = NewLayer("Fade", 210);          // a black card over everything while a page changes
            _fade.sprite = SolidSprite(new Color32(255, 255, 255, 255));
            _fade.color = new Color(0f, 0f, 0f, 0f);
            _fade.enabled = false;
            _fade.transform.localScale = new Vector3(SweepScript.PageW / Ppu, SweepScript.PageH / Ppu, 1f);
            _fade.transform.localPosition = PageTransform.CanvasToWorld(SweepScript.PageW * 0.5f,
                                                                       SweepScript.PageH * 0.5f, Ppu);

            // the whole page, painted per floor
            _pageTex = new Texture2D(SweepScript.PageW, SweepScript.PageH, TextureFormat.RGBA32, false);
            _pageTex.filterMode = FilterMode.Point;
            _pageTex.name = "SweepPageCard";
            _background.sprite = Sprite.Create(_pageTex, new Rect(0, 0, SweepScript.PageW, SweepScript.PageH),
                                               new Vector2(0.5f, 0.5f), Ppu);
            _background.transform.localPosition = PageTransform.CanvasToWorld(SweepScript.PageW * 0.5f,
                                                                             SweepScript.PageH * 0.5f, Ppu);

            _root.SetActive(false);
            return true;
        }

        private SpriteRenderer NewLayer(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            // SpriteRenderer IS a Renderer: set the order directly, never via GetComponent<MeshRenderer>().
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Loads the glyph atlas once, from the same resources the CRT and letter use.</summary>
        private bool LoadText()
        {
            var palette = MonitorScreenView.PaletteReadOnly;
            // the walk happens at night, so the ink is the CRT's, not the paper's
            _glyphs = MonitorScreenView.Load(AtlasResource, palette);
            if (_glyphs == null) return false;
            _cols = SweepScript.Cols;
            return true;
        }

        // ---------------------------------------------------------------- play
        /// <summary>Starts the walk. False when there is nothing to walk (clean day) or no page yet.</summary>
        public bool Open(List<SweepTrace> traces) { return Open(traces, -1); }

        /// <summary>
        /// Starts the walk ON THE BUILDING THE DAY ACTUALLY HAS (v130.68, A08).
        ///
        /// `corruption` is the day's damage level, and it is what `Sweep.Floors` grows the building with. Without
        /// it, `Build` is handed no floor list and infers one -- and floors with nothing on them are dropped, so a
        /// day at level 2 walked [desk, corridor, records, lift] and the SERVER ROOM, the floor the machines have
        /// reached, was never on screen. The rule said the walk visits it; the view could not. -1 still means "not
        /// told" (the editor preview, and any caller with no day in hand), and the builder falls back as before.
        /// </summary>
        public bool Open(List<SweepTrace> traces, int corruption)
        {
            if (_root == null || traces == null || traces.Count == 0) return false;
            _pages = SweepScript.Build(traces, corruption >= 0 ? Sweep.Floors(corruption) : null, corruption);
            if (_pages == null || _pages.Count == 0) return false;
            _index = 0;
            BuildPlace(corruption);
            _root.SetActive(true);
            Show();
            if (_game != null) _game.CuePage();     // the shift's paperwork is picked up
            return true;
        }

        public void Close()
        {
            _touchWalkAxis = 0f;
            if (_root != null) _root.SetActive(false);
        }

        /// <summary>
        /// PUT THE WALKER WHERE THE RULE SAYS IT IS (v130.70, A40).
        ///
        /// ScreenFeetRow is top-down page space; SpriteRenderer positions are bottom-left/y-up world space.
        /// Convert the sprite centre through the page height before placing it, or the feet float above the art.
        /// </summary>
        private void PlaceWalker()
        {
            if (_walkerLayer == null || _place == null) return;
            var sourceSprite = WalkerSprite();
            if (sourceSprite == null) { _walkerLayer.enabled = false; return; }
            var sprite = LitWalkerSprite(sourceSprite);
            if (_walkerLayer.sprite != sprite) _walkerLayer.sprite = sprite;
            _walkerLayer.color = Color.white; // per-pixel source lighting replaces the old whole-sprite tint
            _walkerLayer.enabled = IsOpen;
            // DRAWN AT THE RULE'S SCALE: 64x96 source -> 48x72 room pixels at 75%.
            float scale = Core.Rules.WalkState.WalkerScale;
            float cx = _place.ScreenX;
            float idleBreath = !_walkerMoving && _place.OnFloor && _interactionT < 0f
                ? IdleBreathScale(UnityEngine.Time.unscaledTime) : 1f;
            float scaleY = scale * idleBreath;
            float drawnH = Core.Rules.WalkState.WalkerH * scaleY;
            // Centre row in the top-down page raster; compute it from the animated height so the shoes stay
            // on the same floor row while the torso takes a quiet breath.
            float topDownCentreY = _place.ScreenFeetRow - drawnH * 0.5f;
            _walkerLayer.transform.localPosition = PageTransform.TopDownToWorld(
                cx, topDownCentreY, Ppu, SweepScript.PageH);
            float sx = _place.Face == Core.Rules.WalkFace.Left ? -scale : scale;
            _walkerLayer.transform.localScale = new Vector3(sx, scaleY, 1f);
            // The source sprite is shaded per pixel in LitWalkerSprite(): shirt, skin, blue suit and trim
            // each react through their own RGB reflectance. The sample is anchored to room-world x/y.
        }

        /// <summary>The row that says the page had more to say than the band can hold (v130.73).</summary>
        private const string MORE = "... SEE THE DESK LOG FOR THE REST";

        private float _fadeT = -1f;   // <0 = no fade running

        private void Update()
        {
            // the strip's answer line fades back to the hint
            if (_saidFor >= 0f)
            {
                _saidFor += Time.unscaledDeltaTime;
                if (_saidFor >= SaidSeconds) { _saidFor = -1f; _said = null; RepaintHere(); }
            }
            if (_bubbleFor >= 0f)
            {
                _bubbleFor += Time.unscaledDeltaTime;
                if (_bubbleFor >= BubbleSeconds) { _bubbleFor = -1f; _bubbleText = null; RepaintHere(); }
            }
            if (_interactionT >= 0f)
            {
                _interactionT += Time.unscaledDeltaTime;
                if (_interactionT >= 0.28f) _interactionT = -1f;
            }
            // ---- THE WALK MOVES BY ITSELF NOW (v130.73). The view owns the clock and the RULES own integration.
            // This touch-first walk has no jump action. A repaint is issued only when position actually changed, so a walker
            // standing still costs nothing and never flickers.
            if (IsOpen && _place != null)
            {
                bool left = _touchWalkAxis < -0.18f;
                bool right = _touchWalkAxis > 0.18f;
                // Mobile walk controls have no jump action. Movement remains horizontal and follows the existing
                // WalkState integration; the CLOCK OUT / INTERACT / CHECK buttons are routed by GameInputRouter.
                float dt = Time.unscaledDeltaTime;
                bool moved = _place.Tick(dt, left, right, false);
                bool machineMoved = _place.TickRoaming(dt);
                if (moved || machineMoved) RepaintHere();
                _walkerMoving = AdvanceWalkerMotion(_place, ref _lastX);
                _shadowCueCooldown = Mathf.Max(0f, _shadowCueCooldown - Time.unscaledDeltaTime);
                bool inShadow = Core.Rules.SweepLighting.IsInArchitecturalShadow(
                    _place.X, _place.FeetRow - Core.Rules.SweepLighting.WalkerHeight / 2);
                if (inShadow && !_wasInArchitecturalShadow && _shadowCueCooldown <= 0f && _game != null)
                {
                    _game.CueShadow();
                    _shadowCueCooldown = ShadowCueCooldownSeconds;
                }
                _wasInArchitecturalShadow = inShadow;
            }
            PlaceWalker();
            if (_fade == null) return;
            if (_fadeT >= 0f)
            {
                _fadeT += Time.unscaledDeltaTime / SweepFadeSeconds;
                float a = Mathf.Clamp01(_fadeT);
                // black in, then out: 0 -> 1 over the first half, 1 -> 0 over the second
                float level = a < 0.5f ? a * 2f : (1f - a) * 2f;
                _fade.color = new Color(0f, 0f, 0f, level * 0.85f);
                _fade.enabled = level > 0.001f;
                if (a >= 1f) { _fadeT = -1f; _fade.enabled = false; }
            }
        }

        /// <summary>Half a second of black between floors -- the walk's only animation.</summary>
        private const float SweepFadeSeconds = 0.45f;

        /// <summary>
        /// Legacy advance entry point. With a live place it is only an ACTION alias: it cannot turn a page or
        /// climb a floor from a distance. The player must reach the room door or lift anchor first.
        /// </summary>
        public void Advance()
        {
            if (!IsOpen) return;
            if (_place != null) { ActHere(); return; }
            if (_index + 1 < _pages.Count) { _index++; Show(); return; }
            Close();
            if (_game != null) _game.OnSweepFinished();
        }

        /// <summary>
        /// BUILD WHERE THE PLAYER IS, from the SAME floor list and the SAME day the pages were built from.
        ///
        /// The people standing upstairs are the day's own roster, and a name is marked as a machine when the trace
        /// list says that name hired one. That marking is the whole point of the WATCH verb: walking into somebody
        /// is a second look at a face you already stamped, never a free verdict -- the rule only says what is
        /// standing there, and the player still has to decide what it means.
        /// </summary>
        private void BuildPlace(int corruption)
        {
            var keys = new List<string>();
            for (int i = 0; i < _pages.Count; i++) keys.Add(_pages[i].Floor);
            // The roster comes from the CLOSED day (DeskBootstrap publishes it), because the walk may only put
            // somebody in a corridor who was actually at the desk today. Missing data is not a reason to invent a
            // person: with no roster the building simply has nobody in it, and the room still walks.
            var names = _game != null ? _game.SweepRosterNames : null;
            if (names == null) names = new List<string>();
            var machines = _game != null ? _game.SweepRosterIsMachine : null;
            if (machines == null) machines = new List<bool>();
            _place = new Core.Rules.WalkState();
            int runSeed = _game != null && _game.Session != null ? _game.Session.Seed : 0;
            int closedDay = _game != null && _game.Session != null ? _game.Session.LastClosedDay : 0;
            _place.Build(keys, names, machines, corruption, runSeed, closedDay);
            _lastX = _place.X;
            _walkerMoving = false;
            _interactionT = -1f;
            _shadowCueCooldown = 0f;
            _wasInArchitecturalShadow = false;
            _said = null;
            _saidFor = -1f;
        }

        /// <summary>LEFT/RIGHT: one step. The page is repainted so the walker moves on screen, not just in the rule.</summary>
        public bool StepWalker(int dir)
        {
            if (_place == null || _pages == null) return false;
            var face = dir < 0 ? Core.Rules.WalkFace.Left : Core.Rules.WalkFace.Right;
            if (!_place.Step(face)) return false;
            KeepIndexWithPlace();
            RepaintHere();
            return true;
        }

        /// <summary>ACTION: talk, watch, take the lift, go down, out. Returns the kind, for the caller's cue.</summary>
        public Core.Rules.WalkAnchorKind? ActHere()
        {
            if (_place == null) return null;
            string said;
            var kind = _place.Act(out said);
            if (kind.HasValue) _interactionT = 0f;
            if (kind == Core.Rules.WalkAnchorKind.Person)
            {
                _bubbleText = said;
                _bubbleFor = 0f;
                _bubbleAnchorX = _place.ScreenX;
                _said = null; _saidFor = -1f;
            }
            else
            {
                // INSPECT DESK reads the first line already generated for this floor from the closed-day sweep;
                // it surfaces the real trace rather than inventing a second clue or scoring effect.
                if (kind == Core.Rules.WalkAnchorKind.Desk && _pages != null &&
                    _index >= 0 && _index < _pages.Count && _pages[_index].Lines != null &&
                    _pages[_index].Lines.Count > 0)
                    said = _pages[_index].Lines[0];
                _said = said;
                _saidFor = 0f;
                _bubbleText = null; _bubbleFor = -1f;
            }
            if (kind == Core.Rules.WalkAnchorKind.Lift || kind == Core.Rules.WalkAnchorKind.Stairs ||
                kind == Core.Rules.WalkAnchorKind.Door)
            {
                KeepIndexWithPlace();
                if (_game != null) _game.CueStep();
            }
            RepaintHere();
            return kind;
        }

        /// <summary>
        /// CLOCK OUT (v130.71, BUG-246). The same close-and-report the last floor's page turn did, exposed as its
        /// own verb because [X] and ESC mean "I am done" -- and a player who means "I am done" must not have to
        /// walk to the end of the building to say so.
        /// </summary>
        public void ClockOut()
        {
            if (!IsOpen) return;
            if (_game != null) _game.CuePage();
            Close();
            if (_game != null) _game.OnSweepFinished();
        }

        /// <summary>
        /// READ THE BOARD (v130.72, BUG-252). The strip prints the security line for a few seconds. Null-safe at
        /// every step: a missing session prints that the board is unreadable rather than printing nothing.
        /// </summary>
        public void ReadBoard()
        {
            if (!IsOpen) return;
            string headline = "SECURITY UNREADABLE";
            int alerts = 0;
            if (_game != null)
            {
                var m = _game.SecurityPanelModel();
                if (m != null) { headline = m.Headline; alerts = m.Alerts == null ? 0 : m.Alerts.Count; }
            }
            _said = Core.Rules.SweepScript.BoardLine(headline, alerts);
            _saidFor = 0f;
            if (_game != null) _game.CuePage();
            RepaintHere();
        }

        /// <summary>
        /// LOOK AROUND (his question). The room is 480 px wide and the whole floor is already on screen, so a
        /// "look" here is the walker turning -- the strip says which shoulder the player is looking over, and the
        /// walker sprite is mirrored. What it does NOT do is move the player, which is what makes it a look.
        /// </summary>
        public void LookAround(int dir)
        {
            if (_place == null) return;
            _place.Look(dir < 0 ? Core.Rules.WalkFace.Left : Core.Rules.WalkFace.Right);
            RepaintHere();
        }

        /// <summary>The floor index follows the place, so the caption and the room and the walker agree.</summary>
        private void KeepIndexWithPlace()
        {
            if (_place == null) return;
            if (_place.Floor >= 0 && _place.Floor < _pages.Count) _index = _place.Floor;
        }

        /// <summary>Repaint the current page -- the cheap path, no fade, because a step is not a page change.</summary>
        private string BackgroundKeyFor(SweepPage page)
        {
            return SelectBackgroundKey(page, _place != null ? _place.FloorKey : null,
                                       _place != null && _place.Here != null ? _place.Here.BackgroundKey : null);
        }

        internal static string SelectBackgroundKey(SweepPage page, string liveFloorKey, string liveBackgroundKey)
        {
            // SweepScript still carries the legacy 480x270 page key for its offline reading preview. The live
            // place owns the full side-view room key (960x540, or the narrow 480x540 lift). Prefer that art only
            // when this page and the current floor agree; never silently show the old postcard in the walk.
            if (page != null && !string.IsNullOrEmpty(liveBackgroundKey) && liveFloorKey == page.Floor)
                return liveBackgroundKey;
            return page != null ? page.BackgroundKey : null;
        }

        private void RepaintHere()
        {
            if (_index < 0 || _pages == null || _index >= _pages.Count) return;
            var key = BackgroundKeyFor(_pages[_index]);
            var sprite = string.IsNullOrEmpty(key) ? null : Resources.Load<Sprite>("Art/Kit/" + key);
            if (sprite == null) return;
            Repaint(_pages[_index], sprite);
        }

        /// <summary>The walker's own sprite, loaded once. Null when the art is missing -- reported, never guessed.</summary>
        private Sprite _walker;

        private float _walkT;
        private bool _walkerMoving;
        // Set by GameInputRouter while the fixed touch stick is held. Converted to the existing walk booleans;
        // WalkState speed, acceleration/gravity and all reach rules remain unchanged.
        private float _touchWalkAxis;

        public void SetTouchWalkAxis(float axis)
        {
            float next = axis < -1f ? -1f : (axis > 1f ? 1f : axis);
            if (Mathf.Abs(next - _touchWalkAxis) < 0.08f) return;
            _touchWalkAxis = next;
            if (IsOpen) RepaintHere(); // thumb follows the finger even when the walker is at a wall
        }

        // A gentle 2.8-second idle breath; vertical scale is applied around a feet-anchored centre above.
        internal static float IdleBreathScale(float unscaledTime)
        {
            return 1f + 0.035f * UnityEngine.Mathf.Sin(unscaledTime * (2f * UnityEngine.Mathf.PI / 2.8f));
        }

        private Sprite WalkerSprite()
        {
            // Four distinct weight-transfer poses while walking; action uses a short prepare/reach pair.
            // Walking interrupts the action pose, and the action timer returns to idle without moving the feet.
            bool moving = _place != null && (_walkerMoving || !_place.OnFloor || _place.Air > 1f);
            if (moving) _walkT += UnityEngine.Time.deltaTime * 8f; else _walkT = 0f;
            int frame = !moving && _interactionT >= 0f ? (_interactionT < 0.10f ? 4 : 5) : ((int)_walkT) % 4;
            var f = Resources.Load<UnityEngine.Sprite>(WalkerFrameResourcePath(frame));
            if (f != null) return f;
            if (_walker == null)
            {
                _walker = Resources.Load<UnityEngine.Sprite>("Art/Kit/sweep/sweep_walker_side_64x96");
                if (_walker == null)
                    Debug.LogError("SweepView: side-view walker frame not found at Resources/" + WalkerFrameResourcePath(frame) +
                                   "; the walk will not substitute the old 16x24 mini sprite. Run python tools/art/extract_frames.py");
            }
            return _walker;
        }

        internal static string WalkerFrameResourcePath(int frame)
        {
            int i = frame < 0 ? 0 : frame % 6;
            string pose = i < 4 ? "sweep_walker_side_f" + i :
                          (i == 4 ? "sweep_walker_side_prepare" : "sweep_walker_side_reach");
            return "Art/Kit/sweep/frames/sweep_walker_side_64x96__" + pose;
        }

        /// <summary>One movement sample per rendered frame; idle at spawn must stay on frame zero.</summary>
        internal static bool AdvanceWalkerMotion(Core.Rules.WalkState place, ref int lastX)
        {
            if (place == null) return false;
            bool moving = place.X != lastX || !place.OnFloor || place.Air > 1f;
            lastX = place.X;
            return moving;
        }

        private int _lastX;

        private void Show()
        {
            var page = _pages[_index];
            var backgroundKey = BackgroundKeyFor(page);
            var sprite = string.IsNullOrEmpty(backgroundKey) ? null : Resources.Load<Sprite>("Art/Kit/" + backgroundKey);
            if (sprite == null)
                throw new InvalidOperationException(
                    "sweep background not found at Resources/Art/Kit/" + backgroundKey +
                    ". It ships in art/kit/sweep/ -- run: python tools/art/publish_to_unity.py");

            // WHERE THE PAGE DRAWS (v97). The sprite and the position are set in ONE place, Repaint(),
            // which composes the page texture and binds it with the centre pivot it was created with.
            // This method used to set both for the floor ART, and Repaint then replaced the sprite with
            // the composed page -- so the art decided the placement and the page inherited it by luck.
            // The art sprite is what Repaint reads PIXELS from; it is not what gets drawn.
            Repaint(page, sprite);
            _fadeT = 0f;                 // black card in, then out: the page change reads as a change
        }

        /// <summary>
        /// Fixed horizontal joystick affordance, composited into the room raster (not a Collider or world anchor).
        /// Its clean instrument face stays visually separate from the rendered character; the status band explains movement.
        /// </summary>
        private void PaintTouchControls(Color32[] pixels, int width, int height, float axis)
        {
            if (pixels == null || width <= 0 || height <= 0) return;
            int cx = Mathf.RoundToInt(WalkTouchLayout.StickCenterX);
            int cy = Mathf.RoundToInt(WalkTouchLayout.StickCenterY);
            int radius = Mathf.RoundToInt(WalkTouchLayout.StickRadius);
            DrawCircle(pixels, width, height, cx, cy, radius, 0, WithAlpha(Colour("teal_1", new Color32(9, 20, 26, 255)), 226));
            DrawCircle(pixels, width, height, cx, cy, radius, radius - 2, Colour("linehi", new Color32(63, 85, 112, 255)));
            DrawCircle(pixels, width, height, cx, cy, radius - 3, radius - 5, Colour("steel_2", new Color32(45, 55, 54, 255)));
            int railY = cy;
            for (int x = cx - Mathf.RoundToInt(WalkTouchLayout.StickTravel); x <= cx + Mathf.RoundToInt(WalkTouchLayout.StickTravel); x++)
                DrawRect(pixels, width, height, x, railY - 1, 1, 3, WithAlpha(Colour("linehi", new Color32(63, 85, 112, 255)), 220));
            int thumbX = cx + Mathf.RoundToInt(axis * WalkTouchLayout.StickTravel);
            DrawCircle(pixels, width, height, thumbX, cy, 8, 0, WithAlpha(Colour("cyan_1", new Color32(42, 113, 122, 255)), 240));
            DrawCircle(pixels, width, height, thumbX, cy, 8, 6, Colour("cyan_3", new Color32(143, 231, 221, 255)));
        }

        /// <summary>Paints the fixed mobile status band (no keyboard-only coaching).</summary>
        private void PaintControlStrip(Color32[] pixels, int width, int height, string contextualVerb)
        {
            if (pixels == null || _glyphs == null) return;
            DrawRect(pixels, width, height, 0, WalkTouchLayout.StripTop, width, WalkTouchLayout.StripHeight,
                     WithAlpha(Colour("void", new Color32(4, 5, 7, 255)), 238));
            DrawRect(pixels, width, height, 0, WalkTouchLayout.StripTop, width, 1,
                     Colour("linehi", new Color32(63, 85, 112, 255)));
            string verb = _place != null && _place.InReach != null ? _place.InReach.Verb : string.Empty;
            bool hasMessage = !string.IsNullOrEmpty(_said);
            string[] status = hasMessage
                ? WrapControlStatus(_said, Core.Rules.SweepScript.TouchStatusMaxChars)
                : Core.Rules.SweepScript.TouchStatus(verb);
            Color32 headlineInk = hasMessage
                ? Colour("warn", new Color32(255, 209, 102, 255))
                : (!string.IsNullOrEmpty(verb)
                    ? Colour("ok", new Color32(110, 231, 200, 255))
                    : Colour("textdim", new Color32(169, 199, 228, 255)));
            DrawText(pixels, width, height, 6, WalkTouchLayout.StripTop + 6, status[0], headlineInk);
            DrawText(pixels, width, height, 6, WalkTouchLayout.StripTop + 18, status[1],
                     Colour("textdim", new Color32(169, 199, 228, 255)));
            DrawText(pixels, width, height, 6, WalkTouchLayout.StripTop + 30,
                     Core.Rules.SweepScript.TouchEffectsLine,
                     Colour("textdim", new Color32(169, 199, 228, 255)));

            Color32 clockAccent = Colour("linehi", new Color32(63, 85, 112, 255));
            PaintRoundControl(pixels, width, height, WalkTouchLayout.ClockOutCenterX,
                WalkTouchLayout.ClockOutCenterY, WalkTouchLayout.ClockOutRadius, string.Empty, string.Empty,
                clockAccent, false);
            PaintActionNameplate(pixels, width, height, WalkTouchLayout.ClockOutCenterX,
                WalkTouchLayout.ClockOutCenterY, "CLOCK OUT", clockAccent);
            PaintInteractControl(pixels, width, height, string.IsNullOrEmpty(contextualVerb));
            Color32 checkAccent = Colour("cyan_2", new Color32(101, 194, 194, 255));
            PaintRoundControl(pixels, width, height, WalkTouchLayout.CheckCenterX,
                WalkTouchLayout.CheckCenterY, WalkTouchLayout.CheckRadius, string.Empty, string.Empty,
                checkAccent, false);
            PaintActionNameplate(pixels, width, height, WalkTouchLayout.CheckCenterX,
                WalkTouchLayout.CheckCenterY, "CHECK BOARD", checkAccent);
        }

        private void PaintRoundControl(Color32[] pixels, int width, int height, float centerX, float centerY,
                                       float radius, string line1, string line2, Color32 accent, bool disabled)
        {
            int cx = Mathf.RoundToInt(centerX), cy = Mathf.RoundToInt(centerY), r = Mathf.RoundToInt(radius);
            DrawCircle(pixels, width, height, cx, cy, r, 0, WithAlpha(Colour("teal_1", new Color32(9, 20, 26, 255)), 198));
            DrawCircle(pixels, width, height, cx, cy, r, r - 2, WithAlpha(Colour("void", new Color32(4, 5, 7, 255)), 220));
            DrawCircle(pixels, width, height, cx, cy, r - 2, r - 4,
                       disabled ? Colour("steel_2", new Color32(45, 55, 54, 255)) : Colour("linehi", new Color32(63, 85, 112, 255)));
            DrawCircle(pixels, width, height, cx, cy, r - 5, r - 6,
                       disabled ? Colour("steel_2", new Color32(45, 55, 54, 255)) : accent);
            // Four tiny bezel studs echo the game's stamped hardware and stay inside the medallion silhouette.
            var stud = disabled ? Colour("steel_2", new Color32(45, 55, 54, 255)) : accent;
            DrawRect(pixels, width, height, cx - 1, cy - r + 5, 2, 2, stud);
            DrawRect(pixels, width, height, cx - 1, cy + r - 7, 2, 2, stud);
            Color32 ink = disabled ? Colour("steel_3", new Color32(64, 75, 76, 255)) : Colour("text", new Color32(230, 241, 255, 255));
            int pitch = MonitorScreen.GlyphW + 1;
            if (!string.IsNullOrEmpty(line1))
                DrawText(pixels, width, height, cx - (line1.Length * pitch - 1) / 2, cy - 8, line1, ink);
            if (!string.IsNullOrEmpty(line2))
                DrawText(pixels, width, height, cx - (line2.Length * pitch - 1) / 2, cy + 2, line2, ink);
        }

        private void PaintActionNameplate(Color32[] pixels, int width, int height,
                                          float centerX, float centerY, string label, Color32 accent)
        {
            // Two complete, 5x7 atlas rows stay within the original circular hit region; pressing the
            // name still presses the original control. Labels occupy its lower half without changing target size.
            string[] words = (label ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            const int plateWidth = 33, plateHeight = 16, linePitch = 8;
            int x = Mathf.RoundToInt(centerX) - plateWidth / 2;
            int y = Mathf.RoundToInt(centerY) - 7;
            DrawRect(pixels, width, height, x, y, plateWidth, plateHeight,
                     WithAlpha(Colour("teal_0", new Color32(5, 9, 13, 255)), 230));
            DrawRect(pixels, width, height, x, y, plateWidth, 1, accent);
            Color32 ink = Colour("paper", new Color32(242, 232, 213, 255));
            int pitch = _glyphs == null ? MonitorScreen.GlyphW + 1 : Mathf.Max(1, _glyphs.Pitch);
            for (int row = 0; row < words.Length && row < 2; row++)
            {
                int textWidth = words[row].Length * pitch - 1;
                int textX = Mathf.RoundToInt(centerX) - textWidth / 2;
                DrawText(pixels, width, height, textX, y + 1 + row * linePitch, words[row], ink);
            }
        }

        private void PaintInteractControl(Color32[] pixels, int width, int height, bool disabled)
        {
            int cx = Mathf.RoundToInt(WalkTouchLayout.InteractCenterX);
            int cy = Mathf.RoundToInt(WalkTouchLayout.InteractCenterY);
            int r = Mathf.RoundToInt(WalkTouchLayout.InteractRadius);
            var accent = disabled ? Colour("steel_2", new Color32(45, 55, 54, 255)) : Colour("brass", new Color32(106, 84, 44, 255));
            DrawCircle(pixels, width, height, cx, cy, r, 0, WithAlpha(Colour("teal_1", new Color32(9, 20, 26, 255)), 198));
            DrawCircle(pixels, width, height, cx, cy, r, r - 2, WithAlpha(Colour("void", new Color32(4, 5, 7, 255)), 220));
            DrawCircle(pixels, width, height, cx, cy, r - 2, r - 4,
                       Colour("linehi", new Color32(63, 85, 112, 255)));
            DrawCircle(pixels, width, height, cx, cy, r - 5, r - 6, accent);
            // Tiny reticle icon: a familiar RPG target glyph, redrawn as crisp in-world instrument pixels.
            Color32 icon = disabled ? Colour("steel_3", new Color32(64, 75, 76, 255)) : Colour("warn", new Color32(255, 209, 102, 255));
            DrawCircle(pixels, width, height, cx, cy - 2, 9, 7, icon);
            DrawRect(pixels, width, height, cx - 1, cy - 4, 3, 5, icon);
            DrawRect(pixels, width, height, cx - 8, cy - 3, 5, 2, icon);
            DrawRect(pixels, width, height, cx + 4, cy - 3, 5, 2, icon);
            DrawRect(pixels, width, height, cx - 1, cy - r + 5, 2, 2, accent);
            DrawRect(pixels, width, height, cx - 1, cy + r - 7, 2, 2, accent);

            // Attached nameplate keeps the full action name readable while the medallion itself stays compact.
            int labelX = cx - 27, labelY = cy + 14;
            DrawRect(pixels, width, height, labelX, labelY, 54, 9, WithAlpha(Colour("teal_0", new Color32(5, 9, 13, 255)), 210));
            DrawRect(pixels, width, height, labelX + 1, labelY, 52, 1,
                     disabled ? Colour("steel_2", new Color32(45, 55, 54, 255)) : Colour("brass", new Color32(106, 84, 44, 255)));
            DrawText(pixels, width, height, cx - 24, labelY + 1, "INTERACT",
                     disabled ? Colour("textdim", new Color32(169, 199, 228, 255)) : Colour("paper", new Color32(242, 232, 213, 255)));
        }

        private static string[] WrapControlStatus(string text, int maxChars)
        {
            var result = new string[2];
            string[] words = (text ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int line = 0;
            for (int i = 0; i < words.Length; i++)
            {
                string candidate = string.IsNullOrEmpty(result[line]) ? words[i] : result[line] + " " + words[i];
                if (candidate.Length <= maxChars) { result[line] = candidate; continue; }
                if (line == 0) { line = 1; result[line] = words[i]; continue; }
                result[1] = result[1].Length > maxChars - 3 ? result[1].Substring(0, maxChars - 3) + "..." : result[1] + "...";
                return result;
            }
            return result;
        }

        private void DrawCircle(Color32[] pixels, int width, int height, int cx, int cy, int outer, int inner, Color32 ink)
        {
            int outer2 = outer * outer, inner2 = inner * inner;
            for (int y = cy - outer; y <= cy + outer; y++)
                for (int x = cx - outer; x <= cx + outer; x++)
                {
                    int dx = x - cx, dy = y - cy, d2 = dx * dx + dy * dy;
                    if (d2 <= outer2 && d2 >= inner2) BlendPixel(pixels, width, height, x, y, ink);
                }
        }

        private void DrawRect(Color32[] pixels, int width, int height, int x, int y, int w, int h, Color32 ink)
        {
            int x0 = Mathf.Max(0, x), y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(width, x + w), y1 = Mathf.Min(height, y + h);
            for (int row = y0; row < y1; row++)
                for (int col = x0; col < x1; col++) BlendPixel(pixels, width, height, col, row, ink);
        }

        private static void BlendPixel(Color32[] pixels, int width, int height, int x, int y, Color32 ink)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            int i = y * width + x;
            if (ink.a == 255) { pixels[i] = ink; return; }
            float a = ink.a / 255f, inv = 1f - a;
            Color32 old = pixels[i];
            pixels[i] = new Color32((byte)(ink.r * a + old.r * inv), (byte)(ink.g * a + old.g * inv),
                                    (byte)(ink.b * a + old.b * inv), 255);
        }

        private void DrawText(Color32[] pixels, int width, int height, int x, int y, string text, Color32 ink)
        {
            if (string.IsNullOrEmpty(text) || _glyphs == null) return;
            int pitch = Mathf.Max(1, _glyphs.Pitch);
            for (int i = 0; i < text.Length; i++)
                for (int gy = 0; gy < _glyphs.CellH; gy++)
                    for (int gx = 0; gx < _glyphs.CellW; gx++)
                        if (_glyphs.InkAt(text[i], gx, gy))
                            BlendPixel(pixels, width, height, x + i * pitch + gx, y + gy, ink);
        }

        /// <summary>
        /// Paints the whole page into one texture: floor art, caption band, strip -- composed by
        /// SweepPageComposer (a pure function with its own tests), then flipped ONCE for the GPU.
        ///
        /// THE STRIP IS PAINTED HERE, IN PAGE SPACE (v98). It used to be painted into its own 480x32
        /// texture, uploaded flipped, then read back with GetPixels32 -- which returns rows BOTTOM-UP --
        /// and composited as if it were top-down. Two flips, one of them invisible: the key strip, the only
        /// UI on the walk, rendered mirrored ("bottom 32 px is upside down"). Painting it straight into the
        /// page buffer means there is no second coordinate space left to get wrong.
        ///
        /// THIS METHOD MUST NOT BE ABLE TO LEAVE A BLANK PAGE. An earlier compositing attempt left an empty
        /// card with no exception behind it. Every step is either total (compose always fills w*h) or
        /// reported in the Console by name.
        /// </summary>
        private void Repaint(SweepPage page, Sprite art)
        {
            if (_pageTex == null) return;

            int W = SweepScript.PageW, H = SweepScript.PageH;
            var void_ = Colour("void", new Color32(11, 14, 19, 255));
            var line_ = Colour("line", new Color32(43, 58, 77, 255));

            if (_glyphs == null)
                Debug.LogError("SweepView: no glyph source -- the walk will show its art but no copy. " +
                               "MonitorScreenView.Load failed; check Resources/fonts/monitor_font_5x7.");

            // THE CAPTION IS FIVE ROWS NOW (v130.73). At 480x270 the band could take 20 rows because the room
            // behind it was a postcard; with the room at 960x540 the band is the only thing left that can eat the
            // view, and he chose the tight option deliberately ("5-line band, story cut to fit"). So the band takes
            // heading + as many rows as fit, and when the page has more to say than the band can hold, the LAST row
            // says so instead of the text running under the strip: a truncated caption that admits it is honest; a
            // caption painted over the room is the fault this project has already fixed twice.
            int maxRows = SweepScript.MaxRows;
            var bandLines = new List<string> { page.Heading };
            var bandColours = new List<string> { "warn" };
            int want = page.Lines.Count;
            int room = maxRows - 1;                                  // heading takes one row
            bool cut = want > room;
            for (int i = 0; i < want && bandLines.Count < maxRows - (cut ? 1 : 0); i++)
            {
                bandLines.Add(page.Lines[i]);
                bandColours.Add(i == 0 ? "text" : "textdim");
            }
            if (cut)
            {
                bandLines.Add(MORE);
                bandColours.Add("textdim");
            }

            // THE SCREEN IS A WINDOW INTO THE FLOOR (v130.72, BUG-249). `CameraOrigin` is the rule's number, not
            // the painter's: the page samples its 480 px out of the room at that x, so walking moves the WINDOW
            // and the walker holds the centre of the screen. The caption band and key strip are drawn AFTER the
            // sample, so the words are never dragged along by the camera.
            int camX = _place != null ? _place.CameraOrigin : 0;
            int camY = _place != null ? _place.CameraY : 0;
            var artPixels = ArtToRaster(art, W, H, void_, camX, camY);

            // FIXED SOURCE LIGHTING (v130.178 candidate): after sampling the camera's room window, add the three
            // authored ceiling emitters in room coordinates. The walker's body occludes only the sources
            // whose rays cross it; other lights remain in the sum, producing coloured residual shadows.
            // The caption and controls are composed afterward and therefore remain read-critical and unlit.
            ApplyRoomLighting(artPixels, W, H, camX, camY);
            // Discover cues belong to the actual inspectable anchors, not a free-floating HUD marker. They
            // are rasterized before the caption/strip so no cue can obscure read-critical text.
            if (_place != null && _place.Here != null)
                SweepTargetCuePainter.Draw(artPixels, W, H, _place.Here, camX, camY, _place.InReach, _glyphs,
                    Colour("textdim", new Color32(106, 124, 144, 255)),
                    Colour("warn", new Color32(255, 209, 102, 255)));

            PaintTouchControls(artPixels, W, H, _touchWalkAxis);
            var buf = SweepPageComposer.Compose(artPixels, W, H, bandLines, bandColours,
                                                null, SweepScript.StripTop, _glyphs, void_, line_);

            // WHO IS STANDING IN THE ROOM (v130.72, BUG-250). "There's also no ... one person standing on the
            // floor." The rules placed people on every floor above yours and nothing drew them, so the player was
            // told they were in reach of somebody who was not on the screen. Painted over the room and under the
            // caption band, at the room's own floor row, through the camera's window.
            if (_place != null && _place.Here != null)
            {
                SweepPeople.DrawLit(buf, W, H, _place.Here, camX, camY,
                                 Colour("suit_3", new Color32(54, 87, 143, 255)),
                                 Colour("suit_1", new Color32(25, 24, 74, 255)),
                                 Colour("warn", new Color32(255, 209, 102, 255)),
                                 Colour("line", new Color32(43, 58, 77, 255)));
            }

            // BUBBLE POPUP over NPC (v130.74, chosen over bar -- keeps eyes on actor)
            if (_bubbleText != null && _bubbleFor >= 0f && _place != null)
            {
                int headTop = _place.ScreenFeetRow - 96; // walker height
                // Dialogue sits on the dark void bubble, so use luminous interface text, not paper's dark ink.
                SpeechBubble.Draw(buf, W, H, _bubbleAnchorX, headTop, _bubbleText, _glyphs, void_,
                                  Colour("text", new Color32(230,241,255,255)), line_);
            }
            // ---- the strip: two rows Core publishes, painted into the page buffer ----------------------
            // Line 1: the page prompt (signal ink -- the only UI on the page).
            // Line 2: the mobile movement hint, quiet enough not to compete with the action status.
            // THE STRIP SPEAKS FOR THE PLAYER'S OWN PRESS (v130.70). Row 1 is the walk's prompt; row 2 is either
            // the touch hint or, for a couple of seconds after a press, what that press DID -- "FLOOR 3 OF 5",
            // "YOU WATCH <NAME> FOR A WHILE". Without it, talking to somebody in the corridor and pressing ACTION on
            // a wall are the same experience, which is how a control reads as broken.
            // the verb the ACTION key would perform from where the player is standing, or null (v130.72)
            string inReach = _place != null && _place.InReach != null ? _place.InReach.Verb : null;
            // Fixed touch controls own the widened row; the status band names the exact verb the rules expose here.
            var keyRows = SweepScript.StripRows(string.Empty, string.Empty);
            int stripInk = SweepPageComposer.ComposeStrip(buf, W, H, keyRows, _glyphs, void_, line_,
                                                          SweepScript.StripTop);
            PaintControlStrip(buf, W, H, inReach);
            if (stripInk == 0 && _glyphs == null)
                Debug.LogError("SweepView: touch controls could not load their glyph source; check " +
                               "Resources/fonts/monitor_font_5x7 (json + png).");

            MonitorScreenRaster.FlipToTextureOrder(buf, W, H);
            _pageTex.SetPixels32(buf);
            _pageTex.Apply(false);

            // The composed page is what draws: bind it to the ONE page layer, with the centre pivot it
            // was created with.
            _background.sprite = Sprite.Create(_pageTex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), Ppu);
            _background.transform.localPosition = PageTransform.CanvasToWorld(W * 0.5f, H * 0.5f, Ppu);

            // If the composed page is one flat colour, say so loudly rather than showing a black card.
            var first = buf[0];
            bool allSame = true;
            for (int i = 1; i < buf.Length && allSame; i += 97)
                if (buf[i].r != first.r || buf[i].g != first.g || buf[i].b != first.b) allSame = false;
            if (allSame)
                Debug.LogError("SweepView: the composed page for '" + page.Floor + "' is a single flat colour " +
                               "(" + first.r + "," + first.g + "," + first.b + "). Art=" + (art != null) +
                               " glyphs=" + (_glyphs != null));
        }

        /// <summary>
        /// THE FLOOR ART AS A TOP-DOWN RASTER, SAMPLED THROUGH THE CAMERA (v130.72, BUG-249).
        ///
        /// `camX` is how far the window has travelled into the room. The page is always W x H (one screen); the
        /// room can be wider, so this copies columns camX..camX+W-1 instead of 0..W-1. That single offset is the
        /// whole camera: there is no second texture, no scrolling layer and no second coordinate space.
        /// </summary>
        /// <summary>
        /// Bake the current pose through the same fixed-source light field as the room. Imported frame files
        /// stay untouched; this small readable 64x96 buffer is reused, and only updated when pose, world
        /// position, height or facing changes. RGB reflectance makes the blue suit, pale shirt and skin react
        /// differently without a full-sprite tint.
        /// </summary>
        private Sprite LitWalkerSprite(Sprite source)
        {
            if (source == null || source.texture == null) return source;
            int sourceId = source.GetHashCode();
            int face = _place != null ? (int)_place.Face : 1;
            int feet = _place != null ? _place.FeetRow : Core.Rules.WalkState.FloorRow;
            int worldX = _place != null ? _place.X : 0;
            if (_litWalkerSprite != null && _litWalkerSourceId == sourceId && _litWalkerX == worldX &&
                _litWalkerFeet == feet && _litWalkerFace == face) return _litWalkerSprite;

            int w = Mathf.RoundToInt(source.rect.width), h = Mathf.RoundToInt(source.rect.height);
            if (w <= 0 || h <= 0) return source;
            try
            {
                var texture = source.texture;
                int x0 = Mathf.RoundToInt(source.rect.x), y0 = Mathf.RoundToInt(source.rect.y);
                var sourcePixels = texture.GetPixels32();
                var output = new Color32[w * h];
                var alphaMask = new byte[w * h]; // top-down sprite-local mask for true silhouette pixels
                float scale = Core.Rules.WalkState.WalkerScale;
                for (int yTop = 0; yTop < h; yTop++)
                {
                    int sourceRow = (y0 + h - 1 - yTop) * texture.width + x0;
                    for (int x = 0; x < w; x++) alphaMask[yTop * w + x] = sourcePixels[sourceRow + x].a;
                }
                for (int yTop = 0; yTop < h; yTop++)
                {
                    int sourceRow = (y0 + h - 1 - yTop) * texture.width + x0;
                    int outputRow = (h - 1 - yTop) * w; // SetPixels32 uses bottom-up texture order
                    int roomY = feet - Mathf.RoundToInt((h - yTop) * scale);
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = sourcePixels[sourceRow + x];
                        if (c.a == 0) { output[outputRow + x] = c; continue; }
                        int roomX = worldX + Mathf.RoundToInt((x - w * 0.5f) * scale * face);
                        int rgb = (c.r << 16) | (c.g << 8) | c.b;
                        float nx, ny;
                        int shaded;
                        if (Core.Rules.SweepLighting.SilhouetteNormal(alphaMask, w, h, x, yTop, out nx, out ny))
                            shaded = Core.Rules.SweepLighting.ShadeRgbWithEdge(rgb, roomX, roomY, 0, nx * face, ny);
                        else
                            shaded = Core.Rules.SweepLighting.ShadeRgb(rgb, roomX, roomY, 0);
                        output[outputRow + x] = new Color32((byte)(shaded >> 16), (byte)(shaded >> 8), (byte)shaded, c.a);
                    }
                }

                if (_litWalkerTexture == null || _litWalkerTexture.width != w || _litWalkerTexture.height != h)
                {
                    if (_litWalkerSprite != null) Destroy(_litWalkerSprite);
                    if (_litWalkerTexture != null) Destroy(_litWalkerTexture);
                    _litWalkerTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    _litWalkerTexture.filterMode = FilterMode.Point;
                    _litWalkerTexture.name = "SweepWalker_LitPixels";
                    _litWalkerSprite = null;
                    _litWalkerSource = null;
                }
                if (_litWalkerSprite == null || _litWalkerSource != source)
                {
                    if (_litWalkerSprite != null) Destroy(_litWalkerSprite);
                    var pivot = new Vector2(source.pivot.x / w, source.pivot.y / h);
                    _litWalkerSprite = Sprite.Create(_litWalkerTexture, new Rect(0, 0, w, h), pivot, source.pixelsPerUnit);
                    _litWalkerSprite.name = source.name + "_Lit";
                    _litWalkerSource = source;
                }
                _litWalkerTexture.SetPixels32(output);
                _litWalkerTexture.Apply(false, false);
                _litWalkerSourceId = sourceId;
                _litWalkerX = worldX;
                _litWalkerFeet = feet;
                _litWalkerFace = face;
                return _litWalkerSprite;
            }
            catch (System.Exception e)
            {
                if (!_warnedUnreadableWalker)
                {
                    _warnedUnreadableWalker = true;
                    Debug.LogWarning("SweepView: fixed-source character lighting could not read the walker frame (" +
                                     e.GetType().Name + "); using the unlit source frame for this session.");
                }
                return source;
            }
        }

        /// <summary>
        /// Light only the sampled room pixels. Exact emissive fixture, window/glow and warning colours are
        /// protected; UI is painted after this method. The ray test removes only blocked source contributions,
        /// leaving the other coloured emitters visible in the shadow.
        /// </summary>
        private void ApplyRoomLighting(Color32[] pixels, int w, int h, int camX, int camY)
        {
            if (pixels == null || pixels.Length < w * h) return;
            EnsureEmissiveColours();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    Color32 c = pixels[i];
                    if (c.a == 0 || (_emissiveRgb != null && _emissiveRgb.Contains((c.r << 16) | (c.g << 8) | c.b)))
                        continue;
                    int worldX = camX + x, worldY = camY + y;
                    int blocked = _place == null ? 0 : Core.Rules.SweepLighting.ShadowMaskAt(
                        worldX, worldY, _place.X, _place.FeetRow);
                    int rgb = Core.Rules.SweepLighting.ShadeRgb((c.r << 16) | (c.g << 8) | c.b,
                                                                  worldX, worldY, blocked);
                    pixels[i] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, c.a);
                }
        }

        private static void EnsureEmissiveColours()
        {
            if (_emissiveRgb != null) return;
            _emissiveRgb = new HashSet<int>();
            var palette = MonitorScreenView.PaletteReadOnly;
            string[] keys = { "ultraviolet_2", "mold_2", "glow_amber", "glow_red", "glow_teal",
                              "danger", "dangerdim", "red_1", "red_2", "cyan_2", "cyan_3" };
            for (int i = 0; i < keys.Length; i++)
            {
                Color32 c;
                if (palette.TryGetValue(keys[i], out c)) _emissiveRgb.Add((c.r << 16) | (c.g << 8) | c.b);
            }
        }

        private static Color32[] ArtToRaster(Sprite art, int W, int H, Color32 fill, int camX = 0, int camY = 0)
        {
            if (art == null || art.texture == null) return null;
            var tex = art.texture;
            if (!tex.isReadable)
            {
                Debug.LogError("SweepView: floor art is not Read/Write Enabled, so the walk cannot use it. " +
                               "Run python tools/art/write_unity_metas.py (then let Unity reimport).");
                return null;
            }
            try
            {
                int rw = Mathf.RoundToInt(art.rect.width), rh = Mathf.RoundToInt(art.rect.height);
                int rx = Mathf.RoundToInt(art.rect.x), ry = Mathf.RoundToInt(art.rect.y);
                var px = tex.GetPixels32();            // whole texture, bottom-up
                int tw = tex.width;
                var buf = new Color32[W * H];
                for (int i = 0; i < buf.Length; i++) buf[i] = fill;
                int copy = Mathf.Min(rh, H);
                // the window: never past the room's right edge, so the page cannot show black packing
                int maxCam = Mathf.Max(0, rw - W);
                if (camX < 0) camX = 0;
                if (camX > maxCam) camX = maxCam;
                // THE VERTICAL WINDOW (v130.73): the room is 540 rows and the page is 270, so row y of the page
                // comes from room row camY + y. Clamped to the art for the same reason the horizontal one is.
                int maxCamY = Mathf.Max(0, rh - H);
                if (camY < 0) camY = 0;
                if (camY > maxCamY) camY = maxCamY;
                copy = Mathf.Min(rh - camY, H);
                for (int y = 0; y < copy; y++)
                {
                    int srcRow = (ry + rh - 1 - (y + camY)) * tw + rx + camX;   // flip: PNG row comes from the TOP
                    int dst = y * W;
                    for (int x = 0; x < Mathf.Min(rw - camX, W); x++) buf[dst + x] = px[srcRow + x];
                }
                return buf;
            }
            catch (System.Exception e)
            {
                Debug.LogError("SweepView: could not read the floor art (" + e.GetType().Name + ": " +
                               e.Message + "). The page will draw without its room.");
                return null;
            }
        }

        private void OnDestroy()
        {
            // These are created here, not imported: do not leak the page/lighting buffers across Play sessions.
            if (_pageTex != null) Destroy(_pageTex);
            if (_litWalkerSprite != null) Destroy(_litWalkerSprite);
            if (_litWalkerTexture != null) Destroy(_litWalkerTexture);
        }

        private static Sprite SolidSprite(Color32 c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixels32(new[] { c });
            t.Apply(false, false);
            return Sprite.Create(t, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        private static Color32 WithAlpha(Color32 color, byte alpha)
        {
            return new Color32(color.r, color.g, color.b, alpha);
        }

        private Color32 Colour(string key, Color32 fallback)
        {
            var palette = MonitorScreenView.PaletteReadOnly;
            Color32 value;
            return palette.TryGetValue(key, out value) ? value : fallback;
        }
    }
}
