using System;
using System.Collections.Generic;
using System.IO;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class ControlAffordanceTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return SemanticMarksFitAndRemainRedundant();
            yield return PointerStatesHaveDifferentRasterShapes();
            yield return PassiveReadingsAreNotConvertedIntoPlates();
        }

        private static void True(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }

        private static string SemanticMarksFitAndRemainRedundant()
        {
            var cases = new[]
            {
                new HudObject { Id = HudId.Approve, X = 6, Y = 240, W = 74, H = 24, Label = "APPROVE" },
                new HudObject { Id = HudId.Reject, X = 86, Y = 240, W = 74, H = 24, Label = "REJECT" },
                new HudObject { Id = HudId.Contain, X = 6, Y = 212, W = 74, H = 20, Label = "CONTAIN" },
                new HudObject { Id = HudId.HelpPrev, X = 100, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.HelpNext, X = 178, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.Letter, X = 6, Y = 26, W = 74, H = 16, Label = "LETTER" },
                new HudObject { Id = HudId.Alerts, X = 400, Y = 40, W = 46, H = 12, Label = "ALERTS" },
                new HudObject { Id = HudId.Help, X = 442, Y = 40, W = 32, H = 12, Label = "HELP" },
                new HudObject { Id = HudId.Inbox, X = 412, Y = 54, W = 64, H = 12, Label = "INBOX" },
                new HudObject { Id = HudId.Letter, X = 12, Y = 232, W = 70, H = 26, Label = "CLOSE FILE" },
                new HudObject { Id = HudId.HelpPage, X = 100, Y = 232, W = 40, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.Continue, X = 380, Y = 232, W = 88, H = 24, Label = "CONTINUE" },
                new HudObject { Id = HudId.InboxAllow, X = 16, Y = 100, W = 72, H = 24, Label = "ALLOW" },
                new HudObject { Id = HudId.InboxRefuse, X = 92, Y = 100, W = 72, H = 24, Label = "REFUSE" },
                new HudObject { Id = HudId.InboxReport, X = 168, Y = 100, W = 72, H = 24, Label = "REPORT" },
                new HudObject { Id = HudId.Incident, X = 380, Y = 100, W = 88, H = 26, Label = "ALARM" },
                new HudObject { Id = HudId.ClipboardLower, X = 203, Y = 232, W = 128, H = 26, Label = "LOWER" },
                new HudObject { Id = HudId.ClipboardClose, X = 149, Y = 232, W = 50, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.Hint, X = 16, Y = 112, W = 440, H = 12, Label = "TAB MANUAL 8S", Flat = true }
            };
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            int marked = 0;
            foreach (var o in cases)
            {
                string kind = ObjectPlate.SemanticCueFor(o.Id, o.Label);
                True(!string.IsNullOrEmpty(kind), o.Id + " has no diegetic prop family");
                True(ObjectPlate.CanFitSemanticCue(o, kind), o.Id + " label leaves no measured room for the " + kind + " prop");
                o.State = HudState.Idle;
                var pixels = new Color32[480 * 270];
                int drawn = ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs);
                True(drawn > 0, o.Id + " draws no control pixels");
                int propInk = 0;
                Color32 ink = ObjectPlate.Key(palette, HudRules.InkKey(o.Id, o.State));
                for (int y = o.Y; y < o.Y + o.H; y++)
                    for (int x = o.X; x < Math.Min(o.X + 9, o.X + o.W); x++)
                        if (pixels[y * 480 + x].Equals(ink)) propInk++;
                True(propInk >= 6, o.Id + " has no visible object silhouette in its existing hit rectangle");
                True(o.Label.Length * HudRules.ControlRow.LabelPitch - 1 > 0,
                     o.Id + " lost its readable action word");
                marked++;
            }

            // Narrow flag tabs keep their full three-letter names and no cramped icon. The live help plaque,
            // however, fits a 4 px open-book mark plus the full HELP word without changing its hit rectangle.
            var tab = new HudObject { Id = HudId.Flag1, X = 14, Y = 46, W = 24, H = 20, Label = "MON" };
            True(!ObjectPlate.CanFitSemanticCue(tab, ObjectPlate.SemanticCueFor(tab.Id, tab.Label)),
                 "a prop stole the flag tab's full named label area");
            var tooNarrow = new HudObject { Id = HudId.Help, X = 442, Y = 40, W = 28, H = 12, Label = "HELP" };
            True(!ObjectPlate.CanFitSemanticCue(tooNarrow, ObjectPlate.SemanticCueFor(tooNarrow.Id, tooNarrow.Label)),
                 "a prop overlaps the HELP label on a too-small plate");
            True(ObjectPlate.SemanticCueFor(HudId.Letter, "CLOSE FILE") == "LATCH",
                 "the live close action kept the letter/paper icon instead of a latch");
            return "PASS  " + marked + " diegetic prop silhouettes fit beside unchanged action words; tight tabs/labels keep their authored bounds";
        }

        private static string PointerStatesHaveDifferentRasterShapes()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var idle = Render(HudState.Idle, false, palette, glyphs);
            var hover = Render(HudState.Hover, false, palette, glyphs);
            var held = Render(HudState.Armed, true, palette, glyphs);
            var keyboard = Render(HudState.Armed, false, palette, glyphs);
            var disabled = Render(HudState.Disabled, false, palette, glyphs);
            True(!Same(idle, hover), "idle and hover paint the same pixels");
            True(!Same(hover, held), "hover and held paint the same pixels");
            True(!Same(held, keyboard), "pointer hold and keyboard focus accidentally share the pressed-in shape");
            True(!Same(keyboard, disabled), "keyboard focus and disabled paint the same pixels");

            // The hover now closes the bright frame on right and bottom too, while the original top/left bevel remains.
            var o = new HudObject { Id = HudId.Approve, X = 6, Y = 240, W = 74, H = 24, Label = "APPROVE", State = HudState.Hover };
            var frame = new Color32[480 * 270];
            ObjectPlate.Draw(frame, 480, 270, o, palette, glyphs);
            Color32 edge = ObjectPlate.Key(palette, HudRules.EdgeKey(o.Id, o.State));
            True(frame[(o.Y + 1) * 480 + o.X + o.W - 2].Equals(edge), "hover has no complete right focus edge");
            True(frame[(o.Y + o.H - 2) * 480 + o.X + 1].Equals(edge), "hover has no complete bottom focus edge");
            return "PASS  idle, hover, pointer-held, keyboard-focus, and disabled controls have distinct rasters; hover closes its focus frame";
        }

        private static Color32[] Render(HudState state, bool held, IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            var pixels = new Color32[480 * 270];
            var o = new HudObject { Id = HudId.Approve, X = 6, Y = 240, W = 74, H = 24,
                                   Label = "APPROVE", State = state };
            ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs, false, held);
            return pixels;
        }

        private static bool Same(Color32[] a, Color32[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!a[i].Equals(b[i])) return false;
            return true;
        }

        private static string PassiveReadingsAreNotConvertedIntoPlates()
        {
            var src = File.ReadAllText(Path.Combine(HelpPageTests.RepoRoot(), "unity", "Assets", "Scripts", "Game", "Desk", "ObjectPlate.cs"));
            True(src.Contains("DrawReading("), "the shared reading painter disappeared");
            True(src.Contains("if (o.Flat)"), "flat explanatory/manual rows no longer bypass plate chrome");
            True(src.Contains("passive prose never enters this path"), "flat action/passive copy distinction is undocumented or lost");
            True(src.Contains("if (o.Id == HudId.Clipboard) return DrawClipboardCue"),
                 "the physical clipboard prop was replaced by a generic plate");
            return "PASS  readings, flat manual copy, and clipboard prop keep their distinct non-generic treatments";
        }
    }
}
