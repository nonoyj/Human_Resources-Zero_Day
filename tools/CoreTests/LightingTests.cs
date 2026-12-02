// HR//0D -- the light rules, checked without a renderer.
// Assembly: HRZeroDay.Tests
//
// WHY THESE EXIST (v120)
//   Every bug the player reported in this round was a LIGHT bug, and every one of them was arithmetic that
//   nobody had written down: the lamp's pool was centred on its own foot, the tube had no light at all, the
//   menu's hover painted three rows and called it a highlight. A screenshot can catch the next one, but only
//   if somebody looks; these catch it on every build.
//
//   Nothing here needs Unity's renderer. The light is a set of numbers plus a rule about which pixels move,
//   so the numbers and the rule are what is tested.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class LightingTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("lamp_pool_is_under_the_shade", LampPoolIsUnderTheShade);
            yield return Check("lamp_bounce_switches_with_the_lamp", LampBounceSwitchesWithTheLamp);
            yield return Check("tube_has_three_states", TubeHasThreeStates);
            yield return Check("tube_pool_lands_on_the_desk", TubePoolLandsOnTheDesk);
            yield return Check("two_taps_on_touch_only", TwoTapsOnTouchOnly);
            yield return Check("palette_ladder_is_authored", PaletteLadderIsAuthored);
            yield return Check("security_is_a_shape_before_a_number", SecurityIsAShapeBeforeANumber);
            yield return Check("every_hud_colour_key_exists", EveryHudFillKeyExists);
            yield return Check("every_label_reads_on_its_fill", EveryLabelReadsOnItsFill);
            yield return Check("the_tube_lights_every_static_surface", TheTubeLightsEveryStaticSurface);
            yield return Check("the_tube_lights_the_desk_not_the_floor", TheTubeLightsTheDeskNotTheFloor);
            yield return Check("the_menu_lamp_lights_the_desk_objects", TheMenuLampLightsTheDeskObjects);
            // v130.5 (BUG-040). The player's standing rule, as a gate: "make everything that produces light
            // actually make it visible that it produce light by making the objects around it receive its
            // light based on distance." Two checks: one proves every source is worth at least one ramp step
            // at the objects nearest it, the other proves the light FALLS OFF with distance instead of
            // arriving as a flat coat of paint.
            yield return Check("every_light_lands_on_its_neighbours", EveryLightLandsOnItsNeighbours);
            yield return Check("light_falls_off_with_distance", LightFallsOffWithDistance);
            // v130.6 (BUG-046). "Text became hard to see again", three rounds running. The contrast gate
            // above reads the palette FILE; the game paints with a Dictionary that one view was MUTATING.
            // These two hold the dictionary the game actually paints with.
            yield return Check("one_view_cannot_recolour_another", OneViewCannotRecolourAnother);
            yield return Check("every_surface_ink_clears_its_own_fill", EverySurfaceInkClearsItsOwnFill);
            yield return Check("the_lamp_itself_lights_up", TheLampItselfLightsUp);
            yield return Check("the_main_monitor_lights_the_menu_desk", TheMainMonitorLightsTheMenuDesk);
            yield return Check("the_lamp_lights_the_props_where_they_are_drawn", TheLampLightsThePropsWhereTheyAreDrawn);
            // v130.10 (BUG-088). The gate above was GREEN for four rounds while the player kept saying the
            // objects did not change, because it measured the LIGHT VALUE the rule computes. This one
            // measures the only thing he can see: does the object's own pixel move up its own ramp.
            yield return Check("every_prop_pixel_can_take_the_light", EveryPropPixelCanTakeTheLight);
            yield return Check("the_menu_lamp_lights_its_own_objects", TheMenuLampLightsItsOwnObjects);
            yield return Check("the_lamp_halo_switches_with_the_lamp", TheLampHaloSwitchesWithTheLamp);
            yield return Check("the_light_report_can_report_a_change", TheLightReportCanReportAChange);
            yield return Check("every_prop_the_report_names_is_drawn_in_its_own_materials", EveryPropTheReportNamesIsItsOwnInk);
            yield return Check("the_glass_skip_cannot_eat_the_desk", TheGlassSkipCannotEatTheDesk);
            yield return Check("the_lamp_lights_the_desk_band_and_not_the_wall", TheLampLightsTheDeskBandNotTheWall);
        }

        private static string Check(string name, Func<string> body)
        {
            try { return body(); }
            catch (Exception ex) { return "FAIL  " + name + ": " + ex.Message; }
        }

        private static void True(bool ok, string message) { if (!ok) throw new Exception(message); }

        /// <summary>
        /// THE PLAYER'S BUG (v120, request D): "light appears to travel UP from a source below". The lamp's
        /// pool was centred 70 px DOWN the sprite -- at its foot -- with a symmetric radius, so the wall
        /// behind the fixture was the brightest part of the pool and the desk under the shade caught almost
        /// nothing. The light must start at the shade's MOUTH, and the pool must reach the desk surface.
        /// </summary>
        private static string LampPoolIsUnderTheShade()
        {
            // v126 SPLIT THE LAMP IN TWO. Before this, one ellipse had to be both "the cone leaving the
            // shade" and "the pool lying on the desk", so it failed one of them whichever way it was placed:
            // aimed at the desk it lit the lamp's own foot, aimed at the shade it left the desk dark. The cone
            // is now the light leaving the shade -- it must hang BELOW the bulb (sprite rows 8..28, so the
            // mouth is LampY+28) and must not reach the desk, because the desk's own pool does that.
            var cone = MenuLayout.LampLight();
            var pool = MenuLayout.LampBounceLight();
            int mouth = MenuLayout.LampY + 28;
            True(cone.Y > mouth, "the cone is centred above the bulb's mouth -- it lights the wall");
            True(cone.Y - cone.Ry >= MenuLayout.LampY,
                 "the cone reaches above the shade's top -- it is a fog, not a cone");
            True(cone.Strength <= MenuLayout.MaxLift, "the cone adds more than MaxLift steps");
            True(pool.Y + pool.Ry > MenuLayout.DeskY,
                 "the pool never reaches the desk surface -- nothing on the wood can light");
            True(pool.Strength <= MenuLayout.MaxLift, "the pool adds more than MaxLift steps");
            return "PASS  the cone hangs under the shade and the pool lies on the desk";
        }

        private static string TheMenuLampLightsTheDeskObjects()
        {
            var cone = MenuLayout.LampLight();
            var pool = MenuLayout.LampBounceLight();
            // the mug is the leftmost lit object the player points at, the document stack the rightmost
            int mug = 269, docs = 479;   // measured in desk.png: mug x269..294, papers to x479
            True(pool.X - pool.Rx <= mug,
                 "the lamp's pool starts at x" + (pool.X - pool.Rx) + " -- it misses the mug at x" + mug);
            True(pool.X + pool.Rx >= docs,
                 "the lamp's pool ends at x" + (pool.X + pool.Rx) + " -- it misses the papers at x" + docs);
            // it must lie on the wood, not under the desk's front face
            True(pool.Y - pool.Ry < MenuLayout.DeskY + 40,
                 "the lamp's pool is centred below the desk surface -- it is lighting the front face");
            True(pool.Y + pool.Ry <= MenuLayout.DeskY + 60,
                 "the lamp's pool runs off the desk onto the front face");
            // the cone must stay near the fixture: a cone that reaches the middle of the desk is a fog
            True(cone.Rx < 60 && cone.Ry < 80, "the lamp's cone is as wide as the desk -- it is a fog, not a cone");
            // and the object pool must cover more of the desk than the wall pool does
            True(pool.Rx * pool.Ry > cone.Rx * cone.Ry * 1.2,
                 "the pool on the desk is not bigger than the cone on the wall");
            return "PASS  the lamp's pool spans x" + (pool.X - pool.Rx) + ".." + (pool.X + pool.Rx) +
                   " on the desk surface, covering the mug and the papers";
        }

        private static string LampBounceSwitchesWithTheLamp()
        {
            var cone = MenuLayout.LampLight();
            var bounce = MenuLayout.LampBounceLight();
            True(bounce.Y > cone.Y, "the bounce is not below the cone: light does not come off the desk");
            True(bounce.Ry < cone.Ry, "the bounce is as big as the lamp -- a bounce is a skirting, not a lamp");
            True(MenuLayout.IsLampLight(cone) && MenuLayout.IsLampLight(bounce),
                 "the bounce stays lit when the lamp is switched off");
            True(!MenuLayout.IsLampLight(MenuLayout.WindowLight()), "the window's light is treated as the lamp's");
            return "PASS  the lamp is TWO sources and both switch with the fixture";
        }

        /// <summary>
        /// Request E: "it reads as if it is switched off. Turn it on and off over time."
        /// The state is derived, never stored twice: ending -> OFF, walk/summary/menu -> IDLE, else ON.
        /// </summary>
        private static string TubeHasThreeStates()
        {
            True(Game.ScreenLight.StateFor(true, false, false, false) == Game.ScreenState.Off,
                 "the tube stays lit over the ending");
            True(Game.ScreenLight.StateFor(false, true, false, false) == Game.ScreenState.Idle,
                 "the tube burns at full brightness during the after-hours walk");
            True(Game.ScreenLight.StateFor(false, false, true, false) == Game.ScreenState.Idle,
                 "the tube burns at full brightness over the day summary");
            True(Game.ScreenLight.StateFor(false, false, false, false) == Game.ScreenState.On,
                 "the tube is not on during an interview");
            // and the bias: when the desk cannot tell, it must say ON. A dark screen while the player reads
            // is worse than a lit screen in an empty room.
            True(Game.ScreenLight.StateFor(false, false, false, true) == Game.ScreenState.Idle,
                 "a menu over a live desk should leave the tube idle, not blazing");
            True(Game.ScreenLight.FadeSeconds > 0.2f,
                 "the tube comes on instantly -- a CRT that snaps on reads as a sprite being enabled");
            return "PASS  the tube is OFF over the ending, IDLE over the walk, ON at the desk";
        }

        /// <summary>
        /// Request E, the second half: "when ON it must light the desk IN FRONT of it, with a falloff across
        /// the surface". A pool centred on the glass lights the case and the wall; the light has to project
        /// DOWN onto the desk, and the desk rows must be lit harder than the wall rows.
        /// </summary>
        private static string TubePoolLandsOnTheDesk()
        {
            // v127 / composition N: THE MONITOR IS ON THE RIGHT (the player's instruction). This assertion
            // used to demand the emitter be left of centre, which is the OPPOSITE of the approved layout --
            // it would have failed the correct composition. What actually matters is that the glass sits
            // inside the monitor's case, so the case is what the test reads now.
            int glassL = Game.ScreenLight.GlassX - Game.ScreenLight.GlassRx;
            int glassR = Game.ScreenLight.GlassX + Game.ScreenLight.GlassRx;
            True(Game.ScreenLight.GlassX > MenuLayout.W / 2,
                 "the desk's emitter is not on the right, where the monitor stands");
            True(glassL > MenuLayout.W / 2 - 96 && glassR < MenuLayout.W,
                 "the tube's glass is not inside the monitor's case");
            // the projection: the pool's centre must be BELOW the glass and on the desk band, not on the wall
            True(Game.ScreenLight.ProjectY > Game.ScreenLight.GlassY, "the pool is not projected downward");
            True(Game.ScreenLight.ProjectY >= Game.ScreenLight.DeskRow - 10,
                 "the pool is centred on the wall, not on the desk surface in front of it");
            True(Game.ScreenLight.ProjectY + Game.ScreenLight.GlassRy > Game.ScreenLight.DeskRow,
                 "the pool does not reach the desk");
            return "PASS  the tube's pool is projected down onto the desk, away from the wall";
        }

        /// <summary>
        /// Request F: "on mobile, two taps to confirm". A mouse click is a decision; a thumb is not.
        /// </summary>
        private static string TwoTapsOnTouchOnly()
        {
            True(MenuLayout.ConfirmWindow(true) > 0f, "touch has no confirm step: one tap already decides");
            True(MenuLayout.ConfirmWindow(false) == 0f, "a mouse click asks twice -- that is a tax, not a rule");
            True(MenuLayout.TouchConfirmSeconds >= 1f && MenuLayout.TouchConfirmSeconds <= 3f,
                 "the confirm window is " + MenuLayout.TouchConfirmSeconds + " s -- too short to press twice, " +
                 "or so long that a stale row fires");
            return "PASS  a thumb confirms twice, a mouse once";
        }

        /// <summary>
        /// THE BUG THE PLAYER CAUGHT TWICE (v120, second pass). The tube was bound to ONE renderer --
        /// `L_background` -- which is the picture MenuView replaces with its own composition, and which does
        /// not contain the desk's props at all. So the light was baked into a menu backdrop and the desk in
        /// front of the monitor stayed dark. The desk has seven static surfaces and every one of them must be
        /// captured; the applicant is excluded BY NAME because it animates and must stay a sprite.
        /// </summary>
        private static string TheTubeLightsEveryStaticSurface()
        {
            var layout = File.ReadAllText(Path.Combine("unity", "Assets", "Resources", "desk_layout.json"));
            True(layout.Contains("\"applicant\""), "the layout has no applicant layer, so this test is meaningless");
            var src = File.ReadAllText(Path.Combine("unity", "Assets", "Scripts", "Game", "Desk", "ScreenLight.cs"));
            True(src.Contains("layer.id == \"applicant\""), "ScreenLight does not exclude the animated applicant");
            True(src.Contains("root.Find(\"L_\" + layer.id)"), "ScreenLight does not walk the layout's layers");
            True(!src.Contains("Bind(SpriteRenderer background, SpriteRenderer monitor)"),
                 "ScreenLight still takes a single background renderer -- that is the bug");
            // and the desk builder must hand it the layout, not one sprite
            var builder = File.ReadAllText(Path.Combine("unity", "Assets", "Scripts", "Game", "Desk",
                                                         "DeskSceneBuilder.cs"));
            True(builder.Contains("tube.Bind(root, layout)"), "the builder does not bind the tube to the layout");
            return "PASS  the tube lights every static layer of the desk and leaves the applicant alone";
        }

        /// <summary>
        /// THE OTHER HALF OF THE SAME BUG: the pool was anchored at row 172 on a canvas whose desk surface
        /// starts at row 206 in the game's own layout -- above the surface, so the brightest part of the light
        /// landed on the wall/monitor and the wood in front of it stayed dark. The centre must be BELOW the
        /// surface line and inside the canvas.
        /// </summary>
        private static string TheTubeLightsTheDeskNotTheFloor()
        {
            True(Game.ScreenLight.ProjectY > Game.ScreenLight.DeskRow,
                 "the tube's pool is centred above the desk surface (row " + Game.ScreenLight.ProjectY +
                 " vs " + Game.ScreenLight.DeskRow + ") -- it lights the wall, not the desk");
            True(Game.ScreenLight.ProjectY < Game.ScreenLight.CanvasH,
                 "the tube's pool is off the bottom of the canvas");
            True(Game.ScreenLight.ProjectY - Game.ScreenLight.DeskRow < 60,
                 "the pool is centred half a screen below the surface -- it is lighting the floor");
            True(Game.ScreenLight.GlassY < Game.ScreenLight.DeskRow,
                 "the glass is below the desk surface, so the monitor is standing in the floor");
            return "PASS  the pool is on the desk, in front of the tube, and inside the canvas";
        }

        /// <summary>
        /// Request G / docs/89 #7: "prefer shape/bar over raw number". The security score is five cells and
        /// then the digits, and the two must agree at every boundary -- a bar that says 3 while the digits
        /// say 59 is worse than no bar at all.
        /// </summary>
        private static string SecurityIsAShapeBeforeANumber()
        {
            var full = SecurityRules.CornerLine(100);
            var none = SecurityRules.CornerLine(0);
            True(full.StartsWith("SECURITY "), "the corner line does not start with the thing it is about");
            // at zero the line still NAMES itself and still shows five empty cells: silence would be worse
            True(none.StartsWith("SECURITY ") && none.Contains("\u25AF"), "a zero rating shows no empty cells");
            int bars = 0;
            foreach (char c in full) if (c == '\u25AE') bars++;
            True(bars == 5, "a perfect score fills " + bars + " of 5 cells");
            bars = 0;
            foreach (char c in none) if (c == '\u25AE') bars++;
            True(bars == 0, "a zero score fills " + bars + " cells");
            // monotonic: more score can never mean fewer filled cells
            int last = -1;
            for (int score = 0; score <= 100; score += 5)
            {
                int filled = 0;
                foreach (char c in SecurityRules.CornerLine(score)) if (c == '\u25AE') filled++;
                True(filled >= last, "the bar went DOWN from " + (last) + " to " + filled + " at score " + score);
                last = filled;
            }
            return "PASS  the security score is a 5-cell bar before it is a number, and the two agree";
        }

        /// <summary>
        /// A LABEL MUST BE READABLE ON THE THING IT IS PRINTED ON (v130.4, BUG-040).
        ///
        /// The player: "Texts are hardly visible." The cause was not the font -- it was that a stamp pad's
        /// label was painted in `void` (luminance 0.03) on a `cyan_1` fill (0.42), and the readings were
        /// painted in paper over a dark room with a shadow that only appeared next to its own ink. A contrast
        /// rule that is not measured is a preference, so this measures: for every object the HUD draws, the
        /// ink's luminance and the fill's luminance must differ by at least MIN_INK_GAP.
        /// </summary>
        private const double MIN_INK_GAP = 0.30;    // WCAG's 3:1 for large text, expressed as Rec.709 luma

        private static double Luma(int[] c)
        {
            return (0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]) / 255.0;
        }

        private static string EveryLabelReadsOnItsFill()
        {
            string path = Path.Combine("unity", "Assets", "Resources", "palette.json");
            var pal = new Dictionary<string, int[]>();
            using (var doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    var v = e.GetProperty("value");
                    pal[e.GetProperty("key").GetString()] = new[]
                    {
                        v.GetProperty("r").GetInt32(), v.GetProperty("g").GetInt32(), v.GetProperty("b").GetInt32()
                    };
                }
            }

            var worst = 9.0;
            var worstId = "";
            foreach (HudId id in Enum.GetValues(typeof(HudId)))
            {
                foreach (HudState st in Enum.GetValues(typeof(HudState)))
                {
                    // DISABLED is the one state that is allowed to be quiet: "grey means dead" (v126) -- a
                    // pad you cannot use is drawn dark on dark ON PURPOSE, and refusing the click is what tells
                    // the player, not the contrast. The rule under test is about labels the player must read.
                    if (st == HudState.Disabled) continue;
                    string fillKey = HudRules.FillKey(id, st);
                    string inkKey = HudRules.InkKey(id, st);
                    True(pal.ContainsKey(fillKey), "missing fill key " + fillKey + " for " + id);
                    True(pal.ContainsKey(inkKey), "missing ink key " + inkKey + " for " + id);
                    double gap = System.Math.Abs(Luma(pal[inkKey]) - Luma(pal[fillKey]));
                    if (gap < worst) { worst = gap; worstId = id + "/" + st; }
                    True(gap >= MIN_INK_GAP,
                         "the label on " + id + " (" + st + ") is " + inkKey + " on " + fillKey + ": a luma gap " +
                         "of " + gap.ToString("0.00") + ", under the " + MIN_INK_GAP.ToString("0.00") +
                         " a 5x7 font needs at this size -- this is the player's 'texts are hardly visible'");
                }
            }
            return "PASS  every label clears " + MIN_INK_GAP.ToString("0.00") +
                   " luma of its own fill (worst: " + worstId + " at " + worst.ToString("0.00") + ")";
        }

        /// <summary>
        /// EVERY COLOUR KEY THE HUD ASKS FOR MUST EXIST (v130.4, BUG-039).
        ///
        /// The player's screen showed a MAGENTA Continue pad and this warning, once per frame:
        ///   [HR//0D] palette key 'cyan_3' is missing -- painting magenta so it shows
        /// The palette's cyan ramp stopped at cyan_2 while HudRules asked for cyan_3 and cyan_4. Nothing
        /// caught it because the fill tables are strings and the palette is JSON; a string cannot be
        /// type-checked, so it has to be TESTED. This walks every key the three fill tables can return and
        /// asks the published palette whether it is there.
        /// </summary>
        private static string EveryHudFillKeyExists()
        {
            string path = Path.Combine("unity", "Assets", "Resources", "palette.json");
            True(File.Exists(path), "the published palette is missing: " + path);
            var have = new HashSet<string>();
            using (var doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                foreach (var e in doc.RootElement.EnumerateArray())
                    have.Add(e.GetProperty("key").GetString());
            }

            var wanted = new List<string>();
            foreach (HudId id in Enum.GetValues(typeof(HudId)))
            {
                wanted.Add(HudRules.FillKey(id));
                wanted.Add(HudRules.HoverFillKey(id));
                wanted.Add(HudRules.ArmedFillKey(id));
            }
            var missing = new List<string>();
            foreach (var k in wanted)
            {
                if (!have.Contains(k)) missing.Add(k);
            }
            missing.Sort();
            True(missing.Count == 0,
                 "the HUD asks for palette keys the palette does not have (they paint MAGENTA): " +
                 string.Join(", ", missing.ToArray()));
            return "PASS  every colour key the HUD can ask for exists in the palette (" +
                   new HashSet<string>(wanted).Count + " keys)";
        }

        /// <summary>
        /// THE LADDER IS AUTHORED, NOT GUESSED (v120). The desk's light walks a pixel one step up ITS material.
        /// If the ladder were built by sorting the palette by brightness, a cold grey would be "lit" into a
        /// warm cream -- which is exactly what the first preview pass did. `material_N -> material_N+1` comes
        /// from the published palette's own names, and the art gate keeps those names honest.
        /// </summary>
        private static string PaletteLadderIsAuthored()
        {
            string path = Path.Combine("unity", "Assets", "Resources", "palette.json");
            True(File.Exists(path), "the published palette is missing: " + path);
            using (var doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                var byKey = new Dictionary<string, int[]>();
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    var key = e.GetProperty("key").GetString();
                    var v = e.GetProperty("value");
                    byKey[key] = new[] { v.GetProperty("r").GetInt32(), v.GetProperty("g").GetInt32(),
                                         v.GetProperty("b").GetInt32() };
                }
                True(byKey.Count >= 60, "the palette has only " + byKey.Count + " colours");
                // every ramp that exists must be a run of consecutive indices, darkest first
                int ramps = 0;
                foreach (var key in byKey.Keys)
                {
                    if (!key.EndsWith("_0")) continue;
                    ramps++;
                    string stem = key.Substring(0, key.Length - 1);
                    int n = 0;
                    int last = -1;
                    while (byKey.ContainsKey(stem + n))
                    {
                        var c = byKey[stem + n];
                        int lum = (c[0] * 299 + c[1] * 587 + c[2] * 114) / 1000;
                        True(lum >= last, stem + n + " is not brighter than " + stem + (n - 1));
                        last = lum;
                        n++;
                    }
                    True(n >= 3, stem + "0.." + (n - 1) + " has " + n + " steps -- a ramp needs three");
                }
                True(ramps >= 8, "only " + ramps + " ramps in the palette");
            }
            return "PASS  every ramp is a run of consecutive, brightening steps";
        }

        /// <summary>
        /// EVERY LIGHT IS WORTH A RAMP STEP WHERE IT LANDS (v130.5, BUG-040).
        ///
        /// The player's rule, stated as arithmetic: a thing that produces light must make the objects around
        /// it measurably brighter, and brighter BY DISTANCE. The renderer shows a light as an integer number
        /// of palette steps (floor of the sum) plus a dithered fraction. A source that contributes 0.5 steps
        /// at its own centre is invisible -- it turns one pixel in thirty-two up by one step, which is why
        /// the desk lamp was the one fixture the player could not see lighting anything. So: at the object
        /// nearest each source, the source alone must be worth at least one whole step.
        /// </summary>
        private static string EveryLightLandsOnItsNeighbours()
        {
            var rig = LightRig.ForDesk(tubeOn: true, lampOn: true, roomLevel: 1f);
            // WHERE EACH LIGHT IS SUPPOSED TO BE SEEN, on the objects it actually neighbours. A light's target
            // is the thing it exists to make readable -- the lamp's is the wood and the mouse it stands beside,
            // the tube's is the glass and the keyboard in front of it, the clock's is its own face. Sampling the
            // source's own centre (which is what this test used to do) proves nothing: a source is always
            // lit at its own centre.
            var targets = new Dictionary<LightKind, int[]>
            {
                { LightKind.Lamp,   new[] { 366, 189 } },   // the mouse, at the fixture's foot
                // A11 (v130.64): `Glow` used to answer with the lamp's old bounce under the room fill's name.
                // That source is `LampBounce` now, and the two `Glow` sources are the ROOM's: a wash on the
                // wall and a floor fill that ships at zero. Its target is therefore the wall it exists to
                // light, not the keyboard on the wood -- asking a wall wash to reach the wood tests the wrong
                // surface and would have failed a correct rig.
                { LightKind.Glow,   new[] { LightRig.GlowWallX, LightRig.GlowWallY } },   // the wall behind the person
                { LightKind.Tube,   new[] { 300, 190 } },   // the wood in front of the glass
                { LightKind.Clock,  new[] { LightRig.ClockX, LightRig.ClockY } },  // the clock's own face
            };
            string report = "";
            foreach (var src in rig.Sources)
            {
                if (!src.IsOn) continue;
                if (!targets.ContainsKey(src.Kind)) continue;      // the window is the room's cold fill
                var t = targets[src.Kind];
                float c = src.Contribution(t[0], t[1]);
                True(c >= 1.0f,
                     "the " + src.Kind + " light is worth only " + c.ToString("0.00") +
                     " ramp steps at (" + t[0] + "," + t[1] + ") -- under one whole step the renderer cannot " +
                     "show it at all, so the player sees no light landing");
                // and it must reach ZERO somewhere, or it is a flat tint over the whole room
                True(src.Contribution(src.X + 900, src.Y + 400) <= 0.001f,
                     "the " + src.Kind + " light never reaches zero -- it is a coat of paint");
                report += src.Kind + "=" + c.ToString("0.00") + " ";
            }
            return "PASS  every light is at least one step on the thing it exists to light (" + report.Trim() + ")";
        }

        /// <summary>
        /// THE PLAYER'S RULE, STATED AS A SWITCH (v130.5, BUG-040).
        ///
        /// "Make everything that produces light actually make it visible that it produce light by making the
        /// objects around it receive its light based on distance."
        ///
        /// The testable form of that sentence is not "the pool is bright at its centre" -- a wide flat wash
        /// passes that and still looks like tinted paint, and the first version of this check passed a lamp
        /// that lit the far end of the desk as hard as its own foot. It is: SWITCH THE LIGHT AND THE OBJECT
        /// NEXT TO IT MUST CHANGE BY A VISIBLE AMOUNT. The renderer shows a light as whole palette steps (the
        /// floor of the sum) plus a dithered fraction, so the bar is one whole step, and the object nearest
        /// the lamp must gain it while an object across the desk gains less or nothing. Turning it off must
        /// give every one of them back.
        /// </summary>
        private static string LightFallsOffWithDistance()
        {
            var on = LightRig.ForDesk(tubeOn: true, lampOn: true, roomLevel: 1f);
            var off = LightRig.ForDesk(tubeOn: true, lampOn: false, roomLevel: 1f);

            // the objects the desk carries, from ScreenLight.Props -- canvas points on each one
            var spots = new[]
            {
                new { name = "mouse by the lamp", x = 366, y = 189 },   // nearest the lamp at x444
                new { name = "keyboard", x = 304, y = 186 },
                new { name = "forms", x = 127, y = 190 },
                new { name = "coffee mug", x = 56, y = 190 },   // furthest from it
            };

            float nearGain = 0f, farGain = 0f;
            for (int i = 0; i < spots.Length; i++)
            {
                int lit = on.LightAt(spots[i].x, spots[i].y);
                int dark = off.LightAt(spots[i].x, spots[i].y);
                int gain = lit - dark;
                True(gain >= 0, "switching the lamp ON made " + spots[i].name + " DARKER (" +
                                dark + " -> " + lit + " steps)");
                if (i == 0) nearGain = gain;
                if (i == spots.Length - 1) farGain = gain;
            }
            True(nearGain >= 1,
                 "the object nearest the lamp (" + spots[0].name + ") gains " + nearGain +
                 " steps when the lamp is switched on -- less than one whole step is not a visible light");
            // v130.9: the ceiling is the reason this read 2 vs 2 for a whole round. Both ends measured 2 of
            // a 3-step ceiling with the TUBE ON, so the two ends were being compared after both had been
            // clipped against the same wall -- a difference of +1.7 and +0.9 both print as "2", and the
            // distance vanishes into the clamp, not into the art. The lamp's distance is measured with the
            // tube OFF, where nothing is pinned: then the pool under the shade and the bounce at the far end
            // cannot both round to the same step unless the light really is a wash.
            var lampOnlyOn = LightRig.ForDesk(tubeOn: false, lampOn: true, roomLevel: 1f);
            var lampOnlyOff = LightRig.ForDesk(tubeOn: false, lampOn: false, roomLevel: 1f);
            int nearOnly = lampOnlyOn.LightAt(spots[0].x, spots[0].y) - lampOnlyOff.LightAt(spots[0].x, spots[0].y);
            int farOnly = lampOnlyOn.LightAt(spots[spots.Length - 1].x, spots[spots.Length - 1].y) -
                          lampOnlyOff.LightAt(spots[spots.Length - 1].x, spots[spots.Length - 1].y);
            True(nearOnly >= 2,
                 "with the tube off the lamp adds only " + nearOnly + " step(s) at the " + spots[0].name +
                 " -- the light nearest the shade has to be at least two steps or the fixture has no near side");
            True(nearOnly > farOnly,
                 "with the tube off the lamp lights the far end of the desk (" + farOnly +
                 " steps) as hard as the end under the shade (" + nearOnly +
                 ") -- that is a wash, not a light with a distance");
            // and with everything on, switching the lamp must still be VISIBLE on the nearest object, which is
            // the player's actual complaint. Under the ceiling that is one step, and one step is enough.
            True(nearGain >= 1, "with every light on, the lamp's nearest object gains " + nearGain + " step(s)");

            // and the light must be MONOTONIC away from the lamp, so nothing pokes out brighter further off.
            // v130.9: the lamp's wash is its own kind now (LampBounce), not the room fill's Glow -- the
            // fixture owns every source it throws, which is the whole point of the split.
            var pool = on.Find(LightKind.LampBounce);
            float prev = float.MaxValue;
            int y = LightRig.DeskRow + 14;
            for (int dx = 0; dx <= 260; dx += 20)
            {
                float c = pool.Contribution(pool.X - dx, y);
                True(c <= prev + 0.0001f,
                     "the lamp's light got BRIGHTER " + dx + " px away from it (" + prev.ToString("0.000") +
                     " -> " + c.ToString("0.000") + ")");
                prev = c;
            }

            // the TUBE's own switch, on the same rule: the glass in front of it must change
            var tubeOff = LightRig.ForDesk(tubeOn: false, lampOn: true, roomLevel: 1f);
            int woodLit = on.LightAt(300, 190), woodDark = tubeOff.LightAt(300, 190);
            True(woodLit > woodDark,
                 "turning the tube off does not dim the wood in front of it (" + woodLit + " -> " +
                 woodDark + " steps)");

            return "PASS  lamp ON gains " + nearGain + " step(s) at the " + spots[0].name + " and " +
                   farGain + " at the " + spots[spots.Length - 1].name + "; the tube changes the wood by " +
                   (woodLit - woodDark);
        }


        /// <summary>
        /// BUILDING THE LETTER MUST NOT CHANGE THE REST OF THE GAME'S TEXT (v130.6, BUG-046).
        ///
        /// The letter is cream paper and recolours its own ink to near-black. It did that by writing into
        /// `MonitorScreenView.PaletteCached`, the ONE shared dictionary every view reads -- so from scene
        /// build onward the debrief, the HUD, the read-out and the intro all painted near-black text on a dark
        /// panel. The player reported it three rounds running as "text became hard to see again", and every
        /// contrast gate stayed green, because those gates read the palette JSON and this was a runtime
        /// mutation of the dictionary. This check asks the only question that matters: is the shared palette
        /// the same before and after the paper inks are made?
        /// </summary>
        private static string OneViewCannotRecolourAnother()
        {
            var shared = MonitorScreenView.PaletteCopy;      // a fresh copy = what every reader sees
            var before = shared["text"];
            var paper = LetterView.PaperInks(shared);
            var after = shared["text"];                      // UNCHANGED, or the copy is a lie

            True(before.r == after.r && before.g == after.g && before.b == after.b,
                 "making the letter's paper inks changed the shared palette: text " +
                 Describe(before) + " -> " + Describe(after) + " (every other view paints with that)");
            True(paper["text"].r != before.r || paper["text"].g != before.g,
                 "the letter did not get dark ink of its own -- it is still painting light text on cream paper");

            // and the letter's own copy must be a DIFFERENT object, or the next writer wins by accident
            var dedicated = MonitorScreenView.PaletteCopy;
            True(!ReferenceEquals(dedicated, shared), "PaletteCopy handed out the shared dictionary");

            // the answer the player can see: the debrief's body ink must be light on its dark panel
            double panel = Luma(shared["panel"]);
            True(Luma(shared["text"]) - panel >= 0.30,
                 "the debrief body is " + Describe(shared["text"]) + " on " + Describe(shared["panel"]) +
                 " -- a " + (Luma(shared["text"]) - panel).ToString("0.00") + " luma gap, under the 0.30 bar");
            return "PASS  the paper's dark ink stays in the paper's dictionary; text on panel is a " +
                   (Luma(shared["text"]) - panel).ToString("0.00") + " gap";
        }

        /// <summary>
        /// EVERY SURFACE THE GAME PAINTS TEXT ON, MEASURED (v130.6). One row per (surface, ink, fill): the
        /// read-out panel, the CRT glass, a HUD pad, the paper. Each pair is the dictionary the game uses,
        /// not the palette file, so a runtime recolour cannot slip under it again.
        /// </summary>
        private static string EverySurfaceInkClearsItsOwnFill()
        {
            var p = MonitorScreenView.PaletteCopy;
            var paper = LetterView.PaperInks(p);
            // (name, ink, fill) -- the four surfaces the player reads text on, in the shipped colours
            var surfaces = new[]
            {
                new { name = "the read-out body",   ink = p["text"],  fill = p["panel"] },
                new { name = "the read-out label",  ink = p["warn"],  fill = p["panel"] },
                new { name = "the CRT card",        ink = p["text"],  fill = new Color32(0x0b, 0x0e, 0x13, 0xff) },
                new { name = "an idle HUD plaque",  ink = p["white"], fill = p["steel_1"] },
                new { name = "the paper letter",    ink = paper["text"], fill = p["paper"] },
                // ---- AND THE NIGHT'S CARD (v130.19, BUG-097). This list is the whole point of the gate, and
                // the card the player could not read was NOT on it: four surfaces were measured and the one that
                // says FILES ARE BEING ENCRYPTED at 02:14 was not. Each pair below is a pair IncidentCard.Draw
                // uses, key for key -- if the painter changes a key, this row has to change with it.
                new { name = "the night card's body",       ink = p["paper"], fill = p["panel"] },
                new { name = "the night card's clock",      ink = p["warn"],  fill = p["panel"] },
                new { name = "the night card's answer row", ink = p["white"], fill = p["steel_1"] },
                new { name = "the night card's plaque ink", ink = p["void"],  fill = p["warn"] },
                new { name = "the greeting chip",           ink = p["white"], fill = p["panel"] },
            };
            string worst = "";
            double worstGap = 9;
            foreach (var s in surfaces)
            {
                double gap = Math.Abs(Luma(s.ink) - Luma(s.fill));
                if (gap < worstGap) { worstGap = gap; worst = s.name; }
                True(gap >= 0.30, s.name + " is " + Describe(s.ink) + " on " + Describe(s.fill) +
                                  " -- a " + gap.ToString("0.00") + " luma gap, under the 0.30 bar");
            }
            return "PASS  every surface's ink clears 0.30 of its own fill (worst: " + worst + " at " +
                   worstGap.ToString("0.00") + ")";
        }

        private static double Luma(Color32 c)
        {
            return (0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b) / 255.0;
        }

        private static string Describe(Color32 c)
        {
            return "#" + c.r.ToString("x2") + c.g.ToString("x2") + c.b.ToString("x2");
        }

        /// <summary>
        /// THE LAMP ITSELF LIGHTS UP (v130.6). The player: "The lamp itself should light up, the mug, the
        /// forms, the keyboard, the wood does not change."
        ///
        /// The first half of that sentence is a requirement about the FIXTURE: switching a lamp on must make
        /// the lamp visibly brighter, not one shade of brown away. The gate is the halo -- its size, its ramp,
        /// and the fact that its brightest step clears its own background by a real margin.
        /// </summary>
        private static string TheLampItselfLightsUp()
        {
            True(LampView.HaloRamp.Length == 3,
                 "the halo has " + LampView.HaloRamp.Length + " steps; a glow needs three to fall off");
            var p = MonitorScreenView.PaletteCopy;
            double brightest = Luma(p[LampView.HaloRamp[0]]);
            double darkest = Luma(p[LampView.HaloRamp[LampView.HaloRamp.Length - 1]]);
            // the halo is drawn on the wall/room behind the lamp, which is a wall_* or floor_* step
            double wall = Luma(p["wall_1"]);
            True(brightest - wall >= 0.30,
                 "the halo's hottest step is " + (brightest - wall).ToString("0.00") +
                 " over the wall it is drawn on; under 0.30 a glow is a smudge");
            True(brightest > darkest, "the halo's ramp does not fall off: " + brightest.ToString("0.00") +
                                      " at the mouth, " + darkest.ToString("0.00") + " at the rim");
            // and it must be big enough to read as thrown light rather than a rim
            True(LampView.HaloW >= 48 && LampView.HaloH >= 64,
                 "the halo is " + LampView.HaloW + "x" + LampView.HaloH + " -- too small to read as a lit lamp");
            // ---- AND IT MUST BE THIN (v130.7). The player's report on v130.6: "it covers everything around it
            // since its too strong, instead it should be very thin." A glow whose rim is more than a third
            // covered is a painted shape; the fixture's light has to leave the mug and the forms readable.
            True(LampView.HaloRimCoverage <= 6,
                 "the halo's rim covers " + LampView.HaloRimCoverage + "/16 of its band -- that is a fill, not a glow");
            True(LampView.HaloRimCoverage < 16, "the halo's rim is a solid edge");
            // it must not reach across the desk: the mug is at x56 and the lamp at x444
            True(LampView.HaloW <= 80,
                 "the halo is " + LampView.HaloW + " px wide on a 480 px canvas -- it is a second lamp");
            return "PASS  the shade's halo is " + LampView.HaloW + "x" + LampView.HaloH + ", three warm steps, rim " +
                   LampView.HaloRimCoverage + "/16, " + (brightest - wall).ToString("0.00") + " over the wall";
        }

        /// <summary>
        /// THE MAIN MONITOR LIGHTS THE MENU'S DESK (v130.7). The player, after three rounds: "For the menu, I
        /// meant the main monitor to light up and produce light to the surrounding objects."
        ///
        /// The tube's source was one ellipse centred in the middle of the GLASS -- 98 px up the wall from the
        /// desk it was supposed to light -- so the wall around the bezel was lit and the wood under it was not.
        /// This asks the question in the player's terms: with the tube ON, does each object on the menu's desk
        /// get at least one whole ramp step from the tube ALONE, and does switching the tube off take it away?
        /// </summary>
        private static string TheMainMonitorLightsTheMenuDesk()
        {
            var on = LightRig.ForMenu(tubeOn: true, lampOn: true, roomLevel: 1f);
            var off = LightRig.ForMenu(tubeOn: false, lampOn: true, roomLevel: 1f);
            var spots = new[]
            {
                new { name = "the keyboard", x = 330, y = 186 },
                new { name = "the mouse",    x = 432, y = 190 },
                new { name = "the forms",    x = 120, y = 190 },
                new { name = "the cup",      x = 60,  y = 188 },
            };
            string report = "";
            foreach (var s in spots)
            {
                int lit = on.LightAt(s.x, s.y), dark = off.LightAt(s.x, s.y);
                // the tube's own share: (everything on) - (everything but the tube)
                var tube = on.Find(LightKind.Tube);
                float share = tube != null ? tube.Contribution(s.x, s.y) : 0f;
                True(share >= 1f, s.name + " gets " + share.ToString("0.00") + " ramp steps from the tube -- " +
                                  "under one step the main monitor is not lighting it at all");
                True(lit > dark, s.name + " is the same brightness with the tube off (" + lit + " vs " + dark +
                                 " steps) -- switching the monitor must change the desk");
                report += s.name.Replace("the ", "") + "=" + share.ToString("0.00") + " ";
            }
            return "PASS  the main monitor lands a whole step on every object on its desk (" + report.Trim() + ")";
        }

        /// <summary>
        /// THE LAMP LANDS ON THE PROPS, MEASURED AT THE PIXELS THE PROPS OCCUPY (v130.8, BUG-051/053).
        ///
        /// The player switched the lamp twice and saw nothing change. The bake math was right; three of the four
        /// prop rects were not. They had been read off the LAYOUT's prop list, and the slab's own pixels say the
        /// mug is at x 21..46 while the rect said 34..78 -- so the mug's handle sat in shadow and 34 px of empty
        /// wood beside it was "lit". A prop's rect must be the pixels the prop occupies.
        ///
        /// This asks the two questions the player actually asked: is each prop inside the lamp's pool, and does
        /// switching the lamp change each prop by at least one whole ramp step?
        /// </summary>
        private static string TheLampLightsThePropsWhereTheyAreDrawn()
        {
            var on = LightRig.ForDesk(tubeOn: true, lampOn: true, roomLevel: 1f);
            var off = LightRig.ForDesk(tubeOn: true, lampOn: false, roomLevel: 1f);
            var props = new[]
            {
                new { name = "the mug",      x0 = 21,  x1 = 46,  y0 = 170, y1 = 199 },
                new { name = "the forms",    x0 = 96,  x1 = 158, y0 = 176, y1 = 204 },
                new { name = "the keyboard", x0 = 262, x1 = 345, y0 = 176, y1 = 195 },
                new { name = "the mouse",    x0 = 356, x1 = 369, y0 = 172, y1 = 188 },
                new { name = "the wood",     x0 = 380, x1 = 420, y0 = 180, y1 = 200 },
            };
            string report = "";
            foreach (var p in props)
            {
                int cx = (p.x0 + p.x1) / 2, cy = (p.y0 + p.y1) / 2;
                float lit = on.LightAt(cx, cy), dark = off.LightAt(cx, cy);
                True(lit - dark >= 1f, p.name + " gains only " + (lit - dark).ToString("0.00") +
                                       " ramp steps when the lamp is switched -- under one step it cannot be seen");
                report += p.name.Replace("the ", "") + "+" + (lit - dark).ToString("0.0") + " ";
            }
            // v130.9 (BUG-087): and the CONE must land on NONE of them. The player's console said the fixture
            // "lands on 0..3 of them" while it was counting baked SURFACES; the cone is the light that belongs
            // to the wall behind the lamp, and if it ever moves a step on an object the fixture is back to
            // lighting its own background. Asserted by name so the log cannot grow with the tube again.
            var cone = on.ConeLight();
            foreach (var p in props)
            {
                int cx = (p.x0 + p.x1) / 2, cy = (p.y0 + p.y1) / 2;
                float byCone = cone == null ? 0f : cone.Contribution(cx, cy);
                True(byCone < 0.05f, "the lamp's cone reaches " + p.name + " at (" + cx + "," + cy + ") by " +
                                     byCone.ToString("0.00") + " -- that is the fixture lighting the wall, not the wood");
            }
            return "PASS  the lamp lands a whole step on every prop at the pixel it is drawn (" + report.Trim() +
                   ") and its cone lands on none of them";
        }

        /// <summary>
        /// BUG-088, and the reason four rounds of green gates did not help (v130.10).
        ///
        /// The player: "the lamp now lights itself up and the table side but not the objects around it." He was
        /// right, and the numbers were right too -- the rig really did add +2 steps at the mouse. What was
        /// wrong is that a STEP IS NOT A LIGHT unless the pixel can take it. `ScreenLight.Lift` walks a pixel
        /// up `PaletteLadder.Up`, a colour -> one-step-brighter table; a pixel already at the TOP of its ramp
        /// has no entry, the walk stops on the first step, and the pixel does not move. The keyboard's top face
        /// is `steel_2`, which WAS the last step of steel, and the mug's body was `cup_1` of a three-step cup.
        /// So the props the player was told to watch could not brighten, while the wood beside them -- four
        /// steps of room under its own top face -- visibly climbed. "The lamp lights the desk but not the
        /// objects" was a missing MATERIAL, and no amount of light tuning could ever have fixed it.
        ///
        /// The rule this holds: every material a prop is DRAWN in must have a step above it in the same
        /// ladder the desk's light walks. Anything at the top of its ramp is a pixel the light cannot reach,
        /// no matter what the rig says.
        /// </summary>
        private static string EveryPropPixelCanTakeTheLight()
        {
            // 1. the ladder, as PaletteLadder builds it: MenuLayout.Ramps first, then the `material_N` names.
            var pal = new Dictionary<string, int[]>();
            using (var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine("unity", "Assets", "Resources", "palette.json"))))
            {
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    var v = e.GetProperty("value");
                    pal[e.GetProperty("key").GetString()] = new[]
                    {
                        v.GetProperty("r").GetInt32(), v.GetProperty("g").GetInt32(), v.GetProperty("b").GetInt32()
                    };
                }
            }
            var up = new Dictionary<string, string>();
            for (int i = 0; i < MenuLayout.Ramps.GetLength(0); i++)
            {
                string a = MenuLayout.Ramps[i, 0], b = MenuLayout.Ramps[i, 1];
                if (!pal.ContainsKey(a) || !pal.ContainsKey(b))
                    True(false, "the light's ladder names '" + a + "' -> '" + b + "', and one of them is not " +
                                "in palette.json -- a rung that does not exist");
                if (!up.ContainsKey(a)) up[a] = b;
            }
            foreach (var k in pal.Keys)
            {
                int cut = k.LastIndexOf('_');
                if (cut <= 0) continue;
                int n;
                if (!int.TryParse(k.Substring(cut + 1), out n)) continue;
                string nxt = k.Substring(0, cut) + "_" + (n + 1);
                if (pal.ContainsKey(nxt) && !up.ContainsKey(k)) up[k] = nxt;
            }

            // 2. the colours each prop is actually drawn in, read off the slab the desk is painted into. The
            //    slab's own row 0 is canvas row 170 (DeskRow), which is how the prop rects were measured in
            //    v130.8 -- same file, same rule.
            var slabPath = Path.Combine("art", "kit", "desk", "desk_slab_M.png");
            True(File.Exists(slabPath), "the desk slab is missing: " + slabPath);
            int w, h;
            var rgb = PngRgb(slabPath, out w, out h);
            var byRgb = new Dictionary<int, string>();
            foreach (var kv in pal) byRgb[(kv.Value[0] << 16) | (kv.Value[1] << 8) | kv.Value[2]] = kv.Key;

            var props = new[]
            {
                new { name = "the coffee",   x = 21,  w = 26, top = 170, h = 30 },
                new { name = "the forms",    x = 96,  w = 63, top = 176, h = 29 },
                new { name = "the keyboard", x = 262, w = 84, top = 176, h = 20 },
                new { name = "the mouse",    x = 356, w = 14, top = 172, h = 17 },
            };
            string report = "";
            foreach (var pr in props)
            {
                int total = 0, frozen = 0;
                string worst = "";
                for (int y = pr.top - 170; y < Math.Min(h, pr.top - 170 + pr.h); y++)
                {
                    for (int x = pr.x; x < Math.Min(w, pr.x + pr.w); x++)
                    {
                        int packed = rgb[y * w + x];
                        string key;
                        if (!byRgb.TryGetValue(packed, out key)) continue;   // off-palette: never lit, by rule
                        total++;
                        if (!up.ContainsKey(key))
                        {
                            frozen++;
                            if (worst.IndexOf(key) < 0) worst += key + " ";
                        }
                    }
                }
                True(total > 0, pr.name + " has no palette pixels at all in its rect -- the rect is wrong " +
                                 "(palette " + pal.Count + " keys, decoded " + w + "x" + h + ", first pixel " +
                                 rgb[0].ToString("X6") + ")");
                int pct = (int)Math.Round(100.0 * (total - frozen) / total);
                True(pct >= 60, pr.name + " can only take the light on " + pct + "% of its pixels: " +
                                 (total - frozen) + " of " + total + " are at the TOP of their own ramp (" +
                                 worst.Trim() + ") and cannot climb a step. That is the lamp lighting the desk " +
                                 "and not the objects -- the material has no step for the light to land on.");
                report += pr.name.Replace("the ", "") + " " + pct + "% ";
            }
            return "PASS  every prop can take a step up its own ramp where it is drawn (" + report.Trim() + ")";
        }


        /// <summary>
        /// BUG-089 (v130.10). The player, for the fifth round: "the menu lamp still lights up background instead
        /// of desk space... the lamp lights itself and the table side but not the objects around it."
        ///
        /// This is the MENU's version of `every_prop_pixel_can_take_the_light`, and it exists because the tests
        /// were green while his screen was wrong. `the_menu_lamp_lights_the_desk_objects` asked whether the pool's
        /// ELLIPSE covered the mug and the papers -- a question about a rectangle in a header file. It passed for
        /// two rounds while the sprite drawn at those coordinates did not change when the lamp was switched,
        /// because two different things were eating the light:
        ///
        ///   1. the fixture. The cone's core sat inside the 56x132 lamp sprite, so the most-lit object in the
        ///      room was the lamp: "it lights itself."
        ///   2. the tube's CASE. MenuView skipped the CRT's case rect (260x186 from row 10) where it meant its
        ///      GLASS (228x152 from row 22), which swallowed 20 rows of desk and 64 px of keyboard. "Not the
        ///      objects around it" was, pixel for pixel, the keyboard and the wood in front of the monitor.
        ///
        /// So the assertion is the same shape as the desk's and the same shape as the player's complaint: for
        /// every object on the menu's desk, does switching the lamp change the pixels THE OBJECT IS DRAWN IN?
        /// Read off `menu/desk.png` (the sprite the front door blits at (0,150)), through MenuLayout's own rects,
        /// with the same two facts the runtime uses -- the ladder the light walks, and the two rects that are
        /// sources rather than surfaces.
        /// </summary>
        private static string TheMenuLampLightsItsOwnObjects()
        {
            var pal = new Dictionary<string, int[]>();
            using (var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine("unity", "Assets", "Resources", "palette.json"))))
            {
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    var v = e.GetProperty("value");
                    pal[e.GetProperty("key").GetString()] = new[]
                    {
                        v.GetProperty("r").GetInt32(), v.GetProperty("g").GetInt32(), v.GetProperty("b").GetInt32()
                    };
                }
            }
            // THE SHIPPED LADDER, not a copy of it (v130.11, BUG-090). This used to build its own table --
            // declared rungs first, then any `material_N -> material_(N+1)` it could infer from the json -- which
            // made the gate STRICTLY MORE OPTIMISTIC than the game: the inference found rungs the runtime never
            // had, so the gate lit props the painter could not. The gate now calls MenuLayout.Ladder(), the same
            // function MenuView.UpTable() calls, and fails loudly if a declared rung will not resolve.
            string firstBad;
            int missing = MenuLayout.LadderMissing(pal.ContainsKey, out firstBad);
            True(missing == 0, missing + " of the ladder's " + MenuLayout.Ramps.GetLength(0) + " rungs do not " +
                                "resolve against the shipped palette (first: " + firstBad + "). Those materials " +
                                "are pixels the light can never move, which is BUG-090.");
            var up = MenuLayout.Ladder(pal.ContainsKey);
            var byRgb = new Dictionary<int, string>();
            foreach (var kv in pal) byRgb[(kv.Value[0] << 16) | (kv.Value[1] << 8) | kv.Value[2]] = kv.Key;

            string path = Path.Combine("art", "kit", "menu", "desk.png");
            True(File.Exists(path), "the menu's desk sprite is missing: " + path);
            int w, h;
            var rgb = PngRgb(path, out w, out h);

            // the objects, as the sprite draws them (desk.png is blitted at (0,150), so its own row 0 is canvas
            // row 150 and these are canvas coordinates, which is what every MenuLayout rect is in)
            var props = new[]
            {
                new { name = "the mug",      x = 269, w = 26, top = 165, h = 41 },
                new { name = "the keyboard", x = 300, w = 64, top = 186, h = 20 },
                new { name = "the mouse",    x = 366, w = 16, top = 176, h = 17 },
                new { name = "the papers",   x = 430, w = 50, top = 176, h = 36 },
            };
            var lights = MenuLayout.Lights();
            int x0, y0, fw, fh;
            var inLamp = LampInk(out x0, out y0, out fw, out fh);
            string report = "";
            foreach (var pr in props)
            {
                int drawn = 0, lit = 0;
                for (int y = pr.top; y < Math.Min(h + 150, pr.top + pr.h); y++)
                {
                    for (int x = pr.x; x < Math.Min(w, pr.x + pr.w); x++)
                    {
                        int packed = rgb[(y - 150) * w + x];
                        if (packed == 0) continue;                        // transparent: not the object
                        string key;
                        if (!byRgb.TryGetValue(packed, out key)) continue;  // off-palette: never lit, by rule
                        drawn++;
                        if (!up.ContainsKey(key)) continue;                 // at the top of its ramp: frozen
                        // the two rects that are SOURCES, not surfaces (MenuView.Light skips both)
                        if (x >= MenuLayout.GlassX && x < MenuLayout.GlassX + MenuLayout.GlassW &&
                            y >= MenuLayout.GlassY && y < MenuLayout.GlassY + MenuLayout.GlassH) continue;
                        if (Ink(inLamp, x0, y0, w, x, y)) continue;
                        // and the lamp's own reach, summed the way Light() sums it, lamp on and lamp off
                        if (LiftAt(lights, x, y, true) > LiftAt(lights, x, y, false)) lit++;
                    }
                }
                True(drawn > 0, pr.name + " has no palette pixels where it is drawn -- the rect is wrong " +
                                 "(decoded " + w + "x" + h + ")");
                int pct = (int)Math.Round(100.0 * lit / drawn);
                True(pct >= 25, "switching the menu lamp changes only " + pct + "% of " + pr.name + " (" + lit +
                                " of " + drawn + " px). The pool nominally covers it, but no light reaches the " +
                                "pixels it is drawn in -- this is the player's \"not the objects around it\".");
                report += pr.name.Replace("the ", "") + " " + pct + "% ";
            }
            return "PASS  switching the menu lamp moves every object on the desk where it is drawn (" + report.Trim() + ")";
        }




        /// <summary>
        /// BUG-091 (v130.12): "0 of 2908 surface px moved" was produced by a line that could not say anything
        /// else. The counter incremented when `once != lifted`, and `once` had been ASSIGNED to `lifted` one
        /// statement earlier, so the two differed only if the assignment had not happened. A measurement that
        /// cannot fail is not a measurement; this one is the reason the round before it looked like a fix and
        /// its console line looked like a total failure.
        ///
        /// The rule, in the only form a test can hold: the token that counts a move must compare against the
        /// colour the pixel HELD BEFORE the pass, and it must be incremented inside the pass.
        /// </summary>
        private static string TheLightReportCanReportAChange()
        {
            string src = File.ReadAllText(Path.Combine("unity", "Assets", "Scripts", "Game", "Interaction",
                                                       "MenuView.cs"));
            int i = src.IndexOf("private void Light()", StringComparison.Ordinal);
            True(i >= 0, "MenuView.Light() not found");
            int end = src.IndexOf("private bool MovedAt(", i, StringComparison.Ordinal);
            True(end > i, "the end of Light() not found");
            string body = src.Substring(i, end - i);

            True(body.Contains("Color32 before = _room[idx];"),
                 "Light() does not capture the colour the pixel held before the pass, so it cannot say whether " +
                 "the pass changed anything. That is exactly BUG-091.");
            int cmp = body.IndexOf("if (!Same(once, before))", StringComparison.Ordinal);
            True(cmp > 0, "the moved-pixel counter is not comparing the result against the colour BEFORE the " +
                          "pass; comparing it against anything the pass itself computed can only report zero.");
            True(body.IndexOf("movedPx++", cmp, StringComparison.Ordinal) > 0,
                 "movedPx is not incremented at the comparison");
            True(!body.Contains("!Same(once, lifted)"),
                 "the counter still compares the result to the value it overwrote -- it can never move");

            // ...and the props it names must be counted IN the pass, not sampled afterwards
            True(body.Contains("famInk[fam]++"), "no per-prop ink is counted in the pass");
            True(body.Contains("famMoved[fam]++"), "no per-prop movement is counted in the pass");
            return "PASS  Light() counts the write, not the intent, and counts it per prop";
        }

        /// <summary>
        /// The four names in the console line were sampled at four fixed points, and at the shipped art those
        /// points are the mug (right), a keyboard key, THE DESK BEHIND THE MOUSE, and the red REJECT STAMP.
        /// "papers NO" was a report about a rubber stamp, which has no rung above it and never will.
        ///
        /// The rule now: a prop is the INK of its own ramp, every pixel of it, and no stock name may be
        /// reported through a colour that belongs to something else -- or the line must say so.
        /// </summary>
        private static string EveryPropTheReportNamesIsItsOwnInk()
        {
            string src = File.ReadAllText(Path.Combine("unity", "Assets", "Scripts", "Game", "Interaction",
                                                       "MenuView.cs"));
            True(!src.Contains("MovedAt(up, lights, 282, 188)"),
                 "the console line still samples the mug at one fixed point");
            True(!src.Contains("MovedAt(up, lights, 373, 184)"),
                 "the console line still samples the mouse at (373,184), which the shipped desk draws as WOOD");
            True(!src.Contains("MovedAt(up, lights, 454, 193)"),
                 "the console line still samples the papers at (454,193), which the shipped desk draws as the " +
                 "REJECT STAMP -- an emitter with no rung above it");
            True(src.Contains("SharedWith("), "the line cannot say when two props are drawn in the same colours");

            // and the families it names must be real ramp keys
            foreach (var fam in new[] { "Cup", "Key", "MouseKey", "Paper" })
            {
                int at = src.IndexOf("public static readonly string[] " + fam, StringComparison.Ordinal);
                True(at > 0, "Movers." + fam + " is missing");
            }
            // the mouse and the keyboard really are the same colours in the raster; the report must admit it
            // the overlap is OFFSET: key_1 is mouse_0's colour and key_2 is mouse_1's, because the mouse's ramp
            // starts one steel step higher. Any cross-index match counts.
            var dup = 0;
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    int[] a, b;
                    if (!Pal.TryGetValue("mouse_" + i, out a)) continue;
                    if (!Pal.TryGetValue("key_" + j, out b)) continue;
                    if (a[0] == b[0] && a[1] == b[1] && a[2] == b[2]) dup++;
                }
            }
            True(dup > 0, "expected the mouse and key ramps to share colours; if they no longer do, the " +
                          "shared-colour note can be simplified");
            return "PASS  the line names props by their own ink, and admits when two props share a colour";
        }

        /// <summary>
        /// BUG-091 (v130.12), the last of the three. The glass is a SOURCE and must never be lit -- that part
        /// was right. But it was skipped as a RECTANGLE, GlassY..GlassY+GlassH = rows 22..174, while the desk
        /// layer is blitted at y=150 and drawn after the CRT. Rows 150..174 of that rectangle are DESK, and the
        /// mug's base and the keyboard's top row are inside them: 5,472 px of desk that could never take a
        /// step, in the exact place the player was looking.
        ///
        /// It is skipped by the glass's own reveal now. This holds the arithmetic that made it visible: the
        /// rectangle really does extend below the desk's top edge, so a future round cannot quietly put it back.
        /// </summary>
        private static string TheGlassSkipCannotEatTheDesk()
        {
            int glassBottom = MenuLayout.GlassY + MenuLayout.GlassH;
            True(glassBottom > MenuLayout.DeskY,
                 "if the glass rectangle no longer reaches the desk, this check can be retired");
            string src = File.ReadAllText(Path.Combine("unity", "Assets", "Scripts", "Game", "Interaction",
                                                       "MenuView.cs"));
            True(src.Contains("AtGlassInk(x, y)"), "Light() does not skip the glass by its ink");
            True(!src.Contains("y >= MenuLayout.GlassY && y < MenuLayout.GlassY + MenuLayout.GlassH) continue;"),
                 "Light() still skips the glass as a RECTANGLE, which eats " +
                 "desk rows " + MenuLayout.DeskY + ".." + glassBottom);

            // and the sprite it reads must be there, or the fallback is the rectangle again
            string p = Path.Combine("art", "kit", "menu", "crt.png");
            True(File.Exists(p), "menu/crt.png is missing, so the glass would fall back to its rectangle");
            return "PASS  the glass is skipped as its ink: rows " + MenuLayout.DeskY + ".." + glassBottom +
                   " of desk are a surface again";
        }

        /// <summary>
        /// BUG-090 (v130.11): "the lamp lights itself and the table side but not the objects". Half of that
        /// sentence was a LAYER PROBLEM: the lamp's warm halo was baked into the one glow sprite, and a glow is
        /// resolved from a COLOUR -- the runtime had no way to ask whether the lamp was on, so pressing K took
        /// the light off the wood and left the halo burning on the wall and the desk. The table side was
        /// painted, not lit, and could not be switched off.
        ///
        /// The lamp's halo is now its own sprite (MenuLayout.GlowSprites, last entry), and this holds the two
        /// things that must be true of it: it is a separate layer, and the runtime skips it when the lamp is off.
        /// </summary>
        private static string TheLampHaloSwitchesWithTheLamp()
        {
            var names = MenuLayout.GlowSprites;
            True(names.Length >= 2, "there is only one glow layer (" + names.Length + "), so the lamp's halo " +
                                    "cannot be switched off separately from the window's and the tube's");
            var lampGlow = names[names.Length - 1];
            True(lampGlow == "menu/lamp_glow", "the last glow layer is '" + lampGlow + "', which is not the " +
                                               "lamp's: the runtime treats the LAST entry as the switchable one");
            True(MenuLayout.GlowPos.Length >= names.Length, "GlowPos has " + MenuLayout.GlowPos.Length +
                                                           " entries for " + names.Length + " sprites");
            // ...and the sprite must ship, or Glow() silently draws nothing for it
            string p = Path.Combine("art", "kit", lampGlow + ".png");
            True(File.Exists(p), "the lamp's halo sprite is missing: " + p);
            int w, h;
            PngRgb(p, out w, out h);
            True(w == MenuLayout.W && h == MenuLayout.H, "the lamp's halo is " + w + "x" + h +
                                                         ", not the canvas (" + MenuLayout.W + "x" + MenuLayout.H + ")");
            // and it must contain the lamp's warm bands at all, or the layer is an empty file that switches
            var rgb = PngRgb(p, out w, out h);
            var byRgb = new Dictionary<int, int>();
            foreach (var k in new[] { "amber_1", "amber_2", "amber_3", "amber_4" })
            {
                int[] v;
                if (Pal.TryGetValue(k, out v)) byRgb[(v[0] << 16) | (v[1] << 8) | v[2]] = 1;
            }
            int warm = 0;
            for (int i = 0; i < rgb.Length; i++) if (byRgb.ContainsKey(rgb[i])) warm++;
            True(warm > 400, "the lamp's halo carries only " + warm + " warm px -- it would be invisible when the " +
                             "lamp is switched on");
            return "PASS  the lamp's halo is its own " + w + "x" + h + " layer (" + warm + " warm px) and it " +
                   "switches with the fixture";
        }

        /// <summary>
        /// BUG-090 (v130.11), the shape half. "Menu lamp still lights up background instead of desk space."
        ///
        /// Five rounds of tuning ellipses never fixed this because the answer was never an ellipse: the halo was
        /// a distance transform from the shade's mouth, i.e. a fog that grows in every direction including UP the
        /// wall. This asserts the shape the player asked for, on the shipped sprite, in his nouns: with the lamp
        /// on, most of what changes is the DESK BAND, and the wall above it changes least.
        /// </summary>
        private static string TheLampLightsTheDeskBandNotTheWall()
        {
            int w, h;
            var rgb = PngRgb(Path.Combine("art", "kit", "menu", "lamp_glow.png"), out w, out h);
            var warmKeys = new Dictionary<int, int>();
            var order = new[] { "amber_1", "amber_2", "amber_3", "amber_4" };
            for (int i = 0; i < order.Length; i++)
            {
                int[] v;
                if (Pal.TryGetValue(order[i], out v)) warmKeys[(v[0] << 16) | (v[1] << 8) | v[2]] = i;
            }
            int fx0, fy0, fw, fh;
            var inLamp = LampInk(out fx0, out fy0, out fw, out fh);
            int band = 0, above = 0, below = 0, fixture = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!warmKeys.ContainsKey(rgb[y * w + x])) continue;
                    // the fixture is its INK, not its box (BUG-089): the lamp's bounding box also contains the
                    // wood either side of its base and the papers behind its pole, and counting those as
                    // "lighting itself" would be the same rect-instead-of-pixels mistake that cost two rounds.
                    // the EMISSIVE step is the bulb itself, painted: a lit pixel on a bulb is the bulb, not a
                    // surface the light landed on. Every LIFT band on the fixture is still a failure.
                    if (warmKeys[rgb[y * w + x]] < 3 &&
                        Ink(inLamp, MenuLayout.LampX, MenuLayout.LampY, fw, x, y)) { fixture++; continue; }
                    if (y >= MenuLayout.DeskTopY && y <= MenuLayout.DeskEdgeY) band++;
                    else if (y < MenuLayout.DeskTopY) above++;
                    else below++;
                }
            }
            int total = band + above + below + fixture;
            True(total > 0, "the lamp's halo is empty");
            True(fixture == 0, fixture + " px of the lamp's halo land ON the fixture -- it is lighting itself, " +
                                    "which is the first half of the player's sentence");
            int pctBand = (int)Math.Round(100.0 * band / total);
            True(pctBand >= 55, "only " + pctBand + "% of the lamp's halo lands on the desk band (rows " +
                                MenuLayout.DeskTopY + ".." + MenuLayout.DeskEdgeY + "); " + above + " px is above " +
                                "it, on the wall and the monitor stack. That is the background the player keeps " +
                                "telling us to stop lighting.");
            True(above <= total * 0.30, above + " px of the lamp's halo is above the desk band (" +
                                        (int)Math.Round(100.0 * above / total) + "%) -- a lamp with a shade " +
                                        "throws DOWN");
            return "PASS  the lamp's halo is on the desk band: " + pctBand + "% of it in rows " +
                   MenuLayout.DeskTopY + ".." + MenuLayout.DeskEdgeY + ", " + above + " px above, " + fixture +
                   " px on itself";
        }

        private static Dictionary<string, int[]> _pal;

        /// <summary>The shipped palette, decoded once. Key -> rgb.</summary>
        private static Dictionary<string, int[]> Pal
        {
            get
            {
                if (_pal != null) return _pal;
                _pal = new Dictionary<string, int[]>();
                using (var doc = JsonDocument.Parse(File.ReadAllText(
                           Path.Combine("unity", "Assets", "Resources", "palette.json"))))
                {
                    foreach (var e in doc.RootElement.EnumerateArray())
                    {
                        var v = e.GetProperty("value");
                        _pal[e.GetProperty("key").GetString()] = new[]
                        {
                            v.GetProperty("r").GetInt32(), v.GetProperty("g").GetInt32(), v.GetProperty("b").GetInt32()
                        };
                    }
                }
                return _pal;
            }
        }

        /// <summary>
        /// The lamp's painted pixels, as canvas coordinates (v130.10, BUG-089).
        ///
        /// The skip in MenuView needs to know where the FIXTURE is, and a rectangle cannot say that: the lamp is
        /// a 30 px shade at rows 62..90, a 2 px pole, and a 34 px base at rows 109..181. Its bounding box is
        /// also, unavoidably, the place where the papers are drawn -- the stack runs right, the pole is in front
        /// of it -- so skipping the box starves 34% of the papers. This reads the sprite instead. Every rect in
        /// this project that has stood in for an object's pixels has eventually starved the pixels next to it.
        /// </summary>
        private static bool[] LampInk(out int x0, out int y0, out int w, out int h)
        {
            int sw, sh;
            var sprite = PngRgb(Path.Combine("art", "kit", "menu", "lamp.png"), out sw, out sh);
            x0 = MenuLayout.LampX; y0 = MenuLayout.LampY; w = sw; h = sh;
            var ink = new bool[sw * sh];
            for (int i = 0; i < sprite.Length; i++) ink[i] = sprite[i] != 0;   // PngRgb packs RGB; a transparent
                                                                              // pixel packs to 0 and cannot be
                                                                              // a palette colour, so this is the
                                                                              // sprite's alpha
            return ink;
        }

        /// <summary>Is canvas (x,y) one of the fixture's own painted pixels?</summary>
        private static bool Ink(bool[] ink, int x0, int y0, int w, int x, int y)
        {
            int sx = x - x0, sy = y - y0;
            return sy >= 0 && sx >= 0 && sy < ink.Length / w && sx < w && ink[sy * w + sx];
        }

        /// <summary>
        /// The ramp steps Light() adds at one pixel, dither and all: the sum of the sources' falloffs, the 2x2
        /// ordered pattern splitting the fraction, clamped to MaxLift. Written out here rather than approximated,
        /// because a gate that uses floor() where the painter uses floor()+dither measures a different picture --
        /// the same false-FAIL trap as the zlib decoder. Lamp on and lamp off are the same call with the lamp's
        /// own two sources dropped.
        /// </summary>
        private static int LiftAt(MenuLayout.LightSource[] all, int x, int y, bool lampOn)
        {
            double lift = 0;
            foreach (var L in all)
            {
                bool isLamp = MenuLayout.IsLampLight(L);
                if (isLamp && !lampOn) continue;
                double dx = (x - L.X) / (double)L.Rx, dy = (y - L.Y) / (double)L.Ry;
                double r = Math.Sqrt(dx * dx + dy * dy);
                if (r >= 1.0) continue;
                lift += Math.Pow(1.0 - r, L.Falloff) * L.Strength;
            }
            int add = (int)Math.Floor(lift);
            double frac = lift - add;
            int pat = (x & 1) + ((y & 1) << 1);
            if (frac > 0.62) add += 1;
            else if (frac > 0.30 && pat < 2) add += 1;
            return Math.Min(add, MenuLayout.MaxTotalLift);
        }

        /// <summary>Just enough PNG to read an 8-bit RGB(A) file: the slab is drawn by our own generator.</summary>
        private static int[] PngRgb(string path, out int w, out int h)
        {
            var bytes = File.ReadAllBytes(path);
            int pos = 8, width = 0, height = 0, colourType = 6;
            var idat = new System.IO.MemoryStream();
            while (pos + 8 <= bytes.Length)
            {
                int len = (bytes[pos] << 24) | (bytes[pos + 1] << 16) | (bytes[pos + 2] << 8) | bytes[pos + 3];
                string type = "" + (char)bytes[pos + 4] + (char)bytes[pos + 5] + (char)bytes[pos + 6] + (char)bytes[pos + 7];
                if (type == "IHDR")
                {
                    width = (bytes[pos + 8] << 24) | (bytes[pos + 9] << 16) | (bytes[pos + 10] << 8) | bytes[pos + 11];
                    height = (bytes[pos + 12] << 24) | (bytes[pos + 13] << 16) | (bytes[pos + 14] << 8) | bytes[pos + 15];
                    colourType = bytes[pos + 17];
                }
                else if (type == "IDAT") idat.Write(bytes, pos + 8, len);
                else if (type == "IEND") break;
                pos += 12 + len;
            }
            w = width; h = height;
            int bpp = colourType == 6 ? 4 : 3;
            // PNG's IDAT is a ZLIB stream, not raw deflate: it carries a 2-byte header and an Adler-32 tail.
            // `.NET 6` and later ship ZLibStream, which is exactly that; DeflateStream would have decoded
            // garbage and the gate would have reported every prop as "not in the palette" -- a false FAIL is
            // as useless as a false PASS, so the first version of this helper is why the gate now says how
            // many palette keys it loaded and what colour it read at pixel zero.
            byte[] raw;
            idat.Position = 0;
            using (var z = new System.IO.Compression.ZLibStream(idat, System.IO.Compression.CompressionMode.Decompress))
            using (var plain = new System.IO.MemoryStream())
            {
                z.CopyTo(plain);
                raw = plain.ToArray();
            }
            var outPx = new int[width * height];
            var line = new byte[width * bpp];
            var prev = new byte[width * bpp];
            int p = 0;
            for (int y = 0; y < height && p < raw.Length; y++)
            {
                byte filter = raw[p++];
                for (int i = 0; i < line.Length && p < raw.Length; i++) line[i] = raw[p++];
                for (int i = 0; i < line.Length; i++)
                {
                    int a = i >= bpp ? line[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0;
                    int v = line[i];
                    if (filter == 1) v += a;
                    else if (filter == 2) v += b;
                    else if (filter == 3) v += (a + b) / 2;
                    else if (filter == 4)
                    {
                        int pp = a + b - c, pa = Math.Abs(pp - a), pb = Math.Abs(pp - b), pc = Math.Abs(pp - c);
                        v += (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : c);
                    }
                    line[i] = (byte)(v & 0xFF);
                }
                for (int x = 0; x < width; x++)
                    outPx[y * width + x] = (line[x * bpp] << 16) | (line[x * bpp + 1] << 8) | line[x * bpp + 2];
                Array.Copy(line, prev, line.Length);
            }
            return outPx;
        }
    }
}
