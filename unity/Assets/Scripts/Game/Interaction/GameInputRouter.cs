// HR//0D -- touch/mouse/keyboard input for the first playable minute.
// Assembly: HRZeroDay.Game
//
// Uses the NEW Input System only (docs/02-tech-stack.md). Hotspot picking uses an orthographic
// screen-to-world conversion instead of the EventSystem: the scene has 2D colliders but no Canvas,
// and this keeps pointer handling identical in the Editor, on a phone and in a player build.
// All gameplay actions are delegated to DeskBootstrap; this file owns no rules.
using HRZeroDay.Core.Rules;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace HRZeroDay.Game.Interaction
{
    public sealed class GameInputRouter : MonoBehaviour
    {
        /// <summary>The layout's canvas. Every hit test in the game is expressed in these pixels.</summary>
        private const int ReferenceWidth = 480;
        private const int ReferenceHeight = 270;
        private const float ReferencePpu = 16f;

        public DeskBootstrap bootstrap;
        // Mouse capture plus two independent finger captures let one thumb hold MOVE while another taps ACT.
        private int _walkPointerControl;
        private Vector2 _walkPointerStart;
        private float _walkPointerStartedAt;
        private struct WalkTouchCapture
        {
            public int FingerId;
            public int Control;
            public Vector2 Start;
            public float StartedAt;
            public bool Active;
        }
        private WalkTouchCapture _walkTouchA, _walkTouchB;

        private void Awake()
        {
            if (bootstrap == null) bootstrap = GetComponent<DeskBootstrap>();
            if (bootstrap == null) bootstrap = FindFirstObjectByType<DeskBootstrap>();
        }

        /// <summary>
        /// THE pointer conversion. Every pointer path in this file goes through this ONE function (v130.43,
        /// BUG-165); before that, five call sites each inlined their own copy of the arithmetic.
        ///
        /// ---- WHAT `screenPixels` IS, IN ONE SENTENCE ------------------------------------------------
        /// It is whatever `Mouse.current.position.ReadValue()` returns, UNCHANGED: screen pixels with
        /// (0,0) at the BOTTOM-left and y increasing UP.
        ///
        /// That single fact is the whole bug. Unity's docs describe the Input System mouse position as
        /// "in screen pixels from the bottom left corner, like Input.mousePosition", and `Input.mousePosition`
        /// is documented as "the bottom-left of the screen or window is at (0,0)". This file used to treat
        /// the value as if it were y DOWN from the TOP and flipped it again -- twice. ReadValue gives y up;
        /// the old code mirrored it; the artists paint y down and the painters flip once on their way to the
        /// texture. Do that arithmetic and the pointer lands on the object mirrored about the canvas's
        /// horizontal centre line. Two things hid it:
        ///
        ///   1. THE FRONT DOOR'S ROWS SIT AT canvas y 90..149, CENTRED ON THE MIDDLE OF A 270 px SCREEN
        ///      (MenuLayout.PillTop = 92, bands run to PillTop + count * PillStep = 148; the canvas centre is
        ///      135). A flip about y = 135 maps that band 92..148 almost exactly onto itself. So rows hovered
        ///      in a scrambled order and the ERROR LOOKED SMALL, while everything away from the centre --
        ///      the lamp, the keyboard, the pads in the corners -- was blatantly mirrored. That is the
        ///      player's report: "everything does not match my mouse location", "hovering goes up as I go
        ///      down".
        ///   2. THE GATES AGREED WITH THE CODE, NOT WITH THE ENGINE. `ScreenPointToCanvasForTest` does
        ///      `1f - screenY/sh`, so a test that wants "screen top-left is canvas (0, 270)" passes a
        ///      TOP-DOWN screen y and gets the answer it asserted. Feeding it `ReadValue`'s actual y-up value
        ///      gives the mirrored answer instead. A second, independent copy of the arithmetic is exactly
        ///      how a gate stays green while the game is wrong (the shape of BUG-050 and BUG-161).
        ///
        /// So: ONE function, ONE truth, and it is fed `ReadValue()` with nothing done to it.
        /// </summary>
        public static PixelPoint ScreenToCanvas(UnityEngine.Vector2 screenPixels, int screenW, int screenH)
        {
            return ScreenToCanvas(screenPixels, screenW, screenH, CanvasRectOnScreen(screenW, screenH));
        }

        /// <summary>Screen pixels -> canvas pixels, given EXACTLY where the canvas is drawn on screen.</summary>
        public static PixelPoint ScreenToCanvas(UnityEngine.Vector2 screenPixels, int screenW, int screenH,
                                                PixelRect canvasOnScreen)
        {
            if (canvasOnScreen.Width < 1f || canvasOnScreen.Height < 1f)
                canvasOnScreen = CanvasRectOnScreen(screenW, screenH);
            // (0,0) bottom-left, y UP -- the same origin as the canvas. Position and scale, no flip.
            return HotspotHitTest.ScreenToCanvasNdc(
                new PixelPoint((screenPixels.x - canvasOnScreen.X) / canvasOnScreen.Width,
                               (screenPixels.y - canvasOnScreen.Y) / canvasOnScreen.Height),
                new PixelRect(0f, 0f, ReferenceWidth, ReferenceHeight));
        }

        /// <summary>
        /// ---- WHERE THE 480x270 CANVAS IS DRAWN, AND WHY THAT IS NOT THE WHOLE WINDOW (v130.44, BUG-166)
        ///
        /// THE PLAYER, WITH THE EXACT GEOMETRY OF THE ANSWER:
        ///     "the left side of the screen the cursor is off to the right, the right side of the screen, the
        ///      cursor is off to the left."
        ///     "The background tv screens and lamp is not, cursor has to be in right side."
        ///
        /// That is not a flip. A flip is symmetric and reverses; this is an error that is ZERO in the middle and
        /// GROWS BOTH WAYS with opposite signs, which is what multiplying by the wrong SCALE does. And it was
        /// measured, not guessed (probe, 2000x900 window):
        ///
        ///     mouse px     0 | router 0   | drawn at -60 | off by +60 px
        ///     mouse px  1000 | router 240 | drawn at 240 | off by   0 px   <- the centre is always right
        ///     mouse px  2000 | router 480 | drawn at 540 | off by -60 px
        ///
        /// WHY. `DeskSceneBuilder.ConfigureCamera` fits the WHOLE canvas and lets the slack fall OUTSIDE it
        /// (Bug 044's "contain" rule, and it is right -- the room must never be cropped). On a window that is not
        /// 16:9 that slack is real world the canvas does not cover:
        ///
        ///     orthographicSize = max(270/2/16, 480/2/16/aspect)     -> 8.4375 at 16:9, 8.4375 at 16:10
        ///     for a 2000x900 window: visible 37.5 world units, canvas 30 -> 7.5 units (120 px) of empty world,
        ///     60 px of it on each side.
        ///
        /// v130.43's conversion was a pure PROPORTION of the window, so it assumed the canvas filled the window.
        /// The renderer letterboxes; the pointer did not. Every pointer position was therefore stretched from
        /// the window onto the canvas, and the error is exactly what the player described.
        ///
        /// This function asks Unity where the canvas's bottom-left corner is on screen and how big it is drawn,
        /// by projecting the canvas's own corners -- the SAME camera that draws it -- so the two cannot drift.
        /// A 16:9 window gives back the whole window and changes nothing.
        /// </summary>
        public static PixelRect CanvasRectOnScreen(int screenW, int screenH)
        {
            int w = Mathf.Max(1, screenW), h = Mathf.Max(1, screenH);
            var cam = Camera.main;
            // No camera (a headless gate, or a moment before GameBoot builds one): the proportion is the only
            // answer available, and it is the RIGHT answer whenever the window is 16:9.
            if (cam == null || !cam.orthographic || cam.orthographicSize <= 0f)
                return new PixelRect(0f, 0f, w, h);

            float ppu = ReferencePpu;
            float canvasW = ReferenceWidth, canvasH = ReferenceHeight;
            // the canvas's own corners in world space: PixelsToUnits puts bottom-left at (0,0) and the canvas
            // spans width/ppu by height/ppu (DeskSceneBuilder.PixelsToUnits, same maths, same ppu).
            var bl = cam.WorldToScreenPoint(new Vector3(0f, 0f, 0f));
            var tr = cam.WorldToScreenPoint(new Vector3(canvasW / ppu, canvasH / ppu, 0f));
            float rw = tr.x - bl.x, rh = tr.y - bl.y;
            if (rw <= 1f || rh <= 1f)
                return new PixelRect(0f, 0f, w, h);   // a degenerate projection is never worth trusting
            return new PixelRect(bl.x, bl.y, rw, rh);
        }

        /// <summary>
        /// Screen pixels -> the rects the RULES use: canvas px, 480x270, **y DOWN from the top**.
        ///
        /// Two conventions live in this game and both are correct: the collision maths and the players'
        /// page coordinates are y UP (HotspotHitTest, DeskLayout anchors, PixelsToUnits), while every
        /// authored rect the rules consult -- MenuLayout's pills, HudObject's plates, the page art -- is
        /// y DOWN from the top. This wrapper is the single, explicit place the two meet. Anything that
        /// reaches a `Contains`/`RowAt`/`InGlass` wants THIS; anything that talks to a BoxCollider2D or a
        /// sprite anchor wants ScreenToCanvas above.
        /// </summary>
        public static PixelPoint ScreenToCanvasTopDown(UnityEngine.Vector2 screenPixels, int screenW, int screenH)
        {
            return ScreenToCanvasTopDown(screenPixels, screenW, screenH, CanvasRectOnScreen(screenW, screenH));
        }

        public static PixelPoint ScreenToCanvasTopDown(UnityEngine.Vector2 screenPixels, int screenW, int screenH,
                                                       PixelRect canvasOnScreen)
        {
            var p = ScreenToCanvas(screenPixels, screenW, screenH, canvasOnScreen);
            return new PixelPoint(p.X, ReferenceHeight - p.Y);
        }

        /// <summary>
        /// Screen pixels -> the layout's 480x270 canvas pixels, y DOWN from the top (the front door's own
        /// convention, because MenuLayout's rows are top-down).
        ///
        /// THE WHOLE GAME WAS UNCLICKABLE AND THIS FUNCTION WAS WHY (v130.40, BUG-152).
        ///
        /// It used to start `var cam = Camera.main; if (cam == null) { x = y = -1; return; }`. `Camera.main`
        /// is defined as "the enabled camera TAGGED MainCamera", and the camera this game builds was never
        /// given that tag -- so `Camera.main` was null, this function returned -1 for every mouse position,
        /// and the `if (px >= 0)` guards downstream dropped every hover and every click. The room still drew,
        /// because the camera COMPONENT was real. The player's report -- "I can't hover or tap anything" --
        /// is this one line.
        ///
        /// Two things are wrong with the old code and only one of them is the tag:
        ///   1. the tag (fixed in GameBoot.EnsureCamera and the editor menu's scene builder);
        ///   2. THE CONVERSION NEVER NEEDED A CAMERA. A 480x270 canvas scaled to the window is a proportion,
        ///      which is what HotspotHitTest.ScreenToCanvasNdc already computes and every other pointer path
        ///      in this file already calls. So this is now a CALL to that one function, not a second copy of
        ///      the arithmetic -- two copies of a coordinate conversion is how the menu and the desk drift
        ///      apart. With no camera in the expression, a missing tag can never eat input again.
        /// </summary>
        private void ToCanvas(UnityEngine.Vector2 screen, out int x, out int y)
        {
            // The front door's rects are top-down, so this one asks for the top-down form. `screen` is
            // ReadValue() unchanged -- see ScreenToCanvas for why that is the whole of BUG-165.
            var p = ScreenToCanvasTopDown(screen, Screen.width, Screen.height);
            x = Mathf.RoundToInt(p.X);
            y = Mathf.RoundToInt(p.Y);
            x = x < 0 ? 0 : (x > ReferenceWidth - 1 ? ReferenceWidth - 1 : x);
            y = y < 0 ? 0 : (y > ReferenceHeight - 1 ? ReferenceHeight - 1 : y);
        }

        /// <summary>The same conversion, reachable from the headless runner so a gate can hold the two
        /// conventions together without a camera, a window or an editor.</summary>
        public static PixelPoint ScreenPointToCanvasForTest(float screenX, float screenY, int screenW,
                                                            int screenH)
        {
            // NOT a copy: the same function the live path calls, so a gate cannot agree with itself.
            return ScreenToCanvas(new UnityEngine.Vector2(screenX, screenY), screenW, screenH);
        }

        private void Update()
        {
            var game = bootstrap;
            if (game == null) return;
            // A walk action can close the walk during a captured two-finger gesture. Clear every owner on the
            // next state transition so a held stick cannot leak movement into the desk or another page.
            if (!game.ShowingSweep && (_walkPointerControl != WalkTouchLayout.None ||
                _walkTouchA.Active || _walkTouchB.Active)) ResetWalkPointer();

            // The separate guided-practice screen owns every tap before the door, intro, or live desk.
            // Choices are authored tutorial-only state; the practice view never dispatches gameplay actions.
            if (game.ShowingTutorial)
            {
                var tutorialMouse = Mouse.current;
                var tutorialTouch = Touchscreen.current;
                bool mouseTap = tutorialMouse != null && tutorialMouse.leftButton.wasPressedThisFrame;
                bool fingerTap = tutorialTouch != null && tutorialTouch.primaryTouch.press.wasPressedThisFrame;
                if (mouseTap)
                {
                    var p = ScreenToCanvasTopDown(tutorialMouse.position.ReadValue(), Screen.width, Screen.height);
                    game.Tutorial.Pointer(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Y));
                }
                else if (fingerTap)
                {
                    var p = ScreenToCanvasTopDown(tutorialTouch.primaryTouch.position.ReadValue(), Screen.width, Screen.height);
                    game.Tutorial.Pointer(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Y));
                }
                return;
            }

            // THE FRONT DOOR OWNS EVERY KEY WHILE IT IS UP (v110). It comes before the intro and before the
            // desk: nothing behind the menu may move, and no key may stamp an applicant the player cannot see.
            if (game.ShowingMenu)
            {
                // THE POINTER (v119). Hover is tracked every frame so the row under the cursor lights up,
                // and a click is resolved against the row first and the room's props second. A click that
                // lands on nothing still chooses -- the old behaviour -- so a keyboard player who happens to
                // click somewhere harmless is never stuck.
                var mm = Mouse.current;
                var ts = Touchscreen.current;
                bool mouseClick = mm != null && mm.leftButton.wasPressedThisFrame;
                bool touchTap = ts != null && ts.primaryTouch.press.wasPressedThisFrame;
                int px = -1, py = -1;
                if (mm != null) { var pos = mm.position.ReadValue(); ToCanvas(pos, out px, out py); }
                // A desktop can expose both a Mouse and a Touchscreen. Use the live finger position for a
                // touch-only event rather than the stale mouse hover; otherwise the tap is dispatched to a
                // different menu row/prop. If a mouse click happened too, retain the established mouse path.
                if (!mouseClick && ts != null && ts.primaryTouch.press.isPressed)
                { var pos = ts.primaryTouch.position.ReadValue(); ToCanvas(pos, out px, out py); }

                if (px >= 0) game.MenuPointer(px, py);
                else game.MenuPointerLeave();

                bool tappedMenu = mouseClick || touchTap;
                // A THUMB IS NOT A CURSOR (v120): the menu asks twice for a decision on touch only.
                bool byTouch = touchTap && !mouseClick;
                if (tappedMenu && px >= 0)
                {
                    // THE ROOM IS NOT A BUTTON (v119.5, BUG-086). This line used to read
                    // `if (px < 0 || !game.MenuClick(px, py)) game.MenuChoose();` -- so a click that hit
                    // NOTHING chose whatever row happened to be selected. Combined with the old clamp in
                    // MenuLayout.RowAt, that meant a click anywhere on screen pressed CREDITS. Now the
                    // click has to land on a row or a prop, and a click on the room does nothing at all,
                    // which is what makes the props read as props.
                    game.MenuClick(px, py, byTouch);
                }
                return;
            }

            // THE INTRO OWNS EVERY KEY WHILE IT IS UP (v102). It is the first thing the player sees, and
            // nothing behind it may move: pressing A during the intro must not stamp the first applicant.
            // SPACE/ENTER steps a beat, X/ESC leaves, everything else is swallowed until it closes.
            if (game.ShowingIntro)
            {
                var m0 = Mouse.current;
                var introTouch = Touchscreen.current;
                bool tapped = false;
                Vector2 introPoint = Vector2.zero;
                if (m0 != null && m0.leftButton.wasPressedThisFrame)
                {
                    tapped = true;
                    introPoint = m0.position.ReadValue();
                }
                else if (introTouch != null && introTouch.primaryTouch.press.wasPressedThisFrame)
                {
                    tapped = true;
                    introPoint = introTouch.primaryTouch.position.ReadValue();
                }
                if (tapped)
                {
                    var introCanvas = ScreenToCanvasTopDown(introPoint, Screen.width, Screen.height);
                    int ix = Mathf.RoundToInt(introCanvas.X);
                    int iy = Mathf.RoundToInt(introCanvas.Y);
                    if (IntroView.IsSkipTouch(ix, iy)) game.IntroSkip();
                    else game.IntroAdvance();
                }
                return;
            }

            // THE NIGHT AND THE ENDING ARE ASKED FIRST (v130.21, BUG-100). Order is the whole bug: on the frame
            // the player reported, the walk was drawn over the loudest screen in the game and took the keys with
            // it. An emergency outranks a receipt, a wallet and a menu, so this branch comes before the letter,
            // the alerts panel and the walk. HudRules.NightMayBegin is what stops a walk and a night being open
            // together at all; this is the second lock, in case anything ever opens one behind the other.
            //
            // THE NIGHT OWNS THE KEYBOARD WHILE IT IS UP (v130.19, BUG-096). It came fifteenth in this method:
            // A stamped, S rejected, L opened a letter, SPACE advanced the day -- behind a card that covers the
            // screen. The player's report was "I can't click any of the buttons on the card", and the cause was
            // ordering: the desk was still taking every key because no branch had asked whether the card was up.
            // One branch, first, and it returns: the night is not the desk.
            if (game.IncidentOpen || game.ShowEnding)
            {
                // THE POINTER, DOWN AND UP (v130.25, BUG-105). This branch fired the card's rows on the button
                // going DOWN, which meant the night's three answers could be committed by a press the player
                // made to see whether the row was alive -- the same bug as the desk's pads, on the loudest screen
                // in the game. It now asks the same three questions the desk asks, through the same rules:
                // down = arm the row (the plate lights), hold = draw it as held and commit NOTHING, and only a
                // short release on the same row answers. Everything else is swallowed, as before.
                var nm = Mouse.current;
                var nt = Touchscreen.current;
                Vector2 nightPoint = Vector2.zero;
                bool nightDown = false, nightUp = false;
                if (nm != null)
                {
                    nightPoint = nm.position.ReadValue();
                    nightDown = nm.leftButton.wasPressedThisFrame;
                    nightUp = nm.leftButton.wasReleasedThisFrame;
                }
                if (!nightDown && !nightUp && nt != null && nt.primaryTouch != null &&
                    (nt.primaryTouch.press.wasPressedThisFrame || nt.primaryTouch.press.wasReleasedThisFrame))
                {
                    nightPoint = nt.primaryTouch.position.ReadValue();
                    nightDown = nt.primaryTouch.press.wasPressedThisFrame;
                    nightUp = nt.primaryTouch.press.wasReleasedThisFrame;
                }
                if (nightDown)
                {
                    _pressStartedAt = Time.unscaledTime;
                    _pressStartedOn = NightObjectAt(nightPoint);
                    _pressStartCanvas = ScreenToCanvasTopDown(nightPoint, Screen.width, Screen.height);
                    if (bootstrap != null && bootstrap.HudObjects != null)
                        bootstrap.HudObjects.Press(_pressStartedOn, nightPoint);
                }
                else if (nightUp)
                {
                    float nightHeld = Time.unscaledTime - _pressStartedAt;
                    var nightReleasedOn = NightObjectAt(nightPoint);
                    // v130.47 (BUG-173): the night's rows get the same tolerance as the desk's plates, from the
                    // same rule. A row is 20-odd px tall; a hand is not a pixel.
                    var nightRelease = ScreenToCanvasTopDown(nightPoint, Screen.width, Screen.height);
                    bool nightSame = _pressStartedOn.HasValue && nightReleasedOn.HasValue &&
                                     _pressStartedOn.Value == nightReleasedOn.Value &&
                                     PointerRules.StayedOnTarget(true, true,
                                         nightRelease.X - _pressStartCanvas.X,
                                         nightRelease.Y - _pressStartCanvas.Y);
                    if (bootstrap != null && bootstrap.HudObjects != null) bootstrap.HudObjects.Release();
                    if (PointerRules.IsTap(nightSame, nightHeld)) HudClick(nightPoint);   // the one commit
                    else if (bootstrap != null && _pressStartedOn.HasValue) bootstrap.CueDeniedHold();
                    _pressStartedOn = null;
                }
                else if (bootstrap != null && bootstrap.HudObjects != null && !bootstrap.HudObjects.IsEmpty)
                {
                    // a resting pointer still lights the row it is over, which is the hover animation
                    UpdateHoverOnly(nightPoint);
                }
                return;
            }

            // The walk owns the whole frame and routes only its fixed touch controls to existing actions.
            // No keyboard movement, jump, or action route remains in the live walk.
            if (game.ShowingSweep)
            {
                // Walk input is touch-first; no keyboard actions or jump are routed here. Pointer routing continues
                // even when a Keyboard device exists, and visible controls preserve the existing action methods.
                UpdateWalkPointer(game);
                return; // the walk owns touch input; nothing reaches the desk behind it
            }

            // ==========================================================================================
            // THE POINTER IS READ BEFORE STATE FALL-THROUGH; this ordering is the whole of BUG-175 (v130.48).
            //
            // THE PLAYER, sixth report of the same two plates, and the first one that named the right half:
            //     "the Letter and the help button DOES open the tabs, but the problem is the buttons IN them."
            //
            // He was exactly right, and his own state dump proves it in two adjacent lines:
            //     asked for       letter x2   help x2
            //     HelpVisible     False   page 0
            // Both pages were opened TWICE and both were shut again by the same press. Not refused -- flinched.
            //
            // WHY. Every keyboard branch below ends with a bare `return;`, and this block of pointer code used
            // to sit BELOW all of them, under `if (kb != null)`. The desk branch's two guards --
            //     if (game.HelpVisible) { ... return; }
            //     if (game.LetterOpen) { ... return; }
            // -- therefore returned on EVERY FRAME while a page was up, before the mouse was ever read. The page
            // opened (its own pad lives in the branch above those guards), and from that frame onward the page's
            // CLOSE, PREV and NEXT pads received nothing at all. The only input that still reached the router was
            // the keyboard, so the one press that could close the page was `H` or `X` -- which is why the page
            // appeared to open and immediately vanish: a player pressing CLOSE, missing, and touching a key.
            //
            // THE RULE, since this is the third round in which ordering was the bug (BUG-096, BUG-100, BUG-166):
            // A FULL-SCREEN SURFACE OWNS THE POINTER *AND* THE KEYS, AND BOTH ARE READ ON THE SAME FRAME. Neither
            // may return before the other has had its turn. So the press is resolved FIRST, here, for every state
            // that has an object layer -- and the branch that takes it does so by returning from THIS function
            // having already done the work, not by skipping the code that does it.
            // ==========================================================================================
            // ---- A PRESS IS DOWN **AND UP**, IN THE SAME PLACE (v130.25, BUG-105).
            //
            // The player asked for a hover animation "if it's being long pressed or hovered", which is how you
            // notice that nothing on this desk ever answered a hold. Every pad fired on `wasPressedThisFrame`
            // -- the instant the button went DOWN -- so a player who pressed a pad to see whether it was alive
            // had already stamped the applicant. On the last applicant of a day with nothing approved, that is
            // the day's refusal, and the next stamp is the next day: the pattern behind "reaching 2/5 in my
            // fifth day greys out all the choices", and behind a day ending when the player thought he was
            // only looking.
            //
            // Now: down arms the pad (the model draws it ARMED -- the hover animation the player asked for),
            // and only a QUICK RELEASE on the same object commits. A hold longer than PointerRules.TapSeconds
            // does nothing at all except stop looking held. A drag off the pad does nothing either.
            Vector2 point = Vector2.zero;
            bool pressed = false, down = false, up = false;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                point = mouse.position.ReadValue();
                down = mouse.leftButton.wasPressedThisFrame;
                up = mouse.leftButton.wasReleasedThisFrame;
                pressed = down || up;
            }
            if (!pressed && Touchscreen.current != null)
            {
                var touch = Touchscreen.current.primaryTouch;
                if (touch != null)
                {
                    point = touch.position.ReadValue();
                    down = touch.press.wasPressedThisFrame;
                    up = touch.press.wasReleasedThisFrame;
                    pressed = down || up;
                }
            }

            if (down)
            {
                _pressStartedAt = Time.unscaledTime;
                _pressStartedOn = ObjectAt(point);          // the pad under the press, or null
                _pressPoint = point;
                _pressStartCanvas = ScreenToCanvasTopDown(point, Screen.width, Screen.height);
                if (bootstrap != null && bootstrap.HudObjects != null &&
                    bootstrap.HudObjects.IsEmpty == false && _pressStartedOn.HasValue == false)
                {
                    // a press on the room is not a hold on anything: it goes straight through, as before
                }
                if (bootstrap != null && bootstrap.HudObjects != null)
                    bootstrap.HudObjects.Press(_pressStartedOn, point);
                UpdateHoverOnly(point);                     // and the pad lights while it is held
                return;
            }

            if (up)
            {
                float held = Time.unscaledTime - _pressStartedAt;
                var releasedOn = ObjectAt(point);
                // ---- A PRESS MAY SLIDE A LITTLE AND STILL BE THE SAME PRESS (v130.47, BUG-173).
                //
                // HUD targets still require down and up on the SAME object; bare-room interactions have no
                // HudId, so they instead require both ends outside the HUD and within the same canvas slop.
                // This used to demand a non-null HUD object for every press, which silently dropped all world
                // taps before applicant hotspots could be resolved (reported 2026-11-25). The question is now
                // asked with the same tolerance the hotspots use, and the two canvas points are compared --
                // not the screen points, so a phone and his editor window disagree about nothing.
                var releaseCanvas = ScreenToCanvasTopDown(point, Screen.width, Screen.height);
                float dx = releaseCanvas.X - _pressStartCanvas.X;
                float dy = releaseCanvas.Y - _pressStartCanvas.Y;
                bool hudTap = _pressStartedOn.HasValue && releasedOn.HasValue &&
                              _pressStartedOn.Value == releasedOn.Value &&
                              PointerRules.StayedOnTarget(true, true, dx, dy) && held < PointerRules.TapSeconds;
                // Bare-room presses have no HudId at either edge. They still need a press/release gesture,
                // but the HUD-object-only test above used to reject every such press before DispatchPointer
                // could reach FindAt -- making applicant hotspots (and other world taps) impossible to use.
                bool worldTap = !_pressStartedOn.HasValue && PointerRules.IsWorldTap(
                    releasedOn.HasValue, dx, dy, held);
                // THE PAD UN-ARMS ON EVERY RELEASE, tap or not (v130.25). The first draft only released on a
                // hold, so a tapped pad stayed ARMED until the next press -- a control that looks held after you
                // let go is as wrong as one that fires while you hold it.
                if (bootstrap != null && bootstrap.HudObjects != null) bootstrap.HudObjects.Release();
                if (hudTap || worldTap)
                {
                    DispatchPointer(point);
                }
                else if (bootstrap != null && _pressStartedOn.HasValue &&
                         !(_pressStartedOn.Value == HudId.ClipboardLower && bootstrap.ClipboardOpen))
                {
                    // A hold or drag on an ordinary pad is denied. ClipboardLower is the deliberate exception:
                    // holding it is the action, and releasing it raises the clipboard without a denial cue.
                    bootstrap.CueDeniedHold();
                }
                _pressStartedOn = null;
                return;
            }

            // CS0165: this was declared unassigned and then passed to DispatchPointer under a flag the
            // compiler cannot prove, so the Game assembly did not compile at all (Unity too, not just the
            // headless gate).
            // ...and nothing at all is delivered while the button is simply held down.
            if (mouse != null) UpdateHoverOnly(mouse.position.ReadValue());
        }

        /// <summary>
        /// THE SAME QUESTION AS `ObjectAt`, for the two screens that own the whole frame (v130.25). The night and
        /// the ending have no desk behind them, so "a press on the card's field" must resolve to no object --
        /// which is what `IdAt` answers -- and never to the applicant's hotspots.
        /// </summary>
        private HudId? NightObjectAt(Vector2 screenPoint)
        {
            return ObjectAt(screenPoint);
        }

        /// <summary>
        /// The HUD object under a screen point, asked of the SAME hit test the press path uses, so the pad a
        /// press started on and the pad it ended on cannot be decided by two different rules (BUG-050's shape).
        /// </summary>
        private HudId? ObjectAt(Vector2 screenPoint)
        {
            if (bootstrap == null || bootstrap.HudObjects == null || bootstrap.HudObjects.IsEmpty) return null;
            var p = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
            return bootstrap.HudObjects.IdAt(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Y));
        }

        private float _pressStartedAt;
        private HudId? _pressStartedOn;
        private Vector2 _pressPoint;
        /// <summary>
        /// Where the press went DOWN, in canvas pixels, y down (v130.47, BUG-173). `_pressPoint` is screen
        /// pixels, which is what the HUD's own held-plate animation wants; this is the same point in the space
        /// the hit test uses, so the release can be compared to it without converting twice and without
        /// depending on the window's shape.
        /// </summary>
        private PixelPoint _pressStartCanvas;

        /// <summary>
        /// A press delivered ONLY to the HUD object layer (v130.19). The night and the ending are full-screen
        /// moments: the rows, the plaque and the arrow are the only targets on the screen, and a press that
        /// lands on the card's field must not reach the applicant behind it or switch the lamp.
        /// It uses the same canvas conversion as DispatchPointer; duplicate suppression belongs to the physical
        /// release boundary, never inside this helper, which is also called from that boundary.
        /// disagree about where a press landed.
        /// </summary>
        private void HudClick(Vector2 screenPoint)
        {
            var game = bootstrap;
            if (game == null || game.HudObjects == null || game.HudObjects.IsEmpty) return;

            var point = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
            int hx = Mathf.RoundToInt(point.X);
            int hy = Mathf.RoundToInt(point.Y);
            game.HudObjects.Click(hx, hy);
            if (game.HudObjects != null) game.HudObjects.Hover(hx, hy);
        }

        // Input backends can report one physical release twice in adjacent frames. A global 120 ms lockout
        // dropped legitimate second taps after a state transition (including the next applicant); deduplicate
        // only same-location deliveries within two frames instead.
        public const int DuplicateDispatchFrameWindow = 2;
        public const float DuplicateDispatchSlopCanvasPx = 1.5f;
        private int _lastDispatchFrame = -1;
        private Vector2 _lastDispatchCanvasPoint;

        private bool IsDuplicateDispatch(Vector2 screenPoint)
        {
            var point = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
            bool duplicate = PointerRules.IsDuplicateDispatch(Time.frameCount, _lastDispatchFrame,
                point.X - _lastDispatchCanvasPoint.x, point.Y - _lastDispatchCanvasPoint.y,
                DuplicateDispatchFrameWindow, DuplicateDispatchSlopCanvasPx);
            if (!duplicate)
            {
                _lastDispatchFrame = Time.frameCount;
                _lastDispatchCanvasPoint = new Vector2(point.X, point.Y);
            }
            return duplicate;
        }

        /// <summary>Captures mouse and up to two independent touch controls on the walk.</summary>
        private void UpdateWalkPointer(DeskBootstrap game)
        {
            if (game == null || game.Walk == null) { ResetWalkPointer(); return; }

            var touches = EnhancedTouch.Touch.activeTouches;
            if (touches.Count > 0 || _walkTouchA.Active || _walkTouchB.Active)
            {
                UpdateWalkTouches(game, touches);
                // Do not let a touch-emulated mouse pointer steal, reset or duplicate the finger action.
                if (_walkPointerControl != WalkTouchLayout.None) CancelWalkMousePointer(game);
                return;
            }
            UpdateWalkMousePointer(game);
        }

        private void UpdateWalkTouches(DeskBootstrap game, UnityEngine.InputSystem.Utilities.ReadOnlyArray<EnhancedTouch.Touch> touches)
        {
            bool sawA = false, sawB = false;
            for (int i = 0; i < touches.Count; i++)
            {
                var p = touches[i];
                bool down = p.phase == UnityEngine.InputSystem.TouchPhase.Began;
                bool up = p.phase == UnityEngine.InputSystem.TouchPhase.Ended;
                bool canceled = p.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                bool held = down || p.phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                            p.phase == UnityEngine.InputSystem.TouchPhase.Stationary;

                int fingerId = p.touchId;
                Vector2 screenPoint = p.screenPosition;
                if (down) BeginWalkTouch(game, fingerId, screenPoint);

                if (_walkTouchA.Active && _walkTouchA.FingerId == fingerId)
                {
                    sawA = true;
                    if (canceled) CancelWalkTouch(ref _walkTouchA, game);
                    else UpdateWalkTouch(ref _walkTouchA, game, screenPoint, down, up, held);
                }
                else if (_walkTouchB.Active && _walkTouchB.FingerId == fingerId)
                {
                    sawB = true;
                    if (canceled) CancelWalkTouch(ref _walkTouchB, game);
                    else UpdateWalkTouch(ref _walkTouchB, game, screenPoint, down, up, held);
                }
            }

            // A missing contact without a release/cancel record means device loss. Never leave a stick latched.
            if (_walkTouchA.Active && !sawA) CancelWalkTouch(ref _walkTouchA, game);
            if (_walkTouchB.Active && !sawB) CancelWalkTouch(ref _walkTouchB, game);
        }

        private void BeginWalkTouch(DeskBootstrap game, int fingerId, Vector2 screenPoint)
        {
            if ((_walkTouchA.Active && _walkTouchA.FingerId == fingerId) ||
                (_walkTouchB.Active && _walkTouchB.FingerId == fingerId)) return;

            PixelPoint p = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
            if (p.X < 0f || p.X >= WalkTouchLayout.PageWidth ||
                p.Y < 0f || p.Y >= WalkTouchLayout.PageHeight) return;
            int control = WalkTouchLayout.ControlAt(p.X, p.Y);
            // A second finger on an already-owned control cannot duplicate its action or override its capture.
            if ((_walkTouchA.Active && _walkTouchA.Control == control) ||
                (_walkTouchB.Active && _walkTouchB.Control == control)) return;

            var capture = new WalkTouchCapture
            {
                FingerId = fingerId,
                Control = control,
                Start = new Vector2(p.X, p.Y),
                StartedAt = Time.unscaledTime,
                Active = true
            };
            if (!_walkTouchA.Active) _walkTouchA = capture;
            else if (!_walkTouchB.Active) _walkTouchB = capture;
        }

        private void UpdateWalkTouch(ref WalkTouchCapture capture, DeskBootstrap game,
                                    Vector2 screenPoint, bool down, bool up, bool held)
        {
            PixelPoint p = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
            if (capture.Control == WalkTouchLayout.Stick && held)
                game.Walk.SetTouchWalkAxis(WalkTouchLayout.HorizontalAxis(p.X));

            if (up)
            {
                CompleteWalkPointer(capture.Control, capture.Start, capture.StartedAt, p, game);
                if (!game.ShowingSweep) { ResetWalkPointer(); return; }
                if (capture.Control == WalkTouchLayout.Stick) game.Walk.SetTouchWalkAxis(0f);
                capture.Active = false;
            }
            else if (!held && !down)
            {
                CancelWalkTouch(ref capture, game);
            }
        }

        private void UpdateWalkMousePointer(DeskBootstrap game)
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                if (_walkPointerControl != WalkTouchLayout.None) CancelWalkMousePointer(game);
                return;
            }

            bool down = mouse.leftButton.wasPressedThisFrame;
            bool up = mouse.leftButton.wasReleasedThisFrame;
            bool held = mouse.leftButton.isPressed;
            PixelPoint p = ScreenToCanvasTopDown(mouse.position.ReadValue(), Screen.width, Screen.height);
            if (down)
            {
                _walkPointerStart = new Vector2(p.X, p.Y);
                _walkPointerStartedAt = Time.unscaledTime;
                _walkPointerControl = WalkTouchLayout.ControlAt(p.X, p.Y);
            }
            if (_walkPointerControl == WalkTouchLayout.Stick && held)
                game.Walk.SetTouchWalkAxis(WalkTouchLayout.HorizontalAxis(p.X));
            if (up && _walkPointerControl != WalkTouchLayout.None)
            {
                CompleteWalkPointer(_walkPointerControl, _walkPointerStart, _walkPointerStartedAt, p, game);
                if (!game.ShowingSweep) { ResetWalkPointer(); return; }
                if (_walkPointerControl == WalkTouchLayout.Stick) game.Walk.SetTouchWalkAxis(0f);
                _walkPointerControl = WalkTouchLayout.None;
            }
            else if (_walkPointerControl != WalkTouchLayout.None && !held && !down)
            {
                CancelWalkMousePointer(game);
            }
        }

        private static void CompleteWalkPointer(int control, Vector2 start, float startedAt,
                                                PixelPoint p, DeskBootstrap game)
        {
            float dx = p.X - start.x, dy = p.Y - start.y;
            float heldFor = Time.unscaledTime - startedAt;
            bool quickTap = PointerRules.IsTap(true, heldFor) &&
                            PointerRules.StayedOnTarget(true, true, dx, dy);
            if (control == WalkTouchLayout.ClockOut && WalkTouchLayout.ClockOutButton.Contains(p.X, p.Y) && quickTap)
                game.SweepClockOut();
            else if (control == WalkTouchLayout.CheckBoard && WalkTouchLayout.CheckButton.Contains(p.X, p.Y) && quickTap)
                game.SweepReadBoard();
            else if (control == WalkTouchLayout.ContextAction && WalkTouchLayout.ContextActionButton.Contains(p.X, p.Y) && quickTap)
            {
                var place = game.WalkPlace;
                if (place != null && place.InReach != null) game.SweepAct();
            }
            else if (control == WalkTouchLayout.LegacyLeftStep && p.X < 160f && quickTap) game.SweepStep(-1);
            else if (control == WalkTouchLayout.LegacyRightStep && p.X > 320f && quickTap) game.SweepStep(1);
            else if (control == WalkTouchLayout.LegacyCenterAction && p.X >= 160f && p.X <= 320f && quickTap) game.SweepAct();
        }

        private void CancelWalkTouch(ref WalkTouchCapture capture, DeskBootstrap game)
        {
            if (capture.Active && capture.Control == WalkTouchLayout.Stick) game.Walk.SetTouchWalkAxis(0f);
            capture.Active = false;
        }

        private void CancelWalkMousePointer(DeskBootstrap game)
        {
            if (_walkPointerControl == WalkTouchLayout.Stick) game.Walk.SetTouchWalkAxis(0f);
            _walkPointerControl = WalkTouchLayout.None;
        }

        private void ResetWalkPointer()
        {
            _walkPointerControl = WalkTouchLayout.None;
            _walkTouchA = new WalkTouchCapture();
            _walkTouchB = new WalkTouchCapture();
            if (bootstrap != null && bootstrap.Walk != null) bootstrap.Walk.SetTouchWalkAxis(0f);
        }

        private void OnEnable() { EnhancedTouch.EnhancedTouchSupport.Enable(); }
        private void OnDisable()
        {
            ResetWalkPointer();
            EnhancedTouch.EnhancedTouchSupport.Disable();
        }
        private void OnApplicationFocus(bool hasFocus) { if (!hasFocus) ResetWalkPointer(); }
        private void OnApplicationPause(bool paused) { if (paused) ResetWalkPointer(); }

        /// <summary>
        /// Turns a touch into an artifact. The applicant's hotspots are the only world-space targets;
        /// the rest of the desk is keyboard.
        ///
        /// WHAT WAS WRONG (found 2026-11-26, the player's report: "I can't click anything")
        ///   The old version derived the canvas point from the CAMERA (orthographicSize x pixel aspect).
        ///   That is only the same as the layout's 480x270 canvas when the window is exactly 16:9. In any
        ///   other window the whole canvas is letterboxed inside the view, so every hit was offset by
        ///   part of the bar -- small near the middle, huge at the edges. It also tested "is the point
        ///   inside objectOrigin +- colliderSize/2", which is only true where the hotspot object happens
        ///   to sit, not where the player sees the body part.
        ///
        /// Now: one normalised pointer -> the SAME canvas rect the layout and the art use, then the
        /// smallest containing box wins (so the eyes' 40x28 'no_blink' target is not swallowed by the
        /// 60x16 glasses band). The mapping is a pure function in HotspotHitTest, so it is tested.
        private void DispatchPointer(Vector2 screenPoint)
        {
            // THE WALK TAKES A TAP LIKE IT TAKES SPACE (v97). The player's report was literal: "I tried
            // clicking everything in the walk page but nothing responds." The strip says [SPACE] and it
            // was the only way forward -- correct for a keyboard, hostile on a phone and non-obvious on a
            // desktop. A tap anywhere on the page now turns it, which is what a page turn should always
            // have been; the desk behind it is untouched while the walk is up.
            // ---- ONE PHYSICAL PRESS, ONE ACTION (v130.7, BUG-048).
            //
            // The player: "clicking K or tapping it seems randomized if it will turn off or on". K was not the
            // problem -- a tap was, and it was being delivered TWICE. Unity's legacy `Input.mousePresent` path
            // (line ~160) and the new Input System both report the same physical click on a desktop, and BOTH
            // ran this method: the lamp flipped twice and landed where it started. Whether the second delivery
            // arrived in the same frame or the next one decided the answer, which is exactly what "randomized"
            // looks like from the outside. The same double-delivery would have hit the monitor, the letter and
            // every stamp pad.
            // ---- THE DEBOUNCE MUST STILL UN-ARM THE PLATE (v130.47, BUG-173).
            //
            // A second delivery of one physical press inside 120 ms is one press, and this is where it is
            // dropped. It used to drop the whole call: the plate that the down-arrow armed stayed ARMED until
            // the next press, which from the chair looks like a control that is stuck down -- and, worse, it
            // threw away its own release on the way. Dropping the ACTION is the point; dropping the RELEASE is
            // a plate that never comes back up.
            if (IsDuplicateDispatch(screenPoint))
            {
                if (bootstrap != null && bootstrap.HudObjects != null) bootstrap.HudObjects.Release();
                return;
            }

            // A SCREEN THAT IS UP GETS THE PRESS, IN THE SAME ORDER AS THE KEYS (v130.21, BUG-100).
            // The night first -- an emergency outranks a receipt -- then the walk, whose tap turns its page.
            if (bootstrap != null && (bootstrap.IncidentOpen || bootstrap.ShowEnding))
            {
                // A NIGHT SWALLOWS ITS CLICKS (v130.23, BUG-102). The card owns the frame: a press on a row
                // answers, a press on the field of the card does nothing while the alarm runs, and once the
                // alarm has been answered a press anywhere on the card closes the receipt. It never falls
                // through to the desk behind it, and it never advances the day.
                if (bootstrap.IncidentOpen)
                {
                    if (bootstrap.IncidentSettled) { bootstrap.DismissIncidentReceipt(); return; }
                    HudClick(screenPoint);
                    return;
                }
                HudClick(screenPoint);
                return;
            }
            // Fallback walk route for a dispatched quick tap. Normal walk pointer capture is handled before
            // this dispatcher so held-stick state and button down/up ownership remain explicit.
            if (bootstrap != null && bootstrap.ShowingSweep)
            {
                var wp = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
                int control = WalkTouchLayout.ControlAt(wp.X, wp.Y);
                if (control == WalkTouchLayout.ClockOut) bootstrap.SweepClockOut();
                else if (control == WalkTouchLayout.CheckBoard) bootstrap.SweepReadBoard();
                else if (control == WalkTouchLayout.ContextAction || control == WalkTouchLayout.LegacyCenterAction)
                { if (bootstrap.WalkPlace != null && bootstrap.WalkPlace.InReach != null) bootstrap.SweepAct(); }
                else if (control == WalkTouchLayout.LegacyLeftStep) bootstrap.SweepStep(-1);
                else if (control == WalkTouchLayout.LegacyRightStep) bootstrap.SweepStep(1);
                return;
            }

            // ---- A PRESS THAT IS SWALLOWED HERE IS A PRESS THE PLAYER MADE FOR NOTHING (v130.47, BUG-173).
            //
            // These three guards used to `return` BEFORE the HUD object layer was asked, and the object layer
            // is the thing that answers "...and then some state changed" on every swipe of the desk. Two of
            // them are now removed outright: `ShowingSweep` is already handled six lines above by the walk's own
            // branch, so this line was dead code that could only ever fire when `bootstrap` was null -- and the
            // null case is already tested on the line before. `ShowingIntro` is handled by the early return
            // above it. What is left is the one state that genuinely owns the whole frame and draws no pads on
            // the desk behind it.
            if (bootstrap == null) return;
            if (bootstrap.ShowingMenu) return;

            // HudRules' rects are top-down, like the page art, so the top-down form is the one the rules want.
            var point = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
            int hx = Mathf.RoundToInt(point.X);
            int hy = Mathf.RoundToInt(point.Y);

            // THE HUD IS ON TOP OF THE ROOM (v126). It used to be prose, so a click anywhere went to the
            // desk. Now it is a rack of objects, and a press on APPROVE must not also land on the applicant
            // standing behind it -- an approve that inspects a body part is a way to lose a shift by
            // accident. The objects get the click first, and if one takes it, the desk never sees it.
            //
            // The HUD's objects get the press first; if one takes it, the desk never sees it. HudRules decides
            // which objects exist in each state, so there is nothing to special-case about WHICH.
            if (bootstrap.HudObjects != null && !bootstrap.HudObjects.IsEmpty && bootstrap.HudObjects.Click(hx, hy))
                return;

            // The monitor is a power/card switch, never an implicit cover-letter shortcut. Resolve modal
            // ownership BEFORE the room fallback: inbox glass returns to the applicant card; every other owned
            // surface swallows the miss. The HUD's own controls above still win first.
            bool insideMonitor = hx >= DeskBootstrap.MonitorGlassL && hx <= DeskBootstrap.MonitorGlassR &&
                                 hy >= DeskBootstrap.MonitorGlassT && hy <= DeskBootstrap.MonitorGlassB;
            bool modalOwnsGlass = bootstrap.HelpVisible || bootstrap.LetterOpen || bootstrap.ClipboardOpen ||
                                  bootstrap.InterviewOpen || bootstrap.StaffOpen || bootstrap.AlertsOpen || bootstrap.ShowDebrief ||
                                  bootstrap.ShowDaySummary || bootstrap.ShowEnding || bootstrap.IncidentOpen ||
                                  bootstrap.ShowingSweep || bootstrap.ShowingMenu || bootstrap.ShowingIntro;
            var monitorAction = HudRules.ResolveMonitorTap(insideMonitor, bootstrap.InboxOpen, modalOwnsGlass);
            if (monitorAction == MonitorTapAction.ReturnToApplicant) { bootstrap.CloseInbox(); return; }
            if (monitorAction == MonitorTapAction.Swallow) return;
            if (monitorAction == MonitorTapAction.TogglePower) { bootstrap.ToggleMonitor(); return; }

            // ---- A FULL-SCREEN PAGE SWALLOWS THE PRESSES IT DOES NOT TAKE (v130.32, BUG-130).
            //
            // The help page has had this since BUG-112. The LETTER had not, and the comment that used to sit
            // above this line said why: "the flag tabs and the stamp pads are the letter's edge and must stay
            // live, so there is nothing to special-case here". The pads are gone from the page (BUG-127), so the
            // letter is now in exactly the help page's position: a press that misses its controls is a press on
            // a sheet of paper and must not reach the monitor's power switch, the lamp, or the applicant behind
            // it. One predicate, both pages, so the next page inherits it instead of re-learning it.
            // ---- ONLY A MISS IS SWALLOWED, AND ONLY ONCE THE PAGE HAS ACTUALLY SEEN IT (v130.47, BUG-173).
            //
            // This was a bare `return`, so a press that MISSED the page's controls was swallowed -- which is
            // correct and is exactly what BUG-130 asked for. But it also swallowed the press that HIT them:
            // DispatchPointer is reached on the RELEASE, after the object layer has already armed the plate on
            // the way down, and the object layer is only asked from inside this method. So on the letter and
            // the help page the two plates whose words are "CLOSE FILE" and "CLOSE PAGE" could arm on the way
            // down and then have their release eaten by this line, leaving the page up and the player pressing
            // harder. The page still owns the screen; it just gets its own controls back first.
            if (bootstrap.HelpVisible || bootstrap.LetterOpen || bootstrap.ClipboardOpen || bootstrap.InterviewOpen ||
                bootstrap.StaffOpen || bootstrap.AlertsOpen || bootstrap.InboxOpen)
            {
                if (bootstrap.HudObjects != null && !bootstrap.HudObjects.IsEmpty) bootstrap.HudObjects.Click(hx, hy);
                return;
            }

            // ...AND THE LAMP IS SWITCHED THE SAME WAY (v130.5). The lamp stands in front of the monitor's
            // right edge on this desk, so the tube's glass gets first refusal above; the fixture's own body
            // is what catches the tap here.
            if (DeskBootstrap.InLampBox(hx, hy))
            {
                bootstrap.ToggleLamp();
                return;
            }

            // Whatever the object layer did NOT take: the letter page and the three full-screen states own
            // the rest of the screen, and the desk behind them is inert. This used to be one long `return`
            // that also turned off the hotspots; it is now after the objects, so a flag tab and a stamp pad
            // still work while the page is open -- which is the whole gesture of the letter.
            if (bootstrap.LetterOpen || bootstrap.ClipboardOpen || bootstrap.InterviewOpen || bootstrap.StaffOpen || bootstrap.InboxOpen ||
                bootstrap.HelpVisible || bootstrap.AlertsOpen || bootstrap.ShowDebrief ||
                bootstrap.ShowDaySummary || bootstrap.ShowEnding) return;

            if (bootstrap.HudObjects != null && !bootstrap.HudObjects.IsEmpty) bootstrap.HudObjects.Hover(hx, hy);

            var best = FindAt(screenPoint);
            // hover: brighten the bracket under the mouse, so a desktop player can see the target before
            // committing to a click. Cheap -- it only touches a colour when the hovered hotspot CHANGES.
            if (Mouse.current != null) SetHovered(best);

            if (best != null) { best.OnPointerDown(null); return; }

            // A tap on the callout dismisses it. Without this the panel sits over the applicant and
            // swallows the very body parts the player is trying to inspect (the 2026-11-26 report:
            // "opens something on the screen after that I can't click anything else").
            var overlay = bootstrap.GetComponentInChildren<DeskEvidenceOverlay>(true);
            if (overlay != null && overlay.Contains(new Vector2(point.X, point.Y)))
            {
                overlay.Hide();
                return;
            }

            // A tap on the desk that hits no hotspot dismisses any open callout, so the desk is never
            // left in a state where the player cannot tell what is clickable.
            if (overlay != null) overlay.Hide();
        }

        private HotspotInteractor _hovered;

        /// <summary>
        /// The hotspot under a screen point, smallest first. ONE implementation, used by both the click and
        /// the hover path -- the bug that made everything unclickable was partly two copies of this test.
        /// </summary>
        private HotspotInteractor FindAt(Vector2 screenPoint)
        {
            if (bootstrap == null) return null;
            // THE SAME conversion the click path uses (v130.44, BUG-166). This was the last hand-rolled copy in
            // the file, and it was the one that broke: hover and press must not be able to disagree about where
            // the canvas is, which is exactly how the room felt right while the front door did not.
            var point = ScreenToCanvas(screenPoint, Screen.width, Screen.height);

            var hotspots = GetComponentsInChildren<HotspotInteractor>();
            HotspotInteractor best = null;
            float bestArea = float.MaxValue;
            for (int i = 0; i < hotspots.Length; i++)
            {
                var hotspot = hotspots[i];
                var box = hotspot.GetComponent<BoxCollider2D>();
                if (box == null) continue;
                var centre = CanvasOf(hotspot);
                float scale = hotspot.transform.lossyScale.x;
                if (scale <= 0f) scale = 1f;
                var half = new Vector2(box.size.x * scale * ReferencePpu * 0.5f,
                                       box.size.y * scale * ReferencePpu * 0.5f);
                if (Mathf.Abs(point.X - centre.x) > half.x || Mathf.Abs(point.Y - centre.y) > half.y) continue;
                float area = half.x * half.y;
                if (area < bestArea) { best = hotspot; bestArea = area; }
            }
            return best;
        }

        /// <summary>Hover without a click: same target search, no side effects beyond the bracket.</summary>
        private void UpdateHoverOnly(Vector2 screenPoint)
        {
            // THE HUD OBJECTS HOVER TOO (v126). A clickable plate that does not change when the pointer is
            // over it is a plate a player will not believe is clickable, so hover has to reach the object
            // layer as well as the desk hotspots. It is fed the same canvas point the click path computes.
            if (bootstrap != null && bootstrap.HudObjects != null && !bootstrap.HudObjects.IsEmpty)
            {
                var point = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
                bootstrap.HudObjects.Hover(Mathf.RoundToInt(point.X), Mathf.RoundToInt(point.Y));
            }

            if (bootstrap == null || bootstrap.LetterOpen || bootstrap.ClipboardOpen || bootstrap.InterviewOpen || bootstrap.ShowDebrief ||
                bootstrap.ShowDaySummary || bootstrap.ShowEnding || bootstrap.ShowingSweep)
            {
                SetHovered(null);
                return;
            }
            SetHovered(FindAt(screenPoint));
        }

        private void SetHovered(HotspotInteractor next)
        {
            if (_hovered == next) return;
            if (_hovered != null) _hovered.SetHover(false);
            _hovered = next;
            if (_hovered != null) _hovered.SetHover(true);
            if (bootstrap != null) bootstrap.SetHoveredArtifact(next == null ? null : next.artifact);
        }

        /// <summary>
        /// A hotspot's position in canvas pixels. Hotspots are children of L_applicant, which carries the
        /// layout's scaleFactor, so the world position is converted by ppu and multiplied by the parent
        /// chain's scale -- Unity's lossyScale already includes it.
        /// </summary>
        /// <summary>The same call the hit-test makes, reachable from the state dump (BUG-169's report).</summary>
        public static Vector2 CanvasOfForTest(HotspotInteractor hotspot)
        {
            if (hotspot == null) return Vector2.zero;
            var p = hotspot.transform.position;
            float scale = hotspot.transform.lossyScale.x;
            if (scale <= 0f) scale = 1f;
            return new Vector2(p.x * ReferencePpu / scale, p.y * ReferencePpu / scale);
        }

        private Vector2 CanvasOf(HotspotInteractor hotspot) { return CanvasOfForTest(hotspot); }
        // ==================================================================== the press path, testable
        // (v130.32, BUG-127). The two functions below are the router's OWN arithmetic, exposed so a gate can drive
        // the press path without a scene. They are not copies: `EncodePressForTest` calls the same
        // `HotspotHitTest.ScreenToCanvasNdc` + `HudRules.Hit` pair that `HudClick` and `DispatchPointer` call, and
        // `CanvasToScreenForTest` is the invertible form of the same 480x270 mapping. A copy of this arithmetic is
        // exactly what would have passed a gate while the live path went somewhere else (BUG-050's shape).

        /// <summary>
        /// A canvas point -> the screen point a finger would land on, for a window of w x h.
        ///
        /// ---- THIS WAS THE SAME MISTAKE AS THE CORNER TEST (v130.44, BUG-166) -------------------------
        /// A pure proportion of the window is only right when the canvas FILLS the window, and the camera
        /// letterboxes it on any window that is not 16:9. So this function used to hand the conversion the
        /// screen point the conversion expected, the two cancelled, and `painted_pad_does_not_answer` passed
        /// on every window shape while the pads were unreachable on the player's. It now inverts the SAME
        /// `CanvasRectOnScreen` the live path uses -- where the camera actually draws the canvas -- so a gate
        /// that feeds this cannot disagree with the game.
        /// </summary>
        public static Vector2 CanvasToScreenForTest(int canvasX, int canvasY, int screenW, int screenH)
        {
            return CanvasToScreenForTest(canvasX, canvasY, screenW, screenH,
                                         CanvasRectOnScreen(screenW, screenH));
        }

        public static Vector2 CanvasToScreenForTest(int canvasX, int canvasY, int screenW, int screenH,
                                                    PixelRect canvasOnScreen)
        {
            if (screenW <= 0) screenW = 1;
            if (screenH <= 0) screenH = 1;
            if (canvasOnScreen.Width < 1f || canvasOnScreen.Height < 1f)
                canvasOnScreen = CanvasRectOnScreen(screenW, screenH);
            return new Vector2(canvasOnScreen.X + canvasX * canvasOnScreen.Width / ReferenceWidth,
                               canvasOnScreen.Y + (ReferenceHeight - canvasY) * canvasOnScreen.Height / ReferenceHeight);
        }

        /// <summary>A screen point -> the HUD object the press lands on, through the router's own conversion.</summary>
        public static HudId? EncodePressForTest(Vector2 screenPoint, int screenW, int screenH,
                                                IList<HudObject> objects)
        {
            if (objects == null) return null;
            var point = ScreenToCanvasTopDown(screenPoint, screenW, screenH);
            int hx = Mathf.RoundToInt(point.X);
            int hy = Mathf.RoundToInt(point.Y);
            var list = objects as List<HudObject>;
            if (list == null) list = new List<HudObject>(objects);
            var hit = HudRules.Hit(list, hx, hy);
            return hit == null ? (HudId?)null : hit.Id;
        }

    }
}
