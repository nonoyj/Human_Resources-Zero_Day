// HR//0D -- TutorialView: an optional, isolated first-run practice card.
// Assembly: HRZeroDay.Game
//
// It uses the shared compact page dock and existing object plate painters. Practice choices are local to this
// view; the only gameplay call is the final/skip lifecycle notification, which records profile completion.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public sealed class TutorialView : MonoBehaviour
    {
        public const string RootName = "TutorialView";
        public const int SkipX = 60, SkipY = HudRules.ControlRow.Y, SkipW = 72, SkipH = HudRules.ControlRow.H;
        public const int PrevX = 312, NextX = 390;
        public const int TurnW = HudRules.TurnW, TurnH = HudRules.TurnH;
        public const int ChoiceY = 174, ChoiceW = 160, ChoiceH = 28, ChoiceLeftX = 72, ChoiceRightX = 248;

        private const float Ppu = 16f;
        private DeskBootstrap _game;
        private GameObject _root;
        private SpriteRenderer _renderer;
        private Texture2D _tex;
        private IGlyphSource _glyphs;
        private Dictionary<string, Color32> _palette;
        private Color32[] _buffer;
        private bool _ready;
        private int _step;
        private int _choice = TutorialRules.Continue;

        public bool IsOpen { get { return _root != null && _root.activeSelf; } }
        public int Step { get { return _step; } }
        public int SelectedChoice { get { return _choice; } }

        public static TutorialView Attach(DeskBootstrap game)
        {
            var go = new GameObject(RootName);
            var view = go.AddComponent<TutorialView>();
            view._game = game;
            return view;
        }

        public bool Build()
        {
            if (_ready) return true;
            _palette = MonitorScreenView.PaletteReadOnly;
            _glyphs = MonitorScreenView.Load("fonts/monitor_font_5x7", _palette);
            if (_palette == null || _palette.Count == 0 || _glyphs == null) return false;

            _root = new GameObject("GuidedPractice");
            _root.transform.SetParent(transform, false);
            var page = new GameObject("PracticeDock");
            page.transform.SetParent(_root.transform, false);
            _renderer = page.AddComponent<SpriteRenderer>();
            _renderer.sortingOrder = 230;
            _renderer.transform.localPosition = PageTransform.CanvasToWorld(240f, 135f, Ppu);
            _tex = new Texture2D(480, 270, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Point;
            _tex.name = "GuidedPractice";
            _renderer.sprite = Sprite.Create(_tex, new Rect(0, 0, 480, 270), new Vector2(0.5f, 0.5f), Ppu);
            _buffer = new Color32[480 * 270];
            _root.SetActive(false);
            _ready = true;
            return true;
        }

        public bool Open()
        {
            if (!Build()) return false;
            _step = 0;
            _choice = TutorialRules.Continue;
            _root.SetActive(true);
            Paint();
            return true;
        }

        public void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        public bool Pointer(int x, int y)
        {
            if (!IsOpen) return false;
            if (Contains(x, y, SkipX, SkipY, SkipW, SkipH)) { Finish(); return true; }
            if (Contains(x, y, PrevX, HudRules.ControlRow.Y, TurnW, TurnH)) { Previous(); return true; }
            if (Contains(x, y, NextX, HudRules.ControlRow.Y, TurnW, TurnH)) { Advance(); return true; }
            if (_step == 0 && Contains(x, y, ChoiceLeftX, ChoiceY, ChoiceW, ChoiceH)) { Advance(); return true; }
            if (_step == TutorialRules.StepCount - 1 && Contains(x, y, ChoiceLeftX, ChoiceY, ChoiceW, ChoiceH)) { Finish(); return true; }
            if (TutorialRules.HasChoice(_step))
            {
                if (Contains(x, y, ChoiceLeftX, ChoiceY, ChoiceW, ChoiceH)) { Select(TutorialRules.ChoiceFirst); return true; }
                if (Contains(x, y, ChoiceRightX, ChoiceY, ChoiceW, ChoiceH)) { Select(TutorialRules.ChoiceSecond); return true; }
            }
            return true; // this modal owns the whole screen; taps outside its controls are swallowed
        }

        public bool Advance()
        {
            if (!IsOpen || !TutorialRules.CanAdvance(_step, _choice)) return false;
            if (_step >= TutorialRules.StepCount - 1) { Finish(); return true; }
            _step++;
            _choice = TutorialRules.Continue;
            Paint();
            return true;
        }

        public bool Previous()
        {
            if (!IsOpen || _step <= 0) return false;
            _step--;
            _choice = TutorialRules.Continue;
            Paint();
            return true;
        }

        public bool Select(int choice)
        {
            if (!IsOpen || !TutorialRules.HasChoice(_step) || choice < 0 || choice >= TutorialRules.ChoiceCount) return false;
            _choice = choice;
            Paint();
            return true;
        }

        public void Skip() { if (IsOpen) Finish(); }

        private void Finish()
        {
            Close();
            if (_game != null) _game.OnTutorialFinished();
        }

        private void Paint()
        {
            if (!_ready || !IsOpen) return;
            for (int i = 0; i < _buffer.Length; i++) _buffer[i] = new Color32(0, 0, 0, 0);
            DrawFrame(_buffer, 480, 270, _step, _choice, _palette, _glyphs);
            MonitorScreenRaster.FlipToTextureOrder(_buffer, 480, 270);
            _tex.SetPixels32(_buffer);
            _tex.Apply(false);
            _renderer.enabled = true;
        }

        /// <summary>Shared offline/live painter: compact dock, readable practice copy, existing control plates.</summary>
        public static int DrawFrame(Color32[] buffer, int w, int h, int step, int choice,
                                    IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || palette == null || glyphs == null || w < 480 || h < 270 || buffer.Length < w * h)
                return 0;
            step = TutorialRules.ClampStep(step);
            Color32 steel = ObjectPlate.Key(palette, "steel_1");
            Color32 bezel = ObjectPlate.Key(palette, "steel_0");
            Color32 signal = ObjectPlate.Key(palette, "teal_2");
            Color32 paper = ObjectPlate.Key(palette, "paper_2");
            Color32 ink = ObjectPlate.Key(palette, "void");
            int painted = 0;
            for (int y = PageSurface.DockY; y < PageSurface.DockY + PageSurface.DockH && y < h; y++)
                for (int x = PageSurface.DockX; x < PageSurface.DockX + PageSurface.DockW && x < w; x++)
                {
                    bool edge = x == PageSurface.DockX || x == PageSurface.DockX + PageSurface.DockW - 1 ||
                                y == PageSurface.DockY || y == PageSurface.DockY + PageSurface.DockH - 1;
                    bool top = y == PageSurface.DockY + 1;
                    buffer[y * w + x] = edge ? bezel : (top ? signal : steel);
                    painted++;
                }
            int ix = PageSurface.DockX + 5, iy = PageSurface.DockY + 5;
            int iw = PageSurface.DockW - 10, ih = PageSurface.DockH - 10;
            for (int y = iy; y < iy + ih && y < h; y++)
                for (int x = ix; x < ix + iw && x < w; x++)
                { buffer[y * w + x] = paper; painted++; }

            var rows = new List<MonitorScreenRaster.RasterRow>();
            rows.Add(new MonitorScreenRaster.RasterRow { text = "GUIDED PRACTICE", x = 58, top = 30, colour = "signal" });
            rows.Add(new MonitorScreenRaster.RasterRow { text = (step + 1).ToString() + "/" + TutorialRules.StepCount + "  " + TutorialRules.Title(step), x = 58, top = 48, colour = "text" });
            int topRow = 70;
            IList<string> copy = TutorialRules.Lines(step);
            for (int i = 0; i < copy.Count; i++)
            {
                var wrapped = TextWrap.Wrap(copy[i], 54);
                for (int j = 0; j < wrapped.Count; j++)
                {
                    rows.Add(new MonitorScreenRaster.RasterRow { text = wrapped[j], x = 58, top = topRow, colour = "text" });
                    topRow += 14;
                }
            }
            if (TutorialRules.HasChoice(step) && choice >= 0)
            {
                string feedback = TutorialRules.Feedback(step, choice);
                var wrapped = TextWrap.Wrap(feedback, 54);
                for (int i = 0; i < wrapped.Count && i < 2; i++)
                {
                    rows.Add(new MonitorScreenRaster.RasterRow { text = wrapped[i], x = 58, top = 136 + i * 12, colour = TutorialRules.IsCorrectChoice(step, choice) ? "signal" : "warn" });
                }
            }
            painted += MonitorScreenRaster.RenderRows(buffer, w, h, rows,
                glyphs, MonitorScreenRaster.RasterClip.Box(48, 20, 384, 190));

            if (TutorialRules.HasChoice(step))
            {
                painted += ObjectPlate.Draw(buffer, w, h, new HudObject { Id = HudId.InboxReport, X = ChoiceLeftX, Y = ChoiceY, W = ChoiceW, H = ChoiceH,
                    Label = TutorialRules.ChoiceLabel(step, 0), State = choice == 0 ? HudState.Hover : HudState.Idle }, palette, glyphs);
                painted += ObjectPlate.Draw(buffer, w, h, new HudObject { Id = HudId.InboxAllow, X = ChoiceRightX, Y = ChoiceY, W = ChoiceW, H = ChoiceH,
                    Label = TutorialRules.ChoiceLabel(step, 1), State = choice == 1 ? HudState.Hover : HudState.Idle }, palette, glyphs);
            }
            else if (step == 0)
            {
                painted += ObjectPlate.Draw(buffer, w, h, new HudObject { Id = HudId.HelpNext, X = ChoiceLeftX, Y = ChoiceY, W = ChoiceW, H = ChoiceH,
                    Label = "BEGIN PRACTICE", State = HudState.Idle }, palette, glyphs);
            }
            else if (step == TutorialRules.StepCount - 1)
            {
                painted += ObjectPlate.Draw(buffer, w, h, new HudObject { Id = HudId.HelpNext, X = ChoiceLeftX, Y = ChoiceY, W = ChoiceW, H = ChoiceH,
                    Label = "START SHIFT", State = HudState.Idle }, palette, glyphs);
            }
            painted += ObjectPlate.Draw(buffer, w, h, new HudObject { Id = HudId.HelpPage, X = SkipX, Y = SkipY, W = SkipW, H = SkipH,
                Label = "SKIP", State = HudState.Idle }, palette, glyphs);
            painted += ObjectPlate.Draw(buffer, w, h, new HudObject { Id = HudId.HelpPrev, X = PrevX, Y = HudRules.ControlRow.Y, W = TurnW, H = TurnH,
                Label = "PREV", State = step == 0 ? HudState.Disabled : HudState.Idle, }, palette, glyphs);
            painted += ObjectPlate.Draw(buffer, w, h, new HudObject { Id = HudId.HelpNext, X = NextX, Y = HudRules.ControlRow.Y, W = TurnW, H = TurnH,
                Label = step == TutorialRules.StepCount - 1 ? "DONE" : "NEXT", State = TutorialRules.CanAdvance(step, choice) ? HudState.Idle : HudState.Disabled,
                }, palette, glyphs);
            return painted;
        }

        private static bool Contains(int x, int y, int rx, int ry, int rw, int rh)
        { return x >= rx && y >= ry && x < rx + rw && y < ry + rh; }

    }
}
