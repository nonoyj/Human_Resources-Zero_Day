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
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    public static class InputPathTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("pointer_conversion_needs_no_camera", PointerConversionNeedsNoCamera);
            yield return Check("pointer_conversion_hits_all_four_corners", PointerConversionHitsAllFourCorners);
            yield return Check("pointer_conversion_agrees_with_the_hit_test", PointerConversionAgreesWithHitTest);
            yield return Check("a_centre_press_lands_in_the_middle_of_the_page", ACentrePressLandsInTheMiddle);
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
        /// Screen y is DOWN from the top (the Input System's convention); canvas y here is UP from the
        /// bottom (the layout's). Getting this backwards puts every hover on the mirrored control, which
        /// looks like "the pads are in the wrong place" and is really one sign.
        /// </summary>
        private static void PointerConversionHitsAllFourCorners()
        {
            const int w = 1920, h = 1080;
            var topLeft = GameInputRouter.ScreenPointToCanvasForTest(0f, 0f, w, h);
            True(Near(topLeft.X, 0f) && Near(topLeft.Y, 270f),
                 "screen top-left must be canvas (0, 270); got (" + topLeft.X + ", " + topLeft.Y + ")");
            var bottomRight = GameInputRouter.ScreenPointToCanvasForTest(w, h, w, h);
            True(Near(bottomRight.X, 480f) && Near(bottomRight.Y, 0f),
                 "screen bottom-right must be canvas (480, 0); got (" + bottomRight.X + ", " +
                 bottomRight.Y + ")");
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
                        new PixelPoint(sx / w, 1f - sy / h), canvas);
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

        private static bool Near(float a, float b) { return Math.Abs(a - b) < 0.51f; }
    }
}
