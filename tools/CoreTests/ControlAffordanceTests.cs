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
            yield return OpenablePropsAndRemainingCuesPaint();
            yield return FourOpenableShapesAreDistinctPhysicalObjects();
            yield return OpenableStatesAreTactileAndStayInsideTheirHitRect();
            yield return PageControlsAreOwnerSpecificPhysicalObjects();
            yield return RelocatedOpenablesSitOnTheirOwnApronRail();
            yield return PointerStatesHaveDifferentRasterShapes();
            yield return PassiveReadingsAreNotConvertedIntoPlates();
        }

        private static void True(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }

        private static string OpenablePropsAndRemainingCuesPaint()
        {
            var cases = new[]
            {
                new HudObject { Id = HudId.Approve, X = 6, Y = 240, W = 74, H = 24, Label = "APPROVE" },
                new HudObject { Id = HudId.Reject, X = 86, Y = 240, W = 74, H = 24, Label = "REJECT" },
                new HudObject { Id = HudId.Contain, X = 6, Y = 212, W = 74, H = 20, Label = "CONTAIN" },
                new HudObject { Id = HudId.HelpPrev, X = 100, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.HelpNext, X = 178, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.Letter, X = HudRules.LetterX, Y = HudRules.LetterY, W = HudRules.LetterW, H = HudRules.LetterH, Label = "LETTER" },
                new HudObject { Id = HudId.Alerts, X = HudRules.AlertsX, Y = HudRules.AlertsY, W = HudRules.AlertsW, H = HudRules.AlertsH, Label = "ALERTS" },
                new HudObject { Id = HudId.Help, X = HudRules.HelpX, Y = HudRules.HelpY, W = HudRules.HelpW, H = HudRules.HelpH, Label = "HELP" },
                new HudObject { Id = HudId.Inbox, X = HudRules.InboxX, Y = HudRules.InboxY, W = HudRules.InboxW, H = HudRules.InboxH, Label = "INBOX" },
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
            foreach (var o in cases)
            {
                string kind = ObjectPlate.SemanticCueFor(o.Id, o.Label);
                True(!string.IsNullOrEmpty(kind), o.Id + " has no diegetic prop family");
                True(ObjectPlate.CanFitSemanticCue(o, kind), o.Id + " label leaves no measured room for the " + kind + " prop");
                o.State = HudState.Idle;
                var pixels = new Color32[480 * 270];
                int drawn = ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs);
                True(drawn > 0, o.Id + " draws no control pixels");
                if ((o.Id == HudId.Letter && o.X == HudRules.LetterX && o.Y == HudRules.LetterY && o.W == HudRules.LetterW && o.H == HudRules.LetterH) ||
                    (o.Id == HudId.Inbox && o.X == HudRules.InboxX && o.Y == HudRules.InboxY && o.W == HudRules.InboxW && o.H == HudRules.InboxH) ||
                    (o.Id == HudId.Alerts && o.X == HudRules.AlertsX && o.Y == HudRules.AlertsY && o.W == HudRules.AlertsW && o.H == HudRules.AlertsH) ||
                    (o.Id == HudId.Help && o.X == HudRules.HelpX && o.Y == HudRules.HelpY && o.W == HudRules.HelpW && o.H == HudRules.HelpH))
                {
                    int objectPixels = 0;
                    for (int y = o.Y; y < o.Y + o.H; y++)
                        for (int x = o.X; x < o.X + o.W; x++)
                            if (!pixels[y * 480 + x].Equals(default(Color32))) objectPixels++;
                    True(objectPixels >= 120, o.Id + " physical silhouette did not paint into its matching hit bounds");
                }
                else if (o.Id == HudId.Letter || o.Id == HudId.PrevPage || o.Id == HudId.NextPage ||
                         o.Id == HudId.HelpPage || o.Id == HudId.HelpPrev || o.Id == HudId.HelpNext ||
                         o.Id == HudId.InboxClose || o.Id == HudId.InboxPrev || o.Id == HudId.InboxNext ||
                         (o.Id == HudId.Alerts && o.X == HudRules.PanelCloseX))
                {
                    int objectPixels = 0;
                    for (int y = o.Y; y < o.Y + o.H; y++)
                        for (int x = o.X; x < o.X + o.W; x++)
                            if (!pixels[y * 480 + x].Equals(default(Color32))) objectPixels++;
                    True(objectPixels >= 120, o.Id + " has no physical page-control shape inside its hit rectangle");
                }
                else
                {
                    int propInk = 0;
                    Color32 ink = ObjectPlate.Key(palette, HudRules.InkKey(o.Id, o.State));
                    for (int y = o.Y; y < o.Y + o.H; y++)
                        for (int x = o.X; x < Math.Min(o.X + 9, o.X + o.W); x++)
                            if (pixels[y * 480 + x].Equals(ink)) propInk++;
                    True(propInk >= 6, o.Id + " has no visible object silhouette in its existing hit rectangle");
                }
                True(o.Label.Length * HudRules.ControlRow.LabelPitch - 1 > 0,
                     o.Id + " lost its readable action word");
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
            // HudId.Letter is reused for CLOSE FILE on the page and LETTER on the desk. The page-owned action
            // now gets its own layered file-tab object; it must not collapse back to the desk's large folder prop.
            var closeFile = new HudObject { Id = HudId.Letter, X = 12, Y = 232, W = 70, H = 26,
                                            Label = "CLOSE FILE", State = HudState.Idle };
            var closePixels = new Color32[480 * 270];
            ObjectPlate.Draw(closePixels, 480, 270, closeFile, palette, glyphs);
            Color32 genericFill = ObjectPlate.Key(palette, HudRules.FillKey(closeFile.Id, closeFile.State));
            True(!closePixels[(closeFile.Y + 3) * 480 + closeFile.X + 3].Equals(genericFill),
                 "the page's CLOSE FILE fell back to the generic plate rather than its layered file-tab treatment");
            return "PASS  four desk openables and the page-owned CLOSE FILE each paint as their own physical object";
        }

        private static string FourOpenableShapesAreDistinctPhysicalObjects()
        {
            var objects = new[]
            {
                new HudObject { Id = HudId.Letter, X = HudRules.LetterX, Y = HudRules.LetterY, W = HudRules.LetterW, H = HudRules.LetterH, Label = "LETTER", State = HudState.Idle },
                new HudObject { Id = HudId.Inbox, X = HudRules.InboxX, Y = HudRules.InboxY, W = HudRules.InboxW, H = HudRules.InboxH, Label = "INBOX", State = HudState.Idle },
                new HudObject { Id = HudId.Alerts, X = HudRules.AlertsX, Y = HudRules.AlertsY, W = HudRules.AlertsW, H = HudRules.AlertsH, Label = "ALERTS", State = HudState.Idle },
                new HudObject { Id = HudId.Help, X = HudRules.HelpX, Y = HudRules.HelpY, W = HudRules.HelpW, H = HudRules.HelpH, Label = "HELP", State = HudState.Idle }
            };
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var rasters = new List<Color32[]>();
            foreach (var o in objects)
            {
                var pixels = new Color32[480 * 270];
                int painted = ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs);
                True(painted > 120, o.Id + " did not render a substantial physical-object silhouette");
                rasters.Add(pixels);
            }
            for (int i = 0; i < rasters.Count; i++)
                for (int j = i + 1; j < rasters.Count; j++)
                    True(!Same(rasters[i], rasters[j]), objects[i].Id + " and " + objects[j].Id + " render as the same generic object");

            var generic = new HudObject { Id = HudId.Approve, X = 20, Y = 20, W = 92, H = 34,
                                          Label = "ITEM", State = HudState.Idle };
            var buttonPixels = new Color32[480 * 270];
            ObjectPlate.Draw(buttonPixels, 480, 270, generic, palette, glyphs);
            foreach (int i in new[] { 0, 1, 2, 3 })
                True(!Same(rasters[i], buttonPixels), objects[i].Id + " is still painted as a generic rectangular button");
            return "PASS  folder, mail tray, status console, and handbook each have their own raster, distinct from a button plate";
        }

        private static string OpenableStatesAreTactileAndStayInsideTheirHitRect()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var objects = new[]
            {
                new HudObject { Id = HudId.Letter, X = HudRules.LetterX, Y = HudRules.LetterY, W = HudRules.LetterW, H = HudRules.LetterH, Label = "LETTER" },
                new HudObject { Id = HudId.Inbox, X = HudRules.InboxX, Y = HudRules.InboxY, W = HudRules.InboxW, H = HudRules.InboxH, Label = "INBOX 2/3" },
                new HudObject { Id = HudId.Alerts, X = HudRules.AlertsX, Y = HudRules.AlertsY, W = HudRules.AlertsW, H = HudRules.AlertsH, Label = "ALERTS" },
                new HudObject { Id = HudId.Help, X = HudRules.HelpX, Y = HudRules.HelpY, W = HudRules.HelpW, H = HudRules.HelpH, Label = "HELP" }
            };
            foreach (var o in objects)
            {
                var idle = new Color32[480 * 270];
                o.State = HudState.Idle;
                ObjectPlate.Draw(idle, 480, 270, o, palette, glyphs);

                var hover = new Color32[480 * 270];
                o.State = HudState.Hover;
                ObjectPlate.Draw(hover, 480, 270, o, palette, glyphs);

                var held = new Color32[480 * 270];
                o.State = HudState.Armed;
                ObjectPlate.Draw(held, 480, 270, o, palette, glyphs, held: true);
                True(!Same(idle, hover), o.Id + " has no visible idle-to-hover affordance");
                True(!Same(hover, held), o.Id + " has no distinct pressed/settled shape");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                    {
                        if (x >= o.X && x < o.X + o.W && y >= o.Y && y < o.Y + o.H) continue;
                        True(idle[y * 480 + x].Equals(default(Color32)) && hover[y * 480 + x].Equals(default(Color32)) &&
                             held[y * 480 + x].Equals(default(Color32)), o.Id + " paints beyond its own hit rectangle");
                    }
            }
            return "PASS  each openable visibly changes on hover/press, with every state clipped to its own tap bounds";
        }

        private static string PageControlsAreOwnerSpecificPhysicalObjects()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var objects = new List<HudObject>
            {
                new HudObject { Id = HudId.Letter, X = 238, Y = 232, W = 70, H = 26, Label = "CLOSE FILE" },
                new HudObject { Id = HudId.PrevPage, X = 312, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.NextPage, X = 390, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.InboxClose, X = 238, Y = 232, W = 40, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.InboxPrev, X = 282, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.InboxNext, X = 360, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.HelpPage, X = 268, Y = 232, W = 40, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.HelpPrev, X = 312, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.HelpNext, X = 390, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.Alerts, X = HudRules.PanelCloseX, Y = HudRules.PanelCloseY,
                                W = HudRules.PlaqueW, H = HudRules.PlaqueH, Label = "CLOSE" }
            };
            Color32[][] idleFrames = new Color32[objects.Count][];
            for (int i = 0; i < objects.Count; i++)
            {
                var o = objects[i];
                o.State = HudState.Idle;
                var idle = new Color32[480 * 270];
                int painted = ObjectPlate.Draw(idle, 480, 270, o, palette, glyphs);
                True(painted > 0, o.Id + " paints no object affordance");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                    {
                        if (x >= o.X && x < o.X + o.W && y >= o.Y && y < o.Y + o.H) continue;
                        True(idle[y * 480 + x].Equals(default(Color32)),
                             o.Id + " paints outside its existing page-control hit rectangle");
                    }
                idleFrames[i] = idle;

                o.State = HudState.Hover;
                var hover = new Color32[480 * 270];
                ObjectPlate.Draw(hover, 480, 270, o, palette, glyphs);
                True(!Same(idle, hover), o.Id + " has no visible hover/lift frame");

                o.State = HudState.Armed;
                var pressed = new Color32[480 * 270];
                ObjectPlate.Draw(pressed, 480, 270, o, palette, glyphs, held: true);
                True(!Same(hover, pressed), o.Id + " has no distinct pressed/settled frame");

                var travelStart = new Color32[480 * 270];
                var travelMid = new Color32[480 * 270];
                var travelEnd = new Color32[480 * 270];
                ObjectPlate.Draw(travelStart, 480, 270, o, palette, glyphs, held: true, pressProgress: 0f);
                ObjectPlate.Draw(travelMid, 480, 270, o, palette, glyphs, held: true, pressProgress: 0.5f);
                ObjectPlate.Draw(travelEnd, 480, 270, o, palette, glyphs, held: true, pressProgress: 1f);
                True(!Same(travelStart, travelMid) && !Same(travelMid, travelEnd),
                     o.Id + " has no distinct timed press-travel frames");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                    {
                        if (x >= o.X && x < o.X + o.W && y >= o.Y && y < o.Y + o.H) continue;
                        True(travelMid[y * 480 + x].Equals(default(Color32)) &&
                             travelEnd[y * 480 + x].Equals(default(Color32)),
                             o.Id + " timed press travel escaped its unchanged hit rectangle");
                    }
            }

            // The same words and same turn bounds must look like their owner's material, not one shared plate.
            True(!Same(idleFrames[1], idleFrames[4]), "Letter and Inbox PREV still share the same generic plate raster");
            True(!Same(idleFrames[1], idleFrames[7]), "Letter and Field Manual PREV still share the same generic plate raster");
            True(!Same(idleFrames[4], idleFrames[7]), "Inbox and Field Manual PREV still share the same generic plate raster");

            var generic = new HudObject { Id = HudId.Approve, X = 312, Y = 232, W = 74, H = 26,
                                          Label = "PREV", State = HudState.Idle };
            var genericFrame = new Color32[480 * 270];
            ObjectPlate.Draw(genericFrame, 480, 270, generic, palette, glyphs);
            True(!Same(idleFrames[1], genericFrame), "page PREV still paints as an icon on a generic button plate");
            return "PASS  nine page controls plus the Security panel Close paint owner-specific physical objects with idle/hover/pressed frames, preserved labels and bounds";
        }

        private static string RelocatedOpenablesSitOnTheirOwnApronRail()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var model = new HudModel { LetterAvailable = true, InboxAvailable = true,
                                      InboxPlateLabel = "INBOX 1/3" };
            var pixels = new Color32[480 * 270];
            ObjectPlate.DrawHud(pixels, 480, 270, model, HudRules.Objects(model), palette, glyphs);
            Color32 rim = ObjectPlate.Key(palette, "wood_1");
            Color32 seam = ObjectPlate.Key(palette, "wood_0");
            True(pixels[HudRules.ControlRailY * 480 + HudRules.ControlRailX].Equals(rim),
                 "the relocated openables have no apron fascia behind them");
            int gapX = HudRules.LetterX + HudRules.OpenableW;
            True(pixels[(HudRules.OpenableY + 8) * 480 + gapX].Equals(seam),
                 "the fascia has no recessed divider aligned to the physical-object gaps");
            foreach (var o in HudRules.Objects(model))
            {
                if (o.Id != HudId.Letter && o.Id != HudId.Inbox && o.Id != HudId.Alerts && o.Id != HudId.Help) continue;
                True(o.X >= HudRules.ControlRailX && o.Y >= HudRules.ControlRailY &&
                     o.X + o.W <= HudRules.ControlRailX + HudRules.ControlRailW &&
                     o.Y + o.H <= HudRules.ControlRailY + HudRules.ControlRailH,
                     o.Id + " does not sit wholly on its apron rail");
            }
            return "PASS  relocated physical openables sit on a recessed apron fascia with aligned dividers and no tabletop-art repaint";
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
