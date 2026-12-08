
#pragma warning restore 649// HR//0D -- MonitorScreenView: the MonoBehaviour that puts MonitorScreen's text INTO the CRT.
// Assembly: HRZeroDay.Game  (UnityEngine)
// Owner: Agent (written) / Dev A (owns it afterwards). Started 2026-11-26.
//
// THE THREE-PART SPLIT (keep it -- it is why the screen is testable)
//   MonitorScreen        pure C#: what text, measured, clipped. No Unity. Tested headlessly.
//   MonitorScreenRaster  pure C#: text -> Color32[]. No Unity runtime. Tested headlessly.
//   MonitorScreenView    THIS: owns the Texture2D/SpriteRenderer, listens to the shift, repaints.
//
// REPAINT POLICY
//   Only when the CONTENT changes. The desk re-renders on applicant change and on trust change;
//   nothing repaints per frame, because a per-frame SetPixels on a phone at 480x270 is pure waste.

using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Game.Desk;   // v130.51: InboxGlass paints the mail onto this tube
using UnityEngine;

namespace HRZeroDay.Game
{
    /// <summary>Loads the generated atlas + metrics from Resources/fonts and answers InkAt().</summary>
    public sealed class FontAtlasGlyphSource : IGlyphSource
    {
        private readonly Dictionary<char, Vector2> _rects = new Dictionary<char, Vector2>();
        private readonly Color32[] _atlas;
        private readonly int _atlasW;
        private readonly Dictionary<string, Color32> _palette;
        private readonly Dictionary<char, byte[,]> _rows = new Dictionary<char, byte[,]>();
        private readonly int _cellW, _cellH;

        public int CellW { get; private set; }
        public int CellH { get; private set; }

        /// <summary>The pen's step: the glyph plus the font's own letter gap (v130.33, BUG-135).</summary>
        public int Pitch { get { return CellW + MonitorScreen.LetterGap; } }

        public FontAtlasGlyphSource(FontMetrics metrics, Color32[] atlasPixels, int atlasW,
                                    Dictionary<string, Color32> palette)
            : this(metrics, atlasPixels, atlasW, palette, RowsFromMetrics(metrics))
        {
        }

        public FontAtlasGlyphSource(FontMetrics metrics, Color32[] atlasPixels, int atlasW,
                                    Dictionary<string, Color32> palette, byte[][,] rows)
        {
            CellW = metrics.cellW;
            CellH = metrics.cellH;
            _cellW = metrics.cellW;
            _cellH = metrics.cellH;
            _atlas = atlasPixels;
            _atlasW = atlasW;
            if (rows != null)
            {
                for (int i = 0; i < metrics.glyphs.Count && i < rows.Length; i++)
                {
                    var g = metrics.glyphs[i];
                    if (string.IsNullOrEmpty(g.ch) || rows[i] == null) continue;
                    // FIRST glyph wins, same rule as _rects: the text metrics and the art must not disagree.
                    if (!_rows.ContainsKey(g.ch[0])) _rows[g.ch[0]] = rows[i];
                }
            }
            _palette = palette ?? new Dictionary<string, Color32>();
            for (int i = 0; i < metrics.glyphs.Count; i++)
            {
                var g = metrics.glyphs[i];
                // the atlas json stores the glyph as a string; the lookup key is its single char
                if (string.IsNullOrEmpty(g.ch)) continue;
                char key = g.ch[0];
                if (!_rects.ContainsKey(key)) _rects[key] = new Vector2(g.x, g.y);
            }
        }

        /// <summary>Builds the ink table from the json's `rows` -- no texture required.</summary>
        public static byte[][,] RowsFromMetrics(FontMetrics metrics)
        {
            if (metrics == null || metrics.glyphs == null) return new byte[0][,];
            var all = new byte[metrics.glyphs.Count][,];
            for (int i = 0; i < metrics.glyphs.Count; i++)
            {
                var g = metrics.glyphs[i];
                if (g.rows == null || g.rows.Count == 0) continue;
                int h = g.rows.Count;
                int w = 0;
                for (int r = 0; r < h; r++) if (g.rows[r] != null && g.rows[r].Length > w) w = g.rows[r].Length;
                if (w == 0) continue;
                var cell = new byte[w, h];
                for (int r = 0; r < h; r++)
                {
                    var line = g.rows[r];
                    if (line == null) continue;
                    for (int c = 0; c < line.Length && c < w; c++)
                        cell[c, r] = (byte)(line[c] == '#' || line[c] == 'X' || line[c] == '1' ? 1 : 0);
                }
                all[i] = cell;
            }
            return all;
        }

        public bool InkAt(char ch, int gx, int gy)
        {
            // data path first: it always exists, and it cannot be unreadable
            byte[,] cell;
            if (Lookup(_rows, ch, out cell))
            {
                if (gx < 0 || gy < 0) return false;
                if (gx >= cell.GetLength(0) || gy >= cell.GetLength(1)) return false;
                return cell[gx, gy] != 0;
            }

            Vector2 origin;
            if (_atlas == null) return false;
            if (!_rects.TryGetValue(ch, out origin))
            {
                if (!_rects.TryGetValue(char.ToUpperInvariant(ch), out origin)) return false;
            }
            int ax = (int)origin.x + gx;
            int ay = (int)origin.y + gy;
            if (ax < 0 || ay < 0 || ax >= _atlasW || ay * _atlasW + ax >= _atlas.Length) return false;
            return _atlas[ay * _atlasW + ax].a != 0;
        }

        private static bool Lookup<T>(Dictionary<char, T> table, char ch, out T value)
        {
            if (table.TryGetValue(ch, out value)) return true;
            return table.TryGetValue(char.ToUpperInvariant(ch), out value);
        }

        public Color32 Colour(string key)
        {
            Color32 c;
            if (key != null && _palette.TryGetValue(key, out c)) return c;
            Color32 fallback;
            if (_palette.TryGetValue("text", out fallback)) return fallback;
            return new Color32(0xe6, 0xf1, 0xff, 0xff);
        }
    }

    /// <summary>Mirrors art/kit/fonts/monitor_font_5x7.json (JsonUtility-friendly: public fields).</summary>
    [Serializable]
    public class FontMetrics
    {
        [Serializable]
        public class Glyph
        {
            public string ch;
            public int x;
            public int y;
            // The glyph's ink, one string per pixel row ('#' or '.'). This is the SAME ink the atlas PNG
            // holds -- the json is not a substitute for the art, it is a second copy of it, which is why
            // the CRT can draw with no readable texture at all.
            public List<string> rows = new List<string>();
        }

        public int cellW = 5, cellH = 7, pad = 2, cols = 16;
        public int atlasW, atlasH;
        public string ink = "text";
        public List<Glyph> glyphs = new List<Glyph>();
    }

    [RequireComponent(typeof(SpriteRenderer))]
    /// <summary>
    /// A small pixel-exact text panel: one texture, one sprite, painted from the same 5x7 atlas the CRT
    /// and the letter use. This replaces the evidence callout's TextMesh pair, whose engine font was too
    /// small to read and whose "panel" was the cream tooltip 9-slice stretched over the applicant's face.
    ///
    /// The painter is public and pure enough to be called from a test: give it lines, colours and a size,
    /// it returns pixels with the panel's own background, border and padding already in.
    /// </summary>
    public sealed class TextPanel
    {
        public static Color32 Ink(Dictionary<string, Color32> palette, string key, Color32 fallback)
        {
            Color32 value;
            return palette != null && palette.TryGetValue(key, out value) ? value : fallback;
        }

        // WHERE THE PEN STARTS, and how far it advances. These are the numbers that decide whether a page of
        // text prints inside its own paper, so they are named once and used by the painter AND by any layout
        // that has to reserve rows. v130.27, BUG-109.
        public const int TextLeft = 8;                                                    // px from the edge
        public const int TextTop = 6;                                                     // px to the first line
        public const int LineAdvance = MonitorScreen.GlyphH + MonitorScreen.LineGap;      // 10 px at 1x

        /// <summary>
        /// How many full lines of `scale` fit in a `h`-tall panel: the ones whose glyph ENDS above the border
        /// at h - 1. A layout that claims more rows than this is claiming rows the painter will drop.
        /// </summary>
        public static int RowsThatFit(int h, int scale)
        {
            if (scale < 1) scale = 1;
            int pitch = LineAdvance * scale;
            int first = TextTop * scale;
            int glyph = MonitorScreen.GlyphH * scale;
            if (h - 1 - first - glyph < 0) return 0;
            return (h - 1 - first - glyph) / pitch + 1;
        }

        /// <summary>
        /// How many characters of `scale` fit across a `w`-wide panel, before the border at w - 1.
        /// </summary>
        public static int ColumnsThatFit(int w, int scale)
        {
            if (scale < 1) scale = 1;
            int cell = (MonitorScreen.GlyphW + MonitorScreen.LetterGap) * scale;
            int glyph = MonitorScreen.GlyphW * scale;
            if (w - 1 - TextLeft - glyph < 0) return 0;
            return (w - 1 - TextLeft - glyph) / cell + 1;
        }

        /// <summary>
        /// Paints `lines` into a w x h buffer, top row first. Row 0 of the buffer is the TOP of the panel
        /// in PNG order -- the caller flips once if its texture wants bottom-up.
        /// </summary>
        public static Color32[] Paint(int w, int h, IList<string> lines, IList<string> colours,
                                      IGlyphSource glyphs, Color32 fill, Color32 border)
        {
            return Paint(w, h, lines, colours, glyphs, fill, border, 1);
        }

        /// <summary>
        /// The same painter at `scale`. v130.27, BUG-109: the letter painted 5x7 glyphs 1:1 onto a 456x246
        /// texture that is then drawn at 1:1 on a 480x270 page, so a page of prose came out as an unreadable
        /// wash of tiny ink -- the player's "fills the screen with white with no way out". The CRT escapes
        /// it because it rasterises at 1x into a 175x116 glass and the SPRITE is scaled up by the camera;
        /// the letter's page is full-screen, so its glyphs must be drawn at the size they are read at.
        /// </summary>
        public static Color32[] Paint(int w, int h, IList<string> lines, IList<string> colours,
                                      IGlyphSource glyphs, Color32 fill, Color32 border, int scale)
        {
            int drawn;
            return Paint(w, h, lines, colours, glyphs, fill, border, scale, out drawn);
        }

        /// <summary>
        /// The painter, and the NUMBER OF GLYPHS IT ACTUALLY INKED (v130.28, BUG-111).
        ///
        /// The player sent a screenshot of the letter page: #f2e8d5 from edge to edge, not one glyph on it,
        /// while every gate was green. Green because the gates asked "does the painter fit the rows" and
        /// "does the page print a way out" -- questions about STRINGS and CONSTANTS -- and never "did a single
        /// pixel come out". A blank page passed all of them.
        ///
        /// So the painter now reports what it drew, and the letter's own loader refuses a page that paints
        /// zero glyphs instead of showing an empty sheet. A view that cannot say whether it drew anything is
        /// a view that fails silently, and silent failure is what a player reads as a crash.
        /// </summary>
        public static Color32[] Paint(int w, int h, IList<string> lines, IList<string> colours,
                                      IGlyphSource glyphs, Color32 fill, Color32 border, int scale,
                                      out int glyphsInked)
        {
            glyphsInked = 0;
            if (glyphs == null) return null;
            var buf = new Color32[w * h];
            for (int i = 0; i < buf.Length; i++) buf[i] = fill;
            for (int x = 0; x < w; x++)
            {
                buf[x] = border;
                buf[(h - 1) * w + x] = border;
            }
            for (int y = 0; y < h; y++)
            {
                buf[y * w] = border;
                buf[y * w + w - 1] = border;
            }

            if (scale < 1) scale = 1;
            int step = LineAdvance * scale;
            int top0 = TextTop * scale;
            int left = TextLeft;
            for (int li = 0; li < lines.Count; li++)
            {
                var text = lines[li];
                if (string.IsNullOrEmpty(text)) continue;
                int top = top0 + li * step;
                for (int ci = 0; ci < text.Length; ci++)
                {
                    int gx = left + ci * (MonitorScreen.GlyphW + MonitorScreen.LetterGap) * scale;
                    if (gx + MonitorScreen.GlyphW * scale > w - 2) break;
                    bool anyInk = false;
                    for (int gy = 0; gy < MonitorScreen.GlyphH; gy++)
                    {
                        // THE BUG THIS LINE USED TO BE (2026-11-27): the row loop skipped any row whose
                        // LEFT-MOST pixel was empty, as a cheap early-out. At 5x7 that is most rows of
                        // most letters, so painted text came out half-erased -- the player's
                        // "~HHUIU I~ THE DEbK" and "I PHIE WHLK". The CRT never had it because it goes
                        // through MonitorScreenRaster, which has no such shortcut; that is the entire
                        // difference between the text that read correctly and the text that did not.
                        for (int px = 0; px < MonitorScreen.GlyphW; px++)
                        {
                            if (!glyphs.InkAt(text[ci], px, gy)) continue;
                            anyInk = true;
                            Color32 ink = glyphs.Colour(colours[li]);
                            // one atlas pixel becomes a scale x scale block: nearest neighbour, never a
                            // resample, so the glyph keeps the exact shape the atlas drew
                            for (int sy = 0; sy < scale; sy++)
                            {
                                int y = top + gy * scale + sy;
                                if (y < 1 || y >= h - 1) continue;
                                for (int sx = 0; sx < scale; sx++)
                                {
                                    int x = gx + px * scale + sx;
                                    if (x < 1 || x >= w - 1) continue;
                                    buf[y * w + x] = ink;
                                }
                            }
                        }
                    }
                    if (anyInk) glyphsInked++;
                }
            }
            return buf;
        }
    }

    public sealed class MonitorScreenView : MonoBehaviour
    {
        public const string RootName = "MonitorScreen";
        private const string AtlasResource = "fonts/monitor_font_5x7";

        [Serializable]
        public class PaletteEntry { public string key; public Color32 value; }

        // assigned by DeskSceneBuilder (or in the inspector)
        public ShiftController shift;

        /// <summary>True once the glass has a run to print (v130.45). The dump asks this because a glass that is
        /// drawn, lit and bound to nothing prints nothing -- on screen that is indistinguishable from a dark
        /// monitor, and the two need different fixes.</summary>
        public bool HasShift { get { return shift != null; } }
        // ---- `monitorLayer` USED TO BE HERE (deleted v130.30, BUG-117).
        //
        // `Initialise(controller, monitor, background)` stored its `monitor` argument in a public field and no
        // line in the project ever read it again. The safety it looks like it provides -- "keep a handle on the
        // layer so the screen cannot outlive its bezel" -- was never implemented; the one thing that actually
        // positions the glass is `_sr.sortingOrder = monitorLayerData.sortingOrder + 1` from the shipped layout
        // JSON, a few lines below. A field that is assigned once and read never is not a spare part, it is a
        // promise the code does not keep, and it is the same shape as BUG-111 (a flag with no painter) one file
        // over. If a future change needs the layer, it can take the argument it already receives.

        private Texture2D _tex;
        // BUG-169, the same shape as the lamp's `_sr`: this is handed the glass renderer by DeskSceneBuilder's
        // Initialise, and a plain private field is NOT written into the saved scene. Build Desk Scene made the
        // glass, bound it, saved the scene with a null in it, and Play never called Initialise again -- so the
        // tube had no texture and the monitor read as OFF. Serialize the binding, and rebuild on load if absent.
        [SerializeField] private SpriteRenderer _sr;
        private IGlyphSource _glyphs;
        private MonitorScreen.GlassRect _glass;
        /// <summary>
        /// BUG-170: `_bg` was a plain field as well, so a scene loaded from disk got alpha 0 -- a TRANSPARENT
        /// tube, which shows the bezel and reads as a blank white/empty screen. Serialized now, and
        /// `EnsureGlass` refuses a background with no alpha.
        /// </summary>
        [SerializeField] private Color32 _bg = new Color32(0x0b, 0x0e, 0x13, 0xff);
        private string _lastSignature;

        // ---- THE GLASS HAS TWO THINGS TO SAY (v130.51, docs/95 row A07).
        //
        // The player's own words: "when inbox is clicked, maybe we should make the monitor switch between inbox
        // and applicant details." So the tube is a SWITCH, not a second window: `Mail` is the day's inbox while
        // the player is reading it, and null the rest of the time, when the tube shows the applicant's card
        // exactly as it always has. One screen, two cards, and the desk never has two things painted at once --
        // which is also the answer to his second report, that the page overlapped itself.
        //
        // It is a field and not a second component because the texture, the glyphs, the glass rect and the light
        // are all already this object's. A second view would be a second tube drawn where the first one is.
        public HRZeroDay.Core.Rules.InboxDay Mail { get; private set; }

        /// <summary>Show the day's mail on the tube, or (null) go back to the applicant's card.</summary>
        public void ShowMail(HRZeroDay.Core.Rules.InboxDay day)
        {
            EnsureGlass();                       // a scene loaded from disk arrives without its tube (BUG-169)
            Mail = day;
            _lastSignature = null;               // whatever is on the glass is not this
            Repaint(force: true);
        }

        /// <summary>True when the glass is showing mail rather than a person.</summary>
        public bool ShowingMail { get { return Mail != null; } }

        /// <summary>
        /// THE TUBE'S POWER (v130.6, BUG-043). The player, twice: "the monitor is the same when F is clicked",
        /// and the menu's monitor "still does not change or turn on". Both were true, and both had the same
        /// shape: the switch existed, the flag flipped, and NOTHING THAT DRAWS ANYTHING was told.
        ///
        /// This view IS the drawing. It owns the glass texture -- the card with the day, the applicant and the
        /// trust bar. It has no Update(), so nothing ever asks it to refresh, and it was never handed the run
        /// either: `DeskSceneBuilder.Build` is called with `shift = null` from `DeskRuntimeScene`, so `Refresh`
        /// returned on its first line every time. The glass was painted once at build and then never again.
        ///
        /// `Lit` is the state the switch changes. OFF is not "a dark card": it is the dead tube -- no card, no
        /// text, just the bezel's cold reflection -- because that is what a switched-off CRT looks like and
        /// because the player has to be able to SEE the switch work.
        /// </summary>
        public bool Lit
        {
            get { return _lit; }
            set
            {
                if (_lit == value) return;
                _lit = value;
                _lastSignature = null;      // the content is now different by definition
                Repaint(force: true);
            }
        }
        private bool _lit = true;
        private bool _rebuilt;

        /// <summary>
        /// THE GLASS AND THE SESSION MEET HERE (v130.6). The desk scene is built before `DeskSession` exists,
        /// so the monitor cannot be given a run at build time; this is how it gets one afterwards, and how it
        /// is told to repaint when the applicant or the day changes.
        /// </summary>
        public void Bind(ShiftController controller)
        {
            shift = controller;
            EnsureGlass();           // a scene loaded from disk arrives without its tube (BUG-169)
            _lastSignature = null;
            Repaint(force: true);
        }

        /// <summary>
        /// A SCENE LOADED FROM DISK HAS NEITHER THE GLASS NOR ITS GLYPHS (BUG-169, finished in BUG-170).
        ///
        /// The first version of this method rebuilt `_tex` and the sprite and then called `Repaint`, which
        /// begins `if (_glyphs == null || _tex == null) return;` -- and `_glyphs` was still null, because only
        /// Initialise ever built it. So the heal produced a tube with a texture nobody had ever written to:
        /// Unity hands back a WHITE texture, and the player's report was exactly that, "monitor is now white
        /// screen". The gate could not see it: `_glyphs` is an interface, not a SpriteRenderer, so the
        /// scene-binding gate had no opinion about it.
        ///
        /// So the order is now the honest one: build everything the tube needs, and only then paint.
        /// </summary>
        private void EnsureGlass()
        {
            if (_rebuilt) return;
            _rebuilt = true;
            BindSprite();           // the sprite, whatever the saved scene did or did not carry
            BuildGlyphs();
            if (_glyphs == null || _tex == null) return;          // Initialise will have said why
            Repaint(force: true);
        }

        /// <summary>Fallback glass size when the layout names no screen rect. The atlas is 110x34 and the
        /// glass is derived from it by MonitorScreen, so this is the same call Initialise makes.</summary>
        private const int AtlasSpriteW = 110, AtlasSpriteH = 34;

        /// <summary>The glass sprite and its texture, from the shipped layout. Idempotent.
        /// Named BindSprite, NOT Bind: this class already has a public Bind(ShiftController), and two things
        /// called Bind in one file is the kind of ambiguity this project keeps paying for.</summary>
        private void BindSprite()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) return;
            if (_bg.a == 0) _bg = new Color32(0x0b, 0x0e, 0x13, 0xff);   // a transparent tube is a blank tube
            if (_tex != null && _sr.sprite != null) return;             // made this session: nothing to do
            var layout = DeskLayout.Load();
            var monitorLayerData = layout.Layer("monitor");
            var spec = monitorLayerData.screen;
            _glass = spec != null
                ? new MonitorScreen.GlassRect { x = spec.x, y = spec.y, w = spec.w, h = spec.h }
                : MonitorScreen.GlassForSprite(AtlasSpriteW, AtlasSpriteH);
            _tex = new Texture2D(_glass.w, _glass.h, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Point;
            _tex.name = "CRT_glass";
            // A NEW TEXTURE IS WHITE UNTIL SOMEONE WRITES IT (BUG-170). Fill it with the tube's own dead tone
            // first, so no frame can ever show a blank sheet even if a repaint is refused for any reason.
            var clear = new Color32[_glass.w * _glass.h];
            for (int i = 0; i < clear.Length; i++) clear[i] = _bg;
            _tex.SetPixels32(clear);
            _tex.Apply(false);
            _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, _glass.w, _glass.h),
                                       new Vector2(0.5f, 0.5f), layout.canvas.pixelsPerUnit);
            _sr.sortingOrder = monitorLayerData.sortingOrder + 1;
            PositionGlass(layout, monitorLayerData);
            _sr.enabled = true;
        }

        /// <summary>The one glyph source, built the one way (see Load). Separate from the glass so a tube that
        /// heals itself cannot end up with half of what it needs.</summary>
        private void BuildGlyphs()
        {
            if (_glyphs != null) return;
            _glyphs = Load("fonts/monitor_font_5x7", Palette.FromResources());
        }

        /// <summary>
        /// The SpriteRenderer's sprite uses a centre pivot, while desk_layout.json measures the glass from
        /// the monitor art's bottom-left. Keep the generated glass aligned to that authored rect; leaving
        /// this child at local zero shifts it left/down and covers the lower bezel lip.
        /// </summary>
        private void PositionGlass(DeskLayout layout, DeskLayer monitorLayerData)
        {
            if (transform.parent == null || layout == null || monitorLayerData == null || layout.canvas == null)
                return;
            var art = SpriteManifest.Load().Find(monitorLayerData.sprite);
            transform.localPosition = GlassLocalOffset(art.width, art.height,
                _glass.x, _glass.y, _glass.w, _glass.h, layout.canvas.pixelsPerUnit);
        }

        /// <summary>Centre-pivot sprite offset for a glass rect measured from art bottom-left, in y-up units.</summary>
        public static Vector3 GlassLocalOffset(int artW, int artH, int x, int y, int w, int h, int ppu)
        {
            if (ppu <= 0) throw new ArgumentOutOfRangeException("ppu", "pixels-per-unit must be positive");
            return new Vector3((x + w * 0.5f - artW * 0.5f) / ppu,
                               (y + h * 0.5f - artH * 0.5f) / ppu, 0f);
        }

        /// <summary>Wired once, after the desk is built. Returns false (and logs) if art is missing.</summary>
        public bool Initialise(ShiftController controller, GameObject monitor, Color32 background)
        {
            shift = controller;
            _rebuilt = true;         // the glass is being built HERE, with the sprite it needs
            // `monitor` is kept as an ARGUMENT, not a field: nothing here reads it, and the audit that deleted
            // the field (v130.30, BUG-117) would otherwise fire again the moment it came back.
            _ = monitor;
            _bg = background;

            // Two assets, two extensions: Resources.Load<Texture2D>("fonts/x") resolves fonts/x.png and
            // Resources.Load<TextAsset>("fonts/x") resolves fonts/x.json. They are not interchangeable,
            // and before the atlas PNG was published this failed and left the CRT blank on screen.
            var tex = Resources.Load<Texture2D>(AtlasResource);
            var metricsAsset = Resources.Load<TextAsset>(AtlasResource);
            if (tex == null)
            {
                Debug.LogError("MonitorScreenView: Resources/" + AtlasResource + ".png missing. " +
                               "Run HR//0D > Publish Art To Resources.");
                return false;
            }
            if (metricsAsset == null)
            {
                Debug.LogError("MonitorScreenView: Resources/" + AtlasResource + ".json missing. " +
                               "Run HR//0D > Publish Art To Resources.");
                return false;
            }

            var metrics = JsonUtility.FromJson<FontMetrics>(metricsAsset.text);
            var palette = Palette.FromResources();
            // READ/COPY PROBLEM (2026-11-25): tex.GetPixels32() throws "texture data is either not
            // readable, corrupted or does not exist" unless the texture is imported with Read/Write
            // Enabled, and that flag lives ONLY in a .meta file. A fresh clone has no .meta (Unity
            // generates them on import), so the import default applies and the game died on the first
            // Play. Two fixes, both kept:
            //   1. the glyph metrics in the json carry the same ink, so the atlas PNG is optional;
            //   2. if the texture IS readable, it is used and wins, so art and data cannot disagree.
            byte[][,] rows = FontAtlasGlyphSource.RowsFromMetrics(metrics);
            Color32[] atlasPixels = null;
            if (tex.isReadable)
            {
                try { atlasPixels = tex.GetPixels32(); }
                catch (Exception) { atlasPixels = null; }
            }
            if (atlasPixels == null)
            {
                Debug.Log("[HR//0D] font atlas is not readable (no .meta); drawing glyphs from the json " +
                          "rows instead. Visual result is identical.");
            }
            _glyphs = new FontAtlasGlyphSource(metrics, atlasPixels, tex.width, palette, rows);

            // the glass is derived from the sprite the desk actually placed, never hard-coded
            var layout = DeskLayout.Load();
            var monitorLayerData = layout.Layer("monitor");
            var spec = monitorLayerData.screen;
            _glass = spec != null
                ? new MonitorScreen.GlassRect { x = spec.x, y = spec.y, w = spec.w, h = spec.h }
                : MonitorScreen.GlassForSprite((int)tex.width, (int)tex.height);

            _tex = new Texture2D(_glass.w, _glass.h, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Point;
            _tex.name = "CRT_glass";

            _sr = GetComponent<SpriteRenderer>();
            _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, _glass.w, _glass.h),
                                       new Vector2(0.5f, 0.5f), layout.canvas.pixelsPerUnit);
            _sr.sortingOrder = monitorLayerData.sortingOrder + 1;   // directly above the bezel
            PositionGlass(layout, monitorLayerData);

            Repaint(force: true);
            return true;
        }

        /// <summary>
        /// A tube with nothing on it: the darkest step of the glass, one faint scanline sweep, and no type at
        /// all. Deliberately not `void`-flat -- a black rectangle reads as a hole in the desk, not a screen.
        /// </summary>
        private void DeadTube()
        {
            var buf = new Color32[_glass.w * _glass.h];
            Color32 dead = new Color32(0x06, 0x07, 0x0a, 0xff);
            Color32 cold = new Color32(0x14, 0x1a, 0x22, 0xff);
            for (int i = 0; i < buf.Length; i++) buf[i] = dead;
            // the cold reflection of the room on the glass: two soft bands, the same trick the bezel uses
            for (int y = _glass.h / 6; y < _glass.h / 6 + 3 && y < _glass.h; y++)
                for (int x = 0; x < _glass.w; x++) buf[y * _glass.w + x] = cold;
            for (int y = 0; y < 3 && y < _glass.h; y++)
                for (int x = 0; x < _glass.w; x++) buf[y * _glass.w + x] = cold;
            MonitorScreenRaster.FlipToTextureOrder(buf, _glass.w, _glass.h);
            _tex.SetPixels32(buf);
            _tex.Apply(false);
            _lastSignature = _lit ? "-" : "off";
        }

        /// <summary>
        /// Repaints only when the visible content changed. The signature is the trust level plus the
        /// applicant id, which is cheap and cannot miss a real change.
        /// </summary>
        public void Refresh()
        {
            if (_glyphs == null) return;
            if (!_lit || shift == null)
            {
                if (_lastSignature != ( _lit ? "-" : "off")) Repaint(force: false);
                return;
            }
            string sig = shift.Day + "|" + shift.Trust + "|" + (shift.Current != null ? shift.Current.id : "-");
            // ---- THE MAIL'S PAGE IS PART OF THE PICTURE (v130.51). Without these four numbers, turning to the
            // next email or answering one would change a value nothing repaints -- BUG-105's class, which this
            // project has now paid for on the letter, the help page, the hold animation and the HUD. The mail's
            // signature is separate so that a person arriving mid-read does not force a mail repaint either.
            if (Mail != null)
                sig = "mail|" + Mail.Day + "|" + Mail.Index + "|" + Mail.Sheet + "|" +
                      Mail.AnswerAt(Mail.Index) + "|" + Mail.ReceiptView + "|" + Mail.Count;
            if (sig == _lastSignature) return;
            Repaint(force: false);
        }

        private void Repaint(bool force)
        {
            if (_glyphs == null || _tex == null) return;
            if (!_lit)
            {
                DeadTube();
                return;
            }
            // ---- THE MAIL, IF THE PLAYER IS READING IT (v130.51). This is checked before the run, because the
            // mail exists whether or not there is somebody in the chair -- and a day whose applicants are all
            // stamped is exactly when a player goes back to his inbox.
            if (Mail != null)
            {
                var mailBuf = new Color32[_glass.w * _glass.h];
                int mailInk = InboxGlass.Draw(mailBuf, _glass.w, _glass.h, Mail,
                                              PaletteReadOnly, _glyphs, _bg);
                if (mailInk <= 0)
                {
                    // a page that draws nothing must SAY so, not go blank: BUG-111's rule, one surface over
                    for (int i = 0; i < mailBuf.Length; i++) mailBuf[i] = _bg;
                }
                MonitorScreenRaster.FlipToTextureOrder(mailBuf, _glass.w, _glass.h);
                _tex.SetPixels32(mailBuf);
                _tex.Apply(false);
                _lastSignature = "mail|" + Mail.Day + "|" + Mail.Index + "|" + Mail.Sheet + "|" +
                                 Mail.AnswerAt(Mail.Index) + "|" + Mail.ReceiptView + "|" + Mail.Count;
                return;
            }

            if (shift == null || shift.Current == null)
            {
                // NO RUN YET IS NOT "LEAVE THE LAST PICTURE UP" (v130.6). A glass that keeps whatever it drew
                // last is how a screen appears frozen through a restart, a menu and a new shift.
                DeadTube();
                return;
            }
            var model = new MonitorScreenModel
            {
                day = shift.Day,
                trust = shift.Trust,
                applicant = shift.Current
            };
            var specs = MonitorScreen.BuildLines(model);
            var rects = MonitorScreen.LinesToRects(specs, _glass);

            var buf = new Color32[_glass.w * _glass.h];
            MonitorScreenRaster.Render(buf, _glass.w, _glass.h, rects, _glyphs, _bg);
            // the raster is PNG-ordered (row 0 = top); the texture is not
            MonitorScreenRaster.FlipToTextureOrder(buf, _glass.w, _glass.h);
            _tex.SetPixels32(buf);
            _tex.Apply(false);

            _lastSignature = shift.Day + "|" + shift.Trust + "|" + shift.Current.id;
            if (force) Debug.Log("MonitorScreenView: glass " + _glass.w + "x" + _glass.h +
                                 ", " + rects.Count + " lines");
        }

        private const string AtlasPath = "fonts/monitor_font_5x7";

        /// <summary>
        /// THE ONLY WAY TO GET A GLYPH SOURCE. Everything that paints text -- the CRT, the letter, the
        /// read-out, the walk strip -- calls this, so there is exactly one set of glyphs on screen.
        ///
        /// Why it is a factory and not a constructor call at each site: on 2026-11-27 the CRT and the
        /// letter rendered perfectly while the read-out and the walk strip rendered scrambled text
        /// ("~HHUIU I~ THE DEbK"). They were the only two that built their glyphs from the PNG
        /// (GetPixels32) instead of from the json's `rows`, and the PNG is row-bottom-up while the
        /// lookup indexes it row-top-down -- so every glyph pulled its pixels from a different glyph.
        /// The json copy is the same ink, is never unreadable, and is the one the CRT proves works.
        /// </summary>
        public static FontAtlasGlyphSource Load(string resourcePath, Dictionary<string, Color32> palette)
        {
            string path = string.IsNullOrEmpty(resourcePath) ? AtlasPath : resourcePath;
            var tex = Resources.Load<Texture2D>(path);
            var metricsAsset = Resources.Load<TextAsset>(path);
            if (tex == null || metricsAsset == null)
            {
                Debug.LogError("font atlas missing at Resources/" + path +
                               " -- run HR//0D > Publish Art To Resources.");
                return null;
            }
            var metrics = JsonUtility.FromJson<FontMetrics>(metricsAsset.text);
            // atlasPixels stays null on purpose: the json rows are authoritative (see above).
            return new FontAtlasGlyphSource(metrics, null, tex.width, palette);
        }

        /// <summary>
        /// A COPY of the shipped palette, for any view that needs to recolour text for its own surface.
        ///
        /// THE NAME IS THE RULE (v130.6, BUG-046). This used to be `PaletteCached` and it returned the ONE
        /// shared dictionary, so `LetterView`'s paper-must-be-dark lines silently recoloured the text of the
        /// debrief, the HUD, the read-out and the intro for the rest of the run -- "text became hard to see
        /// again", three rounds in a row, with every contrast gate green because the gates read the palette
        /// FILE, not the mutated dictionary the game paints with.
        ///
        /// A caller that wants to CHANGE a colour gets its own dictionary and cannot reach anyone else's.
        /// A caller that only READS still pays one small copy per view, which is microseconds at build time.
        /// </summary>
        public static Dictionary<string, Color32> PaletteCopy
        {
            get { return new Dictionary<string, Color32>(PaletteShared()); }
        }

        /// <summary>The dictionary itself, for READ-ONLY callers. Writing to this is a bug: use PaletteCopy.</summary>
        public static Dictionary<string, Color32> PaletteReadOnly { get { return PaletteShared(); } }

        private static Dictionary<string, Color32> PaletteShared()
        {
            if (_paletteCache == null) _paletteCache = Palette.FromResources();
            return _paletteCache;
        }
        private static Dictionary<string, Color32> _paletteCache;

        /// <summary>Colour keys the screen may use, read from the published palette json.</summary>
        public static class Palette
        {
            public static Dictionary<string, Color32> FromResources()
            {
                var dict = new Dictionary<string, Color32>();
                var asset = Resources.Load<TextAsset>("palette");
                if (asset == null) return dict;             // Colour() falls back to 'text'
                foreach (var e in JsonHelper.ParsePalette(asset.text))
                    dict[e.key] = e.value;
                return dict;
            }
        }
    }

    /// <summary>JsonUtility cannot parse a bare object-of-objects, so the palette ships as an array.</summary>
    public static class JsonHelper
    {
        // JsonUtility assigns `entries` by reflection; the compiler cannot see it, so it warns (CS0649).
#pragma warning disable 649
        [Serializable] private class Wrapper { public List<MonitorScreenView.PaletteEntry> entries; }
#pragma warning restore 649

        public static List<MonitorScreenView.PaletteEntry> ParsePalette(string json)
        {
            var w = JsonUtility.FromJson<Wrapper>("{\"entries\":" + json + "}");
            return w != null && w.entries != null ? w.entries : new List<MonitorScreenView.PaletteEntry>();
        }
    }
}
