// HR//0D -- THE POINTER NEVER DEPENDS ON A CAMERA (v130.40, BUG-152).
//
// The player: "The console is repeatedly spamming this and I can't hover or tap anything in the screen."
// The cause was not the spam. It was GameInputRouter.ToCanvas, which began
//
//     var cam = Camera.main;
//     if (cam == null) { x = y = -1; return; }
//
// `Camera.main` is the enabled camera TAGGED MainCamera. This project built its camera with
// `new GameObject("Main Camera")` and never set the tag, so Camera.main was null, every pointer position
// became -1, and the `if (px >= 0)` guards downstream dropped every hover and every click. The room drew
// perfectly, because the camera COMPONENT was real -- which is why this looked like "input is broken"
// rather than "the camera has no tag".
//
// These tests hold the two halves of the fix:
//   A. the conversion is a PROPORTION of a 480x270 canvas and therefore needs no camera at all;
//   B. the game's screen->canvas conversion agrees with HotspotHitTest, which every other pointer path in
//      the router already calls -- one conversion, not two.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    public static class InputPathTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("pointer_conversion_needs_no_camera", PointerConversionNeedsNoCamera);
            yield return Check("p6_reference_viewport_profiles_round_trip", P6ReferenceViewportProfilesRoundTrip);
            yield return Check("pointer_conversion_hits_all_four_corners", PointerConversionHitsAllFourCorners);
            yield return Check("pointing_at_a_row_lights_that_same_row", PointingAtARowLightsThatSameRow);
            yield return Check("pointing_at_a_drawn_pixel_on_a_wide_window_lands_on_it", PointingAtADrawnPixelOnAWideWindowLandsOnIt);
            yield return Check("the_letterbox_is_not_the_canvas", TheLetterboxIsNotTheCanvas);
            yield return Check("pointer_conversion_agrees_with_the_hit_test", PointerConversionAgreesWithHitTest);
            yield return Check("a_centre_press_lands_in_the_middle_of_the_page", ACentrePressLandsInTheMiddle);
            yield return Check("rapid_next_action_is_not_globally_debounced", RapidNextActionIsNotGloballyDebounced);
            yield return Check("world_taps_reach_applicant_hotspots_without_hud_ids", WorldTapsReachApplicantHotspots);
        }

        private static string Check(string name, Action test)
        {
            try { test(); return "PASS  " + name; }
            catch (Exception e) { return "FAIL  " + name + ": " + e.Message; }
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        /// <summary>
        /// The published conversion, at a window far from 16:9 -- and it must still return a point ON the
        /// page. If a future round reintroduces a camera lookup that can return nothing, this is the caller
        /// that fails first, because the router's -1 sentinel is unreachable from here.
        /// </summary>
        private static void PointerConversionNeedsNoCamera()
        {
            var shapes = new[,] { { 1920, 1080 }, { 1280, 720 }, { 480, 270 }, { 2560, 1080 }, { 800, 600 } };
            for (int i = 0; i < shapes.GetLength(0); i++)
            {
                int w = shapes[i, 0], h = shapes[i, 1];
                var p = GameInputRouter.ScreenPointToCanvasForTest(w * 0.5f, h * 0.5f, w, h);
                True(p.X >= 0f && p.X <= 480f, "x off the page at " + w + "x" + h + ": " + p.X);
                True(p.Y >= 0f && p.Y <= 270f, "y off the page at " + w + "x" + h + ": " + p.Y);
            }
        }

        /// <summary>
        /// ---- BUG-165, AND WHY THIS TEST USED TO PASS WHILE THE GAME WAS MIRRORED -------------------
        ///
        /// This gate previously asserted "screen top-left is canvas (0, 270)". That assertion is true only
        /// if you feed it a screen y measured DOWN from the top. `Mouse.current.position.ReadValue()` is y
        /// UP from the BOTTOM -- Unity documents it as "screen pixels from the bottom left corner, like
        /// Input.mousePosition", and Input.mousePosition as "the bottom-left of the screen or window is at
        /// (0,0)". So the test was hand-feeding the conversion the opposite convention to the one the game
        /// receives, the conversion flipped it a second time, and the two wrongs cancelled INSIDE THE TEST
        /// while the live game stayed mirrored.
        ///
        /// The corners are therefore asserted from the ENGINE's origin now: (0,0) is the BOTTOM-left.
        /// </summary>
        private static void PointerConversionHitsAllFourCorners()
        {
            const int w = 1920, h = 1080;
            var bottomLeft = GameInputRouter.ScreenPointToCanvasForTest(0f, 0f, w, h);
            True(Near(bottomLeft.X, 0f) && Near(bottomLeft.Y, 0f),
                 "screen (0,0) is the BOTTOM-left, so it must be canvas (0, 0); got (" + bottomLeft.X +
                 ", " + bottomLeft.Y + ")");
            var topRight = GameInputRouter.ScreenPointToCanvasForTest(w, h, w, h);
            True(Near(topRight.X, 480f) && Near(topRight.Y, 270f),
                 "screen (w,h) is the TOP-right, so it must be canvas (480, 270); got (" + topRight.X +
                 ", " + topRight.Y + ")");
            // and the mirrored pair, because a flip is symmetric and a sign error is not
            var topLeft = GameInputRouter.ScreenPointToCanvasForTest(0f, h, w, h);
            True(Near(topLeft.X, 0f) && Near(topLeft.Y, 270f),
                 "screen (0,h) is the TOP-left, so it must be canvas (0, 270); got (" + topLeft.X + ", " +
                 topLeft.Y + ")");
            var bottomRight = GameInputRouter.ScreenPointToCanvasForTest(w, 0f, w, h);
            True(Near(bottomRight.X, 480f) && Near(bottomRight.Y, 0f),
                 "screen (w,0) is the BOTTOM-right, so it must be canvas (480, 0); got (" + bottomRight.X +
                 ", " + bottomRight.Y + ")");
        }

        /// <summary>
        /// ---- THE GATE THAT WOULD HAVE CAUGHT BUG-165 -----------------------------------------------
        ///
        /// Point at each row of the front door the way the ENGINE reports the pointer, and demand that the
        /// row which lights up is the row that is DRAWN there. Nothing is hand-flipped: the drawn rect comes
        /// from MenuLayout (y down from the top), the screen y comes from the same rect converted to the
        /// engine's y-up origin, and the only code between them is the router's own conversion plus the
        /// menu's own RowAt.
        ///
        /// Under the old double flip this fails on rows 0 and 3 outright: the top row is looked for 78 px
        /// above the canvas centre and the pointer is mirrored 78 px below it, where there is no row at all.
        /// </summary>
        private static void PointingAtARowLightsThatSameRow()
        {
            const int w = 1920, h = 1080, rows = 4;
            for (int row = 0; row < rows; row++)
            {
                // the middle of the row's pill, as drawn: MenuLayout's own arithmetic, y down from the top
                int drawnY = MenuLayout.PillTop + row * MenuLayout.PillStep + MenuLayout.PillStep / 2;
                int drawnX = MenuLayout.PillX + MenuLayout.PillW / 2;
                // the screen point a player would be pointing at to be on that drawn pixel, in the
                // engine's origin: y up from the bottom of the window
                float screenX = drawnX * (float)w / 480f;
                float screenY = (270f - drawnY) * (float)h / 270f;

                var p = GameInputRouter.ScreenPointToCanvasForTest(screenX, screenY, w, h);
                int got = MenuLayout.RowAt((int)Math.Round(p.X), (int)Math.Round(270f - p.Y), rows);
                True(got == row,
                     "pointing at the drawn row " + row + " (canvas y down " + drawnY + " -> screen y up " +
                     (int)screenY + ") lit row " + got + " instead; the pointer is mirrored about the " +
                     "canvas's centre line");
            }
        }

        /// <summary>A proportion is a proportion: the game's own path and the shared hit test must agree
        /// at every one of a grid of points, or one of them is a second copy of the arithmetic.</summary>
        private static void PointerConversionAgreesWithHitTest()
        {
            const int w = 1366, h = 768;
            var canvas = new PixelRect(0f, 0f, 480f, 270f);
            for (int ix = 0; ix <= 8; ix++)
            {
                for (int iy = 0; iy <= 8; iy++)
                {
                    float sx = w * ix / 8f, sy = h * iy / 8f;
                    var mine = GameInputRouter.ScreenPointToCanvasForTest(sx, sy, w, h);
                    var shared = HotspotHitTest.ScreenToCanvasNdc(
                        new PixelPoint(sx / w, sy / h), canvas);   // y UP: the engine's origin
                    True(Near(mine.X, shared.X) && Near(mine.Y, shared.Y),
                         "the router and the hit test disagree at screen (" + sx + ", " + sy + "): (" +
                         mine.X + ", " + mine.Y + ") vs (" + shared.X + ", " + shared.Y + ")");
                }
            }
        }

        private static void ACentrePressLandsInTheMiddle()
        {
            var p = GameInputRouter.ScreenPointToCanvasForTest(960f, 540f, 1920, 1080);
            True(Near(p.X, 240f) && Near(p.Y, 135f),
                 "the centre of the window must be the centre of the 480x270 page; got (" + p.X + ", " +
                 p.Y + ")");
        }

        /// <summary>
        /// Applicant hits are in the world layer, not the HUD's HudId table. A short press that starts and ends
        /// in the room must therefore reach DispatchPointer, while holds, drags, and transitions onto a HUD pad
        /// remain rejected.
        /// </summary>
        private static void WorldTapsReachApplicantHotspots()
        {
            True(PointerRules.IsWorldTap(false, 0f, 0f, 0.12f),
                 "a short bare-room press/release should reach the applicant hotspot hit test");
            True(PointerRules.IsWorldTap(false, PointerRules.PressSlopCanvasPx, 0f, 0.12f),
                 "a small hand wobble should still reach the world interaction");
            True(!PointerRules.IsWorldTap(true, 0f, 0f, 0.12f),
                 "a press that ends on a HUD object must not leak into the world");
            True(!PointerRules.IsWorldTap(false, PointerRules.PressSlopCanvasPx * 2f, 0f, 0.12f),
                 "a drag across the room must not activate an unrelated hotspot");
            True(!PointerRules.IsWorldTap(false, 0f, 0f, PointerRules.TapSeconds),
                 "a hold must not activate a world interaction");
        }

        /// <summary>
        /// ---- THE GATE FOR BUG-166: A POINTER MUST LAND WHERE THE RENDERER PUT THE PIXEL --------------
        ///
        /// The player: "the left side of the screen the cursor is off to the right, the right side of the
        /// screen, the cursor is off to the left." Zero in the middle, growing both ways with opposite signs:
        /// a SCALE error, not a flip.
        ///
        /// The camera fits the WHOLE canvas and letterboxes the slack (BUG-044's contain rule). On a window
        /// that is not 16:9 the canvas is therefore drawn INSIDE the window with bars, and a conversion that
        /// treats the window as the canvas stretches every pointer position.
        ///
        /// The expected screen position is computed HERE, from the camera's own published numbers, and then
        /// checked against the camera stub as well -- so this gate cannot agree with a broken stub, and it does
        /// not trust the shipped conversion to prove itself.
        /// </summary>
        private static void PointingAtADrawnPixelOnAWideWindowLandsOnIt()
        {
            foreach (var win in new[] { new[] { 1920, 1080 }, new[] { 1280, 720 }, new[] { 2000, 900 },
                                        new[] { 2560, 1080 }, new[] { 1000, 700 }, new[] { 1600, 1200 } })
            {
                int w = win[0], h = win[1];
                var cam = BuildCamera(w, h);
                // the camera's own numbers, turned into screen px by hand
                float visW = cam.orthographicSize * cam.aspect * 2f;      // world units across the view
                float visH = cam.orthographicSize * 2f;
                float canvasW = 480f / 16f, canvasH = 270f / 16f;
                float barX = (visW - canvasW) * 0.5f;                     // world units of empty view, one side
                float barY = (visH - canvasH) * 0.5f;

                for (int cy = 0; cy <= 270; cy += 30)
                {
                    for (int cx = 0; cx <= 480; cx += 40)
                    {
                        float sxHand = (barX + cx / 16f) / visW * w;
                        float syHand = (barY + cy / 16f) / visH * h;
                        // 1. the stub's projection must agree with that arithmetic
                        var shot = cam.WorldToScreenPoint(new Vector3(cx / 16f, cy / 16f, 0f));
                        True(Math.Abs(shot.x - sxHand) < 1.5f && Math.Abs(shot.y - syHand) < 1.5f,
                             "the camera stub disagrees with the camera's own geometry at " + w + "x" + h + ": " +
                             "canvas (" + cx + ", " + cy + ") should project to (" + sxHand.ToString("0.0") +
                             ", " + syHand.ToString("0.0") + "), the stub says (" + shot.x.ToString("0.0") +
                             ", " + shot.y.ToString("0.0") + ")");
                        // 2. the shipped conversion must name that same canvas pixel back
                        var got = GameInputRouter.ScreenPointToCanvasForTest(sxHand, syHand, w, h);
                        True(Math.Abs(got.X - cx) <= 1.01f && Math.Abs(got.Y - cy) <= 1.01f,
                             "at " + w + "x" + h + ": canvas pixel (" + cx + ", " + cy + ") is drawn at screen (" +
                             sxHand.ToString("0") + ", " + syHand.ToString("0") + ") but the pointer conversion " +
                             "calls it (" + got.X.ToString("0.0") + ", " + got.Y.ToString("0.0") + ") -- off by " +
                             (got.X - cx).ToString("0.0") + " px in x. The camera letterboxes the canvas and the " +
                             "pointer is using the whole window.");
                    }
                }
            }
            Camera.main = null;      // a static: leaving it set would silently change every test after this
        }

        /// <summary>
        /// The bars are NOT the canvas. On a wide window a point inside the letterbox must not read as an
        /// INTERIOR canvas pixel -- that stretch is the whole bug. The shared hit test clamps, so the honest
        /// assertion is "it clamps to the canvas's own edge", not "it goes negative".
        /// </summary>
        private static void TheLetterboxIsNotTheCanvas()
        {
            const int w = 2000, h = 900;
            var cam = BuildCamera(w, h);
            var rect = GameInputRouter.CanvasRectOnScreen(w, h);
            True(rect.X > 1f && rect.X + rect.Width < w - 1f,
                 "on a 2000x900 window the canvas is drawn inside the window (bars on both sides); the rect " +
                 "came back as x " + rect.X.ToString("0.0") + " width " + rect.Width.ToString("0.0"));
            var bar = GameInputRouter.ScreenPointToCanvasForTest(rect.X - 5f, h / 2f, w, h);
            True(bar.X < 1f, "a point 5 px into the left letterbox must clamp to the canvas's left edge, not " +
                 "land inside the canvas; got x " + bar.X.ToString("0.0"));
            var left = GameInputRouter.ScreenPointToCanvasForTest(rect.X, h / 2f, w, h);
            True(Math.Abs(left.X) < 1.01f, "the canvas's drawn left edge must be canvas x 0; got " +
                 left.X.ToString("0.0"));
            GC.KeepAlive(cam);
            Camera.main = null;      // same reason as above
        }

        private static void RapidNextActionIsNotGloballyDebounced()
        {
            string source = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs");
            True(source.Contains("IsDuplicateDispatch(screenPoint)"),
                 "the live release path does not call the frame/position duplicate guard");
            True(!source.Contains("PressDebounceSeconds") && !source.Contains("_lastPressAt"),
                 "the old elapsed-time global debounce still blocks a legitimate immediate applicant-2 tap");
            int helper = source.IndexOf("private void HudClick(Vector2 screenPoint)", StringComparison.Ordinal);
            int bodyEnd = source.IndexOf("public const int DuplicateDispatchFrameWindow", helper, StringComparison.Ordinal);
            True(helper >= 0 && bodyEnd > helper, "cannot locate HudClick debounce ownership boundary");
            string hudClick = source.Substring(helper, bodyEnd - helper);
            True(!hudClick.Contains("IsDuplicateDispatch") && !hudClick.Contains("Time.unscaledTime"),
                 "HudClick is still suppressing an action invoked from DispatchPointer itself");
        }

        /// <summary>
        /// P6's named reference shapes. Assert the rendered contain rect and pointer round-trip together;
        /// this remains a CPU/stub geometry check, not a device or Unity Player test.
        /// </summary>
        private static void P6ReferenceViewportProfilesRoundTrip()
        {
            var profiles = new[]
            {
                new[] { 1920, 1080, 0, 0, 1920, 1080 },
                new[] { 2000, 900, 200, 0, 1600, 900 },
                new[] { 1600, 1200, 0, 150, 1600, 900 }
            };
            int oldW = Screen.width, oldH = Screen.height;
            Camera oldMain = Camera.main;
            try
            {
                foreach (var profile in profiles)
                {
                    int w = profile[0], h = profile[1];
                    BuildCamera(w, h);
                    var rect = GameInputRouter.CanvasRectOnScreen(w, h);
                    True(Near(rect.X, profile[2]) && Near(rect.Y, profile[3]) &&
                         Near(rect.Width, profile[4]) && Near(rect.Height, profile[5]),
                         "unexpected centered canvas rect at " + w + "x" + h + ": (" + rect.X + ", " +
                         rect.Y + ", " + rect.Width + ", " + rect.Height + ")");

                    float[,] samples = { { 0f, 0f }, { 240f, 135f }, { 480f, 270f },
                                         { 72f, 198f }, { 408f, 54f } };
                    for (int i = 0; i < samples.GetLength(0); i++)
                    {
                        float sx = rect.X + samples[i, 0] * rect.Width / 480f;
                        float sy = rect.Y + samples[i, 1] * rect.Height / 270f;
                        var canvas = GameInputRouter.ScreenPointToCanvasForTest(sx, sy, w, h);
                        True(Near(canvas.X, samples[i, 0]) && Near(canvas.Y, samples[i, 1]),
                             "pointer round-trip failed at " + w + "x" + h + " canvas (" +
                             samples[i, 0] + ", " + samples[i, 1] + "); got (" + canvas.X + ", " + canvas.Y + ")");
                    }
                }
            }
            finally
            {
                Screen.width = oldW; Screen.height = oldH; Camera.main = oldMain;
            }
        }

        /// <summary>The camera, built exactly as DeskSceneBuilder.ConfigureCamera builds it.</summary>
        private static Camera BuildCamera(int w, int h)
        {
            int sw = Screen.width, sh = Screen.height;
            Screen.width = w; Screen.height = h;
            var cam = new GameObject("probe-camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            if (cam.transform == null) cam.transform = new Transform();   // the stub's AddComponent news the type
            cam.transform.position = new Vector3(480f / (2f * 16f), 270f / (2f * 16f), -10f);
            cam.orthographic = true;
            cam.aspect = w / (float)h;
            float fitByHeight = 270f / (2f * 16f);
            float fitByWidth = 480f / (2f * 16f * cam.aspect);
            cam.orthographicSize = Math.Max(fitByHeight, fitByWidth);
            Camera.main = cam;
            // Screen stays at the window under test: Unity's projection reads Screen, and restoring it here
            // would make the stub project into the wrong window while the gate checked the right one.
            GC.KeepAlive(sw); GC.KeepAlive(sh);
            return cam;
        }

        private static bool Near(float a, float b) { return Math.Abs(a - b) < 0.51f; }
    }
}
