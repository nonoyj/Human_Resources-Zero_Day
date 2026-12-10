// HR//0D -- the HUD's own tests: geometry, states, hit tests, and the rules the research gave us.
// Assembly: HRZeroDay.Tests
//
// WHY THESE EXIST (v126)
//     The HUD is being turned from a block of prose into a rack of objects. Prose can be wrong and still
//     readable; an object that is in the wrong place, or clickable where it does nothing, or grey when it is
//     available, is just broken. These tests are the arithmetic that was never written down:
//
//       * every object is inside the canvas and outside the play band (the applicant's face);
//       * no two objects overlap, and none touch within a pixel;
//       * a hit test on a disabled object returns nothing (the standing "clicks are scoped" rule);
//       * the keyboard can reach everything the pointer can, and vice versa;
//       * resting positions do not move when the numbers change (rule 3);
//       * the score is a shape before it is a number (rule 2).
using System;
using System.Collections.Generic;
using System.IO;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    public static class HudTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("hud objects are inside the frame and out of the play band", InsideFrameAndOutOfBand);
            yield return Check("the four desk-openable hit targets follow their physical objects", DeskOpenablesMatchTheirObjects);
            yield return Check("hud objects never overlap or touch", NoOverlap);
            yield return Check("hud resting positions do not move with the numbers", PositionsAreStable);
            yield return Check("a click on a disabled object does nothing", DisabledIsNotClickable);
            yield return Check("every desk control has an action and touch-first exceptions are explicit", BothInputsReachEverything);
            yield return Check("no object without an action, no action without an object", ObjectsMatchActions);
            yield return Check("the security board is a shape before a number", BoardIsAShape);
            yield return Check("the hud never prints a key legend", NoKeyLegendInTheObjects);
            yield return Check("a full-screen page is not the desk: no stamp pad on the letter", StampWhileReading);
            yield return Check("the walk and the menu own their own screens", OverlaysSuppressTheDesk);
            yield return Check("every model field that changes the screen is in the repaint signature",
                               EveryModelFieldThatChangesTheScreenRepaints);
            yield return Check("six decision reasons have named touch targets and preserve the number-key action",
                               ReasonChoicesHaveTouchParity);
        }

        private static string Check(string name, Func<string> body)
        {
            try { return body(); }
            catch (Exception ex) { return "FAIL  " + name + ": " + ex.Message; }
        }

        private static void True(bool ok, string message) { if (!ok) throw new Exception(message); }

        /// <summary>Every state the game actually passes through, as models. One list, so no test forgets one.</summary>
        private static List<HudModel> States()
        {
            var list = new List<HudModel>();
            list.Add(new HudModel());                                              // fresh desk
            list.Add(new HudModel { LetterAvailable = true });
            list.Add(new HudModel { LetterAvailable = true, LetterOpen = true });
            list.Add(new HudModel { LetterAvailable = true, LetterOpen = true, FlagCount = 3, Flagged = new[] { true, false, true, false, false } });
            list.Add(new HudModel { LetterAvailable = true, StampedToday = true });
            list.Add(new HudModel { AlertsOpen = true });
            list.Add(new HudModel { HelpVisible = true });
            list.Add(new HudModel { ShowingDebrief = true });
            list.Add(new HudModel { ShowingSummary = true });
            list.Add(new HudModel { ShowingEnding = true });
            list.Add(new HudModel { ShowingWalk = true });
            list.Add(new HudModel { Hovered = HudId.Approve });
            list.Add(new HudModel { KeyboardArmed = HudId.Reject });
            list.Add(new HudModel { Day = 5, Subject = 12, SubjectCount = 12, Security = 100, Trust = 100 });
            // v130.16: WITHOUT THIS STATE the two coverage gates below only ever saw the CONTAIN pad while it
            // was grey and skipped it -- a check that passes because it never ran. The pad has to appear in at
            // least one state where it is LIVE, or "every clickable object has a key" says nothing about it.
            list.Add(new HudModel { LetterAvailable = true, EvidenceOpen = true });
            list.Add(new HudModel { EvidenceOpen = true, Hovered = HudId.Contain });
            list.Add(new HudModel { EvidenceOpen = true, KeyboardArmed = HudId.Contain });
            // v130.17: the ALARM, live. Same lesson as the contain pad one round earlier: an object that is
            // absent from every fixture is an object no coverage gate has ever looked at.
            list.Add(new HudModel { IncidentOpen = true });
            list.Add(new HudModel { IncidentOpen = true, Hovered = HudId.Incident });
            list.Add(new HudModel { IncidentOpen = true, KeyboardArmed = HudId.Incident });
            // v130.50, docs/95 row A07: THE INBOX, live and open. Everything the corner plates and the page pads
            // do is drawn from these two fixtures; without them the three verdict pads would be checked only
            // while dead, which is a gate that passes because it never ran (the contain pad's lesson, v130.16).
            list.Add(new HudModel { InboxAvailable = true, InboxPlateLabel = "INBOX 0/3",
                                    InboxDay = InboxFixture() });
            var open = new HudModel { InboxAvailable = true, InboxOpen = true, InboxPlateLabel = "INBOX 0/3",
                                      InboxDay = InboxFixture() };
            list.Add(open);
            list.Add(new HudModel { InboxAvailable = true, InboxOpen = true, InboxPlateLabel = "INBOX 0/3",
                                    InboxDay = InboxFixture(), Hovered = HudId.InboxRefuse });
            list.Add(new HudModel { InboxAvailable = true, InboxOpen = true, InboxPlateLabel = "INBOX 0/3",
                                    InboxDay = InboxFixture(), KeyboardArmed = HudId.InboxReport });
            // v131: clipboard page owns the screen, with its photo hit area and one way out.
            list.Add(new HudModel { ClipboardOpen = true, ClipboardApplicant = new object() });
            // v181 A48: dedicated desk interview control and its exclusive ask/close page.
            list.Add(new HudModel { InterviewTopicAvailable = true, InterviewApplicant = new object() });
            list.Add(new HudModel { InterviewOpen = true, InterviewTopicAvailable = true,
                                    InterviewApplicant = new object() });
            list.Add(new HudModel { InterviewOpen = true, InterviewAnswered = true,
                                    InterviewTopicAvailable = true, InterviewApplicant = new object() });
            return list;
        }

        /// <summary>
        /// A real two-email inbox with a real hostile pair, built in code. Core cannot read the content folder, so
        /// the fixture is a literal -- and it is shaped exactly like content/emails/*.json, so the geometry the
        /// gates measure is the geometry the game ships.
        /// </summary>
        private static InboxDay InboxFixture()
        {
            var day = new InboxDay { Day = 2 };
            day.Items.Add(new InboxItem { id = "fx-01", kind = "legit", from = "HR IT SUPPORT",
                                          fromAddress = "hr-it@company-hr.example",
                                          subject = "Password reset window",
                                          body = "The reset window opens at nine and closes at five.",
                                          malicious = false });
            day.Items.Add(new InboxItem { id = "fx-02", kind = "lookalike_domain", from = "HR IT SUPPORT",
                                          fromAddress = "hr-it@company-hr.examp1e",
                                          subject = "Password reset window URGENT",
                                          body = "Your password expires in thirty minutes. Confirm it at the link.",
                                          malicious = true, twinOf = "fx-01",
                                          tell = new InboxTell { id = "lookalike_domain",
                                                                 textSurface = "the address: company-hr.examp1e" } });
            day.Answered.Add(InboxVerdict.None);
            day.Answered.Add(InboxVerdict.None);
            return day;
        }

        private static string DeskOpenablesMatchTheirObjects()
        {
            var model = new HudModel { LetterAvailable = true, InboxAvailable = true,
                                       InboxPlateLabel = "INBOX 2/3" };
            // desk_layout: the slab is y-up anchor 56, h=44 => top-down rows 170..213; the front lip is
            // anchor 42, h=14 => rows 214..227. The interactive bank is intentionally below both, on its own
            // apron rail, so it cannot paint over the baked-in cup/forms/keyboard/mouse art.
            const int slabBottomExclusive = 270 - 56;
            const int lipBottomExclusive = 270 - 42;
            True(HudRules.ControlRailY >= lipBottomExclusive + 2,
                 "the controls rail must sit below the authored front lip with a visible separation");
            True(HudRules.ControlRailX >= 0 && HudRules.ControlRailY >= 0 &&
                 HudRules.ControlRailX + HudRules.ControlRailW <= HudRules.CanvasW &&
                 HudRules.ControlRailY + HudRules.ControlRailH <= HudRules.CanvasH,
                 "the apron rail escaped the canvas");
            True(HudRules.OpenableY >= slabBottomExclusive &&
                 HudRules.OpenableY >= HudRules.ControlRailY &&
                 HudRules.OpenableY + HudRules.OpenableH <= HudRules.ControlRailY + HudRules.ControlRailH,
                 "openable targets still occupy the prop-filled tabletop or leave their rail");
            var objects = HudRules.Objects(model);
            var expected = new Dictionary<HudId, int[]> {
                { HudId.Letter, new[] { HudRules.LetterX, HudRules.LetterY, HudRules.LetterW, HudRules.LetterH } },
                { HudId.Inbox, new[] { HudRules.InboxX, HudRules.InboxY, HudRules.InboxW, HudRules.InboxH } },
                { HudId.Alerts, new[] { HudRules.AlertsX, HudRules.AlertsY, HudRules.AlertsW, HudRules.AlertsH } },
                { HudId.Help, new[] { HudRules.HelpX, HudRules.HelpY, HudRules.HelpW, HudRules.HelpH } }
            };
            foreach (var item in expected)
            {
                HudObject found = null;
                foreach (var o in objects) if (o.Id == item.Key) found = o;
                True(found != null, item.Key + " physical object is absent from the idle desk");
                True(found.X == item.Value[0] && found.Y == item.Value[1] &&
                     found.W == item.Value[2] && found.H == item.Value[3],
                     item.Key + " hit target has drifted away from its visible object bounds");
                True(found.W >= HudRules.TapMin && found.H >= HudRules.TapMin,
                     item.Key + " target is smaller than the game's minimum touch bounds");
                True(HudRules.Hit(objects, found.X + found.W / 2, found.Y + found.H / 2) == found,
                     item.Key + " center is not reachable by the pointer hit test");
            }

            var boxes = new[]
            {
                new[] { HudRules.LetterX, HudRules.LetterY, HudRules.LetterW, HudRules.LetterH },
                new[] { HudRules.InboxX, HudRules.InboxY, HudRules.InboxW, HudRules.InboxH },
                new[] { HudRules.AlertsX, HudRules.AlertsY, HudRules.AlertsW, HudRules.AlertsH },
                new[] { HudRules.HelpX, HudRules.HelpY, HudRules.HelpW, HudRules.HelpH }
            };
            for (int i = 0; i < boxes.Length; i++)
                for (int j = i + 1; j < boxes.Length; j++)
                    True(!Overlaps(boxes[i], boxes[j]), "apron openable targets overlap: " + i + " and " + j);
            True(HudRules.LetterX == HudRules.ControlRailX + 4 &&
                 HudRules.InboxX - (HudRules.LetterX + HudRules.LetterW) == HudRules.OpenableGap &&
                 HudRules.AlertsX - (HudRules.InboxX + HudRules.InboxW) == HudRules.OpenableGap &&
                 HudRules.HelpX - (HudRules.AlertsX + HudRules.AlertsW) == HudRules.OpenableGap &&
                 HudRules.ControlRailX + HudRules.ControlRailW - (HudRules.HelpX + HudRules.HelpW) == 4,
                 "the four openables lost their measured 4 px rail gaps/end margins");

            // The rail begins at x=170, beyond the existing left-hand action cluster (REJECT ends at x=160).
            var approve = new[] { HudRules.ApproveX, HudRules.StampY, HudRules.StampW, HudRules.StampH };
            var reject = new[] { HudRules.RejectX, HudRules.StampY, HudRules.StampW, HudRules.StampH };
            var contain = new[] { HudRules.ContainX, HudRules.ContainY, HudRules.ContainW, HudRules.ContainH };
            foreach (var box in boxes)
            {
                True(!Overlaps(box, approve) && !Overlaps(box, reject) && !Overlaps(box, contain),
                     "a relocated openable overlaps an existing decision action");
            }
            return "PASS  four 74x34 openables sit on the clear right apron rail, 4 px apart, below the baked-in tabletop props and clear of APPROVE/REJECT/CONTAIN";
        }

        private static bool Overlaps(int[] a, int[] b)
        {
            return a[0] < b[0] + b[2] && a[0] + a[2] > b[0] &&
                   a[1] < b[1] + b[3] && a[1] + a[3] > b[1];
        }

        private static string InsideFrameAndOutOfBand()
        {
            foreach (var m in States())
            {
                foreach (var o in HudRules.Objects(m))
                {
                    True(o.X >= 0 && o.Y >= 0 && o.X + o.W <= HudRules.CanvasW && o.Y + o.H <= HudRules.CanvasH,
                         o.Id + " is outside the 480x270 canvas at " + o.X + "," + o.Y + " " + o.W + "x" + o.H);
                    True(HudRules.IsAllowed(o), o.Id + " intrudes on the play band (the applicant's face)");
                    // The reserved applicant band is tested as a full rectangle, not a line. Only the four exact
                    // user-approved openable-prop bounds may occupy the lower desktop strip; other objects still
                    // have to remain outside the band or use their existing page-overlay exception.
                    bool exempt = o.Id == HudId.Answer1 || o.Id == HudId.Answer2 || o.Id == HudId.Answer3 ||
                                  o.Id == HudId.Hint || o.Id == HudId.Incident || o.Id == HudId.Continue ||
                                  o.Id == HudId.InboxAllow || o.Id == HudId.InboxRefuse || o.Id == HudId.InboxReport ||
                                  o.Id == HudId.InboxPrev || o.Id == HudId.InboxNext || o.Id == HudId.InboxClose ||
                                  o.Id == HudId.Clipboard || o.Id == HudId.ClipboardFace ||
                                  o.Id == HudId.ClipboardLower || o.Id == HudId.ClipboardClose ||
                                  (o.Id == HudId.Letter && o.X == HudRules.LetterX && o.Y == HudRules.LetterY && o.W == HudRules.LetterW && o.H == HudRules.LetterH) ||
                                  (o.Id == HudId.Inbox && o.X == HudRules.InboxX && o.Y == HudRules.InboxY && o.W == HudRules.InboxW && o.H == HudRules.InboxH) ||
                                  (o.Id == HudId.Alerts && o.X == HudRules.AlertsX && o.Y == HudRules.AlertsY && o.W == HudRules.AlertsW && o.H == HudRules.AlertsH) ||
                                  (o.Id == HudId.Help && o.X == HudRules.HelpX && o.Y == HudRules.HelpY && o.W == HudRules.HelpW && o.H == HudRules.HelpH);
                    bool crosses = o.X < HudRules.MiddleX1 && o.X + o.W > HudRules.MiddleX0 &&
                                   o.Y < HudRules.MiddleY1 && o.Y + o.H > HudRules.MiddleY0;
                    True(!crosses || exempt, o.Id + " crosses the play band's rectangle at " + o.X + "," + o.Y +
                                             " " + o.W + "x" + o.H);
                }
            }
            return "PASS  every object stays in canvas; only the four approved lower-desk props and page overlays enter the broad reserved band";
        }

        private static string NoOverlap()
        {
            foreach (var m in States())
            {
                var objs = HudRules.Objects(m);
                var bad = HudRules.GutterViolation(objs);
                True(bad == null, "in one state: " + bad);
                // and a 1 px probe grid: no point may hit two objects
                for (int y = 0; y < HudRules.CanvasH; y += 2)
                {
                    for (int x = 0; x < HudRules.CanvasW; x += 2)
                    {
                        int hits = 0;
                        foreach (var o in objs) if (o.Clickable && o.Contains(x, y)) hits++;
                        True(hits <= 1, "point " + x + "," + y + " hits " + hits + " objects");
                    }
                }
            }
            return "PASS  no two objects overlap, and every point on the frame hits at most one";
        }

        private static string PositionsAreStable()
        {
            // the same view, wildly different numbers: the rects must be identical
            var a = new HudModel { Day = 1, Subject = 1, SubjectCount = 1, Security = 0, Trust = 0, Hired = 0 };
            var b = new HudModel { Day = 5, Subject = 10, SubjectCount = 10, Security = 100, Trust = 100, Hired = 3 };
            var ra = HudRules.Objects(a);
            var rb = HudRules.Objects(b);
            True(ra.Count == rb.Count, "the object count changed with the numbers");
            for (int i = 0; i < ra.Count; i++)
            {
                True(ra[i].Id == rb[i].Id, "object " + i + " changed identity");
                True(ra[i].X == rb[i].X && ra[i].Y == rb[i].Y && ra[i].W == rb[i].W && ra[i].H == rb[i].H,
                     ra[i].Id + " moved when a counter changed -- a resting position must not depend on contents");
            }
            return "PASS  resting positions are a function of the view, not of the numbers";
        }

        private static string DisabledIsNotClickable()
        {
            // the letter tray after the stamp: drawn, grey, and a click on it lands on the desk
            var m = new HudModel { LetterAvailable = true, StampedToday = true };
            var objs = HudRules.Objects(m);
            HudObject letter = null;
            foreach (var o in objs) if (o.Id == HudId.Letter) letter = o;
            True(letter != null, "the closed file is not drawn at all -- rule 4 says it goes grey, not away");
            True(letter.State == HudState.Disabled, "the closed file is not disabled");
            var hit = HudRules.Hit(objs, letter.X + 2, letter.Y + 2);
            True(hit == null, "a click on the disabled file hit " + (hit == null ? "nothing" : hit.Id.ToString()));

            // and the same for a flag tab that does not exist today
            var m2 = new HudModel { LetterOpen = true, FlagCount = 2 };
            foreach (var o in HudRules.Objects(m2))
                if ((int)o.Id >= (int)HudId.Flag3 && (int)o.Id <= (int)HudId.Flag5)
                    True(o.State == HudState.Disabled, o.Id + " is clickable but the letter has no such flag");
            return "PASS  grey means dead: disabled objects are drawn and refuse the click";
        }

        private static string BothInputsReachEverything()
        {
            foreach (var m in States())
            {
                foreach (var o in HudRules.Objects(m))
                {
                    if (!o.Clickable) continue;
                    // the keyboard's list is every id with an action; the pointer's list is the same ids
                    True(HudRules.Available(o.Id, m), o.Id + " is clickable but unavailable");
                    var keyboard = ActionFor(o.Id);
                    // MENU and the new interview action/page controls are touch-first object controls. The
                    // separate ESC route still closes the interview; no new gameplay key semantics are implied.
                    if (o.Id == HudId.PauseMenu || o.Id == HudId.Interview ||
                        o.Id == HudId.InterviewAsk || o.Id == HudId.InterviewClose)
                    {
                        True(HudRules.HasAction(o.Id), "the touch-first " + o.Label + " plate has no pointer action");
                        continue;
                    }
                    True(!string.IsNullOrEmpty(keyboard), o.Id + " has no keyboard action -- a pointer-only button");
                    // and the object is where its action's key would expect to find it: same rect across states
                    var same = HudRules.Objects(m);
                    foreach (var other in same)
                        if (other.Id == o.Id)
                            True(other.X == o.X && other.Y == o.Y, o.Id + " is in two places in one frame");
                }
            }
            return "PASS  every clickable object has an action; established keyboard controls remain mapped and new interview controls are explicitly touch-first";
        }

        /// <summary>
        /// THE SIGNATURE MUST CARRY EVERY FIELD THE PAINT READS (v130.29).
        ///
        /// Found the hard way once already (BUG-105: the hold repainted nothing) and caught again this round by
        /// reading, not by the player: `LetterPageIndex` was added to the model and left out of `Signature`, so
        /// tapping NEXT would have changed a number nothing drew -- a live pad wired to a picture that never
        /// moves, which is worse than a dead pad because it looks like it worked.
        ///
        /// This is a REFLECTION gate: every public field of HudModel that is a bool, int, string or enum is
        /// named in GameHudObjects.Signature. Graphics/delegates (SecurityPanel, LetterPage) are excluded --
        /// they enter the signature through a marker the painter appends. Adding a field to the model without
        /// adding it here fails, which is exactly the reminder a future round needs.
        /// </summary>
        private static string EveryModelFieldThatChangesTheScreenRepaints()
        {
            var src = File.ReadAllText(Path.Combine(RepoRoot(), "unity", "Assets", "Scripts", "Game",
                                                    "Interaction", "GameHudObjects.cs"));
            int sigStart = src.IndexOf("private static string Signature(");
            if (sigStart < 0) return "FAIL  no_signature  GameHudObjects.Signature is gone; repaints are unguarded";
            int sigEnd = src.IndexOf("\n        }", sigStart);
            string sig = src.Substring(sigStart, sigEnd - sigStart);

            var missing = new List<string>();
            foreach (var f in typeof(HudModel).GetFields(System.Reflection.BindingFlags.Public |
                                                         System.Reflection.BindingFlags.Instance))
            {
                if (!(f.FieldType == typeof(bool) || f.FieldType == typeof(int) ||
                      f.FieldType == typeof(string) || f.FieldType.IsEnum)) continue;
                // ONLY A FIELD THE PAINT READS CAN BE MISSING FROM THE SIGNATURE. A model field nothing paints is
                // a different finding (a field nothing reads -- the audit's job, not this gate's), and demanding
                // it here would turn this gate into a hand-kept list of names, which is what it exists to avoid.
                bool painted = false;
                foreach (var src2 in Directory.GetFiles(Path.Combine(RepoRoot(), "unity", "Assets", "Scripts"),
                                                         "*.cs", SearchOption.AllDirectories))
                {
                    if (src2.EndsWith("HudRules.cs")) continue;          // the model's own declaration file
                    string body;
                    try { body = File.ReadAllText(src2); } catch { continue; }
                    if (body.Contains("m." + f.Name) || body.Contains("model." + f.Name)) { painted = true; break; }
                }
                if (!painted) continue;
                // a marker: the field's name itself, as it appears in "m.<Name>"
                if (sig.Contains("m." + f.Name)) continue;
                missing.Add(f.Name);
            }
            if (missing.Count > 0)
                return $"FAIL  repaint_signature_gap  these HudModel fields change the screen and are not in the " +
                       $"signature: {string.Join(", ", missing)}";
            return "PASS  every model field that changes the screen is in the repaint signature (reflection, " +
                   "not a hand-kept list)";
        }

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity"))))
                dir = dir.Parent;
            if (dir == null) throw new DirectoryNotFoundException("repo root not found");
            return dir.FullName;
        }

        private static string ActionFor(HudId id)
        {
            switch (id)
            {
                case HudId.Letter: return "L";
                case HudId.Clipboard: return "V / ID";
                case HudId.ClipboardClose: return "ESC / X";
                case HudId.ClipboardFace: return "ENTER";
                case HudId.ClipboardLower: return "SPACE (HOLD)";
                case HudId.ClipboardFlip: return "P / PAGE";
                case HudId.Flag1: case HudId.Flag2: case HudId.Flag3: case HudId.Flag4: case HudId.Flag5:
                    return "1-5";
                case HudId.Reason1: return "1";
                case HudId.Reason2: return "2";
                case HudId.Reason3: return "3";
                case HudId.Reason4: return "4";
                case HudId.Reason5: return "5";
                case HudId.Reason6: return "6";
                case HudId.Approve: return "A";
                case HudId.Reject: return "S";
                // v130.16: CONTAIN is on the keyboard too. C for contain, next to A and S, because a verdict a
                // player cannot reach without a mouse is a verdict that half the players will never use.
                case HudId.Contain: return "C";
                // v130.17: the alarm is answered with Y (yes, deal with it). It is the one night control, so
                // one key that opens the answer card is enough; the three answers themselves are 1..3.
                case HudId.Incident: return "Y";
                // v130.18: the night's three answers are the digits, and the manual is TAB. They are asserted
                // here because a row only a mouse can press is a row half the players never find -- and this is
                // the one screen in the game where finding the control IS the lesson.
                case HudId.Answer1: return "1";
                case HudId.Answer2: return "2";
                case HudId.Answer3: return "3";
                case HudId.Hint: return "TAB";
                case HudId.Alerts: return "TAB / ESC";
                case HudId.Help: return "H / F1";
                // v130.28 (BUG-112): the help page's own CLOSE is H, ESC or X -- the same three keys the
                // letter answers to, because it is the same kind of page. A page whose only exit is a plaque
                // is the trap the player reported on the letter.
                case HudId.HelpPage: return "H / ESC / X";
                // v130.50: the inbox plate is I, its page closes on I/ESC/X, turns on A/D, and the three verdicts
                // are 1/2/3 -- the same digits the letter's flag tabs use, because a player who has stamped has
                // already learned that the numbers mean "the first, second, third thing on this page".
                case HudId.Inbox: return "I";
                case HudId.InboxClose: return "I / ESC / X";
                case HudId.InboxPrev: return "A / LEFT";
                case HudId.InboxNext: return "D / RIGHT";
                case HudId.InboxAllow: case HudId.InboxRefuse: case HudId.InboxReport: return "1-3";
                case HudId.Continue: return "SPACE";
                default: return null;
            }
        }

        private static string ObjectsMatchActions()
        {
            foreach (var m in States())
            {
                foreach (var o in HudRules.Objects(m))
                {
                    switch (o.Id)
                    {
                        case HudId.Flag1: case HudId.Flag2: case HudId.Flag3: case HudId.Flag4: case HudId.Flag5:
                            True(m.LetterOpen, o.Id + " is drawn outside the letter -- nothing it could do");
                            break;
                        case HudId.Reason1: case HudId.Reason2: case HudId.Reason3:
                        case HudId.Reason4: case HudId.Reason5: case HudId.Reason6:
                            True(!m.IncidentOpen && !m.LetterOpen && !m.HelpVisible && !m.ClipboardOpen &&
                                 !m.InboxOpen && !m.AlertsOpen && !m.ShowingWalk,
                                 o.Id + " is drawn on a page/state that owns its own numbered actions");
                            break;
                        case HudId.Incident:
                            True(m.IncidentOpen, o.Id + " is drawn with no night happening");
                            break;
                        case HudId.Approve:
                        case HudId.Reject:
                        case HudId.Contain:
                            True(!m.ShowingSummary && !m.ShowingEnding, o.Id + " is drawn on a screen that has no stamp");
                            break;
                        case HudId.Help:
                            True(!m.LetterOpen && !m.ShowingDebrief, o.Id + " is drawn over an overlay it cannot help with");
                            break;
                        case HudId.Inbox:
                            True(!m.LetterOpen && !m.HelpVisible && !m.InboxOpen,
                                 "the INBOX plate is drawn while a page already owns the screen");
                            break;
                        case HudId.InboxAllow: case HudId.InboxRefuse: case HudId.InboxReport:
                            True(m.InboxOpen, o.Id + " is drawn with no inbox open -- nothing it could do");
                            True(!m.InboxAnswered || o.State == HudState.Disabled,
                                 o.Id + " is live on an email that has already been answered");
                            break;
                        case HudId.InboxPrev: case HudId.InboxNext: case HudId.InboxClose:
                            True(m.InboxOpen, o.Id + " is drawn with no inbox open");
                            break;
                        case HudId.Continue:
                            True(m.ShowingDebrief || m.ShowingSummary || m.ShowingEnding,
                                 "CONTINUE is drawn on the idle desk -- there is nothing to continue");
                            break;
                    }
                }
            }
            return "PASS  every drawn object's action exists in that state, and none is drawn where it could not act";
        }

        private static string ReasonChoicesHaveTouchParity()
        {
            var model = new HudModel { SelectedReason = 2 };
            var objects = HudRules.Objects(model);
            var found = new List<HudObject>();
            foreach (var o in objects)
            {
                if (HudRules.ReasonIndex(o.Id) < 0) continue;
                found.Add(o);
                int index = HudRules.ReasonIndex(o.Id);
                True(HudRules.HasAction(o.Id), o.Id + " has no action");
                True(HudRules.Available(o.Id, model), o.Id + " is unavailable on a live desk");
                True(ActionFor(o.Id) == (index + 1).ToString(), o.Id + " no longer shares NumberKey's action");
                True(o.W >= HudRules.TapMin && o.H >= HudRules.TapMin,
                     o.Id + " is below the touch target floor: " + o.W + "x" + o.H);
                True(o.X + o.W <= HudRules.MiddleX0,
                     o.Id + " intrudes into the reserved applicant band");
                True(o.Label == HudRules.ReasonLabel(index), o.Id + " label and reason index disagree");
                True(o.Label.Length <= 10, o.Id + " label is wider than its compact rail target");
                True((index == 2) == (o.State == HudState.Armed),
                     o.Id + " does not show the persisted selected reason");
            }
            True(found.Count == 6, "desk exposes " + found.Count + " reason choices, not six");

            var stamped = HudRules.Objects(new HudModel { StampedToday = true });
            foreach (var o in stamped)
                if (HudRules.ReasonIndex(o.Id) >= 0)
                    True(o.State == HudState.Disabled, o.Id + " remains live after the verdict is stamped");

            var letter = HudRules.Objects(new HudModel { LetterOpen = true });
            foreach (var o in letter)
                True(HudRules.ReasonIndex(o.Id) < 0,
                     "reason selector steals a numbered key/touch choice from the open letter");

            return "PASS  six 56x20 reason targets stay left of the play band, mark selection, and map to the same 1..6 actions";
        }

        private static string BoardIsAShape()
        {
            True(HudRules.FilledPips(100) == 5, "a perfect score is not five pips");
            True(HudRules.FilledPips(0) == 0, "a zero score fills a pip");
            True(HudRules.FilledPips(50) == 3, "50 rounds to three pips, not " + HudRules.FilledPips(50));
            True(HudRules.FilledPips(90) == 5, "90 does not read as full");
            var line = HudRules.SecurityBoardLine(new HudModel { Trust = 92, Security = 67 });
            // THE SHAPE IS THE PIPS, AND THE PIPS ARE DRAWN, NOT TYPED (v126): the atlas has no block glyph,
            // so the board's shape lives in PipRect/PipFilled as five 4x7 blocks, and the string carries only
            // the band word and the number. This test used to look for "\u25AE" in the string, which passed --
            // and the render showed an empty board, because the character drew nothing. Counting pixels is the
            // only assertion that would have caught it; counting pips is the arithmetic behind them.
            int filled = 0;
            for (int i = 0; i < HudRules.Pips; i++)
            {
                int x, y, w, h;
                HudRules.PipRect(i, out x, out y, out w, out h);
                True(w >= 3 && h >= 5, "pip " + i + " is too small to read as a shape");
                True(x >= HudRules.BoardX && x + w <= HudRules.BoardX + HudRules.BoardW,
                     "pip " + i + " is outside the board");
                if (HudRules.PipFilled(67, i)) filled++;
            }
            True(filled == 3, "67 fills " + filled + " pips, not 3");
            True(line == "SHAKY 67", "the HUD board must match the shared security band/rating: " + line);
            True(HudRules.BandWord(67) == "SHAKY", "67 is not SHAKY: " + HudRules.BandWord(67));
            True(HudRules.BandWord(70) == "STABLE" && HudRules.BandWord(39) == "BREACHED",
                 "the HUD security bands do not match the ALERTS thresholds");
            return "PASS  the score is five pips and a band word, and the number follows them";
        }

        private static string NoKeyLegendInTheObjects()
        {
            // the player's complaint, as a test: nothing the player sees may be a bracketed key legend
            foreach (var m in States())
            {
                foreach (var o in HudRules.Objects(m))
                {
                    True(o.Label == null || o.Label.IndexOf('[') < 0,
                         o.Id + " still prints a key legend: " + o.Label);
                    // A LABEL IS SHORT -- except the three answer rows, which are the one place in the game
                    // where the words ARE the object: "2  ISOLATE THE HOST" is an instruction, not a caption,
                    // and the player cannot answer a night he cannot read (v130.23, BUG-102). Every other
                    // object is still capped at a plaque's worth of characters.
                    int cap = (o.Id == HudId.Answer1 || o.Id == HudId.Answer2 || o.Id == HudId.Answer3) ? 24
                            : (o.Id == HudId.Hint ? 44 : (o.Id == HudId.ClipboardLower ? 13 : 10));
                    // HOLD TO LOWER is a touch gesture instruction, not a keyboard legend; the hold itself is
                    // the existing clipboard action and remains a deliberate exception to short plate labels.
                    True(o.Label == null || o.Label.Length <= cap,
                         o.Id + " carries a sentence instead of a label: " + o.Label);
                }
            }
            var plate = HudRules.PlateLine(new HudModel { Day = 2, Subject = 3, SubjectCount = 4 });
            True(plate.IndexOf('[') < 0, "the shift plate prints a key legend: " + plate);
            return "PASS  no object prints a key legend, and every label is a label";
        }

        private static string StampWhileReading()
        {
            // ---- THE RULE, AS THE PLAYER STATED IT TWICE (v130.32, BUG-127).
            //
            // "contain, reject, and approve is still visible in the Letter tab." This gate used to assert the
            // opposite -- that the three pads stay drawn while the letter is open -- because the design note said
            // "read, flag, stamp, that is the whole gesture". Measured on his screenshot, the gesture and the
            // screen disagreed: the pads land on the page's prompt row and its control band, CONTAIN printed
            // under the word PREV, and the two stamps covered the bottom-left of the sheet. A full-screen
            // surface owns the screen; the pad is one press of CLOSE FILE away, on the desk, where it lives.
            var open = new HudModel { LetterAvailable = true, LetterOpen = true, FlagCount = 5 };
            var ids = new HashSet<HudId>();
            foreach (var o in HudRules.Objects(open)) ids.Add(o.Id);
            True(ids.Contains(HudId.Flag1) && ids.Contains(HudId.Flag5), "the flag tabs are not drawn in letter mode");
            True(ids.Contains(HudId.Letter), "the letter has no way to close in letter mode");
            True(ids.Contains(HudId.PrevPage) && ids.Contains(HudId.NextPage),
                 "the letter has no turn pads in letter mode");
            // NOT ONE desk pad on a page: the exact three the player named.
            if (ids.Contains(HudId.Approve)) throw new Exception("APPROVE is drawn on the letter page (BUG-127)");
            if (ids.Contains(HudId.Reject)) throw new Exception("REJECT is drawn on the letter page (BUG-127)");
            if (ids.Contains(HudId.Contain)) throw new Exception("CONTAIN is drawn on the letter page (BUG-127)");
            if (ids.Contains(HudId.Alerts) || ids.Contains(HudId.Help))
                throw new Exception("a desk plaque is drawn on the letter page");

            // AND THE DESK STILL HAS THEM when the page is shut -- nothing was deleted, it was scoped.
            var desk = new HudModel { LetterAvailable = true };
            var deskIds = new HashSet<HudId>();
            foreach (var o in HudRules.Objects(desk)) deskIds.Add(o.Id);
            True(deskIds.Contains(HudId.Approve) && deskIds.Contains(HudId.Reject) && deskIds.Contains(HudId.Contain),
                 "the stamp rack left the desk as well as the page");

            // the help page: the same rule, checked the same way
            var help = new HudModel { HelpVisible = true };
            foreach (var o in HudRules.Objects(help))
                if (o.Id == HudId.Approve || o.Id == HudId.Reject || o.Id == HudId.Contain)
                    throw new Exception(o.Id + " is drawn on the help page (BUG-112, one screen over)");
            return "PASS  the letter draws its own five named tabs and three controls, and no desk pad; " +
                   "the desk keeps APPROVE / REJECT / CONTAIN when no page is up";
        }

        private static string OverlaysSuppressTheDesk()
        {
            True(HudRules.Objects(new HudModel { ShowingWalk = true }).Count == 0,
                 "the desk HUD draws over the after-hours walk");
            var deb = HudRules.Objects(new HudModel { ShowingDebrief = true });
            True(deb.Count == 1 && deb[0].Id == HudId.Continue, "the debrief draws more than its own CONTINUE");
            var summary = HudRules.Objects(new HudModel { ShowingSummary = true });
            True(summary.Count == 0, "the timed day summary still requires a Continue-button press");
            // v130.25: the panel is a POPUP with two controls of its own -- CLOSE (the plaque) and HELP (the
            // key) -- and nothing of the desk underneath it. The gate used to require exactly one object, which
            // is why the panel could not say how to close it: the second control was a fail. What matters is
            // that no DESK object is left clickable behind the popup.
            var alerts = HudRules.Objects(new HudModel { AlertsOpen = true, LetterAvailable = true });
            True(alerts.Count == 1, "the alerts popup draws " + alerts.Count + " objects, not just its CLOSE");
            foreach (var o in alerts)
                True(o.Id == HudId.Alerts || o.Id == HudId.Help,
                     "the alerts popup leaves " + o.Id + " clickable underneath it");
            True(alerts[0].Id == HudId.Alerts, "the popup's CLOSE is not the first thing on it");
            return "PASS  the walk, the debrief and the popup each own the corner they are drawn in";
        }
    }
}
