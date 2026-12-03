// HR//0D -- SweepView: the after-hours walk, drawn on the game's own page.
// Assembly: HRZeroDay.Game  (UnityEngine)
//
// WHAT THIS IS
//   After a day where a synthetic got through, the player walks the office once. This view owns that
//   walk: one 480x270 page per floor (desk -> corridor -> lift), the traces rendered with the SAME 5x7
//   atlas the paperwork uses, and a neon key strip along the bottom -- the one piece of non-diegetic UI
//   in the game, and the reason the walk reads as "not the interview".
//
// WHAT THIS IS NOT
//   Not a game mode. No movement, no timer, no fail state. SPACE turns the page; the last page clocks
//   out. The rule (which traces exist) lives in Core/Rules/Sweep.cs and the page layout in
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

        /// <summary>Where the player is standing. Never null once a walk has opened.</summary>
        public Core.Rules.WalkState Place { get { return _place; } }

        private GameObject _root;
        private SpriteRenderer _background;
        private SpriteRenderer _walkerLayer;
        private SpriteRenderer _fade;
        private IGlyphSource _glyphs;
        private int _cols;

        private Texture2D _pageTex;       // the whole page: room art + caption band + strip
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
            if (_root != null) _root.SetActive(false);
        }

        /// <summary>
        /// PUT THE WALKER WHERE THE RULE SAYS IT IS (v130.70, A40).
        ///
        /// The y is the ART's business: `WalkState.FloorRow` is 226 because every shipped room's floor starts
        /// there, and the sprite's 24 px of body stand on it. The x is the rule's, in canvas px, so a press of the
        /// right arrow moves the walker exactly `StepPx` and nothing has to convert twice. The sprite is flipped by
        /// its own localScale when the player faces left, which is the whole of the "look around" animation.
        /// </summary>
        private void PlaceWalker()
        {
            if (_walkerLayer == null || _place == null) return;
            var sprite = WalkerSprite();
            if (sprite == null) { _walkerLayer.enabled = false; return; }
            if (_walkerLayer.sprite != sprite) _walkerLayer.sprite = sprite;
            _walkerLayer.enabled = IsOpen;
            // DRAWN AT THE RULE'S SCALE, NOT AT 1x (v130.71). 16x24 against a 190 px door was a mouse in a
            // corridor built for people; 4x is 64x96 and reads as a person. The scale is a CONSTANT in WalkRules
            // so the gate can measure it against the art, and it is applied here and nowhere else.
            float scale = Core.Rules.WalkState.WalkerScale;
            float cx = _place.ScreenX;
            float cy = Core.Rules.WalkState.FloorRow - Core.Rules.WalkState.WalkerH * scale * 0.5f;
            _walkerLayer.transform.localPosition = PageTransform.CanvasToWorld(cx, cy, Ppu);
            float sx = _place.Face == Core.Rules.WalkFace.Left ? -scale : scale;
            _walkerLayer.transform.localScale = new Vector3(sx, scale, 1f);
        }

        private float _fadeT = -1f;   // <0 = no fade running

        private void Update()
        {
            // the strip's answer line fades back to the hint
            if (_saidFor >= 0f)
            {
                _saidFor += Time.unscaledDeltaTime;
                if (_saidFor >= SaidSeconds) { _saidFor = -1f; _said = null; RepaintHere(); }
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

        /// <summary>SPACE: next floor, or clock out when the last page is showing.</summary>
        public void Advance()
        {
            if (!IsOpen) return;
            if (_game != null) _game.CueStep();      // a footstep per floor: the walk is the only movement in the game
            // WITH A PLACE BUILT, THE PAGE FOLLOWS THE PLACE, NEVER THE OTHER WAY ROUND (v130.71). This used to
            // increment the PAGE and leave the walker standing where they were, so after two SPACEs the strip read
            // [WALK 3/3] while the player had not moved a pixel -- the same "pages, not a place" fault he reported
            // from the other side. Advance now steps through the building the way SPACE always claimed to.
            if (_place != null)
            {
                if (_place.Floor + 1 < _pages.Count) { _place.Climb(1); KeepIndexWithPlace(); Show(); return; }
                ClockOut();
                return;
            }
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
            _place.Build(keys, names, machines);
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
            _said = said;
            _saidFor = 0f;
            if (kind == Core.Rules.WalkAnchorKind.Lift || kind == Core.Rules.WalkAnchorKind.Stairs)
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
        private void RepaintHere()
        {
            if (_index < 0 || _pages == null || _index >= _pages.Count) return;
            var sprite = Resources.Load<Sprite>("Art/Kit/" + _pages[_index].BackgroundKey);
            if (sprite == null) return;
            Repaint(_pages[_index], sprite);
        }

        /// <summary>The walker's own sprite, loaded once. Null when the art is missing -- reported, never guessed.</summary>
        private Sprite _walker;

        private Sprite WalkerSprite()
        {
            if (_walker == null)
            {
                _walker = Resources.Load<Sprite>("Art/Kit/sweep/sweep_walker_16x24");
                if (_walker == null)
                    Debug.LogError("SweepView: no walker sprite at Resources/Art/Kit/sweep/sweep_walker_16x24 -- " +
                                   "the player will walk an empty room. Run python tools/art/publish_to_unity.py");
            }
            return _walker;
        }

        private void Show()
        {
            var page = _pages[_index];
            var sprite = Resources.Load<Sprite>("Art/Kit/" + page.BackgroundKey);
            if (sprite == null)
                throw new InvalidOperationException(
                    "sweep background not found at Resources/Art/Kit/" + page.BackgroundKey +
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

            var bandLines = new List<string> { page.Heading, string.Empty };
            var bandColours = new List<string> { "warn", "text" };
            for (int i = 0; i < page.Lines.Count && bandLines.Count < MaxRows; i++)
            {
                bandLines.Add(page.Lines[i]);
                bandColours.Add("textdim");
            }

            // THE SCREEN IS A WINDOW INTO THE FLOOR (v130.72, BUG-249). `CameraOrigin` is the rule's number, not
            // the painter's: the page samples its 480 px out of the room at that x, so walking moves the WINDOW
            // and the walker holds the centre of the screen. The caption band and key strip are drawn AFTER the
            // sample, so the words are never dragged along by the camera.
            int camX = _place != null ? _place.CameraOrigin : 0;
            var artPixels = ArtToRaster(art, W, H, void_, camX);

            var buf = SweepPageComposer.Compose(artPixels, W, H, bandLines, bandColours,
                                                null, SweepScript.StripTop, _glyphs, void_, line_);

            // WHO IS STANDING IN THE ROOM (v130.72, BUG-250). "There's also no ... one person standing on the
            // floor." The rules placed people on every floor above yours and nothing drew them, so the player was
            // told they were in reach of somebody who was not on the screen. Painted over the room and under the
            // caption band, at the room's own floor row, through the camera's window.
            if (_place != null && _place.Here != null)
            {
                int people = SweepPeople.Draw(buf, W, H, _place.Here, camX,
                                              Colour("text", new Color32(169, 199, 228, 255)),
                                              Colour("textdim", new Color32(43, 58, 77, 255)),
                                              Colour("warn", new Color32(255, 209, 102, 255)),
                                              Colour("void", new Color32(11, 14, 19, 255)));
                if (people > 0 && _place.Here.Anchors.Count > 0)
                    Debug.Log("SweepView: floor '" + _place.FloorKey + "' has " + people + " thing(s) drawn on it");
            }

            // ---- the strip: two rows Core publishes, painted into the page buffer ----------------------
            // Line 1: the page prompt (signal ink -- the only UI on the page).
            // Line 2: the player's key line, quiet enough not to compete with it.
            // THE STRIP SPEAKS FOR THE PLAYER'S OWN PRESS (v130.70). Row 1 is the walk's prompt; row 2 is either
            // the key legend or, for a couple of seconds after a press, what that press DID -- "FLOOR 3 OF 5",
            // "YOU WATCH <NAME> FOR A WHILE". Without it, talking to somebody in the corridor and pressing ACTION on
            // a wall are the same experience, which is how a control reads as broken.
            string second = _said != null ? _said : SweepScript.HintLine();
            // the verb the ACTION key would perform from where the player is standing, or null (v130.72)
            string inReach = _place != null && _place.InReach != null ? _place.InReach.Verb : null;
            var keyRows = SweepScript.StripRows(SweepScript.KeyLine(_index, _pages.Count, inReach), second);
            int stripInk = SweepPageComposer.ComposeStrip(buf, W, H, keyRows, _glyphs, void_, line_,
                                                          SweepScript.StripTop);
            if (stripInk == 0)
                Debug.LogError("SweepView: the key strip painted no glyphs for '" + keyRows[0].Text +
                               "' / '" + keyRows[1].Text + "'. The walk's only UI would be a blank bar -- " +
                               "check Resources/fonts/monitor_font_5x7 (json + png).");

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
        private static Color32[] ArtToRaster(Sprite art, int W, int H, Color32 fill, int camX = 0)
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
                for (int y = 0; y < copy; y++)
                {
                    int srcRow = (ry + rh - 1 - y) * tw + rx + camX;   // flip: PNG row y comes from the TOP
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
            // These two are created here, not imported: an un-destroyed Texture2D leaks for the session
            // and, in the editor, keeps the play-mode object alive after Stop.
            if (_pageTex != null) Destroy(_pageTex);
        }

        private static Sprite SolidSprite(Color32 c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixels32(new[] { c });
            t.Apply(false, false);
            return Sprite.Create(t, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        private Color32 Colour(string key, Color32 fallback)
        {
            var palette = MonitorScreenView.Palette.FromResources();
            Color32 value;
            return palette.TryGetValue(key, out value) ? value : fallback;
        }
    }
}
