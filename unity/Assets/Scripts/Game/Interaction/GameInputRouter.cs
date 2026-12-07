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

namespace HRZeroDay.Game.Interaction
{
    public sealed class GameInputRouter : MonoBehaviour
    {
        /// <summary>The layout's canvas. Every hit test in the game is expressed in these pixels.</summary>
        private const int ReferenceWidth = 480;
        private const int ReferenceHeight = 270;
        private const float ReferencePpu = 16f;

        public DeskBootstrap bootstrap;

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

            var kb = Keyboard.current;

            // THE FRONT DOOR OWNS EVERY KEY WHILE IT IS UP (v110). It comes before the intro and before the
            // desk: nothing behind the menu may move, and no key may stamp an applicant the player cannot see.
            if (game.ShowingMenu)
            {
                if (kb != null)
                {
                    // ONE key, one action. v110 could fire twice on a frame where two bindings were true
                    // (arrow and WASD both pressed, say), which is how a toggle appears not to work at all.
                    if (kb.escapeKey.wasPressedThisFrame) { game.MenuBack(); return; }
                    // K = the front door's lamp (v130.5). The room's props are clickable, but a key that
                    // switches the key light is how a player proves to themselves that the light IS the lamp.
                    if (kb.kKey.wasPressedThisFrame) { game.MenuToggleLamp(); return; }
                    // M = the wall of monitors behind the desk (v130.6)
                    if (kb.mKey.wasPressedThisFrame) { game.MenuToggleStack(); return; }
                    // T = the main monitor itself (v130.7): its wash leaves the desk and its bezel goes dark.
                    if (kb.tKey.wasPressedThisFrame) { game.MenuToggleTube(); return; }
                    if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                    { game.MenuChoose(); return; }
                    if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                    { game.MenuMove(-1); return; }
                    if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                    { game.MenuMove(1); return; }
                    // LEFT/RIGHT step the selected row -- the way back down a volume (v111)
                    if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                    { game.MenuStep(-1); return; }
                    if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                    { game.MenuStep(1); return; }
                }
                // THE POINTER (v119). Hover is tracked every frame so the row under the cursor lights up,
                // and a click is resolved against the row first and the room's props second. A click that
                // lands on nothing still chooses -- the old behaviour -- so a keyboard player who happens to
                // click somewhere harmless is never stuck.
                var mm = Mouse.current;
                var ts = Touchscreen.current;
                int px = -1, py = -1;
                if (mm != null) { var pos = mm.position.ReadValue(); ToCanvas(pos, out px, out py); }
                else if (ts != null && ts.primaryTouch.press.isPressed)
                { var pos = ts.primaryTouch.position.ReadValue(); ToCanvas(pos, out px, out py); }

                if (px >= 0) game.MenuPointer(px, py);
                else game.MenuPointerLeave();

                bool mouseClick = mm != null && mm.leftButton.wasPressedThisFrame;
                bool touchTap = ts != null && ts.primaryTouch.press.wasPressedThisFrame;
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
                if (kb != null)
                {
                    if (kb.xKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) game.IntroSkip();
                    else if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) game.IntroAdvance();
                }
                var m0 = Mouse.current;
                bool tapped = (m0 != null && m0.leftButton.wasPressedThisFrame) ||
                              (Touchscreen.current != null &&
                               Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
                if (tapped) game.IntroAdvance();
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
                if (kb != null)
                {
                    if (game.IncidentOpen)
                    {
                        // THE RECEIPT COMES FIRST (v130.23, BUG-102). Once the alarm has been answered the
                        // card is showing what the answer cost, and only a press that dismisses THAT may move
                        // the day. Before this, the press after an answer fell through to the day summary and
                        // then to the next day -- "clicking anywhere takes me to day 5".
                        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                        { game.DismissIncidentReceipt(); return; }
                        if (game.IncidentSettled)
                        {
                            // the alarm is answered: the rows are spent, and nothing here may reach the day
                            if (kb.tabKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame ||
                                kb.digit2Key.wasPressedThisFrame || kb.digit3Key.wasPressedThisFrame)
                            { game.DenyCue(); return; }
                            return;
                        }
                        if (kb.tabKey.wasPressedThisFrame) { game.ToggleIncidentHint(); return; }
                        if (kb.digit1Key.wasPressedThisFrame) { game.AnswerIncidentSlot(1); return; }
                        if (kb.digit2Key.wasPressedThisFrame) { game.AnswerIncidentSlot(2); return; }
                        if (kb.digit3Key.wasPressedThisFrame) { game.AnswerIncidentSlot(3); return; }
                        if (kb.digit4Key.wasPressedThisFrame || kb.digit5Key.wasPressedThisFrame ||
                            kb.digit6Key.wasPressedThisFrame || kb.aKey.wasPressedThisFrame ||
                            kb.sKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame ||
                            kb.lKey.wasPressedThisFrame)
                        { game.DenyCue(); return; }          // a dead key answers, and it says so
                    }
                    else
                    {
                        // the ending: SPACE/ENTER and R both start a new run, ESC does nothing (there is no
                        // screen behind this one to go back to, and a half-restarted run is worse than a
                        // restart the player can see).
                        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                            kb.rKey.wasPressedThisFrame)
                        { game.Restart(); return; }
                    }
                }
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

            // THE WALK OWNS EVERY KEY WHILE IT IS UP (v130.21, BUG-100), and it is asked BEFORE the desk.
            //
            // The player got to his fourth night, found the walk on screen, and reported "nothing happens when I
            // press any of the keys". There were two faults and this is the second one: only SPACE and ENTER did
            // anything on the walk, and every other key fell through to A/S/C/L on the desk behind a page that
            // covers it. A screen that swallows a key silently is indistinguishable from a game that has crashed.
            // Now every key the walk can see is either a page turn or a receipt, and it never reaches the desk.
            // v130.70 (A40): THE WALK IS A PLACE NOW, AND THESE ARE ITS KEYS.
            //
            // LEFT / RIGHT walk. UP takes the lift when you are standing at it, and does nothing anywhere else --
            // the strip says so, which is why a press at a wall is not a dead key. DOWN goes back the way you came.
            // SPACE / ENTER / UP is ACTION: inspect, talk, watch, use the lift or stairs, or exit. J is the
            // optional jump key only. Keep those paths disjoint so Space cannot jump instead of inspecting.
            if (game.ShowingSweep && kb != null)
            {
                // THE LEGEND ON THE STRIP IS A PROMISE (v130.71, BUG-246). It used to print
                // `SPACE WALK  [S] SHIFT  [X] DESK` and NONE of the three did what it said: SPACE turned a page,
                // [S] printed nothing, [X] printed a page cue and closed nothing. He pressed all three and
                // reported all three. Each key below is one the game actually answers, and it is named on the
                // strip in `SweepScript.HintLine()` -- the same words, because the gate drives this router.
                //
                //   [A]/[LEFT]  walk left          [D]/[RIGHT] walk right
                //   [W]/[UP]    ACTION in reach; SPACE/ENTER are the same action (including INSPECT DESK)
                //   [S]/[DOWN]  step back the way you came (a look back, never off the floor)
                //   [J]         jump, read only by SweepView's physics tick; it never calls SweepAct
                //   [X] / ESC   clock out. TAB reads the board. The strip names these controls.
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                { game.SweepStep(-1); return; }
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                { game.SweepStep(1); return; }
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame ||
                    kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                { game.SweepAct(); return; }
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                { game.SweepStepBack(); return; }
                // [TAB] READS THE BOARD WITHOUT LEAVING THE WALK (v130.72, BUG-252). It prints the security line
                // on the strip instead of opening a panel over the page.
                if (kb.tabKey.wasPressedThisFrame)
                { game.SweepReadBoard(); return; }
                if (kb.xKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                { game.SweepClockOut(); return; }
                // ANY OTHER KEY IS SILENT ON PURPOSE (v130.72). This used to cue a footstep for a key that did
                // nothing, which is a sound claiming the player moved when they did not.
                return;
            }

            // ==========================================================================================
            // THE POINTER IS READ BEFORE THE KEYS, AND THIS LINE IS THE WHOLE OF BUG-175 (v130.48).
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
                else if (bootstrap != null && _pressStartedOn.HasValue)
                {
                    // a hold or a drag on a pad: the desk hears the deny cue and nothing else. No stamp, no day,
                    // no state. (A press on bare room never reaches here as a "hold" -- it has no object.)
                    bootstrap.CueDeniedHold();
                }
                _pressStartedOn = null;
                return;
            }

            if (kb != null)
            {
                // ---- THE HELP PAGE SWALLOWS THE DESK KEYS WHILE IT IS UP (v130.28, BUG-112).
                //
                // It is a full-screen page, so the desk behind it must not answer: H or ESC closes it, and
                // nothing else does anything except the deny cue saying "the press arrived". Without this,
                // A on the help page would stamp the applicant the player has not read yet -- the exact
                // failure the tap-window fix (BUG-105) exists to prevent, one screen over.
                if (game.HelpVisible)
                {
                    if (kb.hKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame ||
                        kb.xKey.wasPressedThisFrame)
                    { game.ToggleHelp(); return; }
                    // A and D turn the page, exactly as they turn the letter's sheets
                    if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                    { game.HelpPageTurn(-1); return; }
                    if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                    { game.HelpPageTurn(1); return; }
                    // every key the desk honours, asked one by one: a silent swallow is indistinguishable
                    // from a crash, so a key that does nothing on this page still answers with the deny cue.
                    if (kb.aKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame ||
                        kb.fKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame ||
                        kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                        kb.digit1Key.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame ||
                        kb.digit3Key.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame ||
                        kb.digit5Key.wasPressedThisFrame || kb.digit6Key.wasPressedThisFrame ||
                        kb.vKey.wasPressedThisFrame)
                        game.CueDeniedHold();
                    return;
                }
                // ---- THE CLIPBOARD OWNS THE DESK KEYS WHILE IT IS UP (v132).
                if (game.ClipboardOpen)
                {
                    game.SetClipboardKeyboardLowered(kb.spaceKey.isPressed);
                    if (kb.spaceKey.isPressed || kb.spaceKey.wasReleasedThisFrame) return;
                    if (kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame || kb.vKey.wasPressedThisFrame)
                    { game.SetClipboardKeyboardLowered(false); game.CloseClipboard(); return; }
                    if (kb.leftArrowKey.wasPressedThisFrame) { game.SelectClipboardRegion(-1); return; }
                    if (kb.rightArrowKey.wasPressedThisFrame) { game.SelectClipboardRegion(1); return; }
                    if (kb.enterKey.wasPressedThisFrame)
                    { game.InspectSelectedClipboardRegion(); return; }
                    game.CueDeniedHold();
                    return;
                }
                // ---- THE INBOX OWNS THE DESK KEYS WHILE IT IS UP (v130.50, docs/95 row A07).
                //
                // The fourth page, obeying the rule the other three were taught one bug at a time: a full-screen
                // page that lets the desk's keys through stamps the applicant standing behind it. I (or ESC or
                // X) closes, A/LEFT and D/RIGHT turn, SPACE/ENTER is the answer -- the same key that commits a
                // stamp commits a verdict, deliberately, because both are "yes, this is what I say". Everything
                // else answers with the deny cue: a key that does nothing silently is a crash to the player.
                if (game.InboxOpen && !game.HelpVisible)
                {   // the help page outranks it, as it outranks everything: opening HELP over the inbox leaves one
                    // set of keys live, and they are the help page's
                    if (kb.xKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame ||
                        kb.iKey.wasPressedThisFrame)   // I: inbox, the plate's own letter
                    { game.CloseInbox(); return; }
                    if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                    { game.InboxTurn(-1); return; }
                    if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                    { game.InboxTurn(+1); return; }
                    // ---- THE THREE VERDICTS ON THE THREE NUMBER KEYS, the same digits the letter's flag tabs
                    // use. SPACE does NOT answer here: on every other screen it means "go on", and a key that
                    // silently means APPROVE on one screen is how a player waves a phish through by reflex.
                    if (kb.digit1Key.wasPressedThisFrame) { game.InboxAnswer(InboxVerdict.Allow); return; }
                    if (kb.digit2Key.wasPressedThisFrame) { game.InboxAnswer(InboxVerdict.Refuse); return; }
                    if (kb.digit3Key.wasPressedThisFrame) { game.InboxAnswer(InboxVerdict.Report); return; }
                    if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                    { game.CueDeniedHold(); return; }
                    if (kb.sKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame ||
                        kb.fKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame ||
                        kb.hKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame ||
                        kb.tabKey.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame ||
                        kb.digit5Key.wasPressedThisFrame || kb.digit6Key.wasPressedThisFrame ||
                        kb.vKey.wasPressedThisFrame)
                        game.CueDeniedHold();
                    return;
                }

                // ---- THE LETTER PAGE OWNS THE DESK KEYS WHILE IT IS UP (v130.32, BUG-130).
                //
                // Same structure as the help page above, and it is here for the same reason: a full-screen page
                // that lets A/S/C through stamps the applicant standing behind the sheet the player is still
                // reading. That was not a hypothetical -- A also means PREV on the pages this game prints, so a
                // player pressing A to turn back a sheet STAMPED the person they had not read. The page's keys
                // are the page's controls: A/LEFT is PREV, D/RIGHT is NEXT (a shortcut for the pads that are
                // painted on the band), 1..5 tick a flag, L/X/ESC close it. Everything else answers with the
                // deny cue, because a key that does nothing silently is indistinguishable from a crash.
                if (game.LetterOpen)
                {
                    if (kb.lKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame ||
                        kb.escapeKey.wasPressedThisFrame)
                    { game.ToggleLetter(); return; }
                    if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                    { game.LetterTurn(-1); return; }
                    if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                    { game.LetterTurn(+1); return; }
                    if (kb.digit1Key.wasPressedThisFrame) { game.NumberKey(1); return; }
                    if (kb.digit2Key.wasPressedThisFrame) { game.NumberKey(2); return; }
                    if (kb.digit3Key.wasPressedThisFrame) { game.NumberKey(3); return; }
                    if (kb.digit4Key.wasPressedThisFrame) { game.NumberKey(4); return; }
                    if (kb.digit5Key.wasPressedThisFrame) { game.NumberKey(5); return; }
                    if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                        kb.sKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame ||
                        kb.fKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame ||
                        kb.hKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame ||
                        kb.digit6Key.wasPressedThisFrame || kb.vKey.wasPressedThisFrame)
                        game.CueDeniedHold();
                    return;
                }
                if (kb.lKey.wasPressedThisFrame) game.ToggleLetter();
                if (kb.xKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) game.CloseLetter();
                if (kb.hKey.wasPressedThisFrame) game.ToggleHelp();
                // I = the inbox (v130.50, docs/95 row A07): the plate's own letter, next to H for help.
                if (kb.iKey.wasPressedThisFrame) game.ToggleInbox();
                // V = secondary access to the applicant's application/ID clipboard.
                if (kb.vKey.wasPressedThisFrame) game.ToggleClipboard();
                // F = the monitor's power switch (v130.4). The player asked how to turn it on; this is how.
                if (kb.fKey.wasPressedThisFrame) game.ToggleMonitor();
                // K = the DESK LAMP's switch (v130.5). The room has two practicals; F was the only switch on
                // the desk, so the lamp was the one light the player could not prove was lighting anything.
                if (kb.kKey.wasPressedThisFrame) game.ToggleLamp();
                // ALERTS (v119.6): TAB is the one key the desk and the letter both honour, because the panel is
                // read-only and never steals a decision. ESC closes it before it closes anything else.
                // v130.18: while the night is running TAB is the FIELD MANUAL's key, not the alerts panel.
                // One key, two meanings, decided by which screen is up -- and the manual is the only thing in
                // this game that charges time for being read, so it must be the obvious press, not a hidden one.
                if (kb.tabKey.wasPressedThisFrame)
                {
                    if (game.IncidentOpen) game.ToggleIncidentHint();
                    else game.ToggleAlerts();
                }
                else if (game.AlertsOpen && (kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame))
                { game.CloseAlerts(); return; }
                if (kb.aKey.wasPressedThisFrame) game.Approve();
                if (kb.sKey.wasPressedThisFrame) game.Reject();
                // C = CONTAIN (v130.16). Next to A and S on purpose: a verdict you cannot reach without a
                // mouse is a verdict most players will never use, and this one is the whole point of the
                // round. It obeys the same refusal as the pad -- DeskBootstrap.Contain checks the evidence.
                if (kb.cKey.wasPressedThisFrame) game.Contain();
                // The walk owns SPACE while it is on screen: turning a page must never also advance the
                // day behind it. Order matters here, not cleverness.

                if (kb.digit1Key.wasPressedThisFrame) game.NumberKey(1);
                if (kb.digit2Key.wasPressedThisFrame) game.NumberKey(2);
                if (kb.digit3Key.wasPressedThisFrame) game.NumberKey(3);
                if (kb.digit4Key.wasPressedThisFrame) game.NumberKey(4);
                if (kb.digit5Key.wasPressedThisFrame) game.NumberKey(5);
                if (kb.digit6Key.wasPressedThisFrame) game.NumberKey(6);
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
            // THE WALK ON A TOUCH SCREEN (v130.70, A40). A player with no arrow keys must still be able to walk,
            // so a press is read by WHERE it lands: the left third of the page steps left, the right third steps
            // right, and the middle is ACTION -- which is talk, watch, lift or out, depending on what is in reach.
            // The split is in the same canvas space the walker's own x lives in, so the third a player presses is
            // the third they are walking towards.
            if (bootstrap != null && bootstrap.ShowingSweep)
            {
                var wp = ScreenToCanvasTopDown(screenPoint, Screen.width, Screen.height);
                if (wp.X < 160f)      { bootstrap.SweepStep(-1); return; }
                if (wp.X > 320f)      { bootstrap.SweepStep(1);  return; }
                bootstrap.SweepAct();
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
            if (bootstrap.HelpVisible || bootstrap.LetterOpen || bootstrap.ClipboardOpen)
            {
                if (bootstrap.HudObjects != null && !bootstrap.HudObjects.IsEmpty) bootstrap.HudObjects.Click(hx, hy);
                return;
            }

            // A TAP ON THE MONITOR IS ITS POWER BUTTON (v130.4). The glass is the one object on the desk that
            // the brief says the player must be able to switch, and a key alone is not discoverable on a
            // touchscreen. It comes after the HUD so a stamp pad over the glass still wins.
            if (hx >= DeskBootstrap.MonitorGlassL && hx <= DeskBootstrap.MonitorGlassR &&
                hy >= DeskBootstrap.MonitorGlassT && hy <= DeskBootstrap.MonitorGlassB)
            {
                // ---- THE GLASS DOES WHAT ITS OWN BOTTOM ROW SAYS (v130.28, BUG-113).
                //
                // The tube's last row is the prompt "> READ LETTER" (now "L OR LETTER PLATE"). A tap used to
                // switch the tube off, so the one line that told the player to read the letter was the one
                // control that hid it: his report was "I can't click read letter". While the tube is LIT and
                // there is a letter he can still open, the glass opens it; the power switch keeps F, and it
                // gets the tap whenever the letter is not openable (already read, already stamped, another
                // screen up). Both behaviours are named in the help page.
                bool litAndReadable = bootstrap.MonitorLit && bootstrap.LetterReadable;
                if (litAndReadable) bootstrap.ToggleLetter();
                else bootstrap.ToggleMonitor();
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
            if (bootstrap.LetterOpen || bootstrap.ClipboardOpen || bootstrap.ShowDebrief ||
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

            if (bootstrap == null || bootstrap.LetterOpen || bootstrap.ClipboardOpen || bootstrap.ShowDebrief ||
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
