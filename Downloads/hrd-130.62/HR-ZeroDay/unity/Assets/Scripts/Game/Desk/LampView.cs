// HR//0D -- LampView: the desk lamp on the right of the desk, and the light it throws.
// Assembly: HRZeroDay.Game
//
// THE PLAYER'S FOLLOW-UP (v130): "A followup regarding the lamp since I have not tested the game since what
// you did went wrong."
//
// WHAT THIS FIXES
//     The lamp's light has been a rule (LightingTests) and a bake (make_menu_room) for two rounds, and the
//     game's room had no lamp at all -- so there was nothing to test and no way for the player to see whether
//     the fix worked. There is now a lamp SPRITE on the desk's right end (art/kit/desk/lamp_M.png, the menu's
//     own lamp), a lamp LIGHT in LightRig, and a way to switch it: tap it, or press K.
//
// THE SWITCH
//     Off: the sprite loses one step of its own ramp (it is an object, not a glow, and an object that is on
//     is not necessarily lit). On: it gains it back, and the desk under it gains a warm pool within one
//     frame -- both are the same integer step operation the tube uses, so a lamp and a tube cannot look like
//     two different games.
//
// BUG-031 (the player's screenshot, v130.1): "[HR//0D] could not start the game: There is no
//     'SpriteRenderer' attached to the "Lamp" game object, but a script is trying to access it."
//     Why it happened, exactly: THIS component does not need a SpriteRenderer -- it drives the layer that
//     DeskSceneBuilder created for the lamp (L_lamp). But Awake() grabbed one anyway, and when the lamp
//     layer failed to exist the GameObject "Lamp" had no renderer to grab. AddComponent<MonoBehaviour>
//     throws only for a MISSING SCRIPT; a missing SpriteRenderer is a null, and a null dereferenced in
//     Awake is a caught exception in GameBoot -- which is why the desk never appeared at all.
//     The rule this file now follows (orders/09 A1): a view NEVER dereferences a component it did not
//     create. It is handed the renderer, or it does nothing and says so once.
//
// WHY A MONO BEHAVIOUR AND NOT A LIGHT2D
//     Same reason as ScreenLight: a Light2D blends, and this palette does not. See LightRig.cs's header.
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game
{
    public class LampView : MonoBehaviour
    {
        public const string RootName = "Lamp";

        /// <summary>Where the fixture stands, in canvas px (top-down). Mirrors desk_layout.json's lamp layer.</summary>
        public int x = 420, y = 83;
        /// <summary>0..1, ramped. The rig multiplies its lamp source by this.</summary>
        public float level = 1f;

        /// <summary>
        /// The lamp LAYER's renderer (L_lamp), handed in by DeskSceneBuilder. May be null: this object is a
        /// controller, not the fixture.
        ///
        /// ---- v130.45, BUG-169: WHY THE PLAYER'S LAMP WARNED EVEN THOUGH THE LAYER EXISTED ---------------
        /// The player's console, v130.44:
        ///     "[HR//0D] the lamp is switching, but no renderer is bound to it -- the light will change and
        ///      the fixture will not. Run HR//0D > Build Desk Scene."
        /// and `Build Desk Scene` did not help, because the scene was never the problem: `desk_layout.json`
        /// HAS a `lamp` layer, and the builder binds it every time it builds. The problem is what happens
        /// AFTER the build. `_sr` was a plain private field with no [SerializeField], so it was not written
        /// into the .unity file at all: Build Desk Scene bound it, saved the scene, and the saved scene
        /// recorded a LampView holding NULL. On Play, Awake found no SpriteRenderer on this object (there
        /// never was one by design), so the field started null and NOTHING ever rebound it. The warning was
        /// therefore correct and the advice on the end of it was wrong.
        ///
        /// Two things fix it and both are cheap:
        ///   1. [SerializeField], so a binding made while the scene is built is actually saved with it;
        ///   2. a lazy look-up, so a scene built by an OLDER version -- which is what the player has on disk
        ///      right now -- heals itself instead of telling him to rebuild something that is not broken.
        /// </summary>
        [SerializeField] private SpriteRenderer _sr;
        /// <summary>The fixture layer's name, as DeskSceneBuilder names it: "L_" + desk_layout.json's id.</summary>
        public const string FixtureLayerName = "L_lamp";
        private bool _warned;
        private Color32 _on = new Color32(255, 255, 255, 255);
        private Color32 _off = new Color32(150, 150, 150, 255);

        public bool IsOn { get { return level > 0.5f; } }

        public static LampView Attach(Transform root)
        {
            var existing = root.Find(RootName);
            if (existing != null) return existing.GetComponent<LampView>();
            var go = new GameObject(RootName);
            go.transform.SetParent(root, false);
            return go.AddComponent<LampView>();
        }

        private void Awake()
        {
            // TryGetComponent, not GetComponent: this object is a CONTROLLER that stands next to the lamp
            // layer, and the layer may not exist yet (or at all). Null is a legal state here.
            if (!TryGetComponent(out _sr)) _sr = null;
            // A scene saved by a version without [SerializeField] arrives here with a null binding and a
            // perfectly good layer beside it (BUG-169). Find it rather than warn about it.
            if (_sr == null) _sr = FindFixture();
            if (_sr != null && _halo == null) BindHalo(_sr);     // the halo came back too, or there is none
        }

        /// <summary>
        /// The fixture layer, wherever the desk was built. BUG-169: a controller must be able to find the
        /// thing it controls when it is loaded from a scene file, because a scene file only carries what is
        /// serialized -- and a missing renderer is not a reason to stop switching the light.
        /// </summary>
        private SpriteRenderer FindFixture()
        {
            Transform t = null;
            if (transform.parent != null) t = transform.parent.Find(FixtureLayerName);
            if (t == null && transform.root != null) t = transform.root.Find(FixtureLayerName);
            if (t == null) return null;
            return t.GetComponent<SpriteRenderer>();
        }

        /// <summary>The lamp layer's renderer, handed in by DeskSceneBuilder once the layer exists.</summary>
        public void Bind(SpriteRenderer renderer)
        {
            _sr = renderer;
            if (_sr != null) _sr.color = level > 0.5f ? _on : _off;
        }

        public bool HasRenderer { get { return _sr != null || FindFixture() != null; } }

        /// <summary>Called every frame by DeskLightDriver. Cheap: only touches the renderer on a change.</summary>
        public void SetOn(bool on)
        {
            float target = on ? 1f : 0f;
            if (Mathf.Abs(level - target) < 0.001f) return;
            level = Mathf.MoveTowards(level, target, Time.unscaledDeltaTime * 6f);
            if (_sr != null)
            {
                // an OFF object is drawn one step down its own ramp, never made translucent: alpha stays 255
                _sr.color = level > 0.5f ? _on : _off;
                // ---- AND THE SHADE ITSELF REACTS (v130.5, BUG-040).
                // The player: "make everything that produces light actually make it visible that it produce
                // light". A tint on the whole 56x132 fixture is not visible -- it is mostly POLE, and a pole
                // does not light up. So the fixture shrinks toward its own base as it goes out: 3% is small
                // enough to stay on the pixel grid and big enough that the lamp visibly SETTLES when it is
                // switched. The shade's size is the honest tell, because the shade is what changes temperature.
                float k = 1f - 0.032f * (1f - level);
                _sr.transform.localScale = new Vector3(k, k, 1f);
                PaintHalo();          // the shade's own halo follows the switch, in the same frame
            }
            if (_sr == null)
            {
                // last chance, on the frame the player actually switches it (BUG-169)
                _sr = FindFixture();
                if (_sr != null) { _sr.color = level > 0.5f ? _on : _off; BindHalo(_sr); PaintHalo(); }
            }
            if (_sr == null && !_warned)
            {
                _warned = true;
                // The old text said "Run HR//0D > Build Desk Scene", which was wrong: the scene is not the
                // thing that was missing. Say what is actually absent, and what would put it there.
                Debug.LogWarning("[HR//0D] the lamp is switching but the desk has no '" + FixtureLayerName +
                                 "' layer, so there is no fixture to change. The light still works. " +
                                 "desk_layout.json should list a 'lamp' layer -- re-run HR//0D > Build Desk " +
                                 "Scene only if that layer is missing from the layout.");
            }
        }

        /// <summary>
        /// THE SHADE ITSELF GLOWS (v130.6). The player, on this round's report: "The lamp itself should light
        /// up, the mug, the forms, the keyboard, the wood does not change."
        ///
        /// He is describing the fixture correctly: an object that is on had only ever lost or regained a ramp
        /// step of its own tint, and a 56x132 sprite that steps one shade brighter is not a lamp that is on --
        /// it is a lamp that is a slightly different brown. What a lamp does is THROW LIGHT: the shade's mouth
        /// is the brightest thing in its own picture, and the air under it is warm.
        ///
        /// So the visible state of the fixture is its own halo, drawn behind it, built from the palette's warm
        /// ramp on the same 4x4 dither the room's light uses. It is an OBJECT the player can switch and see
        /// switch, which is what "the lamp itself should light up" asks for.
        /// </summary>
        public bool HaloVisible { get { return level > 0.5f; } }

        /// <summary>
        /// The halo, in canvas px. THIS IS A THIN THING (v130.7).
        ///
        /// v130.6 shipped it at 96x120 with four filled warm bands, and the player's report was exact:
        /// "it covers everything around it since its too strong, instead it should be very thin". A filled
        /// ellipse of amber_4 is not a glow on a 480 px canvas -- it is a second lamp painted over the desk.
        /// The shape is now a soft SHELL: the hot step exists only at the mouth, every band out is one ramp
        /// step darker, the outermost band is 25 % coverage through the 4x4 dither, and the whole thing is
        /// 64x88 so it sits inside the fixture's own light.
        /// </summary>
        public const int HaloW = 56, HaloH = 64;
        /// <summary>Where the halo sits relative to the fixture's centre, in sprite px. The shade's mouth is
        /// 26 px below the sprite's top edge, so it is +0.18 * 132 = +24 px up from centre (y is up).</summary>
        public const float MouthOffsetY = 24f;
        /// <summary>The colour steps the halo uses, brightest at the mouth. Ramp keys, never literals.</summary>
        /// amber_4 is the hottest step (luma 0.555): the halo sits on wall_1 (0.102), and 0.26 of a gap reads
        /// as a smudge -- a glow the player asked for is 0.45 over the wall, measured, not eyeballed.
        public static readonly string[] HaloRamp = { "amber_4", "amber_3", "amber_2" };
        /// <summary>The outermost band's allowed coverage out of 16 (the 4x4 dither). A glow has an edge,
        /// not a boundary -- above ~6/16 the rim is a shape.</summary>
        public const int HaloRimCoverage = 3;

        /// <summary>Same trap as `_sr` (BUG-169): runtime-created, not serialized, null after a scene load.
        /// Found by name before it is created, so healing an old scene does not paint a SECOND halo.</summary>
        [SerializeField] private SpriteRenderer _halo;
        public const string HaloName = "LampHalo";

        /// <summary>
        /// Creates (once) the halo sprite behind the fixture and sizes it. Called by the desk builder with the
        /// fixture's own renderer, because this view never invents a component it was not handed.
        /// </summary>
        public void BindHalo(SpriteRenderer fixture)
        {
            if (fixture == null) return;
            // an older scene already carries the halo child but not the field (BUG-169): adopt it
            if (_halo == null) _halo = fixture.transform.Find(HaloName)?.GetComponent<SpriteRenderer>();
            if (_halo == null)
            {
                var go = new GameObject(HaloName);
                go.transform.SetParent(fixture.transform, false);
                _halo = go.AddComponent<SpriteRenderer>();
                _halo.sprite = HaloSprite();
                _halo.sortingOrder = fixture.sortingOrder - 1;     // behind the shade, in front of the wall
                // THE MOUTH, NOT THE MIDDLE (v130.8). The fixture sprite is 56x132 and the shade is its top
                // third; a child at (0,0) centred the halo on the pole and left it hanging on the wall below.
                // The mouth is 26 px below the sprite's top, i.e. +0.18 of its height above centre, and the
                // light spreads DOWN from there: the sprite's own pivot does the anchoring, this offsets it.
                _halo.transform.localPosition = new Vector3(0f, MouthOffsetY, 0f);
            }
            PaintHalo();
        }

        /// <summary>
        /// Repaints the halo for the current level. Cheap; called on a state change, not per frame.
        ///
        /// BUG-052 (v130.8). The player: "the light still covers its background instead of being a light,
        /// and pressing it only lights a very small amount in the centre of the lamp." Both halves were here:
        ///
        ///   1. `_halo.color` was WHITE and the sprite was multiplied by it, so the palette's warm steps in the
        ///      texture were washed out to a pale smudge -- a stain on the wall, not light. The colour now comes
        ///      from the ramp and the tint stays white only so nothing double-applies it.
        ///   2. the halo was scaled 0.90 -> 1.00 with `level`, and `level` is moved 6 units/second... which is
        ///      a 0.1 s window. A one-frame gradient on a 30 cm shape reads as "nothing happens, except a tiny
        ///      brightening in the middle". The scale is now constant and the SWITCH is a switch: on = full
        ///      halo, off = none, decided by the same `HaloVisible` the tests read.
        ///
        /// It also no longer sits under the whole fixture: the halo is parented to the fixture, which is
        /// 56x132 and mostly POLE, so a 64x88 ellipse centred on the fixture's middle put half its area below
        /// the shade, on the wall the player is looking at. It is now anchored to the SHADE'S MOUTH (see
        /// BindHalo) -- light leaves the shade, not the stand.
        /// </summary>
        public void PaintHalo()
        {
            if (_halo == null) return;
            Color32 warm;
            if (!PaletteLadder.ByKey.TryGetValue(HaloRamp[0], out warm)) warm = new Color32(232, 178, 96, 255);
            _halo.color = new Color32(255, 255, 255, 255);   // no tint: the steps live in the texture
            _halo.enabled = HaloVisible;
            _halo.transform.localScale = Vector3.one;
        }

        /// <summary>The halo's pixels: an ellipse of dithered warm steps, brightest at the shade's mouth.</summary>
        private static Sprite HaloSprite()
        {
            int w = HaloW, h = HaloH;
            var px = new Color32[w * h];
            Color32 c3 = Palette(HaloRamp[0]), c2 = Palette(HaloRamp[1]), c1 = Palette(HaloRamp[2]);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // the mouth is at the top third: the light leaves the shade downward
                    float dx = (x - w * 0.5f) / (w * 0.5f);
                    float dy = (y - h * 0.34f) / (h * 0.52f);
                    float d = dx * dx + dy * dy;
                    if (d >= 1f) continue;
                    float k = 1f - d;                  // 1 at the mouth, 0 at the rim
                    int threshold = MenuLayout.Bayer4[(x & 3) + 4 * (y & 3)];
                    // A SHELL, NOT A DISC (v130.7). Coverage falls with distance and the STEP falls with it:
                    // the hottest colour reaches 3/16 of the band, the next 8/16, the last exactly
                    // HaloRimCoverage/16. Nothing here is solid, so the mug and the forms stay readable
                    // underneath it -- which is the difference between light and paint.
                    Color32 c;
                    float coverage;
                    // v130.8: the bands are THINNER again, and the ellipse is shorter than it was. The
                    // player has now said "too strong" twice; the honest reading is that any band wide enough
                    // to read as a filled shape is too strong. 2/16 at the mouth is already the brightest step
                    // the palette has; what makes it read is that the WALL around it is 0.10 luma.
                    if (k > 0.86f) { c = c3; coverage = 2f; }
                    else if (k > 0.55f) { c = c2; coverage = 6f; }
                    else if (k > 0.28f) { c = c1; coverage = HaloRimCoverage; }
                    else continue;
                    if (coverage <= threshold) continue;
                    px[y * w + x] = c;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.name = "LampHalo";
            tex.SetPixels32(px);
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Color32 Palette(string key)
        {
            Color32 c;
            return PaletteLadder.ByKey.TryGetValue(key, out c) ? c : new Color32(110, 91, 59, 255);
        }

        /// <summary>The rig this lamp's state belongs to. The rest of the room's sources come from LightRig.</summary>
        public LightRig Rig(bool tubeOn, float roomLevel)
        {
            return LightRig.ForDesk(tubeOn, IsOn, roomLevel);
        }
    }
}
