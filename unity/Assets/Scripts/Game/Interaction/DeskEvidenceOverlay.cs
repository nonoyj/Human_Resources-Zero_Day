// HR//0D -- world-space implementation of IEvidenceOverlay: the read-out you get when you inspect.
// Assembly: HRZeroDay.Game
//
// WHAT THIS USED TO BE, AND WHY IT CHANGED (2026-11-26)
//   Two TextMesh lines in the engine's own font at characterSize 0.07-0.09 -- about 3 px tall at this
//   camera, which the player reported as "a text panel with very small text". The "panel" behind it was
//   art/kit/ui/tooltip_9slice.png: a CREAM sheet with 2 px of padding, scaled to 10 x 3 units. Stretched
//   over the applicant's face it read as a blank white card.
//
//   So the callout is now painted, not assembled: TextPanel (in MonitorScreenView.cs) renders the same
//   5x7 atlas the CRT and the letter use into one texture, with its own dark fill, 1 px 'line' border and
//   8 px padding. One sprite, one draw call, readable at 480x270, and it cannot fail to load separately
//   from its text -- which is exactly how the cream box ended up with no words on it.
using System.Collections.Generic;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class DeskEvidenceOverlay : MonoBehaviour, IEvidenceOverlay
    {
        public Transform magnifierRing;
        public Transform callout;
        public TextMesh calloutLabel;      // legacy fields kept so old scenes still bind
        public TextMesh calloutBody;

        public int referenceWidth = 480;
        public int referenceHeight = 270;
        public float pixelsPerUnit = 16f;
        public float zoom = 2f;

        // ANCHOR, in canvas px: the panel's TOP-RIGHT corner. The applicant's bust sits on the right of
        // the desk (head top ~ y 210, left edge ~ x 330), so the read-out hangs to the LEFT of the head
        // and never covers the face it is describing. These used to be read as a CENTRE while the panel
        // was placed by a function that forgot the canvas-centre offset, so the panel was drawn 15 units
        // right and 8 units up of where the tap router thought it was -- off the room entirely.
        // v130.18, BUG-093: these were (316, 214) -- the middle of the desk -- so a six-line debrief landed at
        // x 208..316 over the applicant's record and halfway onto the monitor's glass. That is the screenshot
        // the player sent. The anchor is now the band the composition leaves free: right of the applicant's
        // head (which ends at x 149 on the art) and left of the CRT's bezel at x 256. The numbers live in
        // IncidentCard so the gate measures the SAME ones the overlay places with.
        public float calloutX = IncidentCard.DebriefAnchorX;
        public float calloutY = IncidentCard.DebriefAnchorTop;

        /// <summary>
        /// BUG-169, the third instance of the same shape. `_panel` is found by Initialise, which only
        /// Build Desk Scene ever calls -- so a scene loaded from disk had an overlay with no panel, `_ready`
        /// false, and a callout that could never paint. The applicant's parts answered the click and said
        /// nothing. Serialize it, and find it again on load.
        /// </summary>
        [SerializeField] private SpriteRenderer _panel;
        private bool _healed;

        /// <summary>Read by the runtime state dump: is there a panel to paint into? (BUG-169)</summary>
        public bool PanelBound { get { if (_panel == null) EnsureReady(); return _panel != null; } }

        /// <summary>The panel the layout gives us: the child called "Panel" under this object's callout.</summary>
        private SpriteRenderer FindPanel()
        {
            foreach (var t in GetComponentsInChildren<SpriteRenderer>(true))
                if (t != null && t.gameObject != null && t.gameObject.name == "Panel") return t;
            return null;
        }

        /// <summary>
        /// Called on the first paint of a session. A saved scene carries the panel GameObject but Unity never
        /// wrote the reference into Initialise's field, so the overlay relinks itself here (BUG-169).
        /// </summary>
        private void EnsureReady()
        {
            if (_healed) return;
            _healed = true;
            if (_panel == null) _panel = FindPanel();
            if (_panel == null) return;
            if (_glyphs == null)
            {
                _palette = MonitorScreenView.PaletteReadOnly;
                _glyphs = MonitorScreenView.Load("fonts/monitor_font_5x7", _palette);
            }
            _ready = _glyphs != null;
        }
        private Texture2D _tex;
        private IGlyphSource _glyphs;
        private Dictionary<string, Color32> _palette;
        private string _label = string.Empty;
        // where the panel actually ended up (canvas px), which the tap router must agree with
        private float _anchorX;
        private float _anchorY;
        private string _body = string.Empty;
        private bool _ready;

        // An INDEX CARD. The player's two reports -- "opens it too big" (2026-11-26) and "opens something
        // big at the bottom of the screen which goes off screen" (2026-11-27) -- are the same thing seen
        // twice: the panel had no size bound and no clamp to the page. Now both are constants, and
        // CalloutPlacement is a pure function with its own tests.
        // ONE SIZING, ONE PLACE (v130.18). These were five private constants that only this file knew, so the
        // gate could not measure the panel it was meant to be testing -- and a card 4 px wider than the gate
        // believed is exactly how BUG-093 survived a green run. They now come from IncidentCard, which is
        // where the desktop geometry that decides them already lives.
        private const int PaddingX = IncidentCard.DebriefPadX;
        private const int PaddingY = IncidentCard.DebriefPadY;
        private const int MaxWidthPx = IncidentCard.DebriefMaxW;
        private const int MinWidthPx = 72;
        private const int MaxLines = IncidentCard.DebriefMaxLines;
        private const int MinBodyLines = 1;

        public bool IsShowing { get { return callout != null && callout.gameObject.activeSelf; } }

        /// <summary>Wires the painter. Called once by the scene builder, after the callout exists.</summary>
        public void Initialise(GameObject panelObject)
        {
            _healed = true;          // built here, with the panel in hand: nothing to heal
            _panel = panelObject == null ? null : panelObject.GetComponent<SpriteRenderer>();
            if (_panel == null)
            {
                Debug.LogError("DeskEvidenceOverlay: the read-out has no sprite renderer to paint into.");
                return;
            }
            _palette = MonitorScreenView.PaletteReadOnly;
            // ONE glyph source for the whole game (see MonitorScreenView.Load): built from the json ink,
            // never from the PNG, because the PNG is row-bottom-up and every glyph would come out as one
            // of its neighbours -- the scrambled "~HHUIU I~ THE DEbK" the player photographed.
            _glyphs = MonitorScreenView.Load("fonts/monitor_font_5x7", _palette);
            if (_glyphs == null) return;
            _ready = true;
        }

        public void ShowMagnifier(Rect canvasRect, string label, string wording)
        {
            // A BRACKET, NOT A SHEET (v97). This used to scale ui/panel_active_9slice.png by the hotspot
            // rect times `zoom` and tint it 80 % opaque: a 9-slice stretched as a ring is forbidden in this
            // project (docs/15), and on screen it was a large translucent teal-bordered rectangle lying
            // over the desk -- the player's "big panel I cannot get rid of". A bracket drawn from four
            // solid 1 px bars hugs the thing being inspected, shows the player what their tap hit, and
            // cannot be mistaken for a card.
            if (magnifierRing != null)
            {
                magnifierRing.gameObject.SetActive(false);      // the old 9-slice, if a scene still has one
            }
            ShowBracket(canvasRect);
            ShowText(label, wording);
        }

        /// <summary>
        /// Places the four bars of the inspection bracket around `canvasRect` (canvas px, y up).
        /// Inflated 3 px so the bracket never sits on top of the detail it is pointing at.
        /// </summary>
        private void ShowBracket(Rect canvasRect)
        {
            if (_bracket == null) _bracket = Bracket.Build(transform);
            if (_bracket == null) return;
            float x0 = canvasRect.xMin - 3f, y0 = canvasRect.yMin - 3f;
            float w = canvasRect.width + 6f, h = canvasRect.height + 6f;
            _bracket.Show(x0, y0, w, h, pixelsPerUnit, Colour("signal", new Color32(90, 255, 200, 255)));
        }

        public void ShowCallout(Rect canvasRect, string label, string wording)
        {
            if (magnifierRing != null) magnifierRing.gameObject.SetActive(false);
            ShowText(label, wording);
        }

        public void Hide()
        {
            if (magnifierRing != null) magnifierRing.gameObject.SetActive(false);
            if (_bracket != null) _bracket.Hide();
            if (callout != null) callout.gameObject.SetActive(false);
        }

        private Bracket _bracket;

        private void Update()
        {
            if (_bracket != null) _bracket.Tick(Time.unscaledDeltaTime);
        }

        private Color32 Colour(string key, Color32 fallback)
        {
            return TextPanel.Ink(_palette, key, fallback);
        }

        /// <summary>The footprint of the panel in canvas px -- the router uses it to close on a tap inside.</summary>
        public Rect CalloutCanvasRect()
        {
            // THE SAME FUNCTION THE SPRITE IS PLACED WITH (v130.18). It used to be a second copy of the maths
            // with this file's own w/h; now both sides call IncidentCard.DebriefPanelRect, which is what the
            // gate measures, so "the card the player sees" and "the card the test checks" cannot be two cards.
            // (Two copies of this maths is what BUG-050 and BUG-051 both were -- and BUG-093 survived a green
            // run for exactly that reason.)
            return IncidentCard.DebriefPanelRect(_label, _body);
        }

        public bool Contains(Vector2 canvasPoint)
        {
            if (!IsShowing) return false;
            var r = CalloutCanvasRect();
            return canvasPoint.x >= r.xMin && canvasPoint.x <= r.xMax &&
                   canvasPoint.y >= r.yMin && canvasPoint.y <= r.yMax;
        }

        private void ShowText(string label, string wording)
        {
            if (callout == null) return;
            callout.gameObject.SetActive(true);
            _label = label ?? string.Empty;
            _body = wording ?? string.Empty;
            Repaint();
        }

        /// <summary>
        /// Paints the label (warn) plus the wrapped body (text), sized to the content: the panel is as big
        /// as its words, so a two-word label does not carry a card-sized box.
        /// </summary>
        private void Repaint()
        {
            EnsureReady();
            if (!_ready || _panel == null) return;

            int cols = IncidentCard.DebriefCols;
            var lines = new List<string>();
            var colours = new List<string>();
            lines.Add(Fit(_label, cols));
            colours.Add("warn");
            foreach (var line in IncidentCard.Wrap(_body, cols))
            {
                lines.Add(line);
                colours.Add("text");
            }
            while (lines.Count > MaxLines) { lines.RemoveAt(lines.Count - 1); colours.RemoveAt(colours.Count - 1); }

            int step = MonitorScreen.GlyphH + MonitorScreen.LineGap;
            // width to the longest line, so a short label does not carry a card-sized box
            int widest = 0;
            foreach (var l in lines) if (l.Length > widest) widest = l.Length;
            int w = 2 * PaddingX + widest * (MonitorScreen.GlyphW + MonitorScreen.LetterGap);
            w = w < 72 ? 72 : (w > MaxWidthPx ? MaxWidthPx : w);
            int h = 2 * PaddingY + lines.Count * step - MonitorScreen.LineGap;
            if (_tex == null || _tex.width != w || _tex.height != h)
            {
                if (_tex != null) Destroy(_tex);
                _tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                _tex.filterMode = FilterMode.Point;
                _tex.name = "CalloutPanel";
            }

            var fill = TextPanel.Ink(_palette, "panel", new Color32(19, 25, 38, 255));
            var border = TextPanel.Ink(_palette, "line", new Color32(43, 58, 77, 255));
            var buf = TextPanel.Paint(w, h, lines, colours, _glyphs, fill, border);
            MonitorScreenRaster.FlipToTextureOrder(buf, w, h);   // PNG order -> texture order
            _tex.SetPixels32(buf);
            _tex.Apply(false);

            if (_panel.sprite == null || _panel.sprite.texture != _tex)
                _panel.sprite = Sprite.Create(_tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            _panel.color = Color.white;

            // PLACEMENT IS ONE CALL, AND IT IS THE GATE'S OWN CALL (v130.18). The sprite is put where
            // IncidentCard.DebriefPanelRect says -- the same function CalloutCanvasRect() returns and the same
            // one NightCardTests measures against the glass. Without this, the panel the player sees and the
            // panel the test checks were two different calculations, which is how BUG-093 stayed green.
            var rect = IncidentCard.DebriefPanelRect(_label, _body);
            _anchorX = rect.xMin;
            _anchorY = referenceHeight - rect.yMin;
            callout.localScale = PageTransform.NaturalScale;
            _panel.transform.localScale = PageTransform.NaturalScale;
            var centre = PageTransform.CanvasToWorld(rect.xMin + rect.width * 0.5f,
                                                    referenceHeight - (rect.yMin + rect.height * 0.5f),
                                                    pixelsPerUnit);
            callout.localPosition = centre;
        }

        private static string Fit(string text, int cols)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Length <= cols ? text : text.Substring(0, cols - 1) + "~";
        }

        /// <summary>
        /// A FIFTH WRAP, deleted (v130.18, orders/09 H32). This one put a word longer than the line on a line of
        /// its own and let the glyph painter cut it, which is a third way to split a word. Every surface now
        /// calls Core/Rules/TextWrap.cs, whose three cases are asserted by a gate.
        /// </summary>
        private static List<string> Wrap(string text, int cols)
        {
            return IncidentCard.Wrap(text, cols);
        }

        private Vector3 World(Vector2 canvasPoint)
        {
            var p = PageTransform.CanvasToWorld(canvasPoint.x, canvasPoint.y, pixelsPerUnit);
            p.z = -1f;
            return p;
        }

        private void OnDisable()
        {
            Hide();
        }

        /// <summary>
        /// Four 1 px bars forming a square bracket around an artifact. Built from a single solid sprite, so
        /// there is no 9-slice to stretch and no art to import; it exists because the player needs to SEE
        /// what their tap hit before they can trust the desk.
        /// </summary>
        private sealed class Bracket
        {
            private SpriteRenderer[] _bars;
            private SpriteRenderer _glint;
            private GameObject _root;
            private Sprite _solid;
            private const float ThicknessPx = 1f;
            private const float GlintHeightPx = 2f;
            private float _x0, _y0, _w, _h, _ppu, _glintElapsed;
            private Color32 _glintInk;
            private bool _glintPlaying;

            public static Bracket Build(Transform parent)
            {
                var go = new GameObject("InspectBracket");
                go.transform.SetParent(parent, false);
                var b = new Bracket();
                b._root = go;
                var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                tex.SetPixels32(new[] { new Color32(255, 255, 255, 255) });
                tex.Apply(false, false);
                b._solid = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
                b._bars = new SpriteRenderer[4];
                string[] names = { "Top", "Bottom", "Left", "Right" };
                for (int i = 0; i < 4; i++)
                {
                    var bar = new GameObject(names[i]);
                    bar.transform.SetParent(go.transform, false);
                    var sr = bar.AddComponent<SpriteRenderer>();
                    sr.sprite = b._solid;
                    sr.sortingOrder = 58;          // glint is 59; both stay below the callout card (60)
                    b._bars[i] = sr;
                }
                var glint = new GameObject("InspectionGlint");
                glint.transform.SetParent(go.transform, false);
                b._glint = glint.AddComponent<SpriteRenderer>();
                b._glint.sprite = b._solid;
                b._glint.sortingOrder = 59;       // stays with the bracket, below the callout card
                glint.SetActive(false);
                go.SetActive(false);
                return b;
            }

            /// <summary>`x0,y0` is the bracket's bottom-left in canvas px, y up.</summary>
            public void Show(float x0, float y0, float w, float h, float ppu, Color32 ink)
            {
                if (_root != null) _root.SetActive(true);
                _x0 = x0; _y0 = y0; _w = w; _h = h; _ppu = ppu;
                float t = ThicknessPx;
                Place(0, x0, y0 + h - t, w, t, ppu, ink);        // top
                Place(1, x0, y0, w, t, ppu, ink);                // bottom
                Place(2, x0, y0, t, h, ppu, ink);                // left
                Place(3, x0 + w - t, y0, t, h, ppu, ink);        // right

                // One quick, eased highlight travels along the top bracket edge. It is derived from the
                // palette signal ink and does not pulse or loop while the player reads the evidence.
                _glintInk = new Color32((byte)(ink.r + (255 - ink.r) / 2),
                                        (byte)(ink.g + (255 - ink.g) / 2),
                                        (byte)(ink.b + (255 - ink.b) / 2), 255);
                _glintElapsed = 0f;
                _glintPlaying = _glint != null;
                if (_glintPlaying) _glint.gameObject.SetActive(true);
                Tick(0f);
            }

            public void Tick(float deltaTime)
            {
                if (!_glintPlaying || _glint == null) return;
                _glintElapsed += deltaTime < 0f ? 0f : deltaTime;
                float centerPx;
                byte alpha;
                if (!InspectionGlintMotion.Sample(_glintElapsed, _w, out centerPx, out alpha))
                {
                    _glintPlaying = false;
                    _glint.gameObject.SetActive(false);
                    return;
                }

                float glintW = InspectionGlintMotion.SegmentWidthPx;
                _glint.color = new Color32(_glintInk.r, _glintInk.g, _glintInk.b, alpha);
                _glint.transform.localScale = new Vector3(glintW / _ppu, GlintHeightPx / _ppu, 1f);
                _glint.transform.localPosition = PageTransform.CanvasToWorld(
                    _x0 + centerPx, _y0 + _h - ThicknessPx * 0.5f, _ppu);
            }

            private void Place(int i, float x, float y, float w, float h, float ppu, Color32 ink)
            {
                var sr = _bars[i];
                sr.color = new Color32(ink.r, ink.g, ink.b, 235);
                sr.transform.localScale = new Vector3(w / ppu, h / ppu, 1f);   // 1 px sprite at ppu = 1/ppu units
                sr.transform.localPosition = PageTransform.CanvasToWorld(x + w * 0.5f, y + h * 0.5f, ppu);
            }

            public void Hide()
            {
                _glintPlaying = false;
                if (_glint != null) _glint.gameObject.SetActive(false);
                if (_root != null) _root.SetActive(false);
            }
        }
    }

    /// <summary>Pure timing/position rule for the one-shot inspection-bracket highlight.</summary>
    internal static class InspectionGlintMotion
    {
        internal const float DurationSeconds = 0.42f;
        internal const float SegmentWidthPx = 4f;
        private const float FadeSeconds = 0.12f;

        /// <summary>Returns false once the one-shot has completed; position is relative to the bracket's left edge.</summary>
        internal static bool Sample(float elapsedSeconds, float widthPx, out float centerPx, out byte alpha)
        {
            centerPx = 0f;
            alpha = 0;
            if (elapsedSeconds < 0f) elapsedSeconds = 0f;
            if (widthPx < 1f) widthPx = 1f;
            if (elapsedSeconds >= DurationSeconds) return false;

            float t = elapsedSeconds / DurationSeconds;
            float eased = t * t * (3f - 2f * t); // smoothstep, not a linear UI sweep
            centerPx = -SegmentWidthPx * 0.5f + (widthPx + SegmentWidthPx) * eased;
            float fadeIn = Clamp01(t / (FadeSeconds / DurationSeconds));
            float fadeOut = Clamp01((1f - t) / (FadeSeconds / DurationSeconds));
            float strength = fadeIn < fadeOut ? fadeIn : fadeOut;
            alpha = (byte)(strength * 255f + 0.5f);
            return true;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
