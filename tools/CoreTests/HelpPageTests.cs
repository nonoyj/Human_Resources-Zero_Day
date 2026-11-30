// HR//0D -- tests for the help page (v130.28, BUG-112) and for the class of bug it belongs to.
//
// THE PLAYER'S REPORT, verbatim: "I can't click help". He could: the press flipped a flag and NOTHING PAINTED
// IT. The flag was written in three places and read by no painter at all. So these gates are written the way
// that failure demands -- they do not ask "is the copy sensible", they ask whether the thing DRAWS, and
// whether every state the game can be in has something on the screen that says how to leave it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class HelpPageTests
    {
        public static IEnumerable<string> Run()
        {
            yield return ThePageDrawsAtAll();
            yield return EveryLineFitsThePaper();
            yield return EveryPagePrintsItsWayOut();
            yield return ThePageCoversTheDeskWhileItIsUp();
            yield return EveryPrintedKeyHasAPadOnThePage();
            yield return EveryStateWithAPageHasAPaintedExit();
        }

        /// <summary>
        /// THE GATE THAT WOULD HAVE CAUGHT BUG-112. Draw the real page into a real 480x270 buffer with the real
        /// palette and the real atlas, and count ink. A page that draws nothing is the bug.
        /// </summary>
        private static string ThePageDrawsAtAll()
        {
            var glyphs = RealAtlas();
            var palette = RealPalette();
            int w = 480, h = 270;
            for (int page = 0; page < HelpCopy.PageCount; page++)
            {
                var buf = new Color32[w * h];
                int painted = HelpPage.Draw(buf, w, h, palette, glyphs, page);
                if (painted <= 0)
                    return $"FAIL  help_page_is_blank  page {page + 1} painted {painted} glyph pixels";
                // and it must be ink ON the page, not dust somewhere else
                int minX = w, maxX = -1, minY = h, maxY = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var c = buf[y * w + x];
                        if (c.a == 0) continue;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                if (minX < HelpPage.PageX || maxX >= HelpPage.PageX + HelpPage.PageW ||
                    minY < HelpPage.PageY || maxY >= HelpPage.PageY + HelpPage.PageH)
                    return $"FAIL  help_page_ink_escapes_the_paper  page {page + 1} inks {minX}..{maxX} x {minY}..{maxY}";
            }
            return $"PASS  both help pages paint ink inside the paper ({HelpCopy.PageCount} page(s))";
        }

        /// <summary>
        /// The copy is written to a budget, and the budget is the page's own: 31 cells of 14 px. Content that
        /// does not fit is the same class as BUG-109 (a page whose rows were budgeted wrong), so it fails here
        /// instead of being silently cut by the painter.
        /// </summary>
        private static string EveryLineFitsThePaper()
        {
            int worst = 0;
            string worstLine = "";
            foreach (var line in HelpCopy.AllLines())
            {
                if (line == null) continue;
                if (line.Length > worst) { worst = line.Length; worstLine = line; }
                if (line.Length > HelpPage.Cols)
                    return $"FAIL  help_line_overflows  {line.Length} > {HelpPage.Cols} columns: '{line}'";
            }
            foreach (var page in HelpCopy.Pages())
            {
                if (page.Count > HelpPage.Rows)
                    return $"FAIL  help_page_overflows  {page.Count} > {HelpPage.Rows} rows";
            }
            return $"PASS  every help line fits: longest is {worst} of {HelpPage.Cols} columns ('{worstLine}') " +
                   $"and every page is within {HelpPage.Rows} rows";
        }

        /// <summary>"No way out unless clicking in the same place as the letter button" (BUG-110). Every page
        /// prints its own exit, and the exit names a key the router really answers.</summary>
        private static string EveryPagePrintsItsWayOut()
        {
            var pages = HelpCopy.Pages();
            for (int i = 0; i < pages.Count; i++)
            {
                var page = pages[i];
                bool exit = page.Any(l => (l ?? "").Contains("X DESK") || (l ?? "").Contains("X OR ESC"));
                if (!exit) return $"FAIL  help_page_has_no_way_out  page {i + 1} prints no key line";
                string last = page[page.Count - 1] ?? "";
                if (!last.Contains("X DESK") && !last.Contains("X OR ESC"))
                    return $"FAIL  help_way_out_is_not_the_last_row  page {i + 1} ends '{last}'";
            }
            return $"PASS  every one of the {pages.Count} help pages prints its own way out on its last row";
        }

        /// <summary>
        /// A full-screen page must be the ONLY thing on the screen. While HELP is up the HUD must offer exactly
        /// one object (CLOSE PAGE) in the letter plate's own rect, and it must be pressable -- so a press meant
        /// for the page can never stamp the applicant standing behind it.
        /// </summary>
        private static string ThePageCoversTheDeskWhileItIsUp()
        {
            var m = new HudModel { Day = 1, Subject = 1, Trust = 80, Security = 70, HelpVisible = true };
            // ---- THE DESK IS GONE, AND THAT IS THE PART THAT MATTERS (v130.30, BUG-116).
            //
            // This gate used to demand EXACTLY ONE object here, and it had a reason: while the page is up, no
            // press may reach the applicant behind it. But the rule is "only the page's own controls" -- not "only
            // one control" -- and the stricter phrasing is what let the page ship with its turn printed as
            // "A PREV  D NEXT" and nothing to press. So the assertion is now the honest one: no desk id may
            // appear, every object that does appear must be one of the page's own, pressable, and answered.
            var objects = HudRules.Objects(m);
            var deskIds = new[] { HudId.Approve, HudId.Reject, HudId.Contain, HudId.Letter, HudId.Alerts, HudId.Help,
                                  HudId.Flag1, HudId.Flag2, HudId.Flag3, HudId.Flag4, HudId.Flag5,
                                  HudId.PrevPage, HudId.NextPage, HudId.Incident };
            var mine = new[] { HudId.HelpPage, HudId.HelpPrev, HudId.HelpNext };
            foreach (var o in objects)
            {
                if (deskIds.Contains(o.Id))
                    return $"FAIL  help_page_leaves_the_desk_live  {o.Id} is on screen while HELP is up";
                if (!mine.Contains(o.Id))
                    return $"FAIL  help_page_leaves_the_desk_live  {o.Id} is on screen while HELP is up";
            }
            var close = objects.FirstOrDefault(o => o.Id == HudId.HelpPage);
            if (close == null) return "FAIL  help_page_has_no_close  nothing on the page says CLOSE PAGE";
            if (!close.Clickable) return "FAIL  help_page_close_is_dead  CLOSE PAGE is drawn disabled";
            if (close.X != HudRules.PlateX || close.Y != HudRules.PlateY)
                return "FAIL  help_close_moved  CLOSE PAGE is not where the LETTER plate was";
            foreach (var o in objects)
                if (!HudRules.HasAction(o.Id))
                    return $"FAIL  help_page_control_has_no_action  the page draws {o.Id} and nothing answers it";
            return $"PASS  HELP owns the screen: {objects.Count} page controls and no desk object, CLOSE PAGE in " +
                   "the LETTER plate's own rect, every one of them answered";
        }

        /// <summary>
        /// THE GATE FOR BUG-116, and for every printed key that will ever follow it.
        ///
        /// Standing order 42: "a key is a shortcut, never a control." The help page printed its turn as
        /// "A PREV  D NEXT" and, until v130.30, A and D were the ONLY way to the second page -- on a game the
        /// player plays on a phone. Nothing caught it, because every existing gate asked whether the page DRAWS
        /// and whether it can be LEFT, and neither question is "can it be READ".
        ///
        /// So this gate asks it directly: for each of the game's full-screen pages, the pads that turn it must
        /// be drawn on that page's own object list, must be pressable exactly where the turn is legal, and must
        /// have an action behind them. A pad that is drawn dead at the end of a page is REQUIRED, not optional --
        /// grey says "there is nothing this way", absent says "there was never anything".
        /// </summary>
        private static string EveryPrintedKeyHasAPadOnThePage()
        {
            var first = HudRules.Objects(new HudModel { Day = 1, Subject = 1, HelpVisible = true, HelpPageIndex = 0, HelpPageCount = HelpCopy.PageCount });
            var last = HudRules.Objects(new HudModel { Day = 1, Subject = 1, HelpVisible = true,
                                                      HelpPageIndex = HelpCopy.PageCount - 1, HelpPageCount = HelpCopy.PageCount });
            var next = first.FirstOrDefault(o => o.Id == HudId.HelpNext);
            var prev = first.FirstOrDefault(o => o.Id == HudId.HelpPrev);
            if (next == null || !next.Clickable)
                return "FAIL  help_turn_is_keyboard_only  page 1 prints D NEXT and draws no pressable NEXT pad";
            if (prev == null)
                return "FAIL  help_turn_is_keyboard_only  page 1 draws no PREV pad (it must be drawn dead, not absent)";
            if (prev.Clickable)
                return "FAIL  help_prev_live_on_first_page  PREV is pressable on page 1 of " + HelpCopy.PageCount;
            var lastNext = last.FirstOrDefault(o => o.Id == HudId.HelpNext);
            var lastPrev = last.FirstOrDefault(o => o.Id == HudId.HelpPrev);
            if (lastNext == null)
                return "FAIL  help_turn_is_keyboard_only  the last help page draws no NEXT pad";
            if (lastNext.Clickable) return "FAIL  help_next_live_on_last_page  NEXT is pressable on the last help page";
            if (lastPrev == null || !lastPrev.Clickable)
                return "FAIL  help_turn_is_keyboard_only  the last help page cannot be turned back by touch";
            foreach (var o in new[] { next, prev, lastNext, lastPrev })
                if (!HudRules.HasAction(o.Id))
                    return $"FAIL  help_pad_has_no_action  {o.Id} is drawn and nothing answers it";

            // The letter's pads answer the same question (true since v130.29 -- it is in this gate so that one
            // gate covers the whole class and the letter cannot quietly regress while the help page is fixed).
            var letter = HudRules.Objects(new HudModel { Day = 1, Subject = 1, LetterOpen = true,
                                                          LetterAvailable = false, LetterPageIndex = 0, LetterPageCount = 2 });
            if (!letter.Any(o => o.Id == HudId.NextPage && o.Clickable))
                return "FAIL  letter_turn_is_keyboard_only  the letter prints D NEXT and draws no pressable NEXT pad";
            if (!letter.Any(o => o.Id == HudId.PrevPage))
                return "FAIL  letter_turn_is_keyboard_only  the letter draws no PREV pad";
            return $"PASS  every printed turn has a pad on the page that prints it: help ({HelpCopy.PageCount} pages, " +
                   "each end dead and answered) and the letter (2 pages)";
        }

        /// <summary>
        /// THE CLASS GATE, not just this bug: every full-screen state the HUD can be in must put at least one
        /// pressable object on the screen, and the help page must be one of them. "Any state with nothing
        /// pressable is a hard failure" is already a standing order; this is the state list that proves it for
        /// the page added this round.
        /// </summary>
        private static string EveryStateWithAPageHasAPaintedExit()
        {
            var states = new List<KeyValuePair<string, HudModel>>
            {
                new KeyValuePair<string, HudModel>("desk", new HudModel { Day = 1, Subject = 1, Trust = 80, Security = 70 }),
                new KeyValuePair<string, HudModel>("letter", new HudModel { Day = 1, Subject = 1, LetterOpen = true, LetterAvailable = false }),
                new KeyValuePair<string, HudModel>("alerts", new HudModel { Day = 1, Subject = 1, AlertsOpen = true }),
                new KeyValuePair<string, HudModel>("help", new HudModel { Day = 1, Subject = 1, HelpVisible = true }),
                new KeyValuePair<string, HudModel>("help (last page)", new HudModel { Day = 1, Subject = 1,
                    HelpVisible = true, HelpPageIndex = 1, HelpPageCount = HelpCopy.PageCount })
            };
            foreach (var state in states)
            {
                var objs = HudRules.Objects(state.Value);
                var pressable = objs.Where(o => o.Clickable).ToList();
                if (pressable.Count == 0)
                    return $"FAIL  nothing_pressable  the '{state.Key}' state draws no control that answers";
                foreach (var o in pressable)
                    if (!HudRules.HasAction(o.Id))
                        return $"FAIL  drawn_without_an_action  '{state.Key}' draws {o.Id} and nothing answers it";
            }
            return $"PASS  every full-screen state ({states.Count}) has something pressable with a real action";
        }

        // ------------------------------------------------------------------ the shipping art, not a fake
        private static IGlyphSource _atlas;
        private static IGlyphSource RealAtlas()
        {
            if (_atlas != null) return _atlas;
            var root = RepoRoot();
            using var doc = System.Text.Json.JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "art/kit/fonts/monitor_font_5x7.json")));
            int cw = doc.RootElement.GetProperty("cellW").GetInt32();
            int ch = doc.RootElement.GetProperty("cellH").GetInt32();
            var map = new Dictionary<char, string[]>();
            foreach (var g in doc.RootElement.GetProperty("glyphs").EnumerateArray())
            {
                var t = g.GetProperty("ch").GetString();
                if (string.IsNullOrEmpty(t)) continue;
                var rows = g.GetProperty("rows").EnumerateArray().Select(r => r.GetString()).ToArray();
                if (!map.ContainsKey(t[0])) map[t[0]] = rows;
            }
            _atlas = new Atlas(cw, ch, map, RealPalette());
            return _atlas;
        }

        private static Dictionary<string, Color32> _palette;
        private static Dictionary<string, Color32> RealPalette()
        {
            if (_palette != null) return _palette;
            var pal = new Dictionary<string, Color32>();
            using var doc = System.Text.Json.JsonDocument.Parse(
                File.ReadAllText(Path.Combine(RepoRoot(), "unity/Assets/Resources/palette.json")));
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                var k = e.GetProperty("key").GetString();
                if (string.IsNullOrEmpty(k) || pal.ContainsKey(k)) continue;
                var v = e.GetProperty("value");
                pal[k] = new Color32(v.GetProperty("r").GetByte(), v.GetProperty("g").GetByte(),
                                     v.GetProperty("b").GetByte(), 255);
            }
            _palette = pal;
            return pal;
        }

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity"))))
                dir = dir.Parent;
            return dir == null ? AppContext.BaseDirectory : dir.FullName;
        }

        private sealed class Atlas : IGlyphSource
        {
            private readonly Dictionary<char, string[]> _map;
            private readonly Dictionary<string, Color32> _pal;
            public int CellW { get; private set; }
            public int CellH { get; private set; }
            public Atlas(int cw, int ch, Dictionary<char, string[]> map, Dictionary<string, Color32> pal)
            { CellW = cw; CellH = ch; _map = map; _pal = pal; }
            public bool InkAt(char c, int gx, int gy)
            {
                string[] rows;
                if (!_map.TryGetValue(c, out rows))
                    if (!_map.TryGetValue(char.ToUpperInvariant(c), out rows)) return false;
                if (gy < 0 || gy >= rows.Length) return false;
                var r = rows[gy];
                return gx >= 0 && gx < r.Length && r[gx] == '#';
            }
            public Color32 Colour(string key)
            {
                Color32 c;
                if (key != null && _pal.TryGetValue(key, out c)) return c;
                return _pal.TryGetValue("paper", out c) ? c : new Color32(255, 255, 255, 255);
            }
        }
    }
}
