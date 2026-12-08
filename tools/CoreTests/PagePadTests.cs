// HR//0D -- A PAGE'S OWN CONTROLS, PRESSED WHILE THE PAGE IS UP (v130.48, BUG-175; kept at v130.49).
//
// WHY THIS FILE EXISTS, AND WHY 334 GREEN TESTS MISSED IT.
//
// The player reported the LETTER and HELP plates dead five times. v130.47 fixed the clock and the plates
// started opening -- and he came back with the accurate half: "the Letter and the help button DOES open the
// tabs, but the problem is the buttons IN them." His own state dump agreed in two adjacent lines:
//
//     asked for       letter x2   help x2
//     HelpVisible     False   page 0
//
// Both pages opened twice and both were shut by the same press. The cause was ORDER inside
// `GameInputRouter.Update`: the whole pointer block sat BELOW the `if (kb != null)` keyboard block, and the
// desk branch's `if (game.HelpVisible) { ... return; }` / `if (game.LetterOpen) { ... return; }` returned on
// every frame while a page was up -- before the mouse was ever read. A page could be opened (its pad lives
// above those guards) and could never be closed, turned or flagged by the pointer.
//
// EVERY EXISTING GATE MODELLED THE PAGE AND THE RULES. `LetterViewTests`, `HelpPageTests`, `PageTransformTests`
// and the 54-pad window sweep all ask "does this pad exist and is it where it says it is" -- and the answer was
// always yes, because the pads were perfect. Nothing asked the one question that mattered: WHILE THE PAGE IS
// UP, DOES THE ROUTER STILL READ THE POINTER AT ALL? That is an ordering property of one method, so it is
// gated as one: the source is read and the pointer block must appear ABOVE the keyboard block.
using System;
using System.Collections.Generic;
using System.IO;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class PagePadTests
    {
        private static readonly PixelRect Drawn = new PixelRect(101.2f, 0f, 678.6f, 382f);

        private const int ScreenW = 881, ScreenH = 382;      // the player's own window, from his dump

        public static IEnumerable<string> RunAll()
        {
            yield return ThePointerIsReadBeforeTheKeys();
            yield return EveryPagePadAnswersWhileItsPageIsUp();
            yield return NavigationGeometryAndOwnershipStayShared();
            yield return NoPageTurnsWithOnlyTheKeyboard();
            yield return TheDumpNamesItsOwnBuild();
            yield return RuntimeDumpReportsDeviceGeometry();
            yield return RuntimeDumpWaitsForTheDeskInputOwner();
            yield return RuntimeDumpUsesWritablePlatformPath();
        }

        /// <summary>
        /// THE ORDERING ITSELF, read off the source. This is the one assertion that would have caught BUG-175 on
        /// the day it was written, and it cannot be expressed any other way: the fault was that a `return;` in
        /// one branch made another block unreachable, which is a property of the file, not of any value.
        /// </summary>
        private static string ThePointerIsReadBeforeTheKeys()
        {
            string src = Read("unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs");
            int update = src.IndexOf("private void Update()", StringComparison.Ordinal);
            True(update > 0, "GameInputRouter.Update is gone -- this gate has lost its subject");
            int end = src.IndexOf("private HudId? NightObjectAt", update, StringComparison.Ordinal);
            True(end > update, "could not find the end of Update()");
            string body = StripComments(src.Substring(update, end - update));

            int pointer = body.IndexOf("mouse.leftButton.wasPressedThisFrame", StringComparison.Ordinal);
            True(pointer > 0, "Update() no longer samples the mouse button");
            True(body.Contains("Touchscreen.current") && body.Contains("primaryTouch.press.wasPressedThisFrame"),
                 "Update() no longer samples a touch press");
            True(!body.Contains("Keyboard.current") && !body.Contains("kb."),
                 "a gameplay keyboard route remains in the central input update");
            True(body.Contains("DispatchPointer(point)"),
                 "a same-target touch/mouse release no longer reaches the shared pointer dispatcher");

            int dispatch = src.IndexOf("private void DispatchPointer", end, StringComparison.Ordinal);
            int hover = dispatch < 0 ? -1 : src.IndexOf("private void UpdateHoverOnly", dispatch, StringComparison.Ordinal);
            True(dispatch > end && hover > dispatch, "could not find DispatchPointer() boundaries");
            string pointerBody = StripComments(src.Substring(dispatch, hover - dispatch));
            True(pointerBody.Contains("bootstrap.HelpVisible || bootstrap.LetterOpen") &&
                 pointerBody.Contains("bootstrap.HudObjects.Click(hx, hy)"),
                 "a modal page no longer owns and swallows pointer misses while its own controls remain tappable");
            return "PASS  touch/mouse routes resolve before state fall-through; modal pages own pointer input and no keyboard path remains";
        }

        /// <summary>
        /// With the page up, every pad the page draws must answer at its own centre through the router's own
        /// press path -- the same path the live press takes, at the player's own window shape.
        /// </summary>
        private static string EveryPagePadAnswersWhileItsPageIsUp()
        {
            int pages = 0, padsChecked = 0;

            // ---- the HELP page, both sheets
            for (int page = 0; page < HelpCopy.PageCount; page++)
            {
                var m = new HudModel
                {
                    Day = 1, DayCount = 5, Subject = 1, SubjectCount = 4,
                    Name = "TERESA YLARDE", Role = "INCIDENT RESPONDER", Trust = 80,
                    HelpVisible = true, HelpPageIndex = page, HelpPageCount = HelpCopy.PageCount
                };
                var objects = HudRules.Objects(m);
                int live = 0;
                foreach (var o in objects)
                {
                    if (!o.Clickable) continue;
                    live++;
                    int cx = o.X + o.W / 2, cy = o.Y + o.H / 2;
                    var screen = HRZeroDay.Game.Interaction.GameInputRouter.CanvasToScreenForTest(
                        cx, cy, ScreenW, ScreenH);
                    var hit = HRZeroDay.Game.Interaction.GameInputRouter.EncodePressForTest(
                        new UnityEngine.Vector2(screen.x, screen.y), ScreenW, ScreenH, objects);
                    True(hit.HasValue && hit.Value == o.Id,
                         "help page " + (page + 1) + ": " + o.Id + " is drawn at " + o.X + "," + o.Y + " " +
                         o.W + "x" + o.H + " and a press on its own centre (" + cx + "," + cy + ") answers " +
                         (hit.HasValue ? hit.Value.ToString() : "NOTHING") + " -- the list is [" + Dump(objects) +
                         "] -- the page is up and its control is unreachable (BUG-175)");
                    padsChecked++;
                }
                True(live > 0, "help page " + (page + 1) + " draws nothing pressable at all");
                pages++;
            }

            // ---- the LETTER page, both sheets
            for (int page = 0; page < 2; page++)
            {
                var m = new HudModel
                {
                    Day = 1, DayCount = 5, Subject = 1, SubjectCount = 4,
                    Name = "IMELDA SALAZAR", Role = "COMPLIANCE OFFICER", Trust = 80,
                    LetterOpen = true, LetterAvailable = true,
                    LetterPageIndex = page, LetterPageCount = 3,
                    FlagCount = 5,
                    FlagLabels = new List<string> { "MONEY", "PRESS", "TEMPLATE", "REFEREE", "SIGNATURE" }
                };
                var objects = HudRules.Objects(m);
                int live = 0;
                foreach (var o in objects)
                {
                    if (!o.Clickable) continue;
                    live++;
                    int cx = o.X + o.W / 2, cy = o.Y + o.H / 2;
                    var screen = HRZeroDay.Game.Interaction.GameInputRouter.CanvasToScreenForTest(
                        cx, cy, ScreenW, ScreenH);
                    var hit = HRZeroDay.Game.Interaction.GameInputRouter.EncodePressForTest(
                        new UnityEngine.Vector2(screen.x, screen.y), ScreenW, ScreenH, objects);
                    True(hit.HasValue && hit.Value == o.Id,
                         "letter page " + (page + 1) + ": " + o.Id + " is drawn at " + o.X + "," + o.Y + " " +
                         o.W + "x" + o.H + " and a press on its own centre answers " +
                         (hit.HasValue ? hit.Value.ToString() : "NOTHING") + " (BUG-175)");
                    padsChecked++;
                }
                True(live >= 3, "letter page " + (page + 1) + " draws " + live +
                                " pressable objects -- a page with no way out is a trap");
                pages++;
            }

            return "PASS  " + padsChecked + " page controls across " + pages + " sheets answer at their own " +
                   "centre while their page is up, through the router's own press path at the player's window";
        }

        /// <summary>
        /// RESEARCH-LED CONTRACT: all three page owners keep the established, visible CLOSE / PREV / NEXT row,
        /// identical turn targets and 4 px spacing. Only the CLOSE label and page owner differ. Geometry is not
        /// enlarged or moved in this batch because target bounds are explicitly protected; device-scale adequacy
        /// still requires Unity/device evidence rather than a canvas-pixel claim.
        /// </summary>
        private static string NavigationGeometryAndOwnershipStayShared()
        {
            var cases = new[]
            {
                new {
                    Model = new HudModel { LetterOpen = true, LetterAvailable = true, LetterPageIndex = 1, LetterPageCount = 3 },
                    Close = HudId.Letter, Prev = HudId.PrevPage, Next = HudId.NextPage, CloseLabel = "CLOSE FILE"
                },
                new {
                    Model = new HudModel { HelpVisible = true, HelpPageIndex = 1, HelpPageCount = HelpCopy.PageCount },
                    Close = HudId.HelpPage, Prev = HudId.HelpPrev, Next = HudId.HelpNext, CloseLabel = "CLOSE"
                },
                new {
                    Model = new HudModel { InboxOpen = true, InboxDay = new InboxDay() },
                    Close = HudId.InboxClose, Prev = HudId.InboxPrev, Next = HudId.InboxNext, CloseLabel = "CLOSE"
                }
            };

            int expectedNextX = HudRules.ControlRow.Right - HudRules.TurnW;
            int expectedPrevX = expectedNextX - HudRules.ControlRow.Gap - HudRules.TurnW;
            int checkedControls = 0;
            foreach (var c in cases)
            {
                var objects = HudRules.Objects(c.Model);
                var close = Find(objects, c.Close);
                var prev = Find(objects, c.Prev);
                var next = Find(objects, c.Next);
                True(close != null && prev != null && next != null,
                     c.Close + ": this page owner does not provide all three owned controls");
                True(close.Clickable, c.Close + ": Close must remain the active exit for its owning page");
                True(close.Label == c.CloseLabel && prev.Label == "PREV" && next.Label == "NEXT",
                     c.Close + ": established control labels changed");
                if (c.Close == HudId.InboxClose)
                {
                    var sim = Find(objects, HudId.InboxSimOpen);
                    var allow = Find(objects, HudId.InboxAllow);
                    var refuse = Find(objects, HudId.InboxRefuse);
                    var report = Find(objects, HudId.InboxReport);
                    True(close.X == 60 && close.Y == HudRules.ControlRow.Y && close.W == 40 && close.H == HudRules.ControlRow.H,
                         "InboxClose must be the left-most object on its standardized row");
                    True(allow != null && refuse != null && report != null && sim != null && sim.X == 248 && sim.W == 60,
                         "Inbox row's verdict/simulation controls changed their measured positions");
                }
                else
                {
                    True(close.X == expectedPrevX - HudRules.ControlRow.Gap - HudRules.ControlRow.BandFor(c.CloseLabel) &&
                         close.Y == HudRules.ControlRow.Y && close.W == HudRules.ControlRow.BandFor(c.CloseLabel) &&
                         close.H == HudRules.ControlRow.H,
                         c.Close + ": Close bounds changed from its existing label-fit band");
                    True(close.X + close.W + HudRules.ControlRow.Gap == prev.X,
                         c.Close + ": page exit is not left-most in its control group");
                }
                True(prev.X == expectedPrevX && prev.Y == HudRules.ControlRow.Y &&
                     prev.W == HudRules.TurnW && prev.H == HudRules.TurnH,
                     c.Prev + ": Prev target bounds changed");
                True(next.X == expectedNextX && next.Y == HudRules.ControlRow.Y &&
                     next.W == HudRules.TurnW && next.H == HudRules.TurnH,
                     c.Next + ": Next target bounds changed");
                True(prev.X + prev.W + HudRules.ControlRow.Gap == next.X,
                     c.Close + ": page turn controls overlap or lose their established 4 px spacing");
                checkedControls += 3;
            }
            return "PASS  " + checkedControls + " Close/Prev/Next controls across Letter, Inbox and Field Manual " +
                   "retain their owner, labels, shared turn geometry and current target bounds";
        }

        /// <summary>
        /// THE PLAYER'S SCREENSHOTS (v130.48). On both pages sheet one draws PREV dead grey and the last sheet
        /// draws NEXT dead -- correct, and it must stay correct: a grey pad says "nothing this way". What must
        /// never happen is a page whose ONLY way on is a key, because a phone has no keys.
        /// </summary>
        private static string NoPageTurnsWithOnlyTheKeyboard()
        {
            for (int page = 0; page < HelpCopy.PageCount; page++)
            {
                // ---- THE PREMISE IS PART OF THE TEST, AND THE FIRST CUT GOT IT WRONG (v130.48).
                //
                // This model was built without `HelpPageCount`, so it defaulted to 0 and `HudRules.Available`
                // correctly drew NEXT dead on BOTH sheets: "page 1 + 1 < max(1,0)" is false. The gate then
                // failed, blaming the button. The button was right; the test had lied to it about how many
                // pages there were. The premise is now the same construction the live layer uses
                // (`GameHudObjects.BuildModel`: `m.HelpPageCount = HelpCopy.PageCount`), so a page count can
                // never be the thing that is wrong here without the game being wrong too.
                var m = new HudModel
                {
                    HelpVisible = true, HelpPageIndex = page, HelpPageCount = HelpCopy.PageCount,
                    LetterPageCount = 3
                };
                var objects = HudRules.Objects(m);
                var prev = Find(objects, HudId.HelpPrev);
                var next = Find(objects, HudId.HelpNext);
                var close = Find(objects, HudId.HelpPage);
                True(prev != null && next != null && close != null,
                     "help page " + (page + 1) + " is missing one of CLOSE / PREV / NEXT");
                True(close.Clickable, "help page " + (page + 1) + " has no pressable way out");
                True(prev.Clickable == (page > 0),
                     "help page " + (page + 1) + ": PREV is " + (prev.Clickable ? "live on the first sheet" : "dead mid-book"));
                True(next.Clickable == (page < HelpCopy.PageCount - 1),
                     "help page " + (page + 1) + ": NEXT is " +
                     (next.Clickable ? "live on the last sheet" : "dead mid-book"));
                True(prev.Clickable || next.Clickable,
                     "help page " + (page + 1) + " can only be turned with a key");
            }

            // the letter: PREV dead on sheet one, NEXT dead on the last sheet, and never both
            for (int page = 0; page < 3; page++)
            {
                var m = new HudModel
                {
                    LetterOpen = true, LetterAvailable = true,
                    LetterPageIndex = page, LetterPageCount = 3, FlagCount = 5,
                    FlagLabels = new List<string> { "MONEY", "PRESS", "TEMPLATE", "REFEREE", "SIGNATURE" }
                };
                var objects = HudRules.Objects(m);
                var prev = Find(objects, HudId.PrevPage);
                var next = Find(objects, HudId.NextPage);
                True(prev != null && next != null, "letter sheet " + (page + 1) + " is missing PREV or NEXT");
                True(prev.Clickable == (page > 0), "letter sheet " + (page + 1) + ": PREV is on the wrong sheet");
                True(next.Clickable == (page < 2), "letter sheet " + (page + 1) + ": NEXT is on the wrong sheet");
                True(prev.Clickable || next.Clickable,
                     "letter sheet " + (page + 1) + " can only be turned with a key");
            }
            return "PASS  every sheet of the letter and both help sheets have a pressable turn and a pressable way " +
                   "out; the ends stay grey, never vanished";
        }

        /// <summary>
        /// The dump that cost a day: it printed "130.45" while running a v130.47 build. A diagnostic that
        /// misstates its own provenance makes every line under it suspect, so the version is READ from one
        /// constant and that constant must match the round's bundle.
        /// </summary>
        private static string RuntimeDumpReportsDeviceGeometry()
        {
            string inset = RuntimeStateDump.DisplayMetricsLines(2400, 1080, 480f,
                new UnityEngine.Rect(24f, 0f, 2376f, 1080f),
                new[] { new UnityEngine.Rect(1180f, 0f, 40f, 80f) });
            True(inset.Contains("dpi=480 (reported)"), "device DPI is missing from the runtime dump");
            True(inset.Contains("x=24 y=0 w=2376 h=1080 px, bottom-left origin; inset app window"),
                 "safe-area values or their coordinate origin are not explicit");
            True(inset.Contains("cutout[0] x=1180 y=0 w=40 h=80 px, bottom-left origin"),
                 "reported cutout rectangle or coordinate origin is missing");

            string full = RuntimeStateDump.DisplayMetricsLines(2400, 1080, 0f,
                new UnityEngine.Rect(0f, 0f, 2400f, 1080f), new UnityEngine.Rect[0]);
            True(full.Contains("dpi=0 (unavailable/unknown)"), "unknown DPI must not be presented as a measurement");
            True(full.Contains("full app window"), "full-window safe-area status is not labelled");
            return "PASS  runtime display diagnostics report DPI and safeArea in pixels, label origin, and preserve unknown values";
        }

        private static string RuntimeDumpWaitsForTheDeskInputOwner()
        {
            True(!RuntimeStateDump.DeskOwnsInput(true, false, false),
                 "the front door must not count as active desk input");
            True(!RuntimeStateDump.DeskOwnsInput(false, true, false),
                 "the intro must not count as active desk input");
            True(!RuntimeStateDump.DeskOwnsInput(false, false, true),
                 "the after-hours walk must not count as active desk input");
            True(RuntimeStateDump.DeskOwnsInput(false, false, false),
                 "normal desk mode must be recognized as the active input owner");
            True(RuntimeStateDump.InputOwner(true, false, false) == "FRONT DOOR" &&
                 RuntimeStateDump.InputOwner(false, true, false) == "INTRO" &&
                 RuntimeStateDump.InputOwner(false, false, true) == "AFTER-HOURS WALK" &&
                 RuntimeStateDump.InputOwner(false, false, false) == "DESK",
                 "the dump's input owner labels do not match the active modes");

            string src = Read("unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs");
            int tick = src.IndexOf("public static void Tick(DeskBootstrap game)", StringComparison.Ordinal);
            int guard = src.IndexOf("!DeskOwnsInput(game.ShowingMenu, game.ShowingIntro, game.ShowingSweep)", tick,
                                    StringComparison.Ordinal);
            int timer = src.IndexOf("_t += Time.unscaledDeltaTime", tick, StringComparison.Ordinal);
            True(tick >= 0 && guard > tick && timer > guard,
                 "the automatic timer must defer before accumulating elapsed time outside desk input mode");
            True(src.Contains("cached desk HUD is not evidence of active controls") &&
                 src.Contains("rules say       not compared: ") &&
                 src.Contains("hotspot hit-testing is suspended while "),
                 "a manual off-desk dump can still mislabel cached controls or hotspot geometry as active");
            return "PASS  the automatic runtime dump waits for desk input and labels modal-mode HUD/hotspot data as inactive";
        }

        private static string RuntimeDumpUsesWritablePlatformPath()
        {
            string editor = RuntimeStateDump.ResolveOutputPath(true, @"C:\\Project\\unity\\Assets", @"C:\\unused");
            True(editor.EndsWith(System.IO.Path.Combine("Library", RuntimeStateDump.FileName),
                                 StringComparison.OrdinalIgnoreCase),
                 "Editor dump no longer lands in the project's Library folder");
            string player = RuntimeStateDump.ResolveOutputPath(false, @"/data/app/game.apk",
                                                                @"/storage/emulated/0/Android/data/game/files");
            string expectedPlayer = System.IO.Path.Combine("/storage/emulated/0/Android/data/game/files",
                                                            RuntimeStateDump.FileName);
            True(player == expectedPlayer,
                 "built-player dump must use persistentDataPath, not the APK dataPath");
            bool rejectedEmptyPath = false;
            try { RuntimeStateDump.ResolveOutputPath(false, @"/data/app/game.apk", ""); }
            catch (ArgumentException) { rejectedEmptyPath = true; }
            True(rejectedEmptyPath, "an empty player persistentDataPath must not silently write beside the APK");

            string src = Read("unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs");
            True(src.Contains("Application.isEditor") && src.Contains("Application.persistentDataPath") &&
                 src.Contains("\"state file \" + outputPath"),
                 "runtime dump does not select and print a platform-appropriate output path");
            return "PASS  runtime diagnostics keep the Editor Library path and use the player's writable persistentDataPath";
        }

        private static string TheDumpNamesItsOwnBuild()
        {
            string src = Read("unity/Assets/Scripts/Game/Interaction/RuntimeStateDump.cs");
            True(src.Contains("public const string BuildVersion"),
                 "the state dump has no BuildVersion constant -- the version is a literal again");
            var m = System.Text.RegularExpressions.Regex.Match(src, "BuildVersion\\s*=\\s*\"([0-9.]+)\"");
            True(m.Success, "BuildVersion has no readable value");
            string version = m.Groups[1].Value;
            var ledger = System.Text.RegularExpressions.Regex.Match(
                Read("docs/92-THE-LEDGER.md"), "\\*\\*Last updated:\\*\\*\\s*v([0-9.]+)");
            True(ledger.Success && ledger.Groups[1].Value == version,
                 "BuildVersion " + version + " does not match the current ledger version");

            // the printed line must use the constant, not a number
            True(src.Contains("\"version   \" + BuildVersion"),
                 "the dump still prints a hardcoded version string instead of BuildVersion");
            True(src.Contains("decision state  locked=") && src.Contains("committedIndex=") &&
                 src.Contains("displayedIndex="),
                 "the runtime dump cannot distinguish a locked debrief from a fresh applicant transition");
            True(src.Contains("queueIndex=") && src.Contains("debrief=") && src.Contains("stamped="),
                 "the runtime dump omits the queue/display/debrief state needed to diagnose verdict input");
            True(src.Contains("Screen.dpi") && src.Contains("Screen.safeArea") && src.Contains("Screen.cutouts") &&
                 src.Contains("bottom-left origin") && src.Contains("full app window") && src.Contains("none reported"),
                 "the runtime dump omits DPI, safe-area/cutout rectangles, or their coordinate origin");
            // The code has exactly one numeric version literal: this constant. Comments are removed first, so
            // historical examples in the explanation cannot make the gate fail on a later major round.
            var literals = System.Text.RegularExpressions.Regex.Matches(StripComments(src), "\\\"[0-9]+(?:\\.[0-9]+)*\\\"");
            True(literals.Count == 1,
                 "the dump carries " + literals.Count + " numeric string literals -- only BuildVersion is allowed");
            return "PASS  the state dump reads its own build number (" + version + ") from one constant";
        }

        // ------------------------------------------------------------------ plumbing
        private static string Dump(List<HudObject> list)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var o in list)
                sb.Append(o.Id).Append(o.Clickable ? "+" : "-").Append("(").Append(o.X).Append(",")
                  .Append(o.Y).Append(" ").Append(o.W).Append("x").Append(o.H).Append(") ");
            return sb.ToString();
        }

        private static HudObject Find(List<HudObject> list, HudId id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return list[i];
            return null;
        }

        /// <summary>Blank out every `//` line and every `/* */` region, keeping the line count intact.</summary>
        private static string StripComments(string text)
        {
            var sb = new System.Text.StringBuilder(text.Length);
            bool inBlock = false;
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                char n = i + 1 < text.Length ? text[i + 1] : '\0';
                if (inBlock)
                {
                    if (c == '*' && n == '/') { inBlock = false; sb.Append("  "); i += 2; continue; }
                    sb.Append(c == '\n' ? '\n' : ' ');
                    i++;
                    continue;
                }
                if (c == '/' && n == '*') { inBlock = true; sb.Append("  "); i += 2; continue; }
                if (c == '/' && n == '/')
                {
                    while (i < text.Length && text[i] != '\n') { sb.Append(' '); i++; }
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private static int LineOf(string text, int index)
        {
            int line = 1;
            for (int i = 0; i < index && i < text.Length; i++) if (text[i] == '\n') line++;
            return line;
        }

        private static string Read(string relative)
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity"))))
                dir = dir.Parent;
            if (dir == null) throw new Exception("repo root not found from " + AppContext.BaseDirectory);
            var path = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path)) throw new Exception("cannot read " + relative + " from " + path);
            return File.ReadAllText(path);
        }

        private static void True(bool ok, string what) { if (!ok) throw new Exception(what); }
    }
}
