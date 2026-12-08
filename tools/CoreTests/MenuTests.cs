// HR//0D -- the front door, as tests.
// Assembly: test only
//
// A menu is where trust is set before the game starts: it is where the player is told what will be recorded
// about them, and where they say yes or no. So the tests here are not "does the list have four items" --
// they are "can the game ever start recording without consent", "can a first run show a dead CONTINUE",
// and "can the player get stuck on a row they cannot choose".
using System;
using System.Collections.Generic;
using System.Reflection;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Tests
{
    internal static class MenuTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return CheckContinueOnlyExistsWithASave();
            yield return CheckEveryLabelCanBePainted();
            yield return CheckManualPagesAndNavigation();
            yield return CheckTheSelectionCannotGetStuck();
            yield return CheckSilenceIsNotConsent();
            yield return CheckTheNoticeIsHonestAndPainting();
            yield return CheckTheVolumeControlsBehave();
            yield return CheckTheCursorLandsOnAnOffGridVolume();
            yield return CheckTouchVolumeAdjustersAreVisibleAndRoutedBothWays();
            yield return CheckEveryRowCanBeReachedAndEveryVolumeCanGoBothWays();
            yield return CheckTheConsentRowIsTheDecision();
            yield return CheckTheConceptRowsExistAndFitTheGlass();
            yield return CheckTheRoomHasEveryPieceFromTheBrief();
            yield return CheckEveryLineFitsTheTube();
            yield return CreditsCopyAndEveryPaintedLineFitTheTube();
            yield return CheckTheMaterialsAreRampsNotColours();
            yield return CheckThePointerCanLandOnEveryRow();
            yield return CheckTheGlowOnlyEverAddsLight();
            yield return CheckTheMenuStopsTheClock();
            // v130.5 (BUG-042): the player's "Clicking new run does not do anything" was the click path, but
            // the first thing that could have caused it was the row the click RESOLVES to. Two lists build
            // these five rows -- MenuRules for the actions, MenuLayout/MenuScreenText for the paint -- and
            // nothing held them against each other. A drift there presses one row and shows another.
            yield return ThePaintedRowsAreTheRowsThatFire();
            yield return TheLampIsWhereItIsDrawn();
            yield return TheLivePauseMenuHasSaveReturnAndConfirmedSurrenderActions();
        }

        private static string TheLivePauseMenuHasSaveReturnAndConfirmedSurrenderActions()
        {
            var pause = MenuRules.Pause();
            var painted = MenuScreenText.Pause(0);
            True(pause.Count == 6 && painted.Count == pause.Count,
                 "pause menu rules and paint should share six rows");
            var required = new[] { MenuAction.Continue, MenuAction.SaveNow, MenuAction.OpenManual,
                                   MenuAction.OpenSettings, MenuAction.SaveAndFrontDoor,
                                   MenuAction.OpenSurrenderConfirm };
            for (int i = 0; i < required.Length; i++)
            {
                True(pause[i].Action == required[i] && painted[i].Action == required[i],
                     "pause menu row " + i + " has a different action in its paint model");
                True(pause[i].Label == painted[i].Label,
                     "pause menu row " + i + " has different visible copy");
                True(pause[i].Label.Length <= MenuRules.MaxLabelChars,
                     "pause label exceeds atlas limit: " + pause[i].Label);
                var pill = MenuLayout.Row(i, "void", "white", pause.Count, MenuLayout.PausePillTop);
                True(MenuLayout.InGlass(pill.X, pill.Y) &&
                     MenuLayout.InGlass(pill.X + pill.W - 1, pill.Y + pill.H - 1),
                     "pause-menu row " + i + " falls outside the monitor glass");
                True(MenuLayout.RowAt(pill.X + pill.W / 2, pill.Y + pill.H / 2, pause.Count,
                                      MenuLayout.PausePillTop) == i,
                     "pause-menu row " + i + " paint bounds and pointer routing disagree");
                if (i == pause.Count - 1)
                    True(pill.Y + pill.H <= MenuLayout.FooterTop,
                         "the final pause option overlaps the tap/escape footer");
            }
            True(MenuLayout.PauseTaglineTop + MenuLayout.GlyphH <= MenuLayout.PauseRuleTop,
                 "pause tagline overlaps its divider");
            True(MenuLayout.PauseRuleTop < MenuLayout.PausePillTop,
                 "pause divider and first row have no breathing gap");
            var finalPause = MenuLayout.Row(pause.Count - 1, "void", "white", pause.Count,
                                            MenuLayout.PausePillTop);
            True(finalPause.Y + finalPause.H < MenuLayout.FooterTop,
                 "pause footer has no visual gutter below the last full-size row");
            var confirm = MenuRules.SurrenderConfirm();
            var paintedConfirm = MenuScreenText.SurrenderConfirm(1);
            True(confirm.Count == 2 && paintedConfirm.Count == 2,
                 "surrender confirmation should contain exactly two choices");
            True(confirm[0].Action == MenuAction.ConfirmSurrender && confirm[1].Action == MenuAction.Back,
                 "surrender confirmation must separate destructive confirmation from safe exit");
            True(confirm[0].Label == paintedConfirm[0].Label && confirm[1].Label == paintedConfirm[1].Label,
                 "surrender confirmation paint does not match its actions");

            var normal = HudRules.Objects(new HudModel());
            HudObject menu = null, staff = null;
            for (int i = 0; i < normal.Count; i++)
            {
                if (normal[i].Id == HudId.PauseMenu) menu = normal[i];
                if (normal[i].Id == HudId.Staff) staff = normal[i];
            }
            True(menu != null && menu.Label == "MENU", "normal desk has no visible MENU plate");
            True(menu.X == HudRules.PauseMenuX && menu.Y == HudRules.PauseMenuY &&
                 menu.W == HudRules.PauseMenuW && menu.H == HudRules.PauseMenuH,
                 "MENU plate bounds drifted from the clear left-gutter slot below STAFF");
            True(menu.Y >= HudRules.ReadBottom + 2 && menu.Y >= 28 + 20 + 4,
                 "MENU plate overlaps the later-painted read band or STAFF plate");
            True(HudRules.HasAction(HudId.PauseMenu) && HudRules.Available(HudId.PauseMenu, new HudModel()),
                 "MENU plate is visible but not actionable");
            True(staff != null && staff.Y + staff.H + 4 <= menu.Y,
                 "MENU must sit below STAFF with a 4 px vertical gutter");
            True(HudRules.IsAllowed(menu), "MENU plate violates the screen safe area/play-band rule");
            True(HudRules.GutterViolation(normal) == null, "MENU plate overlaps another HUD target");
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var hudPixels = new Color32[HudRules.CanvasW * HudRules.CanvasH];
            ObjectPlate.DrawHud(hudPixels, HudRules.CanvasW, HudRules.CanvasH,
                                new HudModel(), normal, palette, glyphs);
            Color32 menuInk = ObjectPlate.Key(palette, HudRules.InkKey(HudId.PauseMenu, menu.State));
            int menuLabelPixels = 0;
            for (int y = menu.Y; y < menu.Y + menu.H; y++)
                for (int x = menu.X; x < menu.X + menu.W; x++)
                    if (hudPixels[y * HudRules.CanvasW + x].Equals(menuInk)) menuLabelPixels++;
            True(menuLabelPixels >= 4,
                 "MENU label ink is absent after the full desk painter paints the later status readings");
            // This regression does not close the separate user-side check_menu_copy review; that gate stays UNCHECKED until HANDOVER.
            string root = HelpPageTests.RepoRoot();
            string hudSource = System.IO.File.ReadAllText(System.IO.Path.Combine(
                root, "unity/Assets/Scripts/Game/Interaction/GameHudObjects.cs"));
            string bootstrap = System.IO.File.ReadAllText(System.IO.Path.Combine(
                root, "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs"));
            string view = System.IO.File.ReadAllText(System.IO.Path.Combine(
                root, "unity/Assets/Scripts/Game/Interaction/MenuView.cs"));
            string escapeInput = System.IO.File.ReadAllText(System.IO.Path.Combine(
                root, "unity/Assets/Scripts/Game/Interaction/PauseMenuEscapeInput.cs"));
            string inputRouter = System.IO.File.ReadAllText(System.IO.Path.Combine(
                root, "unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs"));
            True(hudSource.Contains("case HudId.PauseMenu: _game.OpenPauseMenu(); break;"),
                 "the visible MENU plate is not routed through the shared HUD action table");
            True(bootstrap.Contains("public bool OpenPauseMenu()") && bootstrap.Contains("if (!Menu.OpenPause("),
                 "DeskBootstrap does not open the pause UI and freeze the running desk");
            True(view.Contains("case MenuAction.SaveNow:") && view.Contains("case MenuAction.SaveAndFrontDoor:") &&
                 view.Contains("case MenuAction.OpenSurrenderConfirm:") && view.Contains("case MenuAction.ConfirmSurrender:"),
                 "the pause-menu action routes are incomplete");
            True(view.Contains("if (_game == null || !_game.PersistSave())") && view.Contains("item.Label = \"SAVE FAILED\";"),
                 "Save & Front Door returns to the menu without first confirming a successful save");
            True(escapeInput.Contains("keyboard.escapeKey.wasPressedThisFrame") &&
                 escapeInput.Contains("bootstrap.CanOpenPauseMenu") && escapeInput.Contains("bootstrap.MenuBack()") &&
                 escapeInput.Contains("bootstrap.Menu.IsPauseMode"),
                 "Escape does not open the in-run menu and return/back through its pause screens");
            True(!inputRouter.Contains("Keyboard.current") && !inputRouter.Contains("kb."),
                 "the bounded Escape shortcut leaked into the touch-first central router");
            return "PASS  live pause menu exposes save/settings/manual/front-door and confirmed surrender";
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        /// <summary>Q20: a first run has no CONTINUE. Not greyed -- absent.</summary>
        private static string CheckContinueOnlyExistsWithASave()
        {
            var first = MenuRules.Root(false, false);
            // v113: the concept's root is exactly five rows with a save and four on a first run
            // (START is the only first-run row; DATA moved inside SETTINGS). Counts are asserted, not
            // assumed: a row that appears or vanishes has to be a decision somebody wrote down.
            True(first.Count == 4, "a first run shows " + first.Count + " rows, expected 4");
            foreach (var item in first)
                True(item.Action != MenuAction.Continue, "a first run offers CONTINUE");
            True(first[0].Action == MenuAction.NewRun && first[0].Label == "START",
                 "a first run's first row is not START: " + first[0].Label);

            var resumed = MenuRules.Root(true, true);
            True(resumed[0].Action == MenuAction.Continue, "a save does not offer CONTINUE first");
            True(resumed[0].Label == "CONTINUE RUN", "the run label is wrong: " + resumed[0].Label);

            var idle = MenuRules.Root(true, false);
            True(idle[0].Label == "CONTINUE", "a save with no run in progress says: " + idle[0].Label);
            True(idle.Count == 5, "a save shows " + idle.Count + " rows, expected 5 (the concept's root)");

            // and the two things that have never had a home are always reachable -- SETTINGS on the root,
            // DATA & CONSENT one row inside it (v113 moved it there to keep the concept's five-row root)
            foreach (var list in new List<List<MenuItem>> { first, resumed })
            {
                bool settings = false;
                foreach (var item in list)
                    if (item.Action == MenuAction.OpenSettings) settings = true;
                True(settings, "SETTINGS is not in the menu");
            }
            bool consent = false;
            foreach (var item in MenuRules.Settings(false))
                if (item.Action == MenuAction.OpenConsent) consent = true;
            True(consent, "DATA & CONSENT is not reachable from SETTINGS");
            return "PASS  CONTINUE exists only with a save; SETTINGS and CONSENT are always reachable";
        }

        /// <summary>Every row and every settings/consent row must be paintable: upper case, <= 24 chars.</summary>
        private static string CheckEveryLabelCanBePainted()
        {
            var screens = new List<List<MenuItem>>
            {
                MenuRules.Root(false, false), MenuRules.Root(true, true),
                MenuRules.Settings(false), MenuRules.Settings(true),
                MenuRules.Consent(false, false), MenuRules.Consent(true, true)
            };
            int checkedCount = 0;
            foreach (var screen in screens)
            {
                True(screen.Count > 0, "a menu screen is empty");
                foreach (var item in screen)
                {
                    True(MenuRules.LabelIsPaintable(item.Label),
                         "label cannot be painted with the 5x7 atlas: '" + item.Label + "'");
                    checkedCount++;
                }
            }
            // the long ones are the ones worth naming
            True(MenuRules.LabelIsPaintable("DATA & CONSENT"), "the consent label is unpaintable");
            True(!MenuRules.LabelIsPaintable("Continue the run"), "sentence case was accepted -- the atlas has no lowercase");
            True(!MenuRules.LabelIsPaintable(new string('A', MenuRules.MaxLabelChars + 1)),
                 "an over-long label was accepted");
            return "PASS  all " + checkedCount + " labels are upper-case and <= 24 chars";
        }

        /// <summary>The nine-artifact manual is paged, readable, and only its navigation rows act.</summary>
        private static string CheckManualPagesAndNavigation()
        {
            True(ManualRules.Entries.Length == 10, "the manual teaches " + ManualRules.Entries.Length + " entries, expected nine artifacts plus the link rule");
            True(ManualRules.PageCount == 5, "ten entries at two per page should make five pages");
            True(ManualRules.Entry("application_link") != null && ManualRules.Entry("application_link").Label == "LINK: CHECK COMPANY HOST",
                 "the new visible link-host tell is not taught in the manual");
            True(MenuRules.LabelIsPaintable("ONE DETAIL NEVER DECIDES"), "the manual's fairness line does not fit");
            string timedPrompt = "NO BLINK: WATCH " + ((int)EvidenceMap.NoBlinkObserveSeconds).ToString() + " SEC";
            True(ManualRules.Entry(EvidenceMap.NoBlinkArtifact).Label == timedPrompt,
                 "the manual's watch duration drifted from the timed observation rule");
            for (int page = 0; page < ManualRules.PageCount; page++)
            {
                var rows = MenuScreenText.ManualRows(page);
                True(rows.Count == 5, "manual page " + page + " has " + rows.Count + " rows, expected 5");
                True(!rows[0].Enabled && !rows[1].Enabled && rows[0].Action == MenuAction.None && rows[1].Action == MenuAction.None,
                     "manual observations became actionable buttons on page " + page);
                True(rows[2].Action == MenuAction.ManualPrev && rows[2].Enabled == (page > 0),
                     "PREV page availability is wrong at " + page);
                True(rows[3].Action == MenuAction.ManualNext && rows[3].Enabled == (page + 1 < ManualRules.PageCount),
                     "NEXT page availability is wrong at " + page);
                True(rows[4].Action == MenuAction.Back && rows[4].Enabled, "manual page has no live way out");
                for (int i = 0; i < rows.Count; i++)
                    True(MenuRules.LabelIsPaintable(rows[i].Label), "manual row does not fit the atlas: " + rows[i].Label);
            }
            True(ManualRules.ClampPage(-1) == 0 && ManualRules.ClampPage(99) == 4,
                 "manual page selection can leave the page range");
            return "PASS  FIELD MANUAL: 9 artifacts + link-host rule across five readable pages; only PREV/NEXT/BACK act";
        }

        /// <summary>A menu that can park the cursor on a dead row is a menu that looks broken.</summary>
        private static string CheckTheSelectionCannotGetStuck()
        {
            True(MenuRules.Move(0, 4, -1) == 3, "moving up from the top does not wrap");
            True(MenuRules.Move(3, 4, 1) == 0, "moving down from the bottom does not wrap");
            True(MenuRules.Move(0, 0, 1) == 0, "an empty menu did not return 0");

            // a disabled row is skipped in BOTH directions, and never becomes the selection
            var items = new List<MenuItem>
            {
                new MenuItem(MenuAction.Continue, "CONTINUE", true),
                new MenuItem(MenuAction.None, "DISABLED", false),
                new MenuItem(MenuAction.NewRun, "NEW RUN", true)
            };
            True(MenuRules.MoveSkipping(items, 0, 1) == 2, "the cursor landed on a disabled row going down");
            True(MenuRules.MoveSkipping(items, 2, 1) == 0, "the cursor landed on a disabled row wrapping");
            True(MenuRules.MoveSkipping(items, 2, -1) == 0, "the cursor landed on a disabled row going up");

            // all-disabled must not loop forever or throw
            var none = new List<MenuItem> { new MenuItem(MenuAction.None, "A", false) };
            True(MenuRules.MoveSkipping(none, 0, 1) == 0, "an all-disabled menu lost the cursor");
            return "PASS  wrapping works, disabled rows are always skipped, an all-disabled menu cannot hang";
        }

        /// <summary>THE ETHICS TEST. No decision means no telemetry, and no consent means the game still plays.</summary>
        private static string CheckSilenceIsNotConsent()
        {
            True(!ConsentRules.TelemetryAllowed(false, false), "undecided + declined allowed telemetry");
            True(!ConsentRules.TelemetryAllowed(false, true), "undecided + granted allowed telemetry -- silence is not consent");
            True(ConsentRules.TelemetryAllowed(true, true), "decided + granted did not allow telemetry");
            True(!ConsentRules.TelemetryAllowed(true, false), "decided + declined allowed telemetry");

            // a new version of the notice must be re-asked, an old decision is not carried forward silently
            True(ConsentRules.MustAsk(false, 0), "a player who never decided is not asked");
            True(ConsentRules.MustAsk(true, ConsentRules.Version - 1), "a changed notice is not re-asked");
            True(!ConsentRules.MustAsk(true, ConsentRules.Version), "an up-to-date decision is asked again");

            // the summary is honest in all three states
            True(ConsentRules.Summary(false, false) == "DATA: NOT ASKED YET", "undecided summary is wrong");
            True(ConsentRules.Summary(true, true) == "DATA: SHARED", "granted summary is wrong");
            True(ConsentRules.Summary(true, false) == "DATA: NOT SHARED", "declined summary is wrong");

            // THERE IS NO THIRD ROW ON THE CONSENT SCREEN: asking again later would be a deferral, which reads
            // as "yes" in the data while telling the player the opposite.
            var consent = MenuRules.Consent(false, false);
            foreach (var item in consent)
                True(item.Label != "ASK ME LATER", "the consent screen offers a deferral");
            return "PASS  telemetry needs an explicit yes; silence is a no; a changed notice is re-asked";
        }

        /// <summary>The consent text must be readable by the atlas and must not promise more than it can keep.</summary>
        private static string CheckTheNoticeIsHonestAndPainting()
        {
            var lines = ConsentRules.Notice();
            True(lines.Length >= 6, "the consent notice is too short to be honest: " + lines.Length + " lines");
            int chars = 0;
            foreach (var line in lines)
            {
                True(line.Length <= IntroScriptRules.TextChars,
                     "a consent line is " + line.Length + " chars, over the atlas budget: " + line);
                True(IntroScriptRules.IsPaintable(line), "a consent line is unpaintable: " + line);
                chars += line.Length;
            }
            // it must SAY the things a player needs: what, never, why, off by default, changeable
            string all = string.Join(" ", lines);
            True(all.Contains("NEVER RECORDS"), "the notice does not say what it never records");
            True(all.Contains("OFF UNTIL YOU SAY YES"), "the notice does not say it is off by default");
            True(all.Contains("CHANGE YOUR MIND"), "the notice does not say it can be changed");
            True(all.Contains("NAME"), "the notice does not name the thing it protects (the player's name)");
            return "PASS  the consent notice is paintable, " + lines.Length + " lines, and says what, never, why, default, changeable";
        }

        /// <summary>
        /// The off-grid case that actually bit us: a slider sitting at 85% (an old save, or a drag) must move
        /// to the NEXT honest step, not snap-then-jump. Up from 0.85 is 0.9 and down from 0.85 is 0.8 --
        /// snap-first-then-add gives 1.0 and 0.9, which is the bug this test exists to keep dead.
        /// </summary>
        private static string CheckTheCursorLandsOnAnOffGridVolume()
        {
            True(Math.Abs(MenuRules.StepVolume(0.85f, 1) - 0.9f) < 0.0001f,
                "up from an off-grid 85% should reach 90%, got " + MenuRules.StepVolume(0.85f, 1));
            True(Math.Abs(MenuRules.StepVolume(0.85f, -1) - 0.8f) < 0.0001f,
                "down from an off-grid 85% should reach 80%, got " + MenuRules.StepVolume(0.85f, -1));
            True(Math.Abs(MenuRules.StepVolume(0.9f, 1) - 1.0f) < 0.0001f, "90% up should reach 100%");
            True(Math.Abs(MenuRules.StepVolume(1.0f, -1) - 0.9f) < 0.0001f, "100% down should reach 90%");
            True(MenuRules.StepVolume(0.5f, 0) == 0.5f, "a zero step moved the slider");
            return "PASS  an off-grid volume lands on the next honest step in both directions";
        }

        private static string CheckTouchVolumeAdjustersAreVisibleAndRoutedBothWays()
        {
            True(MenuLayout.VolumeAdjustAt(MenuLayout.PillX) == -1 &&
                 MenuLayout.VolumeAdjustAt(MenuLayout.PillX + MenuLayout.PillW - 1) == 1 &&
                 MenuLayout.VolumeAdjustAt(MenuLayout.PillX + MenuLayout.PillW / 2) == 0,
                 "the settings pill's minus/plus touch zones do not map to down/up/center");
            string label = MenuScreenText.Settings(false, 0f, 1f, 0)[1].Label;
            int labelWidth = label.Length * (MenuLayout.GlyphW + MenuLayout.LetterGap) - MenuLayout.LetterGap;
            True(labelWidth + 2 * MenuLayout.VolumeAdjustHitWidth <= MenuLayout.PillW,
                 "volume label overlaps the touch adjusters: " + label + " is " + labelWidth + " px");
            True(MenuRules.Bar(0f, 5) == "-----" && MenuRules.Bar(1f, 5) == "#####",
                 "compact five-cell volume bar does not show its endpoints");
            string menuView = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/MenuView.cs"));
            string bootstrap = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs"));
            string router = System.IO.File.ReadAllText(System.IO.Path.Combine(
                HelpPageTests.RepoRoot(), "unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs"));
            const string footer = "TAP -/+ ONCE; OTHER ROWS TWICE";
            True(footer.Length <= MenuLayout.TextCols && menuView.Contains(footer),
                 "the settings footer does not explain one-tap volume adjustment and two-tap rows within the tube");
            True(menuView.Contains("DrawVolumeAdjusters(buf, pill, ink)") &&
                 menuView.Contains("DrawScaled(buf, \"-\"") && menuView.Contains("DrawScaled(buf, \"+\""),
                 "minus/plus volume adjusters are not painted in the settings rows");
            True(bootstrap.Contains("MenuLayout.VolumeAdjustAt(x)") && bootstrap.Contains("MenuStep(volumeDelta)"),
                 "the painted volume controls do not route through the existing signed MenuStep action");
            int touchPoint = router.IndexOf("if (!mouseClick && ts != null && ts.primaryTouch.press.isPressed)",
                                           StringComparison.Ordinal);
            int menuDispatch = router.IndexOf("if (px >= 0) game.MenuPointer(px, py);", StringComparison.Ordinal);
            True(touchPoint >= 0 && menuDispatch > touchPoint,
                 "a touch-only menu event can still dispatch using a stale Mouse.current position");
            return "PASS  settings volume controls route both ways and touch-only menu presses use the finger position";
        }

        /// <summary>
        /// BUG-065a/b (v111). What the player actually hit in v110:
        ///   - the volume could only go UP, so turning a sound down was one-way;
        ///   - UP/DOWN could not reach BACK, because the menu row count and the cursor wrapped wrong.
        /// This walks every screen from index 0 with "down" and asserts BACK is reachable on the way round.
        /// </summary>
        private static string CheckEveryRowCanBeReachedAndEveryVolumeCanGoBothWays()
        {
            var screens = new Dictionary<string, List<MenuItem>>
            {
                { "root", MenuRules.Root(true, true) },
                { "settings", MenuRules.Settings(false) },
                { "consent", MenuRules.Consent(false, false) }
            };
            foreach (var kv in screens)
            {
                var items = kv.Value;
                True(items.Count >= 2, kv.Key + " has fewer than two rows");
                int at = 0;
                var seen = new HashSet<int> { 0 };
                for (int i = 0; i < items.Count; i++)
                {
                    at = MenuRules.MoveSkipping(items, at, 1);
                    seen.Add(at);
                }
                True(seen.Count == items.Count,
                     kv.Key + ": down from the top reaches " + seen.Count + " of " + items.Count + " rows");
                bool hasBack = false;
                foreach (var it in items) if (it.Action == MenuAction.Back) hasBack = true;
                True(hasBack || kv.Key == "root", kv.Key + " has no BACK row -- the player would be stuck");
            }

            // a volume must come back down, from anywhere, all the way to zero and back up
            float v = 1f;
            for (int i = 0; i < 12; i++) v = MenuRules.StepVolume(v, -1);
            True(v == 0f, "holding down did not reach silence: " + v);
            for (int i = 0; i < 12; i++) v = MenuRules.StepVolume(v, 1);
            True(Math.Abs(v - 1f) < 0.0001f, "holding up did not reach full: " + v);
            return "PASS  every row is reachable and both volumes go down as well as up";
        }

        /// <summary>
        /// BUG-065c (v111). The consent screen used to paint a checkbox as decoration and put the real
        /// decision on a second row, so SPACE on the thing that looked like the checkbox did nothing. The
        /// rule now: row 0 IS the decision, its label carries the state, and BACK is the only other row.
        /// </summary>
        private static string CheckTheConsentRowIsTheDecision()
        {
            var no = MenuRules.Consent(false, false);
            True(no.Count == 2, "the consent screen should be the decision + BACK, got " + no.Count + " rows");
            True(no[0].Label.StartsWith("[ ]"), "an unanswered consent row should read [ ]: " + no[0].Label);
            True(no[1].Action == MenuAction.Back, "the second consent row is not BACK");

            var yes = MenuRules.Consent(true, true);
            True(yes[0].Label.StartsWith("[X]"), "an allowed consent row should read [X]: " + yes[0].Label);
            True(MenuRules.ConsentState(false, false) == "NOT ASKED YET", "undecided state is wrong");
            True(MenuRules.ConsentState(true, true) == "ON - YOU SAID YES", "granted state is wrong");
            True(MenuRules.ConsentState(false, true) == "OFF - YOU SAID NO", "declined state is wrong");
            True(no[0].Label != yes[0].Label, "the row does not visibly change when it is answered");
            return "PASS  the row that looks like the checkbox is the row that answers";
        }

        /// <summary>
        /// The player asked for a specific screen (concept, 2026-11-28): CONTINUE, NEW SHIFT, FIELD MANUAL,
        /// SETTINGS, CREDITS inside a big monitor. This asserts those rows exist AND that the layout maths
        /// puts every pill inside the glass -- a row that renders off the bezel is a row nobody can press.
        /// </summary>
        private static string CheckTheConceptRowsExistAndFitTheGlass()
        {
            var rows = MenuRules.Root(true, true);
            var wanted = new[] { "CONTINUE RUN", "NEW SHIFT", "FIELD MANUAL", "SETTINGS", "CREDITS" };
            True(MenuRules.Root(false, false).Count == 4, "a first-run root is not four rows");
            for (int i = 0; i < wanted.Length; i++)
                True(rows[i].Label == wanted[i],
                     "row " + i + " is \"" + rows[i].Label + "\", the concept says \"" + wanted[i] + "\"");

            var screen = MenuScreenText.Root(true, true, 0);
            True(screen.Count == rows.Count, "the painted rows and the menu rows disagree");
            True(screen[0].Selected, "the first row is not the selected one");

            // every pill: inside the glass, and the label fits inside the pill
            for (int i = 0; i < rows.Count; i++)
            {
                var pill = MenuLayout.Row(i, "signal", "void");
                True(pill.X >= MenuLayout.GlassX && pill.X + pill.W <= MenuLayout.GlassX + MenuLayout.GlassW,
                     "pill " + i + " runs outside the glass horizontally");
                True(pill.Y >= MenuLayout.GlassY && pill.Y + pill.H <= MenuLayout.GlassY + MenuLayout.GlassH,
                     "pill " + i + " runs outside the glass vertically");
                int w = rows[i].Label.Length * (MenuLayout.GlyphW + MenuLayout.LetterGap) - MenuLayout.LetterGap;
                True(w <= pill.W, "\"" + rows[i].Label + "\" is " + w + " px, the pill is " + pill.W);
            }
            // the tagline is drawn at 1x (v114: the concept's tagline is small), so 7 px, not 2x 14 px
            True(MenuLayout.TaglineTop + MenuLayout.GlyphH <= MenuLayout.Row(0, "a", "b").Y,
                 "the tagline runs into the first pill");
            True(MenuLayout.Row(4, "a", "b").Y + MenuLayout.Row(4, "a", "b").H <= MenuLayout.FooterTop,
                 "the last pill runs into the footer");
            return "PASS  the concept's five rows exist and every pill sits inside the monitor glass";
        }

        /// <summary>
        /// The player's room (v115, ADR-019): an old monitor on the desk with the menu inside it, a table of
        /// white screens behind it, a window with a city and a moon beside the table, a server in the corner,
        /// and a tiled floor with black outlines. This asserts the LAYOUT half -- that every piece is on the
        /// frame, that nothing is hidden behind the monitor, and that the desk actually meets the wall. The
        /// sprites themselves are gated by tools/art/make_menu_composite.py --check.
        /// </summary>
        private static string CheckTheRoomHasEveryPieceFromTheBrief()
        {
            // everything on the canvas
            True(MenuLayout.CrtX >= 0 && MenuLayout.CrtY >= 0 &&
                 MenuLayout.CrtX + MenuLayout.CrtW <= MenuLayout.W &&
                 MenuLayout.CrtY + MenuLayout.CrtH <= MenuLayout.H,
                 "the monitor is off the frame");
            True(MenuLayout.StackX + MenuLayout.StackW <= MenuLayout.W &&
                 MenuLayout.WindowX + MenuLayout.WindowW <= MenuLayout.W &&
                 MenuLayout.ServerX + MenuLayout.ServerW <= MenuLayout.W,
                 "the back wall does not fit the frame");

            // THE v118 ORDER, LEFT TO RIGHT: the cold window, the monitor, the wall screens, the lamp, the
            // server. The player's reference still is what set this, and it is the composition the whole
            // frame is built around -- a screen you can read, a cold source on one side, a warm one on the
            // other, and the dark between them.
            True(MenuLayout.WindowX + MenuLayout.WindowW <= MenuLayout.CrtX,
                 "the window runs into the monitor");
            // v119: the stack now stands BEHIND the monitor -- its table's west end is hidden by the case,
            // which is the depth cue that makes it furniture in a room. What must hold is that enough of it
            // survives the monitor to read as a table, and that the cluster's table is not level with the
            // glass (a table at the glass's height would read as wallpaper).
            True(MenuLayout.StackX + MenuLayout.StackW - (MenuLayout.CrtX + MenuLayout.CrtW) >= 50,
                 "the monitor hides the whole table");
            True(MenuLayout.StackTableTop < MenuLayout.GlassY + MenuLayout.GlassH,
                 "the table is level with the bottom of the glass");
            True(MenuLayout.StackFootY >= MenuLayout.DeskY - 2 && MenuLayout.StackFootY <= MenuLayout.DeskY + 6,
                 "the table's feet do not meet the floor plane behind the desk");
            True(MenuLayout.StackY + MenuLayout.StackH <= MenuLayout.DeskY + 8,
                 "the table's legs run into the desk's front plane");
            // the lamp stands ON the desk in FRONT of the wall screens -- it is drawn after them, and it
            // is the warm practical the whole frame is balanced against. It must be right of the monitor
            // and left of the server, or the two temperatures stop being on opposite sides.
            True(MenuLayout.LampX > MenuLayout.CrtX + MenuLayout.CrtW,
                 "the lamp is not right of the monitor");
            // v119: the test used to compare the lamp's FULL sprite width, which includes the shade's
            // overhang -- and that overhang is on purpose (the shade hangs over the wall behind the server,
            // and the lamp is drawn last so it reads as in front). What must not happen is the POLE, the
            // thing that carries the light, colliding with the cabinet.
            True(MenuLayout.LampPoleX + MenuLayout.LampPoleW <= MenuLayout.ServerX,
                 "the lamp's pole runs into the server");
            True(MenuLayout.LampY + MenuLayout.LampH >= MenuLayout.DeskTopY,
                 "the lamp does not stand on the desk");

            // the desk meets the wall where the floor starts, and the monitor stands on it
            // The desk's slab is at y 176 and the floor line at y 196, so the line crosses the desk's FRONT
            // PANEL -- which is what a desk in front of a wall looks like. The v118 assertion compared the
            // slab's far edge to the floor line and would have failed if the suite had ever been run; it
            // never was, because there was no compiler in the build box until v119. The requirement is that
            // the desk SPANS the floor line: surface above it, front panel below it.
            True(MenuLayout.DeskTopY <= MenuLayout.FloorY && MenuLayout.DeskEdgeY >= MenuLayout.FloorY,
                 "the desk does not stand across the floor line");
            True(MenuLayout.CrtY + MenuLayout.CrtH >= MenuLayout.DeskTopY - 4 &&
                 MenuLayout.CrtY + MenuLayout.CrtH <= MenuLayout.DeskTopY + 30,
                 "the monitor does not sit on the desk");
            True(MenuLayout.CrtY + MenuLayout.CrtH <= MenuLayout.DeskEdgeY,
                 "the monitor hangs over the front edge of the desk");

            // the glass is inside the case, and the menu fits inside the glass
            True(MenuLayout.GlassX > MenuLayout.CrtX && MenuLayout.GlassY > MenuLayout.CrtY,
                 "the glass is not inside the case");
            True(MenuLayout.GlassX + MenuLayout.GlassW < MenuLayout.CrtX + MenuLayout.CrtW &&
                 MenuLayout.GlassY + MenuLayout.GlassH < MenuLayout.CrtY + MenuLayout.CrtH,
                 "the glass runs out of the case");
            True(MenuLayout.FooterTop + MenuLayout.GlyphH <= MenuLayout.GlassY + MenuLayout.GlassH,
                 "the footer runs out of the glass");

            // THE LIGHT: two sources of OPPOSITE temperature, and one step each. "Cinematic dark" is not
            // "cyan everywhere" -- the warm practical is what proves the cold one is cold (docs/17).
            var lights = MenuLayout.Lights();
            // v120: FOUR sources, because the lamp contributes a cone AND its bounce off the desk. The film
            // look still needs the same three THINGS -- cold key, warm practical, and the tube between them --
            // so the assertion is about temperature, not about a count that would forbid the bounce.
            // v130: FIVE -- the lamp's cone, the lamp's pool on the wood, the window's cold key, the tube
            // between them, and the wall clock's own small warm light (a source whose only job is to make one
            // object readable). The rule under test was never the count, it is the temperature note below.
            // v130.7: SIX, and the sixth is a SPLIT, not an addition. The player's report -- "the main monitor
            // should light up and produce light to the surrounding objects" -- was one ellipse doing two jobs
            // badly: centred in the middle of the GLASS, so it lit the wall 98 px above the desk it was meant
            // to land on. The tube is now two named sources: the wash on the wood (MonitorLight) and the bezel's
            // own short glow (MonitorWallGlow). A count is still not the rule; the rule is that each source has
            // ONE job and reaches the thing that job names.
            True(lights.Length == 6, "the room is lit by " + lights.Length + " sources; v130.7 has six " +
                 "(window, lamp cone, lamp pool, tube wash on the wood, bezel glow, clock)");
            // and the tube's wash must be ON THE DESK, not on the wall behind it
            var wash = MenuLayout.MonitorLight();
            True(wash.Y > MenuLayout.DeskY,
                 "the tube's light is centred at y" + wash.Y + ", above the desk's far edge y" + MenuLayout.DeskY +
                 " -- it is lighting the wall, which is what the player has reported three times");
            True(wash.Ry * 2 >= 60, "the tube's wash reaches only " + (wash.Ry * 2) +
                 " px vertically -- it cannot reach the keyboard and the forms");
            foreach (var l in lights)
                True(l.Strength >= 1 && l.Strength <= MenuLayout.MaxLift,
                     "a light adds " + l.Strength + " steps; ambient light may add one and no more");
            // "Opposite sides of the eye line" means the frame's vertical axis: the window's cold key is on
            // the left, the lamp's warm practical on the right, and the tube sits between them. The old
            // assertion compared the lamp to the FRAME width (lamp.X > 480), which can only be true if the
            // lamp is off the canvas -- it could never have passed, and nothing ran it.
            var lamp = MenuLayout.LampLight();
            var window = MenuLayout.WindowLight();
            True(window.X < MenuLayout.W / 2 && lamp.X > MenuLayout.W / 2,
                 "the warm practical and the cold key are not on opposite sides of the frame's axis");
            // ---- THE LAMP SHINES DOWN (v120, the player's catch: "the lamp glows upward") -------------
            // The light's origin must be at the shade's MOUTH, and the pool must reach further down the
            // canvas than up it. The old source sat at the lamp's FOOT with a symmetric radius, so the wall
            // behind the fixture was the brightest thing in the pool and the desk under it caught nothing.
            // ---- THE LAMP SHINES DOWN (v120; rewritten in v126 when the lamp became TWO sources) ----------
            // The old assertion -- "the cone's centre is below the sprite's midpoint" -- was written when one
            // ellipse had to be both the light leaving the shade and the pool on the desk. v126 split them,
            // because that one ellipse could not be both: placed low it lit the lamp's own foot, placed high
            // it lit the wall. So the assertions are now about the two things the player actually sees:
            //   * the CONE hangs under the bulb, does not reach up over the shade, and is narrow;
            //   * the POOL lies on the desk surface, is wider than it is tall, and reaches the mug to the
            //     lamp's left and the papers to its right.
            var cone = MenuLayout.LampLight();
            var pool = MenuLayout.LampBounceLight();
            int bulbMouth = MenuLayout.LampY + 28;              // the shade is sprite rows 8..28
            True(cone.Y > bulbMouth, "the cone's centre is above the bulb's mouth -- it lights the wall");
            True(cone.Y - cone.Ry >= MenuLayout.LampY,
                 "the cone reaches above the shade's own top -- it is a fog, not a cone");
            True(cone.Rx < 60, "the cone is as wide as the desk");
            True(pool.Y > cone.Y, "the pool is not below the cone -- it must lie on the desk surface");
            True(pool.Rx > cone.Rx, "the pool on the desk is narrower than the cone -- it is a spot, not a pool");
            True(pool.Y + pool.Ry > MenuLayout.DeskY && pool.Y - pool.Ry < MenuLayout.DeskY + 60,
                 "the pool does not lie on the desk band");
            True(pool.X - pool.Rx <= 269, "the pool misses the mug at x269");
            True(pool.X + pool.Rx >= 479, "the pool misses the papers at x479");
            // and it is the SAME lamp: switching the fixture off takes both away
            True(MenuLayout.IsLampLight(cone) && MenuLayout.IsLampLight(MenuLayout.LampBounceLight()),
                 "the bounce does not switch with the lamp -- turning it off would leave a warm pool");
            True(MenuLayout.FadeDrop > MenuLayout.FadeReach,
                 "the tube's light must reach further DOWN the desk than sideways");
            True(MenuLayout.CrtY + MenuLayout.CrtH + MenuLayout.FadeDrop > MenuLayout.DeskEdgeY,
                 "the cold fade never reaches the front of the desk");
            return "PASS  the room has every piece in the reference's order, lit by a cold key and a warm practical";
        }

        /// <summary>
        /// "The text is offscreen" (v115 -> v116). A CRT's tube is a rounded box: its corners are cut and the
        /// picture is smaller than the tube, so a line that fits the flat glass rect can still sit on the
        /// curve. Every line the door paints is measured against the TUBE here, not the glass.
        /// </summary>
        private static string CheckEveryLineFitsTheTube()
        {
            True(MenuLayout.TubeInset > 0, "the tube has no corner inset, so text sits on the curve");
            True(MenuLayout.TextW < MenuLayout.GlassW && MenuLayout.TextH < MenuLayout.GlassH,
                 "the picture area is not inside the glass");

            // the title is measured with the SAME function the view draws it with: tracking and bleed are
            // part of the width, and v117's mock shipped a title that overflowed because they were not.
            int titleW = MenuLayout.LineWidth(MenuScreenText.Title, MenuLayout.TitleScale);
            True(titleW <= MenuLayout.TextW,
                 "the title is " + titleW + " px and the tube holds " + MenuLayout.TextW);
            True(MenuLayout.TitleGap < MenuLayout.LetterGap,
                 "the title is not tracked tighter than the body text (the player asked for closer letters)");
            True(MenuLayout.LineWidth("II", MenuLayout.TitleScale) >
                 MenuLayout.LineWidth("I", MenuLayout.TitleScale) + MenuLayout.GlyphW,
                 "the title glyphs are not bled: it is not thicker than the body text");

            int subW = MenuLayout.LineWidth(MenuScreenText.Subtitle, MenuLayout.TitleScale);
            True(subW <= MenuLayout.TextW, "ZERO DAY is " + subW + " px and the tube holds " + MenuLayout.TextW);
            True(MenuLayout.SubtitleTop - (MenuLayout.TitleTop + MenuLayout.TitleScale * MenuLayout.GlyphH) <= 6,
                 "ZERO DAY is not closer to the title (the player asked for it directly under)");

            int tagW = MenuScreenText.Tagline.Length * (MenuLayout.GlyphW + MenuLayout.LetterGap) - MenuLayout.LetterGap;
            True(tagW <= MenuLayout.TextW, "the tagline is " + tagW + " px and the tube holds " + MenuLayout.TextW);

            // vertical: title, subtitle, tagline, five pills, footer -- all inside the picture area
            int titleBottom = MenuLayout.TitleTop + MenuLayout.TitleScale * MenuLayout.GlyphH;
            True(titleBottom <= MenuLayout.SubtitleTop, "the title runs into ZERO DAY");
            int subBottom = MenuLayout.SubtitleTop + MenuLayout.TitleScale * MenuLayout.GlyphH;
            True(subBottom <= MenuLayout.TaglineTop, "ZERO DAY runs into the tagline");
            True(MenuLayout.TaglineTop + MenuLayout.GlyphH <= MenuLayout.PillTop,
                 "the tagline runs into the first row");
            True(MenuLayout.PillTop >= MenuLayout.TextY, "the rows start above the tube");
            int lastPill = MenuLayout.PillTop + 4 * MenuLayout.PillStep + MenuLayout.PillH;
            True(lastPill <= MenuLayout.FooterTop, "the last row runs into the footer");
            True(MenuLayout.FooterTop + MenuLayout.GlyphH <= MenuLayout.TextY + MenuLayout.TextH,
                 "the footer runs out of the tube");
            True(MenuLayout.PillX >= MenuLayout.TextX &&
                 MenuLayout.PillX + MenuLayout.PillW <= MenuLayout.TextX + MenuLayout.TextW,
                 "the rows run out of the tube sideways");

            // the breach is rationed: an alarm that fires every few seconds stops being an alarm
            True(MenuLayout.BreachMin >= 10.0,
                 "the breach fires every " + MenuLayout.BreachMin + "s: that is decoration, not a warning");
            True(MenuLayout.BreachHold < MenuLayout.BreachMin,
                 "the breach lasts longer than the gap between breaches");
            // the dust is deterministic AND it moves: a fall speed of zero is v116's static vignette
            True(MenuLayout.DustHash(11, 7) == MenuLayout.DustHash(11, 7), "the dust hash is not stable");
            True(MenuLayout.DustHash(11, 7) != MenuLayout.DustHash(12, 7), "the dust hash is not spread");
            True(MenuLayout.DustFallSpeed > 0, "the dust does not fall (the player asked for falling grain)");
            True(MenuLayout.DustCount > 0 && MenuLayout.DustCount <= 60,
                 "the dust is " + MenuLayout.DustCount + " motes: the player asked for LESS dust, not more");
            return "PASS  every line, row and footer sits inside the tube, and the breach is rationed";
        }

        private static string CreditsCopyAndEveryPaintedLineFitTheTube()
        {
            True(MenuScreenText.CreditsTagline == "Assisted by Arena AI Agent",
                 "credits assistance wording or capitalization drifted from the supplied canonical copy");
            string[] expected =
            {
                "Madredano, Ilczar June;",
                "Amarante, John Kyle;",
                "Arabaca, Monica Sophia;",
                "Dela Cruz, Jrome."
            };
            True(MenuScreenText.CreditsNames.Length == expected.Length,
                 "credits must show all four contributor lines");
            int textLeft = MenuLayout.TextX;
            int textRight = textLeft + MenuLayout.TextW;
            var painter = new MenuView();
            var glyphField = typeof(MenuView).GetField("_glyphs", BindingFlags.Instance | BindingFlags.NonPublic);
            var screenField = typeof(MenuView).GetField("_screen", BindingFlags.Instance | BindingFlags.NonPublic);
            var taglineMethod = typeof(MenuView).GetMethod("Tagline_", BindingFlags.Instance | BindingFlags.NonPublic);
            var centreLine = typeof(MenuView).GetMethod("Centre", BindingFlags.Instance | BindingFlags.NonPublic);
            True(glyphField != null && screenField != null && taglineMethod != null && centreLine != null,
                 "credits raster test cannot reach the live MenuView tagline/centering/raster path");
            glyphField.SetValue(painter, HelpPageTests.RealAtlas());
            screenField.SetValue(painter, MenuScreen.Credits);
            True((string)taglineMethod.Invoke(painter, null) == MenuScreenText.CreditsTagline,
                 "Credits screen does not expose the canonical tagline through MenuView");
            for (int i = 0; i < expected.Length; i++)
            {
                string line = MenuScreenText.CreditsNames[i];
                True(line == expected[i], "credits name/punctuation differs at line " + i +
                     ": expected [" + expected[i] + "] got [" + line + "]");
                int width = MenuLayout.BodyLineWidth(line, 1);
                True(width <= MenuLayout.TextW,
                     "credits line " + i + " is " + width + " px; tube text area is " + MenuLayout.TextW);
                int left = textLeft + (MenuLayout.TextW - width) / 2;
                True(left >= textLeft && left + width <= textRight,
                     "centered credits line " + i + " exceeds the actual tube text rectangle");
                int top = MenuLayout.CreditsNamesTop + i * MenuLayout.CreditsNameStep;
                var pixels = new Color32[MenuLayout.W * MenuLayout.H];
                centreLine.Invoke(painter, new object[] { pixels, line, top, "paper_2", 1 });
                int painted = 0;
                for (int y = 0; y < MenuLayout.H; y++)
                    for (int x = 0; x < MenuLayout.W; x++)
                    {
                        if (pixels[y * MenuLayout.W + x].a == 0) continue;
                        painted++;
                        True(x >= left && x < left + width && y >= top && y < top + MenuLayout.GlyphH,
                             "live credits raster drew outside the measured text line bounds");
                        True(x >= textLeft && x < textRight && y >= MenuLayout.TextY &&
                             y < MenuLayout.TextY + MenuLayout.TextH,
                             "live credits raster escaped the tube text rectangle");
                    }
                True(painted > 0, "live MenuView raster painted no pixels for credits line " + i);
                True(top >= MenuLayout.TextY && top + MenuLayout.GlyphH <= MenuLayout.TextY + MenuLayout.TextH,
                     "credits line " + i + " falls outside the tube's vertical text rectangle");
                var atlas = HelpPageTests.RealAtlas();
                for (int c = 0; c < line.Length; c++)
                {
                    char ch = char.ToUpperInvariant(line[c]);
                    if (ch == ' ') continue;
                    bool hasInk = false;
                    for (int gy = 0; gy < MenuLayout.GlyphH && !hasInk; gy++)
                        for (int gx = 0; gx < MenuLayout.GlyphW && !hasInk; gx++)
                            hasInk = atlas.InkAt(ch, gx, gy);
                    True(hasInk, "credits character has no visible glyph in the shipped monitor atlas: " + ch);
                }
            }
            int tagWidth = MenuLayout.BodyLineWidth(MenuScreenText.CreditsTagline, 1);
            True(tagWidth <= MenuLayout.TextW,
                 "credits tagline is " + tagWidth + " px; tube text area is " + MenuLayout.TextW);
            int tagLeft = textLeft + (MenuLayout.TextW - tagWidth) / 2;
            var tagPixels = new Color32[MenuLayout.W * MenuLayout.H];
            centreLine.Invoke(painter, new object[] { tagPixels, MenuScreenText.CreditsTagline,
                                                      MenuLayout.TaglineTop, "amber_3", 1 });
            int tagInk = 0;
            for (int y = 0; y < MenuLayout.H; y++)
                for (int x = 0; x < MenuLayout.W; x++)
                {
                    if (tagPixels[y * MenuLayout.W + x].a == 0) continue;
                    tagInk++;
                    True(x >= tagLeft && x < tagLeft + tagWidth && y >= MenuLayout.TaglineTop &&
                         y < MenuLayout.TaglineTop + MenuLayout.GlyphH,
                         "live credits tagline raster escaped its measured line bounds");
                    True(x >= textLeft && x < textRight && y >= MenuLayout.TextY &&
                         y < MenuLayout.TextY + MenuLayout.TextH,
                         "live credits tagline raster escaped the tube text rectangle");
                }
            True(tagInk > 0, "live MenuView raster painted no pixels for the credits tagline");
            int namesBottom = MenuLayout.CreditsNamesTop + (expected.Length - 1) * MenuLayout.CreditsNameStep +
                              MenuLayout.GlyphH;
            True(namesBottom <= MenuLayout.CreditsRuleTop,
                 "the last credits name collides with its divider");
            True(MenuLayout.CreditsRuleTop < MenuLayout.CreditsPillTop,
                 "credits divider collides with BACK row");
            var back = MenuLayout.Row(0, "void", "white", 1, MenuLayout.CreditsPillTop);
            True(MenuLayout.RowAt(back.X + back.W / 2, back.Y + back.H / 2, 1,
                                  MenuLayout.CreditsPillTop) == 0,
                 "credits BACK paint and hit-test positions disagree");
            True(back.Y + back.H <= MenuLayout.FooterTop,
                 "credits BACK row collides with the existing footer");
            return "PASS  canonical credits copy and glyph-measured lines fit the rendered tube layout";
        }

        /// <summary>
        /// THE V118 MATERIAL RULE. The player's complaint was that nothing read as its own object, and the
        /// cause was that every surface was one colour brightened by a light. A material now has a RAMP, and
        /// the light can only move it along that ramp. This test pins the table's shape: two steps per
        /// material, no duplicate source key (a key with two "next" steps is ambiguous and the second is
        /// silently ignored), and no ramp that runs backwards into a darker step.
        /// </summary>
        private static string CheckTheMaterialsAreRampsNotColours()
        {
            var seen = new Dictionary<string, string>();
            for (int i = 0; i < MenuLayout.Ramps.GetLength(0); i++)
            {
                string from = MenuLayout.Ramps[i, 0];
                string to = MenuLayout.Ramps[i, 1];
                True(!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to),
                     "ramp " + i + " has an empty step");
                True(from != to, "ramp " + i + " maps " + from + " to itself");
                string previous;
                True(!seen.TryGetValue(from, out previous),
                     from + " has two next steps (" + (previous ?? "?") + " and " + to +
                     "): the light pass would silently take the first");
                seen[from] = to;
                // a step must belong to exactly one material family, or "one object, one colour" is a myth
                True(from.Substring(0, from.IndexOf('_')) == to.Substring(0, to.IndexOf('_')),
                     "ramp " + from + " -> " + to + " crosses materials");
            }
            True(seen.ContainsKey("wood_1") && seen["wood_1"] == "wood_2",
                 "the desk is not a ramp");
            True(seen.ContainsKey("wall_0") && seen["wall_0"] == "wall_1",
                 "the wall is not a ramp");
            return "PASS  every material is a ramp of its own steps, and no key has two next steps";
        }

        /// <summary>
        /// THE CLOCK STOPS BEHIND THE DOOR (BUG-071). The player's report was "the game is playing while the
        /// menu is displaying". DeskBootstrap.Update is the only place the shift is ticked, so the rule is
        /// asserted at its source rather than at the symptoms: while ShowingMenu or ShowingIntro is true,
        /// nothing may advance.
        /// </summary>
        /// <summary>
        /// v119: the menu is interactive, so every row must be reachable by POINTER as well as by key. The
        /// hit test is the same table the pills are drawn from, and a near-miss of 2 px must still count --
        /// a 13 px row is a small target on a phone. This check walks the centre of every row and the two
        /// pixel band under it, and fails if any of them resolves to the wrong row or to none.
        /// </summary>
        private static string CheckThePointerCanLandOnEveryRow()
        {
            for (int screen = 0; screen < 3; screen++)
            {
                var items = screen == 0 ? MenuRules.Root(true, false)
                          : screen == 1 ? MenuRules.Settings(false)
                          : MenuRules.Consent(false, true);
                int rowStep = MenuLayout.RowStep(items.Count);
                for (int i = 0; i < items.Count; i++)
                {
                    int cx = MenuLayout.PillX + MenuLayout.PillW / 2;
                    int cy = MenuLayout.PillTop + i * rowStep + MenuLayout.PillH / 2;
                    True(MenuLayout.RowAt(cx, cy, items.Count) == i,
                         "the pointer does not land on row " + i + " of screen " + screen);
                    // the row's own bottom pixel must belong to it, and so must its top one
                    True(MenuLayout.RowAt(cx, MenuLayout.PillTop + i * rowStep + MenuLayout.PillH - 1,
                         items.Count) == i, "the last pixel of row " + i + " belongs to the row above it");
                }
                int mid = MenuLayout.PillX + MenuLayout.PillW / 2;
                // 1 px above the first row and 1 px below the last still land on the block: the slop lives
                // only at the OUTSIDE edges, never between two rows
                True(MenuLayout.RowAt(mid, MenuLayout.PillTop - 1, items.Count) == 0,
                     "a near-miss above the first row misses the block");
                // v119.5: the slop is OUTSIDE the block only, and it is 2 px. The old check allowed 2 px of
                // slop BOTH ways because RowAt used to clamp everything below the block onto the last row --
                // that clamp is exactly BUG-086 ("clicking anywhere outside the monitor chooses whatever is
                // highlighted"), so the assertion moves with the fix: 2 px belongs to the block, 3 px does not.
                int blockBottom = MenuLayout.PillTop + items.Count * rowStep;
                True(MenuLayout.RowAt(mid, blockBottom + 1, items.Count)
                     == items.Count - 1, "a 1 px near-miss below the last row misses the block");
                True(MenuLayout.RowAt(mid, blockBottom + 3, items.Count)
                     == -1, "a 3 px near-miss below the last row still lands on it");
                True(MenuLayout.RowAt(mid, blockBottom + 4, items.Count) == -1,
                     "the tube below the last row resolves to a row");
            }

            // ---- THE ROOM IS NOT A BUTTON (v119.5, BUG-086) ------------------------------------------
            // The player: "clicking randomly anywhere outside the monitor clicks whatever is highlighted on
            // the screen". RowAt used to CLAMP (anything below the block counted as the last row, and the
            // tube below the pills was never excluded), and the router then fell back to Choose() for any
            // click that hit nothing. Both are gone; this is the arithmetic they left behind.
            int count = MenuRules.Root(true, false).Count;
            int cx0 = MenuLayout.PillX + MenuLayout.PillW / 2;
            int[][] dead =
            {
                new[] { 6, 40 },                                             // the wall, far left
                new[] { MenuLayout.CrtX + 4, MenuLayout.CrtY + 8 },           // the monitor's own bezel
                new[] { cx0, MenuLayout.GlassY + 6 },                         // inside the glass, above the title
                new[] { MenuLayout.GlassX + 6, MenuLayout.PillTop + 20 },     // inside the glass, left of the pills
                new[] { MenuLayout.GlassX + MenuLayout.GlassW - 6, MenuLayout.PillTop + 20 },  // ... and right
                new[] { cx0, MenuLayout.PillTop + count * MenuLayout.PillStep + 2 },           // under the block
                new[] { cx0, MenuLayout.GlassY + MenuLayout.GlassH - 4 },     // the tube's lower lip
                new[] { 470, 260 },                                           // the floor, bottom right
            };
            for (int i = 0; i < dead.Length; i++)
                True(MenuLayout.RowAt(dead[i][0], dead[i][1], count) == -1,
                     "the pointer resolves to a row at dead point " + i + " (" + dead[i][0] + "," + dead[i][1] + ")");

            // ...and the reverse: every point inside a pill still resolves to that pill, so the fix cannot
            // have narrowed the rows into something unclickable
            for (int i = 0; i < count; i++)
            {
                int y = MenuLayout.PillTop + i * MenuLayout.PillStep + MenuLayout.PillH / 2;
                True(MenuLayout.RowAt(MenuLayout.PillX + 1, y, count) == i, "the left edge of row " + i + " is dead");
                True(MenuLayout.RowAt(MenuLayout.PillX + MenuLayout.PillW - 2, y, count) == i,
                     "the right edge of row " + i + " is dead");
            }
            True(MenuLayout.InRowBlock(cx0, MenuLayout.PillTop + 4, count), "the row block does not claim its own area");
            True(!MenuLayout.InRowBlock(6, 40, count), "the row block claims the wall");

            // ---- THE KEYBOARD'S TEXT WINDOW (v119.5) -------------------------------------------------
            // It must be OFF the tube (the first version covered the rows, and the screenshot of it was the
            // whole reason it moved), entirely on the canvas, and wide enough for its longest line.
            True(MenuLayout.TypeWindowY >= MenuLayout.GlassY + MenuLayout.GlassH,
                 "the keyboard's text window covers the tube");
            True(MenuLayout.InGlass(MenuLayout.TypeWindowX + 4, MenuLayout.TypeWindowY + 4) == false,
                 "the text window's top-left corner is inside the monitor's glass");
            True(MenuLayout.TypeWindowX >= 0 && MenuLayout.TypeWindowY >= 0 &&
                 MenuLayout.TypeWindowX + MenuLayout.TypeWindowW <= MenuLayout.W &&
                 MenuLayout.TypeWindowY + MenuLayout.TypeWindowH <= MenuLayout.H,
                 "the keyboard's text window runs off the canvas");
            // it hangs off the keyboard: the desk draws the keys at (300,186) 84x20, so the window's box must
            // at least reach under them in x, or it reads as a box from nowhere
            True(MenuLayout.TypeWindowX <= 300 && MenuLayout.TypeWindowX + MenuLayout.TypeWindowW >= 384,
                 "the text window does not sit under the keyboard");
            // three rows of type (header + 2 body lines at 9 px) plus padding, and it must fit its longest line:
            // 27 cells at the atlas's 7 px pitch is 189 px, plus 8 px of padding, inside 192
            int cells = (MenuLayout.TypeWindowW - 8) / (MenuLayout.GlyphW + MenuLayout.LetterGap);
            True(cells >= 26, "the text window only holds " + cells + " glyph cells");
            True(MenuLayout.TypeWindowH >= 3 * 9 + 6, "the text window is too short for its three lines");
            // the props: each hit box must be inside the canvas and over the thing it names
            // v119.1: the cluster moved right of the monitor (366+), so the hit test follows it
            True(MenuLayout.StackCellAt(MenuLayout.StackX + 8, MenuLayout.StackY + 10) >= 0,
                 "the monitor cluster is not clickable");
            True(MenuLayout.StackCellAt(MenuLayout.StackX - 4, MenuLayout.StackY + 10) < 0,
                 "the wall left of the cluster is clickable");
            // and the cluster must clear the monitor's case, or its hard edge slices a screen in half
            True(MenuLayout.StackX >= MenuLayout.CrtX + MenuLayout.CrtW,
                 "the monitor cluster starts under the monitor's case");
            True(MenuLayout.InLamp(MenuLayout.LampX + 28, MenuLayout.LampY + 80), "the lamp is not clickable");
            True(MenuLayout.InKeyboard(340, 196), "the keyboard is not clickable");
            True(!MenuLayout.InLamp(MenuLayout.LampX + 28, MenuLayout.FloorY + 40), "the lamp's hit box reaches the floor");
            return "PASS  every row and both interactive props answer the pointer, and the gaps between them do not";
        }

        /// <summary>
        /// The glow layer may ONLY add light. It is built as a strength map over the palette's own ramps, and
        /// the runtime walks each surface UP its own ramp -- so a glow pixel can never be a colour the surface
        /// did not already belong to, except the emissive rim. This check is the arithmetic version of that
        /// rule: for every strength in GlowRamp, the thing it lifts to must be a real palette step and the
        /// ramp must be strictly increasing in value.
        /// </summary>
        private static string CheckTheGlowOnlyEverAddsLight()
        {
            var palette = MonitorScreenView.PaletteReadOnly;
            True(palette != null, "the palette did not load, so nothing can be checked about the light");
            True(MenuLayout.GlowSprites.Length >= 1, "there is no glow layer at all");

            double lastCold = -1, lastWarm = -1;
            for (int i = 0; i < MenuLayout.GlowRamp.Length; i++)
            {
                Color32 c;
                True(palette.TryGetValue(MenuLayout.GlowRamp[i], out c),
                     "the glow ramp names a colour the palette does not have: " + MenuLayout.GlowRamp[i]);
                double v = (0.299 * c.r + 0.587 * c.g + 0.114 * c.b) / 255.0;
                if (i < MenuLayout.GlowHotLen)
                {
                    True(v >= lastCold, "the cold glow ramp is not increasing in value at step " + i);
                    lastCold = v;
                }
                else if (i < MenuLayout.GlowEmissive)
                {
                    True(v >= lastWarm, "the warm glow ramp is not increasing in value at step " + i);
                    lastWarm = v;
                }
                else
                {
                    True(v > 0.5, "an emissive glow step is not bright enough to be a specular: "
                         + MenuLayout.GlowRamp[i]);
                }
            }
            // the warm ramp must actually be WARM, and the cold one cold: this is the two-temperature rule
            Color32 cold0, warm0;
            palette.TryGetValue(MenuLayout.GlowRamp[0], out cold0);
            palette.TryGetValue(MenuLayout.GlowRamp[MenuLayout.GlowHotLen], out warm0);
            True(cold0.b > cold0.r, "the cold glow is not cool");
            True(warm0.r > warm0.b, "the warm glow is not warm");

            // the ramp table must be able to lift the wall and the floor: the two surfaces every halo lands on
            bool wallLit = false, floorLit = false;
            for (int i = 0; i < MenuLayout.Ramps.GetLength(0); i++)
            {
                if (MenuLayout.Ramps[i, 0] == "wall_2") wallLit = true;
                if (MenuLayout.Ramps[i, 0] == "floor_2") floorLit = true;
            }
            True(wallLit && floorLit,
                 "the wall and the floor have no lit step, so the glow can only tint them (the v119 first attempt)");
            return "PASS  the glow adds light up the palette's own ramps, cold on one side and warm on the other";
        }

        private static string CheckTheMenuStopsTheClock()
        {
            // the tests run from the repo root (see ManifestBridgeTests), so this is a plain relative read
            string text = System.IO.File.ReadAllText(
                "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs");
            int update = text.IndexOf("private void Update()", StringComparison.Ordinal);
            True(update >= 0, "DeskBootstrap has no Update: the shift clock has no owner");
            int tick = text.IndexOf("Session.Tick(", update, StringComparison.Ordinal);
            True(tick > update, "Session.Tick is not in Update");
            string between = text.Substring(update, tick - update);
            True(between.Contains("ShowingMenu"),
                 "Update ticks the shift while the front door is up: BUG-071 has come back");
            True(between.Contains("ShowingIntro"),
                 "Update ticks the shift while the intro card is up");
            return "PASS  the shift clock stops while the menu or the intro is on screen";
        }

        /// <summary>Volume: ten honest steps, clamped, and a bar made of atlas characters.</summary>
        private static string CheckTheVolumeControlsBehave()
        {
            True(MenuRules.StepVolume(0.8f, 1) > 0.8f, "volume up did nothing");
            True(MenuRules.StepVolume(0.0f, -1) == 0f, "volume went below zero");
            True(MenuRules.StepVolume(1.0f, 1) == 1f, "volume went above one");
            True(Math.Abs(MenuRules.StepVolume(0.85f, 1) - 0.9f) < 0.001f, "steps are not snapped to 10%");

            True(MenuRules.Bar(0f) == "----------", "the empty bar is wrong: " + MenuRules.Bar(0f));
            True(MenuRules.Bar(1f) == "##########", "the full bar is wrong: " + MenuRules.Bar(1f));
            True(MenuRules.Bar(0.5f) == "#####-----", "the half bar is wrong: " + MenuRules.Bar(0.5f));
            True(MenuRules.Bar(4f) == "##########", "an out-of-range volume did not clamp to full");
            True(MenuRules.Percent(0.8f) == "80%", "the percentage is wrong: " + MenuRules.Percent(0.8f));
            return "PASS  volume moves in 10% steps and clamps; the bar is exactly ten atlas cells";
        }

        /// <summary>
        /// THE PAINT AND THE ACTION ARE THE SAME FIVE ROWS (v130.5, BUG-042).
        ///
        /// The front door builds its rows twice: `MenuRules.Root` for the logic (`Choose`, `Move`, what the
        /// pointer acts on) and `MenuScreenText.Root` for the pixels. When those drift, the player clicks the
        /// row he can SEE and the game presses the row that is at that INDEX -- which is exactly what "clicking
        /// new run does not do anything" would look like if NEW SHIFT were painted on row 1 and acted as row 1
        /// with a different action. Nothing tested it, so nothing caught it. Now the two lists must agree on
        /// label, action and order for all four save states.
        /// </summary>
        private static string ThePaintedRowsAreTheRowsThatFire()
        {
            bool[] flags = { false, true };
            foreach (bool hasSave in flags)
                foreach (bool inProgress in flags)
                {
                    var logic = MenuRules.Root(hasSave, inProgress);
                    var paint = MenuScreenText.Root(hasSave, inProgress, 0);
                    True(logic.Count == paint.Count,
                         "save=" + hasSave + " run=" + inProgress + ": the menu ACTS on " + logic.Count +
                         " rows and PAINTS " + paint.Count);
                    for (int i = 0; i < logic.Count; i++)
                    {
                        True(logic[i].Action == paint[i].Action,
                             "row " + i + ": painted '" + paint[i].Label + "' fires " + logic[i].Action +
                             " but the logic says " + paint[i].Action);
                        True(logic[i].Label == paint[i].Label,
                             "row " + i + ": the logic calls it '" + logic[i].Label + "' and the screen " +
                             "paints '" + paint[i].Label + "'");
                        // and every row must be inside the tube's glass, or it is a row the pointer can never
                        // resolve: `RowAt` refuses anything outside `InGlass`
                        var pill = MenuLayout.Row(i, "void", "white");
                        True(MenuLayout.InGlass(pill.X, pill.Y) &&
                             MenuLayout.InGlass(pill.X + pill.W - 1, pill.Y + pill.H - 1),
                             "row " + i + " ('" + logic[i].Label + "') is not inside the glass -- the " +
                             "pointer cannot land on it");
                        True(MenuLayout.RowAt(pill.X + pill.W / 2, pill.Y + pill.H / 2, logic.Count) == i,
                             "a click on the middle of row " + i + " resolves to row " +
                             MenuLayout.RowAt(pill.X + pill.W / 2, pill.Y + pill.H / 2, logic.Count));
                    }
                }
            return "PASS  action and paint agree on all four save states, and every row is a target";
        }

        /// <summary>
        /// THE LAMP'S TARGET IS THE LAMP, NOT ITS BOUNDING BOX.
        ///
        /// v130.5 (BUG-039) rewrote this target to stop MISSING the fixture, and this test was written then: it
        /// took the four corners and the middle of the sprite's 56x132 BOX and required all of them to answer.
        /// The picture is a shade, a 2 px pole and a base -- the box's corners are empty pixels -- so the test
        /// was asking for a target that is deliberately larger than the lamp.
        ///
        /// v130.45 (BUG-168), the player: "the lamp in the menu can be clicked anywhere near it, not exactly in
        /// it." That is this test, in his words. He is right: a click on the desk 13 px BELOW the lamp's base
        /// switched it, because the box ran to the bottom of an empty sprite.
        ///
        /// So the requirement is now the honest one: every part that is PAINTED answers, and the empty pixels
        /// the sprite file carries do not. `tools/art/check_menu_lamp_target.py` holds the pixel-exact version
        /// against the PNG's own alpha channel; this check holds the shape of the rule without needing an image.
        /// </summary>
        private static string TheLampIsWhereItIsDrawn()
        {
            // the three parts of the fixture, as MEASURED off menu/lamp.png's ink (see BUG-168):
            // shade x 430..474 y 62..119, pole x 449..450 y 117..175, base x 441..458 y 176..181
            int[][] painted =
            {
                new[] { 452, 90 },    // the shade, centre -- what a player aims at
                new[] { 432, 70 },    // the shade, left flare
                new[] { 472, 70 },    // the shade, right flare
                new[] { 450, 140 },   // the pole
                new[] { 449, 178 }    // the base
            };
            foreach (var q in painted)
                True(MenuLayout.InLamp(q[0], q[1]),
                     "the lamp is painted at (" + q[0] + "," + q[1] + ") and the click does not reach it");

            // ---- AND THE EMPTY PIXELS MUST NOT ANSWER. These are inside the sprite's own 56x132 box, which is
            // exactly why the old target switched the lamp from the desk beside and below it.
            True(!MenuLayout.InLamp(MenuLayout.LampX, MenuLayout.LampY),
                 "a click at (" + MenuLayout.LampX + "," + MenuLayout.LampY + ") is the EMPTY top-left corner of the " +
                 "lamp's sprite file and it switches the lamp -- the target is a bounding box, not the fixture (BUG-168)");
            True(!MenuLayout.InLamp(MenuLayout.LampX + MenuLayout.LampW - 1, MenuLayout.LampY + MenuLayout.LampH - 1),
                 "a click at the bottom-right corner of the lamp's sprite is empty and it switches the lamp (BUG-168)");
            True(!MenuLayout.InLamp(MenuLayout.LampX + 28, MenuLayout.LampY + MenuLayout.LampH - 1),
                 "a click 13 px BELOW the lamp's base switches it -- the player's report, exactly (BUG-168)");

            // and it must not swallow the room
            True(!MenuLayout.InLamp(MenuLayout.LampX - 30, MenuLayout.LampY + 40),
                 "the lamp's target reaches 30 px left of the fixture");
            return "PASS  the lamp's target covers every painted part of the fixture and none of the empty pixels";
        }

        /// <summary>
        /// v130.7: clicking the main monitor switches its light, so the glass became a pointer target. It sits
        /// UNDER the four rows, and the player's oldest menu complaint (v119.5: "clicking anywhere outside the
        /// monitor clicks whatever is highlighted") is exactly what happens if the switch wins on those pixels.
        /// So: every pixel of a row is a row, and the plain glass -- the picture above and below the block, and
        /// the side margins -- is the switch.
        /// </summary>
        private static void MainMonitorSwitchDoesNotStealTheRows()
        {
            int count = MenuRules.Root(true, false).Count;
            int stolen = 0;
            for (int y = MenuLayout.GlassY; y < MenuLayout.GlassY + MenuLayout.GlassH; y++)
                for (int x = MenuLayout.GlassX; x < MenuLayout.GlassX + MenuLayout.GlassW; x++)
                {
                    bool row = MenuLayout.InRowBlock(x, y, count);
                    if (row && MenuLayout.RowAt(x, y, count) < 0 && x >= MenuLayout.PillX - 2 &&
                        x < MenuLayout.PillX + MenuLayout.PillW + 2) stolen++;
                }
            True(stolen == 0, stolen + " live row pixels do not resolve to a row");
            // and there is still somewhere to click for the switch, or it is a control with no target
            int free = 0;
            for (int y = MenuLayout.GlassY; y < MenuLayout.GlassY + 7; y++)
                for (int x = MenuLayout.GlassX; x < MenuLayout.GlassX + MenuLayout.GlassW; x++)
                    if (MenuLayout.InGlass(x, y) && !MenuLayout.InRowBlock(x, y, count)) free++;
            True(free > 200, "only " + free + " pixels of glass above the rows answer the monitor's switch");
        }
    }
}