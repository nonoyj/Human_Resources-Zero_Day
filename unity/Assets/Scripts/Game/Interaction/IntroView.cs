// HR//0D -- IntroView: the five beats before the first shift, in the game's own pixels.
// Assembly: HRZeroDay.Game  (UnityEngine)
//
// WHAT THIS IS
//   The player's first minute. A dark card over the office with one line of story at a time, the studio's
//   name, and a prompt telling them they can leave. It reads the authored beats in content/intro/intro_01.json
//   and presents that content without hardcoding the story here.
//
// WHAT THIS IS NOT
//   Not a cutscene or loading screen. DISPATCH clips are optional, one per beat, and use the saved SFX/mute
//   setting; a missing clip leaves the text card silent-safe. SPACE/ENTER/click advances, X/ESC skips.
//
// THE THREE RULES IT MUST NEVER BREAK
//   1. It can never block the desk. If the script is missing, empty or unusable, Open() returns false and
//      the game boots straight to the desk -- a player must never see an error for a missing story file.
//   2. It is shown once per run (SaveData.profile.introSeen). Resume keeps the saved run; a new run resets
//      the run-scoped flag while preserving the player's consent/audio/tutorial choices.
//   3. It is drawn with the same 5x7 atlas as everything else, on the same 480x270 canvas, in one texture,
//      so it cannot be the thing that breaks the pixel grid (see docs/15-art-bible, BUG-055..058).
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public sealed class IntroView : MonoBehaviour
    {
        public const string RootName = "IntroView";

        private const string AtlasResource = "fonts/monitor_font_5x7";
        private const float Ppu = 16f;

        // the card: a dark panel inset from the page, with a border, in the same palette keys as the walk
        private const int CardX = 40;
        private const int CardY = 60;
        private const int CardW = 400;
        private const int CardH = 150;
        private const int PadX = 12;
        private const int PadY = 12;
        private const int LineStep = 10;                  // GlyphH 7 + LineGap 3, the project's pitch
        private const int Cols = 56;                      // (400 - 2*12 + 2) / 7 = 54 -> 53 usable, rounded safe

        // The intro is a full-screen modal. Keep its two touch actions visible and comfortably separated;
        // keyboard shortcuts remain optional, but neither advancing nor skipping is keyboard-only.
        public const int ContinueTouchX = CardX + PadX;
        public const int SkipTouchX = CardX + CardW - PadX - 150;
        public const int TouchButtonsY = CardY + CardH - 31;
        public const int ContinueTouchW = 190;
        public const int SkipTouchW = 150;
        public const int TouchButtonsH = 20;

        public static bool IsSkipTouch(int x, int y)
        {
            return x >= SkipTouchX && x < SkipTouchX + SkipTouchW &&
                   y >= TouchButtonsY && y < TouchButtonsY + TouchButtonsH;
        }

        private DeskBootstrap _game;
        private IntroScript _script;
        private int _index;
        private float _held;
        private float _beatDuration;
        private float _fadeT;
        private bool _missingClipLogged;

        private GameObject _root;
        private SpriteRenderer _card;
        private Texture2D _tex;
        private IGlyphSource _glyphs;
        private bool _ready;

        public bool IsOpen { get { return _root != null && _root.activeSelf; } }
        public int BeatIndex { get { return _index; } }
        public int BeatCount { get { return _script == null ? 0 : _script.Beats.Count; } }

        public static IntroView Attach(DeskBootstrap game)
        {
            var go = new GameObject(RootName);
            var view = go.AddComponent<IntroView>();
            view._game = game;
            return view;
        }

        /// <summary>Builds the pixel side once. False when the atlas or the palette is missing.</summary>
        public bool Build()
        {
            if (_ready) return true;
            _glyphs = MonitorScreenView.Load(AtlasResource, MonitorScreenView.PaletteReadOnly);
            if (_glyphs == null)
            {
                Debug.LogWarning("[HR//0D] intro skipped: no glyph atlas (Resources/fonts/monitor_font_5x7).");
                return false;
            }

            _root = new GameObject("IntroCard");
            _root.transform.SetParent(transform, false);

            var go = new GameObject("Card");
            go.transform.SetParent(_root.transform, false);
            _card = go.AddComponent<SpriteRenderer>();
            _card.sortingOrder = 230;                 // over the desk (10..60), the letter (190), the HUD (219)
            _card.transform.localPosition = PageTransform.CanvasToWorld(480f * 0.5f, 270f * 0.5f, Ppu);

            _tex = new Texture2D(480, 270, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Point;
            _tex.name = "IntroCard";
            _card.sprite = Sprite.Create(_tex, new Rect(0, 0, 480, 270), new Vector2(0.5f, 0.5f), Ppu);

            _root.SetActive(false);
            _ready = true;
            return true;
        }

        /// <summary>
        /// Shows the intro if there is one. Returns false -- and touches nothing -- when the script is empty,
        /// unusable, or the player has already seen it. The caller then boots the desk as usual.
        /// </summary>
        public bool Open(IntroScript script, bool alreadySeen)
        {
            if (alreadySeen) return false;
            if (script == null || !script.HasBeats) return false;
            if (!Build()) return false;

            _script = script;
            _index = 0;
            _held = 0f;
            _fadeT = 0f;
            _missingClipLogged = false;
            _root.SetActive(true);
            StartCurrentBeat();
            Paint();
            return true;
        }

        public void Close()
        {
            if (_game != null && _game.Sound != null) _game.Sound.StopNarration();
            if (_root != null) _root.SetActive(false);
        }

        /// <summary>SPACE/ENTER/click: next beat, or close after the last one. Returns true when consumed.</summary>
        public bool Advance()
        {
            if (!IsOpen) return false;
            if (_game != null && _game.Sound != null) _game.Sound.StopNarration();
            _index++;
            if (_script == null || _index >= _script.Beats.Count) { Finish(); return true; }
            _held = 0f;
            StartCurrentBeat();
            Paint();
            return true;
        }

        /// <summary>X/ESC: leave the intro now. Skipping is not a failure state; it is a courtesy.</summary>
        public void Skip() { if (IsOpen) Finish(); }

        private void Finish()
        {
            Close();
            if (_game != null) _game.OnIntroFinished();
        }

        private void Update()
        {
            if (!IsOpen || _script == null) return;

            // the card fades in over a third of a second, then simply stays
            if (_fadeT < 1f)
            {
                _fadeT = Mathf.Clamp01(_fadeT + Time.unscaledDeltaTime * 3f);
                ApplyFade();
            }

            // A voiced beat holds for the longer of its authored minimum and the clip duration; a missing or
            // muted clip falls back to the silent text hold. The script gate enforces the 32-second total cap.
            _held += Time.unscaledDeltaTime;
            if (_beatDuration > 0f && _held >= _beatDuration) Advance();
        }

        private void StartCurrentBeat()
        {
            if (_script == null || _index < 0 || _index >= _script.Beats.Count) return;
            var beat = _script.Beats[_index];
            _beatDuration = beat.Hold;
            if (string.IsNullOrEmpty(beat.Audio)) return;

            var clip = Resources.Load<AudioClip>(beat.Audio);
            if (clip == null)
            {
                if (!_missingClipLogged)
                {
                    Debug.LogWarning("[HR//0D] intro voice clip missing under Resources; using silent text holds.");
                    _missingClipLogged = true;
                }
                return;
            }

            if (_game == null || _game.Sound == null) return;
            float played = _game.Sound.PlayNarration(clip);
            if (played > 0f)
                _beatDuration = Mathf.Max(beat.Hold, Mathf.Min(played, IntroScriptRules.AudioMaxHold));
        }

        private void ApplyFade()
        {
            if (_card != null) _card.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, _fadeT));
        }

        // ------------------------------------------------------------------ paint
        /// <summary>
        /// One texture for the whole card: dark fill, 1 px border, the beat's wrapped lines, the progress
        /// line and the prompt. Same approach as the walk page -- one sprite, nothing to misalign.
        /// </summary>
        private void Paint()
        {
            if (_tex == null || _glyphs == null || _script == null) return;
            int w = _tex.width, h = _tex.height;

            var voidInk = Colour("void", new Color32(11, 14, 19, 255));
            var lineInk = Colour("line", new Color32(43, 58, 77, 255));
            var buf = new Color32[w * h];
            for (int i = 0; i < buf.Length; i++) buf[i] = voidInk;

            // the card, with a closed border
            for (int y = CardY; y < CardY + CardH; y++)
                for (int x = CardX; x < CardX + CardW; x++)
                {
                    bool edge = y == CardY || y == CardY + CardH - 1 || x == CardX || x == CardX + CardW - 1;
                    buf[y * w + x] = edge ? lineInk : voidInk;
                }

            var beat = _script.Beats[_index];
            var rows = new List<string>();

            // header: the studio line, then the beat itself
            rows.Add("HUMAN RESOURCES // ZERO DAY");
            rows.Add("");

            var body = IntroScriptRules.Wrap(IntroScriptRules.LineFor(beat), Cols);
            for (int i = 0; i < body.Count && rows.Count < 8; i++) rows.Add(body[i]);

            var raster = new List<MonitorScreenRaster.RasterRow>();
            int top = CardY + PadY;
            int bodyRows = rows.Count;
            for (int i = 0; i < bodyRows; i++)
            {
                raster.Add(new MonitorScreenRaster.RasterRow
                {
                    text = rows[i],
                    x = CardX + PadX,
                    top = top + i * LineStep,
                    colour = i == 0 ? "signal" : "text"
                });
            }

            // The prompt is PINNED TO THE BOTTOM of the card, not stacked under the words: with a
            // two-line beat the first draft left 100 px of empty card and the only instruction on screen
            // floating in the middle of it. Two fixed things -- header at the top, prompt at the bottom --
            // and the story breathes between them.
            raster.Add(new MonitorScreenRaster.RasterRow
            {
                text = "BEAT " + (_index + 1) + " / " + _script.Beats.Count,
                x = CardX + PadX,
                top = TouchButtonsY - 15,
                colour = "textdim"
            });

            // Two distinct, outlined controls make both touch actions discoverable. The continue action still
            // works anywhere on the card (as before); this hit target names it and gives it a reliable target.
            DrawButton(buf, w, h, ContinueTouchX, TouchButtonsY, ContinueTouchW, TouchButtonsH,
                       Colour("signal", new Color32(80, 190, 210, 255)), voidInk);
            DrawButton(buf, w, h, SkipTouchX, TouchButtonsY, SkipTouchW, TouchButtonsH,
                       lineInk, voidInk);
            raster.Add(new MonitorScreenRaster.RasterRow
            {
                text = "TAP TO CONTINUE",
                x = ContinueTouchX + 42,
                top = TouchButtonsY + 6,
                colour = "text"
            });
            raster.Add(new MonitorScreenRaster.RasterRow
            {
                text = "SKIP INTRO",
                x = SkipTouchX + 40,
                top = TouchButtonsY + 6,
                colour = "textdim"
            });

            MonitorScreenRaster.RenderRows(buf, w, h, raster, _glyphs,
                MonitorScreenRaster.RasterClip.Box(CardX + 1, CardY + 1, CardW - 2, CardH - 2));
            MonitorScreenRaster.FlipToTextureOrder(buf, w, h);
            _tex.SetPixels32(buf);
            _tex.Apply(false);

            _fadeT = 0f;
            ApplyFade();
        }

        private static void DrawButton(Color32[] pixels, int width, int height,
                                       int x, int y, int buttonWidth, int buttonHeight,
                                       Color32 edge, Color32 fill)
        {
            for (int py = y; py < y + buttonHeight; py++)
            {
                if (py < 0 || py >= height) continue;
                for (int px = x; px < x + buttonWidth; px++)
                {
                    if (px < 0 || px >= width) continue;
                    bool border = px == x || px == x + buttonWidth - 1 ||
                                  py == y || py == y + buttonHeight - 1;
                    pixels[py * width + px] = border ? edge : fill;
                }
            }
        }

        private Color32 Colour(string key, Color32 fallback)
        {
            return TextPanel.Ink(MonitorScreenView.PaletteReadOnly, key, fallback);
        }

        private void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
        }
    }
}
