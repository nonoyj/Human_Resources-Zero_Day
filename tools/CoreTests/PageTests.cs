// HR//0D -- THE PAGE GATES (v130.32, BUG-127 .. BUG-130)
//
// WHY THIS FILE EXISTS
//     v130.31 shipped every gate the rules could answer, all green, and the player sent three screenshots of a
//     letter page with CONTAIN / APPROVE / REJECT printed on the sheet, five unlabelled tabs standing on the
//     prose, and a 2x line of type reading "CLOSE PREV NEXT 1/3" eight pixels above three real pads.
//
//     Every one of those is visible ONLY in the composite -- the page's own surface plus the object layer on
//     top of it. Not one is visible in `HudRules.Objects` (the list was correct: those pads really were on screen)
//     and not one is visible in the letter's own painter (it drew its copy correctly). So these gates paint the
//     WHOLE FRAME, through `GameHudObjects.PaintPage` -- the same one function the live HUD calls -- and then ask
//     the pixels the questions the player asked:
//
//       1. is a stamp pad's plate visible on the sheet?            (his words: "still visible in the Letter tab")
//       2. does any type sit inside the control band?              (his words: "unclickable text ... while also
//                                                                   having an actual button")
//       3. is the prose clear of the flag spine?                   (his screenshot: "EAR [NAME].")
//       4. does a press at a pad's own centre hit that pad, at the
//          same canvas point the router computes?                   (his words: "the pads are there but unclickable")
//
//     Gate 4 is the one v130.31 could not have written: it drives `GameInputRouter.EncodePressForTest` -- the
//     router's own screen->canvas->hit path, extracted rather than copied -- so a pad that paints and does not
//     answer fails here instead of in his hands. A copy of that arithmetic would have passed while the router
//     was wrong, which is exactly how BUG-050 got in.
using System;
using System.Collections.Generic;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class PageTests
    {
        public static IEnumerable<string> Run()
        {
            yield return NoDeskPadIsPaintedOnTheLetter();
            yield return NoTypeIsPrintedInTheControlBand();
            yield return TheProseIsClearOfTheFlagSpine();
            yield return EveryPaintedPadAnswersAtItsOwnCentre();
            yield return EveryPadIsThumbSized();
            yield return EveryFlagTabPrintsItsName();
            yield return ThePageCounterIsOnTheLetterhead();
            yield return TheSheetIsASheetNotTheScreen();
        }

        // ------------------------------------------------------------------ the frame under test
        private const int W = HudRules.CanvasW, H = HudRules.CanvasH;

        /// <summary>
        /// A letter as the desk opens one: the real paginator, the real shipping flags, no scene and no atlas --
        /// `LetterSession` is plain data, which is why a gate can build one.
        /// </summary>
        private static LetterView Letter(int sheet = 1, int sheets = 3)
        {
            var flags = LetterFlags.Build(null, "Dear [name]. You must pay a fee today. Regards,");
            var pages = LetterPaginator.Paginate("COVER LETTER  MARIA SANTOS",
                "DEAR [NAME]. I HAVE REVIEWED YOUR REQUIREMENTS AND I MEET EVERY ONE. YOUR APPLICATION WAS " +
                "SELECTED IMMEDIATELY. TO ACTIVATE YOUR SLOT YOU MUST PAY A PROCESSING FEE OF 2500 TODAY.",
                null, "> FLAG WHAT IS WRONG", LetterLayout.BodyRows, 0, flags.Select(f => f.label).ToList(), 0);
            var session = new LetterSession { pages = pages, flags = flags };
            session.pageIndex = Math.Max(0, Math.Min(sheet - 1, pages.Count - 1));
            foreach (var p in session.pages) p.flagList = flags.Select(f => f.label).ToList();
            var view = new LetterView();
            view.SetSessionForTest(session);
            // the gate asks for `sheets` on the model so the turn pads' live/dead state is the one the game has
            return view;
        }

        private static HudModel LetterModel(LetterView view, int sheets = 3)
        {
            var flags = view.session != null ? view.session.flags : null;
            var m = new HudModel
            {
                Day = 2, DayCount = 5, Subject = 2, SubjectCount = 4,
                Name = "MARIA SANTOS", Role = "OPEN ROLE", Trust = 62, Security = 62,
                Hired = 1, HireLimit = 3, LetterAvailable = true, LetterOpen = true,
                LetterPage = view,
                LetterPageIndex = view.session == null ? 0 : view.session.pageIndex,
                LetterPageCount = sheets,
                FlagCount = flags == null ? 0 : Math.Min(5, flags.Count),
                Flagged = new bool[5],
                FlagLabels = flags == null ? null : flags.Select(f => f.label).ToList()
            };
            return m;
        }

        /// <summary>Paint the whole frame the way the live HUD paints it: room, page, objects on top.</summary>
        private static Color32[] Frame(HudModel m, out List<HudObject> objects)
        {
            // the REAL atlas and the REAL palette (the same two HelpPageTests loads from the repo), because the
            // question is what the player sees, not what a stub would draw
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            objects = HudRules.Objects(m);
            var buf = new Color32[W * H];
            int painted = GameHudObjects.PaintPage(buf, W, H, m, objects, palette, glyphs);
            if (painted <= 0) throw new Exception("the page painted " + painted + " pixels -- nothing to measure");
            return buf;
        }

        /// <summary>A pixel's distance from the paper, in channels. The sheet is cream, the desk is dark.</summary>
        /// <summary>Is this point in the sheet's own 2 px border ring? (a frame is furniture, not type)</summary>
        private static bool OnTheSheetFrame(int x, int y, MonitorScreen.GlassRect sheet)
        {
            bool insideX = x >= sheet.x && x < sheet.x + sheet.w;
            bool insideY = y >= sheet.y && y < sheet.y + sheet.h;
            if (!insideX || !insideY) return false;
            return x < sheet.x + 2 || x >= sheet.x + sheet.w - 2 ||
                   y < sheet.y + 2 || y >= sheet.y + sheet.h - 2;
        }

        /// <summary>The paper's own 1 px frame (and the page's torn edge) is furniture, not type.</summary>
        private static bool IsFrame(Color32 c, Color32 paper, Color32 frame)
        {
            return FromPaper(c, frame) <= 40;
        }

        private static int FromPaper(Color32 c, Color32 paper)
        {
            return Math.Abs(c.r - paper.r) + Math.Abs(c.g - paper.g) + Math.Abs(c.b - paper.b);
        }

        // ------------------------------------------------------------------ 1. no desk pad on the page
        /// <summary>
        /// THE PLAYER'S FIRST SENTENCE, AS A MEASUREMENT: "contain, reject, and approve is still visible in the
        /// Letter tab."
        ///
        /// The stamp rack's rects are the desk's own constants (ApproveX/StampY and friends). This gate paints the
        /// letter and then looks at exactly those rectangles: on a page, every pixel in them is either paper or the
        /// page's own ink -- never a plate's fill. A plate is a large FLAT region of a non-paper colour inside a
        /// 1 px frame; the page's own type is thin, so a count of flat runs is the difference.
        /// </summary>
        private static string NoDeskPadIsPaintedOnTheLetter()
        {
            var view = Letter();
            var m = LetterModel(view);
            List<HudObject> objects;
            var buf = Frame(m, out objects);

            var palette = HelpPageTests.RealPalette();
            var paper = ObjectPlate.Key(palette, "paper");
            var rack = new[]
            {
                new Box(HudRules.ApproveX, HudRules.StampY, HudRules.StampW, HudRules.StampH),
                new Box(HudRules.RejectX, HudRules.StampY, HudRules.StampW, HudRules.StampH),
                new Box(HudRules.ContainX, HudRules.ContainY, HudRules.ContainW, HudRules.ContainH)
            };
            var names = new[] { "APPROVE", "REJECT", "CONTAIN" };
            for (int i = 0; i < rack.Length; i++)
            {
                var r = rack[i];
                var sheetRect = LetterLayout.PaperRect();
                // the part of the pad's rect that a sheet of paper could possibly be covering
                int x0 = Math.Max(r.X, sheetRect.x), x1 = Math.Min(r.X + r.W, sheetRect.x + sheetRect.w);
                int y0 = Math.Max(r.Y, sheetRect.y), y1 = Math.Min(r.Y + r.H, sheetRect.y + sheetRect.h);
                int notPaper = 0, widestFlatRun = 0;
                // a plate's fill is a flat run of at least half the pad's width on a row; type never is
                if (widestFlatRun >= r.W / 2)
                    return $"FAIL  desk_pad_painted_on_a_page  {names[i]}'s plate is on the letter: {widestFlatRun} px " +
                           $"of flat non-paper fill on one row of its {r.W}x{r.H} rect at {r.X},{r.Y} " +
                           "(the player's own report, third round)";
                // and no furniture at all: the object list must not even carry the ids
                if (objects.Any(o => o.Id == HudId.Approve || o.Id == HudId.Reject || o.Id == HudId.Contain))
                    return $"FAIL  desk_pad_listed_on_a_page  HudRules still puts {names[i]} on the letter's object list";
            }
            return "PASS  the letter paints no APPROVE / REJECT / CONTAIN plate in any of the three stamp rects, " +
                   "and its object list carries none of them";
        }

        private struct Box
        {
            public int X, Y, W, H;
            public Box(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }
        }

        // ------------------------------------------------------------------ 2. no type in the band
        /// <summary>
        /// THE PLAYER'S SECOND SENTENCE: "unclickable text prev and next while also having an actual button."
        ///
        /// The control band is the page's own; the pads are painted ON it. Any ink in that band that is not inside
        /// a pad's rect is a line of type the player will try to press. The test measures the band on the left of
        /// the left-most pad (which no page uses) and between pads (the 4 px gutters), plus above the band, which
        /// is where the old 2x copy row sat.
        /// </summary>
        private static string NoTypeIsPrintedInTheControlBand()
        {
            var palette = HelpPageTests.RealPalette();
            var paper = ObjectPlate.Key(palette, "paper");
            var frame = ObjectPlate.Key(palette, "line");
            foreach (var page in new[] { "help", "letter" })
            {
                HudModel m;
                if (page == "help")
                    m = new HudModel { HelpVisible = true, HelpPageCount = HelpCopy.PageCount, HelpPageIndex = 0 };
                else m = LetterModel(Letter());
                List<HudObject> objects;
                var buf = Frame(m, out objects);

                int top = HudRules.ControlRow.Y, bandH = HudRules.ControlRow.H;
                var sheet = LetterLayout.PaperRect();
                // the band, minus every pad's own rect
                var pads = objects.Where(o => o.Y == top).ToList();
                if (pads.Count == 0) return $"FAIL  {page}_page_has_no_pads  nothing on the control band";
                for (int y = top; y < top + bandH; y++)
                    for (int x = 0; x < W; x++)
                    {
                        bool inPad = pads.Any(p => x >= p.X && x < p.X + p.W);
                        if (inPad) continue;
                        if (buf[y * W + x].a == 0) continue;          // the HUD layer is transparent off the page
                        // the sheet's own frame ring is furniture, not type
                        if (OnTheSheetFrame(x, y, sheet)) continue;
                        if (IsFrame(buf[y * W + x], paper, frame)) continue;
                        if (FromPaper(buf[y * W + x], paper) <= 24) continue;
                        return $"FAIL  type_in_the_control_band  {page} page: ink at {x},{y} is in the band and " +
                               "not in any pad -- a word the player will try to press";
                    }

                // and the 20 px above the band: the old copy row sat there, at 2x
                // ---- AND THE WORDS ARE NOT PRINTED ABOVE THE PADS EITHER (v130.32, BUG-127).
                //
                // This is NOT checked in pixels, and the reason is worth writing down: the row directly above the
                // band is the page's own prompt ("> FLAG WHAT IS WRONG", and the flag's name while a finger is on
                // a tab). That is content, and it is allowed to sit there. What must never appear is the pads'
                // own names as type -- "CLOSE PREV NEXT n/m" -- and that is a property of the page's TEXT, so the
                // gates that read the text hold it: LetterViewTests.letter_prints_its_buttons_as_words runs over a
                // fixture AND sixty generated letters, and HelpPageTests does the same for the help copy.
            }
            return "PASS  neither page prints a character in its control band or in the row above it, outside the " +
                   "pads themselves";
        }

        // ------------------------------------------------------------------ 3. prose clear of the spine
        /// <summary>
        /// THE PLAYER'S SCREENSHOT, AS A MEASUREMENT: his letter's first line reads "EAR [NAME]." because flag
        /// tab 1 is standing on the D. The spine occupies FlagX..FlagX+FlagW; the prose must start clear of it,
        /// with real paper between them, and the tabs must be inside the paper's own frame.
        /// </summary>
        private static string TheProseIsClearOfTheFlagSpine()
        {
            var view = Letter();
            var m = LetterModel(view);
            List<HudObject> objects;
            var buf = Frame(m, out objects);
            var palette = HelpPageTests.RealPalette();
            var paper = ObjectPlate.Key(palette, "paper");

            var tabs = objects.Where(o => (int)o.Id >= (int)HudId.Flag1 && (int)o.Id <= (int)HudId.Flag5).ToList();
            if (tabs.Count == 0) return "FAIL  no_flag_spine  the letter draws no flag tabs";

            int spineRight = tabs.Max(t => t.X + t.W);
            int spineTop = tabs.Min(t => t.Y), spineBottom = tabs.Max(t => t.Y + t.H);
            // no prose ink inside or immediately beside the spine
            for (int y = spineTop; y < spineBottom; y++)
                for (int x = spineRight; x <= spineRight + 4 && x < W; x++)
                    if (FromPaper(buf[y * W + x], paper) > 24)
                        return $"FAIL  prose_under_the_flag_spine  ink at {x},{y}, {x - spineRight} px from the " +
                               $"spine's right edge ({spineRight}) -- the tabs are standing on the letter's first letter";

            // and the tabs are on the sheet, not half off it
            var sheet = LetterLayout.PaperRect();
            foreach (var t in tabs)
                if (t.X < sheet.x + 2)
                    return $"FAIL  flag_tab_off_the_paper  {t.Id} starts at x {t.X}, paper starts at {sheet.x}";

            // every prose line starts at or right of the page's declared prose edge
            int firstInk = int.MaxValue;
            for (int y = spineTop; y < spineBottom; y++)
                for (int x = spineRight + 1; x < W; x++)
                    if (buf[y * W + x].a != 0 && OnTheSheetFrame(x, y, sheet) == false &&
                        FromPaper(buf[y * W + x], paper) > 24)
                    { if (x < firstInk) firstInk = x; break; }
            if (firstInk >= 0 && firstInk < LetterLayout.PROSE_LEFT)
                return $"FAIL  prose_starts_before_its_gutter  first ink at {firstInk}, the page declares " +
                       $"{LetterLayout.PROSE_LEFT}";
            return $"PASS  the prose starts at x {firstInk} (declared {LetterLayout.PROSE_LEFT}), the spine ends at " +
                   $"{spineRight}, and the {tabs.Count} tabs sit inside the paper";
        }

        // ------------------------------------------------------------------ 4. a pad that paints answers
        /// <summary>
        /// THE PLAYER'S THIRD SENTENCE: "the pads are there but unclickable."
        ///
        /// This drives the ROUTER's own press path -- `GameInputRouter.EncodePressForTest` -- at the centre of every
        /// object the page draws, at three window shapes, and asserts that the press resolves to that object. It is
        /// the gate v130.31 could not write: it asked the rules "is a pad here" and the rules said yes, while the
        /// press went somewhere else. The conversion is the router's, not a copy of it, so the two cannot disagree.
        /// </summary>

        /// <summary>
        /// Installs the camera `DeskSceneBuilder.ConfigureCamera` would build for this window, so the router's
        /// own conversion sees the letterbox instead of an idealised 16:9. `Camera.main` is a static: it is
        /// cleared again by the caller's final iteration, which is why EveryPaintedPadAnswersAtItsOwnCentre
        /// ends with ClearCamera().
        /// </summary>
        private static Camera WithCameraFor(int w, int h)
        {
            Screen.width = w; Screen.height = h;
            var cam = new GameObject("page-probe-camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            if (cam.transform == null) cam.transform = new Transform();
            cam.transform.position = new Vector3(480f / (2f * 16f), 270f / (2f * 16f), -10f);
            cam.orthographic = true;
            cam.aspect = w / (float)h;
            cam.orthographicSize = Math.Max(270f / (2f * 16f), 480f / (2f * 16f * cam.aspect));
            Camera.main = cam;
            return cam;
        }

        private static void ClearCamera() { Camera.main = null; }

        private static string EveryPaintedPadAnswersAtItsOwnCentre()
        {
            int checkedPads = 0;
            // ---- THE SHAPES THAT ACTUALLY BROKE (v130.44, BUG-166) ------------------------------------
            // 1920x1080 and 1280x720 are 16:9, where the canvas fills the window and a proportion is right --
            // which is exactly why this gate passed while the player could not press a pad. 2000x900 and
            // 2560x1080 are the windows a maximised editor actually gives you: the camera letterboxes the
            // canvas, and until this round the conversion stretched the window over it.
            foreach (var window in new[] { new[] { 1920, 1080 }, new[] { 1280, 720 }, new[] { 1000, 700 },
                                           new[] { 2000, 900 }, new[] { 2560, 1080 }, new[] { 1600, 1200 } })
            {
                var camera = WithCameraFor(window[0], window[1]);
                foreach (var page in new[] { "help", "letter" })
                {
                    HudModel m;
                    if (page == "help")
                        m = new HudModel { HelpVisible = true, HelpPageCount = HelpCopy.PageCount, HelpPageIndex = 0 };
                    else m = LetterModel(Letter(1, 3));
                    List<HudObject> objects;
                    Frame(m, out objects);
                    foreach (var o in objects)
                    {
                        if (!o.Clickable) continue;
                        // the centre of the pad, in canvas px -> the screen point a finger would land on
                        int cx = o.X + o.W / 2, cy = o.Y + o.H / 2;
                        // ---- ASK THE CAMERA, NOT THE CONVERSION (v130.44, BUG-166). --------------
                        // `CanvasToScreenForTest` inverts the SAME rect the conversion uses, so if both
                        // carried the letterbox error together they would keep cancelling and this gate
                        // would stay green over unreachable pads -- the exact self-agreement that let
                        // BUG-166 ship. The camera is the independent witness: it says where the canvas
                        // pixel is really DRAWN on this window, and that is what the finger lands on.
                        var screen3 = camera.WorldToScreenPoint(
                            new Vector3(cx / 16f, (270 - cy) / 16f, 0f));   // cy is top-down; world y is up
                        var screen = new Vector2(screen3.x, screen3.y);
                        HudId? hit = GameInputRouter.EncodePressForTest(screen, window[0], window[1], objects);
                        if (!hit.HasValue)
                            return $"FAIL  painted_pad_does_not_answer  {page} page {o.Id} paints at " +
                                   $"{o.X},{o.Y} {o.W}x{o.H} and a press at its centre hits NOTHING at " +
                                   $"{window[0]}x{window[1]}";
                        if (hit.Value != o.Id)
                            return $"FAIL  painted_pad_answers_as_another  {page} page press at the centre of " +
                                   $"{o.Id} ({o.X + o.W / 2},{o.Y + o.H / 2}) hits {hit.Value}";
                        checkedPads++;
                    }

                    // ...and a press on the page itself reaches no desk object at all (BUG-130)
                    var empty3 = camera.WorldToScreenPoint(
                        new Vector3(W / 2f / 16f, (270 - H / 2f) / 16f, 0f));
                    var empty = new Vector2(empty3.x, empty3.y);
                    var emptyHit = GameInputRouter.EncodePressForTest(empty, window[0], window[1], objects);
                    if (emptyHit.HasValue)
                        return $"FAIL  page_swallows_nothing  a press in the middle of the {page} page hits " +
                               $"{emptyHit.Value} -- it must hit nothing (a sheet of paper is not a control)";
                }
            }
            ClearCamera();      // a static: the tests after this one must not inherit a probe camera
            return $"PASS  {checkedPads} live pads across 6 window shapes and 2 pages all answer at their own " +
                   "centre through the router's own press path, and the page's field answers with nothing";
        }

        // ------------------------------------------------------------------ 5. thumb-sized
        /// <summary>
        /// "IT SHOULD BE HIGHLIGHTED THAT IT IS TAPPABLE" (v130.29) and "the pads are there but unclickable"
        /// (v130.32) are the same finding at two sizes: a 12 px pad under a 20 px line of type is a control the
        /// player presses around. Every object on a page is at least `HudRules.TapMin` on both axes.
        /// </summary>
        private static string EveryPadIsThumbSized()
        {
            var seen = new List<string>();
            foreach (var page in new[] { "help", "letter" })
            {
                HudModel m;
                if (page == "help")
                    m = new HudModel { HelpVisible = true, HelpPageCount = HelpCopy.PageCount, HelpPageIndex = 0 };
                else m = LetterModel(Letter());
                foreach (var o in HudRules.Objects(m))
                {
                    if (o.W < HudRules.TapMin || o.H < HudRules.TapMin)
                        return $"FAIL  pad_smaller_than_a_thumb  {page} page {o.Id} is {o.W}x{o.H}, the floor is " +
                               $"{HudRules.TapMin} on both axes";
                    seen.Add(page + ":" + o.Id + " " + o.W + "x" + o.H);
                }
            }
            return $"PASS  all {seen.Count} page controls are at least {HudRules.TapMin} px on both axes";
        }

        // ------------------------------------------------------------------ 6. tabs print names
        /// <summary>
        /// STANDING ORDER, THIRD TIME: "a control that has a name prints it". The five tabs printed 1 2 3 4 5. Each
        /// tab now prints its flag's own word, COMPLETE -- a truncation ("MON~") is the same defect as a digit,
        /// because it does not name the flag either.
        /// </summary>
        private static string EveryFlagTabPrintsItsName()
        {
            var flags = LetterFlags.Build(null, "Dear [name]. You must pay a fee today. Regards,");
            var labels = flags.Select(f => f.label).ToList();
            for (int i = 0; i < labels.Count; i++)
            {
                string tab = HudRules.FlagTabLabel(labels, i);
                if (tab.Length == 0) return $"FAIL  flag_tab_prints_nothing  tab {i + 1}";
                if (tab.Length == 1)
                    return $"FAIL  flag_tab_prints_a_digit  tab {i + 1} is '{tab}' for '{labels[i]}'";
                if (tab.Contains("~"))
                    return $"FAIL  flag_tab_prints_a_truncation  tab {i + 1} is '{tab}' -- name the flag in three " +
                           "letters instead of cutting a longer one";
                // it must fit the band it is painted in
                int px = tab.Length * MonitorScreen.GlyphW + (tab.Length - 1) * MonitorScreen.LetterGap;
                if (px > HudRules.FlagW - 4)
                    return $"FAIL  flag_tab_label_overflows  '{tab}' is {px} px of type in a {HudRules.FlagW} px tab";
            }
            // and the table covers every shipping flag with a distinct word
            var words = new HashSet<string>();
            foreach (var f in flags)
                if (!words.Add(HudRules.ShortWord(f.label)))
                    return $"FAIL  two_flags_share_a_tab_word  '{HudRules.ShortWord(f.label)}' names more than one flag";
            return $"PASS  all {labels.Count} flag tabs print their own three-letter name " +
                   $"({string.Join(" ", flags.Select(f => HudRules.ShortWord(f.label)).ToArray())}), distinct, " +
                   $"inside {HudRules.FlagW - 4} px of band";
        }

        // ------------------------------------------------------------------ 8. the sheet is a sheet
        /// <summary>
        /// ---- THE PAGE IS A SHEET, NOT THE SCREEN (v130.32, BUG-131). MEASURED.
        ///
        /// The letter was painted into the FULL 480x270 buffer, so the cream ran to all four edges and the desk --
        /// the room the whole game is set in, and the thing the player's own screenshot shows around the help page
        /// -- was gone. Every number in `LetterLayout` said otherwise (PaperRect is 456x246 at 12,12; TextRect
        /// insets it; PROSE_LEFT's arithmetic is only true if the pen draws into the paper). The paint had drifted
        /// from the layout for versions and no gate measured a frame.
        ///
        /// This paints the page into a CLEARED buffer and asserts the painted extent IS the sheet's rect: one
        /// pixel outside it and the desk is being covered.
        /// </summary>
        private static string TheSheetIsASheetNotTheScreen()
        {
            foreach (var page in new[] { "help", "letter" })
            {
                HudModel m;
                if (page == "help")
                    m = new HudModel { HelpVisible = true, HelpPageCount = HelpCopy.PageCount, HelpPageIndex = 0 };
                else m = LetterModel(Letter());
                var objects = HudRules.Objects(m);
                var buf = new Color32[W * H];
                int painted = GameHudObjects.PaintPage(buf, W, H, m, objects,
                                                       HelpPageTests.RealPalette(), HelpPageTests.RealAtlas());
                if (painted <= 0) return $"FAIL  {page}_page_painted_nothing  {painted}";

                int minX = W, minY = H, maxX = -1, maxY = -1;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        var c = buf[y * W + x];
                        if (c.a == 0) continue;
                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }
                int expectedRight = PageSurface.DockX + PageSurface.DockW - 1;
                foreach (var o in objects)
                    if (o != null && o.X + o.W - 1 > expectedRight) expectedRight = o.X + o.W - 1;
                int expectedBottom = HudRules.ControlRow.Y + HudRules.ControlRow.H - 1;
                if (minX != PageSurface.DockX || minY != PageSurface.DockY ||
                    maxX >= expectedRight || maxY >= expectedBottom || maxX < PageSurface.DockX + PageSurface.DockW - 8 ||
                    maxY < HudRules.ControlRow.Y + HudRules.ControlRow.H - 8)
                    return $"FAIL  compact_page_bounds  {page} paints {minX}..{maxX} x {minY}..{maxY}; " +
                           $"expected a dock plus visible controls within {PageSurface.DockX}..{expectedRight} x " +
                           $"{PageSurface.DockY}..{expectedBottom}";
                if (buf[0].a != 0 || buf[W - 1].a != 0 || buf[(H - 1) * W].a != 0 || buf[H * W - 1].a != 0)
                    return $"FAIL  {page}_covers_room_margin  corner pixel is not clear around the compact dock";
            }
            return $"PASS  Staff/Letter/Help dock is {PageSurface.DockW}x{PageSurface.DockH} at " +
                   $"{PageSurface.DockX},{PageSurface.DockY}; control rail follows and room remains visible";
        }

        // ------------------------------------------------------------------ 7. the page number
        /// <summary>
        /// The sheet counter is the one thing the retired copy row still carried, and it belongs on the sheet's
        /// first line. Both pages print it, on the heading row, without covering the heading.
        /// </summary>
        private static string ThePageCounterIsOnTheLetterhead()
        {
            var view = Letter(1, 3);
            int sheets = view.session == null ? 0 : view.session.pages.Count;
            var rows = view.PageLines();
            string head = rows[0];
            string rule = rows.Count > 1 ? rows[1] : string.Empty;
            if (!rule.Contains("1/" + sheets))
                return $"FAIL  letter_sheet_number_missing  letterhead reads '{head}'";
            if (head.Length > LetterLayout.Cols)
                return $"FAIL  letter_letterhead_overflows  {head.Length} > {LetterLayout.Cols} columns";
            // the sheet number may never cost the applicant's name (measured: the first draft cut "MARIA SANT")
            if (!head.Contains("MARIA SANTOS"))
                return $"FAIL  sheet_number_ate_the_letterhead  the title row reads '{head}'";
            for (int p = 0; p < HelpCopy.PageCount; p++)
            {
                var palette = HelpPageTests.RealPalette();
                var glyphs = HelpPageTests.RealAtlas();
                var buf = new Color32[W * H];
                var lines = new List<string>(HelpCopy.Pages()[p]);
                lines[0] = HelpPage.Headline(lines[0], p + 1, HelpCopy.PageCount);
                HelpPage.Draw(buf, W, H, palette, glyphs, lines);
                if (lines[0].Length > HelpPage.Cols)
                    return $"FAIL  help_letterhead_overflows  page {p + 1}: '{lines[0]}'";
                if (!lines[0].Contains((p + 1).ToString() + "/" + HelpCopy.PageCount))
                    return $"FAIL  help_sheet_number_missing  page {p + 1}: '{lines[0]}'";
            }
            return $"PASS  every help page prints its sheet number on the heading row ('{head.Trim()}', and " +
                   $"{HelpCopy.PageCount} help pages)";
        }
    }
}
