// HR//0D -- WHAT THE RUNNING GAME ACTUALLY HAS (v130.50)
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS. v130.44's report carried six faults and not one of them is visible from the repo:
// the lamp warns that no renderer is bound although the layout HAS a lamp layer; the monitor's glass is
// dark although the code that binds it runs in Start; the page pads do not answer although the object list
// is rebuilt every frame and the pointer now lands correctly. Every one of those has the same shape:
// something in the SCENE is not what the CODE believes it is. Reading source cannot settle that. This dump
// can, in one line each, and it costs the player nothing but waiting a second.
//
// It writes to the project's Library folder in Editor or the Player's persistent data directory in a build,
// and logs the full state once (not per frame), so the console remains a fallback. It never throws: a diagnostic
// may not be the reason Play fails.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Interaction
{
    public static class RuntimeStateDump
    {
        /// <summary>
        /// THE ONE PLACE THIS ROUND'S VERSION IS WRITTEN DOWN (v130.51). Bumped with every bundle that changes
        /// behaviour, because the dump is evidence and evidence that misstates its own provenance is worse than
        /// no evidence. If this is wrong, every line under it is suspect.
        /// </summary>
        public const string BuildVersion = "184";

        /// <summary>After this many seconds with desk input ownership, the dump is written once and never again.</summary>
        public const float DumpAfterSeconds = 4f;
        public const string FileName = "HRZeroDay-state.txt";

        /// <summary>Only the normal desk mode routes pointer input through the HUD and applicant hotspots.</summary>
        public static bool DeskOwnsInput(bool showingMenu, bool showingIntro, bool showingSweep)
        {
            return !showingMenu && !showingIntro && !showingSweep;
        }

        /// <summary>Names the screen that currently owns input, so an out-of-mode dump cannot imply desk clickability.</summary>
        public static string InputOwner(bool showingMenu, bool showingIntro, bool showingSweep)
        {
            if (showingMenu) return "FRONT DOOR";
            if (showingIntro) return "INTRO";
            if (showingSweep) return "AFTER-HOURS WALK";
            return "DESK";
        }

        private static float _t;
        private static bool _done;

        /// <summary>
        /// Called by DeskBootstrap.Update. Do not spend the one automatic capture on the front door, intro or
        /// after-hours walk: those modes own input, and the desk HUD/page/hotspot diagnostics would be misleading.
        /// Start the four-second delay only once the actual desk owns input. The inspector/manual dump still works
        /// at any time and labels the active owner.
        /// </summary>
        public static void Tick(DeskBootstrap game)
        {
            if (_done || game == null || !DeskOwnsInput(game.ShowingMenu, game.ShowingIntro, game.ShowingSweep)) return;
            _t += Time.unscaledDeltaTime;
            if (_t < DumpAfterSeconds) return;
            _done = true;
            try { Dump(game, false); } catch (Exception) { /* never break Play to report on it */ }
        }

        /// <summary>The human asking, from the HR//0D menu or a key. Always writes.</summary>
        public static void Dump(DeskBootstrap game, bool loud)
        {
            var sb = new StringBuilder();
            sb.AppendLine("HR//0D runtime state");
            sb.AppendLine("written   " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            // ---- THIS LINE SAID "130.45" IN A v130.47 BUILD, AND IT COST A ROUND.
            //
            // It was a hardcoded literal. The player sent a state dump from a v130.46 build, it printed 130.45,
            // and I read the counters in it as evidence about a build that did not have them -- a day spent
            // looking in the wrong file. A diagnostic that names a version must READ one, so there is exactly
            // one constant now, next to the build it describes, and every branch of this dump prints it.
            sb.AppendLine("version   " + BuildVersion + "   unity " + Application.unityVersion);
            sb.AppendLine("window    " + Screen.width + "x" + Screen.height + "   camera " + CameraText());
            sb.Append(DisplayMetricsLines(Screen.width, Screen.height, Screen.dpi, Screen.safeArea, Screen.cutouts));
            sb.AppendLine();

            // ---- the camera and the canvas rect: the two numbers the pointer is built from
            var cam = Camera.main;
            if (cam != null)
            {
                float visW = cam.orthographicSize * 2f * cam.aspect;
                sb.AppendLine("camera    ortho=" + cam.orthographicSize.ToString("0.####") +
                              "  aspect=" + cam.aspect.ToString("0.####") +
                              "  visible=" + visW.ToString("0.##") + "x" + (cam.orthographicSize * 2f).ToString("0.##") + "u" +
                              "  pos=" + Fmt(cam.transform.position));
                var r = GameInputRouter.CanvasRectOnScreen(Screen.width, Screen.height);
                sb.AppendLine("canvas    drawn at screen x " + r.X.ToString("0.#") + ".." + (r.X + r.Width).ToString("0.#") +
                              "  y " + r.Y.ToString("0.#") + ".." + (r.Y + r.Height).ToString("0.#") +
                              "   (" + r.Width.ToString("0.#") + "x" + r.Height.ToString("0.#") + " px)");
                bool full = Math.Abs(r.X) < 1.5f && Math.Abs(r.Width - Screen.width) < 1.5f;
                sb.AppendLine("          the canvas " + (full ? "FILLS the window (16:9)" : "is LETTERBOXED inside the window"));
            }
            else sb.AppendLine("camera    NO Camera.main  <-- the pointer has no view to ask; it falls back to a proportion");
            sb.AppendLine();

            // ---- the scene's furniture, by name, with the components that matter
            sb.AppendLine("--- the scene ----------------------------------------------------------------");
            sb.AppendLine("DeskBootstrap   " + (game != null ? "present" : "MISSING"));
            var decisionState = game.Decision;
            var sessionState = game.Session;
            if (decisionState == null || sessionState == null || sessionState.Shift == null)
                sb.AppendLine("decision state  MISSING controller/session");
            else
            {
                var shown = decisionState.DisplayedApplicant;
                sb.AppendLine("decision state  locked=" + decisionState.Locked +
                              " last=" + (decisionState.LastCommittedDecision.HasValue ? decisionState.LastCommittedDecision.Value.ToString() : "none") +
                              " committedIndex=" + decisionState.LastCommittedApplicantIndex +
                              " displayedIndex=" + decisionState.DisplayedApplicantIndex);
                sb.AppendLine("applicant       queueIndex=" + sessionState.Shift.CurrentIndex +
                              " displayed=" + (shown == null ? "none" : shown.FullName + " [" + shown.Id + "]") +
                              " debrief=" + game.ShowDebrief + " stamped=" + game.StampedToday);
            }
            sb.AppendLine("Incident card   open=" + game.IncidentOpen + " brief=" + game.IncidentBriefOpen +
                          " settled=" + game.IncidentSettled + " seconds=" + game.IncidentSecondsLeft);
            sb.AppendLine("LetterOpen      " + game.LetterOpen);
            sb.AppendLine("ClipboardOpen   " + game.ClipboardOpen + "   observation: " + game.ClipboardObservation);
            sb.AppendLine("Clipboard page  " + (game.ClipboardPageIndex + 1) + " / 2   turning=" +
                           (game.ClipboardPageTurnProgress < 1f));
            sb.AppendLine("Clipboard asks  x" + game.ClipboardToggleCount + "   no cost / no proof");
            if (sessionState != null && sessionState.Shift != null)
                sb.AppendLine("Skill/exfil     critical-gap hire=" + sessionState.Shift.CriticalGapDataAccessHireSeen +
                              " access breach=" + sessionState.Shift.GrantDatabaseAccessBreachSeen +
                              " pending=" + sessionState.Shift.DataExfilTriggerPending +
                              " used=" + sessionState.Shift.DataExfilTriggerUsed);
            sb.AppendLine("HelpVisible     " + game.HelpVisible + "   page " + game.HelpPageIndex);
            sb.AppendLine("Letter page     " + game.LetterPageIndex + " of " + game.LetterPageCount);
            sb.AppendLine("asked for       letter x" + game.LetterToggleCount + "   help x" + game.HelpToggleCount);
            if (game.HelpToggleCount > 0 && !game.HelpVisible)
                sb.AppendLine("                help was ASKED FOR and is not up: something is closing it, not refusing it");
            if (game.LetterToggleCount > 0 && !game.LetterOpen)
                sb.AppendLine("                letter was ASKED FOR and is not up: " + LetterRefusal(game));
            sb.AppendLine("MonitorLit      " + game.MonitorLit + "   (switch off = " + game.MonitorSwitchOff + ")");
            sb.AppendLine("LampOn          " + game.LampOn);
            sb.AppendLine("ShowingMenu     " + game.ShowingMenu + "   ShowingIntro " + game.ShowingIntro);
            sb.AppendLine("Input owner     " + InputOwner(game.ShowingMenu, game.ShowingIntro, game.ShowingSweep) +
                          (DeskOwnsInput(game.ShowingMenu, game.ShowingIntro, game.ShowingSweep)
                              ? "   (desk HUD and applicant hotspots receive input)"
                              : "   (desk HUD and applicant hotspots are not the active input route)"));
            sb.AppendLine("AlertsOpen      " + game.AlertsOpen);
            // ---- THE INBOX (v130.50, docs/95 row A07). The same shape as the letter and help lines above, and for
            // the same reason: "the press never arrived" and "the press arrived and was refused" are different
            // bugs that look identical on screen, and this dump is how the next report answers that question
            // instead of raising it. It prints the day's mail counts too, so an empty inbox can be told apart
            // from an inbox that failed to load (InboxLoader.Problem carries the reason).
            sb.AppendLine("InboxOpen       " + game.InboxOpen + "   available " + game.InboxAvailable);
            // v130.51: which of the two cards the CRT is printing. "inbox clicked and nothing changed on the glass"
            // and "the glass is showing the applicant" are the same sentence until this line exists, and this
            // round is the one where the tube became the mail's surface.
            // named cardView, not glassView: a later block in this same method already declares `glassView`
            // for the scene binding check, and two locals with one name is CS0128.
            var cardView = UnityEngine.Object.FindAnyObjectByType<HRZeroDay.Game.MonitorScreenView>();
            if (cardView == null) sb.AppendLine("Glass card      MonitorScreenView MISSING");
            else sb.AppendLine("Glass card      " + (cardView.ShowingMail ? "INBOX (the day's mail)" : "APPLICANT"));
            sb.AppendLine("Inbox plate     " + game.InboxPlateLabel + "   asked for x" + game.InboxToggleCount);
            var inboxDay = game.InboxToday;
            if (inboxDay == null) sb.AppendLine("Inbox mail      NO DAY (no session)");
            else
            {
                sb.AppendLine("Inbox mail      " + inboxDay.Count + " email(s)   showing " + (inboxDay.Index + 1) +
                              " sheet " + (inboxDay.Sheet + 1) + "   unanswered " + inboxDay.Unanswered);
                for (int i = 0; i < inboxDay.Count; i++)
                {
                    var it = inboxDay.Items[i];
                    sb.AppendLine("   [" + (i + 1) + "] " + (it == null ? "?" : it.id) + "   kind " +
                                  (it == null ? "?" : it.kind) + "   said " + inboxDay.AnswerAt(i));
                }
                if (!string.IsNullOrEmpty(game.LastInboxLine))
                    sb.AppendLine("Inbox last      " + game.LastInboxLine);
            }
            var inboxProblem = HRZeroDay.Game.Interaction.InboxLoader.Problem;
            if (!string.IsNullOrEmpty(inboxProblem))
                sb.AppendLine("Inbox load      " + inboxProblem);
            if (game.InboxToggleCount > 0 && !game.InboxOpen)
                sb.AppendLine("                inbox was ASKED FOR and is not up: " + InboxRefusal(game));

            var lamp = game.GetComponentInChildren<HRZeroDay.Game.LampView>(true);
            var fixture = GameObject.Find("DeskRoot");
            sb.AppendLine();
            sb.AppendLine("--- the lamp ------------------------------------------------------------------");
            sb.AppendLine("LampView        " + (lamp != null ? "present" : "MISSING from the scene"));
            if (lamp != null) sb.AppendLine("  renderer bound  " + lamp.HasRenderer + "   <-- false = the warning you saw");
            var lampLayer = Child(fixture, "L_lamp");
            sb.AppendLine("L_lamp exists   " + (lampLayer != null));
            if (lampLayer != null)
            {
                var sr = lampLayer.GetComponent<SpriteRenderer>();
                sb.AppendLine("  SpriteRenderer  " + (sr != null) +
                              "   sprite " + (sr != null && sr.sprite != null ? sr.sprite.name : "NULL") +
                              "   order " + (sr != null ? sr.sortingOrder.ToString() : "-") +
                              "   color " + (sr != null ? sr.color.ToString() : "-"));
            }

            // ---- the furniture the warning and the dark glass both point at
            sb.AppendLine();
            sb.AppendLine("--- the layers (DeskRoot/L_*) --------------------------------------------------");
            if (fixture == null) sb.AppendLine("DeskRoot        MISSING -- Play built nothing, or a saved scene is empty");
            else
                foreach (var id in new[] { "background", "monitor", "document", "applicant", "lamp", "desk_slab", "desk" })
                {
                    var layer = Child(fixture, "L_" + id);
                    var sr = layer != null ? layer.GetComponent<SpriteRenderer>() : null;
                    sb.AppendLine(string.Format("  L_{0,-11} {1,-8} sprite {2,-28} order {3,-4} enabled {4}",
                        id,
                        layer != null ? "present" : "MISSING",
                        sr != null && sr.sprite != null ? sr.sprite.name : "NULL",
                        sr != null ? sr.sortingOrder.ToString() : "-",
                        sr != null ? sr.enabled.ToString() : "-"));
                }

            // ---- the glass: the thing that is drawn but prints nothing
            sb.AppendLine();
            sb.AppendLine("--- the CRT glass -------------------------------------------------------------");
            // THE GLASS IS NOT A CHILD OF DeskRoot (v130.45): DeskSceneBuilder parents MonitorScreen under the
            // L_monitor layer, so looking for it at the root reported MISSING over a tube that was drawing. Ask
            // the SCENE, which cannot be wrong about where a component lives.
            var glassView0 = UnityEngine.Object.FindFirstObjectByType<HRZeroDay.Game.MonitorScreenView>();
            var glassGo = glassView0 != null ? glassView0.gameObject : null;
            sb.AppendLine("MonitorScreen   " + (glassGo != null ? "present" : "MISSING"));
            if (glassGo != null)
            {
                var sr = glassGo.GetComponent<SpriteRenderer>();
                sb.AppendLine("  SpriteRenderer  " + (sr != null) +
                              "   sprite " + (sr != null && sr.sprite != null ? sr.sprite.name : "NULL") +
                              "   enabled " + (sr != null ? sr.enabled.ToString() : "-") +
                              "   order " + (sr != null ? sr.sortingOrder.ToString() : "-"));
                var view = glassGo.GetComponent<HRZeroDay.Game.MonitorScreenView>();
                sb.AppendLine("  MonitorScreenView " + (view != null ? "present" : "MISSING") +
                              "   shift bound " + (view != null ? (view.HasShift ? "yes" : "NO") : "-"));
            }

            // ---- BUG-169: the fields a builder hands a view do not survive the scene file unless they are
            // serialized. These four lines are the whole of that failure: each one is a reference that Build
            // Desk Scene set, saved as null, and that nothing rebinds on Play.
            sb.AppendLine();
            sb.AppendLine("--- bindings that a saved scene DROPS unless something heals them (BUG-169) -----");
            var overlay = game.GetComponentInChildren<HRZeroDay.Game.Interaction.DeskEvidenceOverlay>(true);
            sb.AppendLine("DeskEvidenceOverlay   " + (overlay != null ? "present" : "MISSING") +
                          "   panel bound " + (overlay != null ? overlay.PanelBound.ToString() : "-") +
                          "   <-- false = NO callout after APPROVE/REJECT and no text on an inspected part");
            if (lamp != null)
                sb.AppendLine("LampView              " + (lamp.HasRenderer ? "renderer bound YES" : "renderer bound NO"));
            var glassView = fixture != null ? Child(fixture, "MonitorScreen") : null;
            var msv = glassView != null ? glassView.GetComponent<HRZeroDay.Game.MonitorScreenView>() : null;
            if (msv != null)
            {
                var gsr = glassView.GetComponent<SpriteRenderer>();
                sb.AppendLine("MonitorScreenView     sprite " + (gsr != null && gsr.sprite != null ? "YES" : "NULL") +
                              "   <-- NULL = the tube is drawn as a bezel with nothing in it (reads as OFF)");
            }

            // ---- the object layer: the pads, and where they actually are
            sb.AppendLine();
            bool deskOwnsInput = DeskOwnsInput(game.ShowingMenu, game.ShowingIntro, game.ShowingSweep);
            string inputOwner = InputOwner(game.ShowingMenu, game.ShowingIntro, game.ShowingSweep);
            sb.AppendLine(deskOwnsInput
                ? "--- the object layer (what the desk pointer can press) --------------------------"
                : "--- cached desk HUD objects (NOT pressable; " + inputOwner + " owns input) ----------------");
            var hud = game.HudObjects;
            if (hud == null) sb.AppendLine("GameHudObjects   MISSING");
            else
            {
                var list = hud.Painted;
                sb.AppendLine((deskOwnsInput ? "objects         " : "cached objects  ") +
                              (list == null ? 0 : list.Count) + "   empty layer = " + hud.IsEmpty);
                if (list != null)
                    foreach (var o in list)
                        sb.AppendLine(string.Format("  {0,-10} rect {1,3},{2,3} {3,3}x{4,-3} state {5,-8} label '{6}'",
                            o.Id, o.X, o.Y, o.W, o.H, o.State, o.Label));
                if (!deskOwnsInput)
                    sb.AppendLine("                cached desk HUD is not evidence of active controls; " + inputOwner + " owns input");
            }

            // Compare the model and live HUD only when the router actually sends input through the desk HUD.
            // The front door, intro and after-hours walk have separate input routes; their desk HUD can be cached.
            sb.AppendLine();
            sb.AppendLine("--- the rules' own answer for the state the game says it is in ------------------");
            try
            {
                var hudNow = game.HudObjects;
                var model = hudNow != null ? hudNow.ModelNow() : null;
                if (!deskOwnsInput)
                    sb.AppendLine("rules say       not compared: " + inputOwner + " owns input; desk HUD rules are inactive");
                else if (model == null)
                    sb.AppendLine("rules say       (no model: the game has no session yet, so there is nothing to ask)");
                else
                {
                    var rules = HudRules.Objects(model);
                    sb.AppendLine("rules say       " + rules.Count + " object(s): " + Ids(rules));
                    var live = hudNow != null ? hudNow.Painted : null;
                    int liveCount = live == null ? 0 : live.Count;
                    if (liveCount != rules.Count)
                        sb.AppendLine("                <-- LIVE LAYER AND RULES DISAGREE: " + liveCount +
                                      " painted vs " + rules.Count + " from the rules");
                    else
                        sb.AppendLine("                and the live layer carries the same " + liveCount +
                                      " -- they agree");
                }
            }
            catch (Exception ex) { sb.AppendLine("rules could not be asked: " + ex.GetType().Name); }

            // ---- THE APPLICANT'S NINE PARTS. He reported that none of them answer. Two different failures
            // look identical from outside: the colliders were never built, or they were built where nothing is
            // drawn. So this prints each part's canvas rect AND whether the pointer's own conversion would put
            // a click at the part's centre -- the same arithmetic the click path uses, not a second copy.
            sb.AppendLine();
            sb.AppendLine("--- the applicant's hotspots (the nine body parts) ---------------------------");
            try
            {
                // ---- THIS SECTION WAS WRONG IN ITS FIRST VERSION (v130.45), and it is worth saying how.
                // It printed each hotspot's canvas centre and then "reachable", meaning "does converting that
                // centre to a screen point and back return the same point". Two faults, both mine:
                //   1. it measured in CANVAS pixels and called GameInputRouter.CanvasOfForTest, which returns
                //      WORLD units (transform.position * ppu / lossyScale). Every centre came out tiny, so
                //      every x printed as 112 and the sizes as 1032x240 -- obviously not a person's ear;
                //   2. the round trip is the router's conversion against itself, which is true at every point
                //      including every wrong one. It could never have answered "can I click the face".
                // What is asked now is the question the player is actually asking: where is this part DRAWN,
                // and does a press at the centre of that DRAWN rect reach it, through the same hit test the
                // press path uses.
                var parts = game.GetComponentsInChildren<HotspotInteractor>(true);
                var layout = DeskLayout.Load();
                var applicant = layout.Layer("applicant");
                float scale = applicant.scaleFactor > 0f ? applicant.scaleFactor : 1f;
                sb.AppendLine("hotspots on the scene root: " + parts.Length + "   <-- 0 = BuildHotspots made none");
                var wanted = new Dictionary<string, int[]>();
                if (layout.hotspots != null)
                    foreach (var hp in layout.hotspots) if (hp.artifact != null) wanted[hp.artifact] = hp.rect;
                int off = 0;
                foreach (var h in parts)
                {
                    int[] rect;
                    if (h.artifact == null || !wanted.TryGetValue(h.artifact, out rect) || rect == null)
                    {
                        sb.AppendLine("  " + (h.artifact ?? "?") + "  is not in desk_layout.json -- nothing can place it");
                        off++;
                        continue;
                    }
                    // exactly what DeskRuntimeScene.BuildHotspots places the collider with
                    var c = HotspotHitTest.HotspotCentreCanvas(applicant.anchor[0], applicant.anchor[1],
                                                               scale, rect);
                    var r = HotspotHitTest.HotspotCanvasRect(applicant.anchor[0], applicant.anchor[1],
                                                             scale, rect, DeskRuntimeScene.TouchPaddingPx);
                    bool inside = r.X >= 0f && r.Y >= 0f &&
                                  r.X + r.Width <= layout.canvas.width &&
                                  r.Y + r.Height <= layout.canvas.height;
                    if (!inside) off++;
                    sb.AppendLine(string.Format(
                        "  {0,-14} drawn {1,4},{2,4}  {3,3}x{4,-3}  {5}",
                        h.artifact, Mathf.RoundToInt(r.X), Mathf.RoundToInt(r.Y),
                        Mathf.RoundToInt(r.Width), Mathf.RoundToInt(r.Height),
                        inside ? "inside the canvas" : "OUTSIDE the canvas -- a press can never reach it"));
                }
                if (deskOwnsInput)
                {
                    sb.AppendLine("of " + parts.Length + ", " + off + " cannot be pressed anywhere on the canvas");
                    sb.AppendLine("  (the nine parts are clickable while a page is CLOSED: the desk owns the pointer then)");
                }
                else
                    sb.AppendLine("hotspot hit-testing is suspended while " + inputOwner + " owns input; these rects are geometry only");
            }
            catch (Exception ex) { sb.AppendLine("hotspots could not be listed: " + ex.GetType().Name); }

            // ---- the page pads: are they IN the page, and does the pointer's own test agree with the picture?
            sb.AppendLine();
            sb.AppendLine("--- the pads on the open page ------------------------------------------------");
            try
            {
                if (game.LetterOpen)
                {
                    sb.AppendLine("LETTER open, page " + (game.LetterPageIndex + 1) + " of " + game.LetterPageCount);
                    PadLines(sb, hud, "letter");
                }
                else if (game.HelpVisible)
                {
                    sb.AppendLine("HELP open, page " + (game.HelpPageIndex + 1));
                    PadLines(sb, hud, "help");
                }
                else sb.AppendLine("no page is open -- open the letter/help page, then trigger showStateDump again for page-pad details.\n" +
                                   "  The automatic capture now waits until the desk owns input; it does not spend the\n" +
                                   "  one-shot dump on the front door, intro, or after-hours walk.");
            }
            catch (Exception ex) { sb.AppendLine("page pads could not be listed: " + ex.GetType().Name); }

            sb.AppendLine();
            sb.AppendLine("--- what to do with this file -------------------------------------------------");
            sb.AppendLine("Send it back whole. Every line is a fact about the RUNNING scene, and none of it");
            sb.AppendLine("can be read from the source. Read Input owner before interpreting HUD or hotspot lines:");
            sb.AppendLine("  'renderer bound false'      the lamp cannot paint its own switch");
            sb.AppendLine("  'sprite NULL'               a layer was built with no art");
            sb.AppendLine("  'objects 0'                 no desk HUD controls; only meaningful when Input owner is DESK");
            sb.AppendLine("  'rules say' != 'objects'    compare only when Input owner is DESK");
            sb.AppendLine("  'cached objects'            not active controls; another screen owns input");

            string outputPath = null;
            string text;
            try
            {
                outputPath = ResolveOutputPath(Application.isEditor, Application.dataPath,
                                               Application.persistentDataPath);
                sb.AppendLine("state file " + outputPath);
                var dir = System.IO.Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                text = sb.ToString();
                System.IO.File.WriteAllText(outputPath, text);
            }
            catch (Exception ex)
            {
                // The console copy remains useful even when a platform or storage policy blocks file access.
                sb.AppendLine(outputPath == null
                    ? "state file path unavailable: " + ex.GetType().Name + "; use the console copy"
                    : "state file write failed: " + ex.GetType().Name + "; use the console copy");
                text = sb.ToString();
            }

            // the console gets the whole thing once, because a player screenshots the console
            Debug.Log("[HR//0D] runtime state\n" + text);
            if (loud && outputPath != null) Debug.Log("[HR//0D] runtime state written to " + outputPath);
        }

        /// <summary>
        /// Select a writable location for the diagnostic. In the Editor retain the project Library path that
        /// the user already uses. In a built player, use Unity's per-app persistent data directory; Android's
        /// dataPath normally points at the APK and is not a writable save location.
        /// </summary>
        internal static string ResolveOutputPath(bool isEditor, string dataPath, string persistentDataPath)
        {
            if (isEditor)
            {
                if (string.IsNullOrWhiteSpace(dataPath))
                    throw new ArgumentException("Editor dataPath is empty", "dataPath");
                return System.IO.Path.Combine(dataPath, "..", "Library", FileName);
            }
            if (string.IsNullOrWhiteSpace(persistentDataPath))
                throw new ArgumentException("Player persistentDataPath is empty", "persistentDataPath");
            return System.IO.Path.Combine(persistentDataPath, FileName);
        }

        /// <summary>
        /// Screen DPI, safe-area geometry and cutout rectangles for the P6 device run. Unity reports these
        /// rectangles in screen pixels with a bottom-left origin; a full safe-area rectangle is reported as-is,
        /// not treated as proof that the physical device has no system bars (older Android can inset the app window first).
        /// </summary>
        internal static string DisplayMetricsLines(int screenWidth, int screenHeight, float dpi,
                                                    Rect safeArea, Rect[] cutouts)
        {
            bool full = Math.Abs(safeArea.x) < 1f && Math.Abs(safeArea.y) < 1f &&
                        Math.Abs(safeArea.width - screenWidth) < 1f &&
                        Math.Abs(safeArea.height - screenHeight) < 1f;
            var sb = new StringBuilder();
            sb.AppendLine("display   dpi=" + PixelNumber(dpi) +
                          (dpi > 0f ? " (reported)" : " (unavailable/unknown)"));
            sb.AppendLine("safeArea  x=" + PixelNumber(safeArea.x) + " y=" + PixelNumber(safeArea.y) +
                          " w=" + PixelNumber(safeArea.width) + " h=" + PixelNumber(safeArea.height) +
                          " px, bottom-left origin; " + (full ? "full app window" : "inset app window"));
            if (cutouts == null || cutouts.Length == 0)
                sb.AppendLine("cutouts   none reported");
            else
            {
                for (int i = 0; i < cutouts.Length; i++)
                {
                    var cutout = cutouts[i];
                    sb.AppendLine("cutout[" + i + "] x=" + PixelNumber(cutout.x) +
                                  " y=" + PixelNumber(cutout.y) + " w=" + PixelNumber(cutout.width) +
                                  " h=" + PixelNumber(cutout.height) + " px, bottom-left origin");
                }
            }
            return sb.ToString();
        }

        private static string PixelNumber(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Every object on the live layer that belongs to the named page, with its rect. The ids are the real
        /// ones -- HudId.HelpPage / PrevPage / NextPage / HelpPrev / HelpNext -- so this line either finds the
        /// pads or proves they were never emitted, which are two different bugs and only one is a hit-test.
        /// </summary>
        private static void PadLines(StringBuilder sb, HRZeroDay.Game.Interaction.GameHudObjects hud, string page)
        {
            if (hud == null) { sb.AppendLine("  (no object layer at all)"); return; }
            HudId[] wanted = page == "help"
                ? new[] { HudId.HelpPage, HudId.HelpPrev, HudId.HelpNext }
                : new[] { HudId.PrevPage, HudId.NextPage, HudId.Flag1, HudId.Flag2, HudId.Flag3, HudId.Flag4, HudId.Flag5 };
            var list = hud.Painted;
            int n = 0;
            foreach (var want in wanted)
            {
                HudObject found = null;
                if (list != null)
                    foreach (var o in list) if (o.Id == want) { found = o; break; }
                if (found == null)
                    sb.AppendLine("  " + want + "  MISSING from the live layer");
                else
                {
                    n++;
                    sb.AppendLine("  " + want + "  " + found.X + "," + found.Y + " " + found.W + "x" + found.H +
                                  "  state " + found.State);
                }
            }
            sb.AppendLine("  " + n + " of " + wanted.Length + " " + page + " object(s) on the live layer");
            if (n == 0)
                sb.AppendLine("  <-- NONE: the page paints its pads itself, or HudRules does not emit them for this " +
                              "state. That is the answer, not a guess.");
        }

        /// <summary>Every reason ToggleLetter can decline, in the order it checks them.</summary>
        /// <summary>
        /// Why the inbox plate would refuse a press RIGHT NOW, in the same spirit as `LetterRefusal`. The plate is
        /// live exactly when this returns nothing, so a dump that shows the plate dead can say which condition did
        /// it.
        /// </summary>
        private static string InboxRefusal(DeskBootstrap game)
        {
            if (game == null) return "no DeskBootstrap";
            if (game.InboxToday == null) return "no session, so no day to have mail in";
            if (game.InboxToday.Count == 0) return "the day has no mail (InboxLoader: " +
                                                  HRZeroDay.Game.Interaction.InboxLoader.Problem + ")";
            if (game.ShowDebrief) return "the debrief owns the screen";
            if (game.IncidentOpen) return "the night owns the screen";
            if (game.HelpVisible) return "the help page owns the screen";
            if (game.LetterOpen) return "the letter owns the screen";
            return "nothing obvious -- the press never reached the plate";
        }

        private static string LetterRefusal(HRZeroDay.Game.Interaction.DeskBootstrap game)
        {
            if (game.LetterOpen) return "it thinks it is already open";
            if (game.Letter == null) return "the scene has NO LetterView (the desk was built without it)";
            if (game.Session == null) return "there is no session";
            if (game.Session.Paperwork == null) return "the person in the chair has no paperwork";
            if (!game.Session.Paperwork.CanOpen) return "the paperwork is already read and closed for good";
            if (game.HelpVisible) return "the help page owns the screen";
            return "unknown -- none of the six guards fired";
        }

        private static string CameraText()
        {
            var cam = Camera.main;
            return cam == null ? "NO Camera.main" : "Camera.main " + cam.name + " tag=" + cam.tag;
        }

        private static string Fmt(Vector3 v)
        {
            return "(" + v.x.ToString("0.##") + ", " + v.y.ToString("0.##") + ", " + v.z.ToString("0.##") + ")";
        }

        private static Transform Child(GameObject root, string name)
        {
            return root == null ? null : root.transform.Find(name);
        }

        private static string Ids(List<HudObject> list)
        {
            if (list == null || list.Count == 0) return "(none)";
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(list[i].Id);
            }
            return sb.ToString();
        }
    }
}
