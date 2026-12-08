using System;
using System.Collections.Generic;
using System.IO;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Tests
{
    internal static class ClipboardTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return ObservationDescribesFaceFeaturesWithoutTruthInput();
            yield return ConfirmationIsFreeAndNeverProof();
            yield return PhysicalDeskClipboardIsARealPointerTarget();
            yield return ClipboardControlsAreAvailableAndSeparated();
            yield return ClipboardKeyboardActionsAreRoutedAndScoped();
            yield return ClipboardPageIsAContainedHeldObjectAndSwings();
            yield return ClipboardPageTurnAnimatesAndDisablesPageActionsDuringTurn();
        }

        private static string ObservationDescribesFaceFeaturesWithoutTruthInput()
        {
            var observations = new[]
            {
                ClipboardObservationRules.Observation(0), ClipboardObservationRules.Observation(1),
                ClipboardObservationRules.Observation(2), ClipboardObservationRules.Observation(3)
            };
            string[] expected = { "BROW:", "EYE:", "NOSE:", "MOUTH:" };
            for (int i = 0; i < observations.Length; i++)
                if (!observations[i].StartsWith(expected[i], StringComparison.Ordinal))
                    return "FAIL  selected face quadrant does not describe an anatomical feature";
            foreach (string text in observations)
                if (text.Contains("LIGHT") || text.Contains("SHADOW") || text.Contains("BACKGROUND") ||
                    text.Contains("PHOTO") || text.Contains("MATCH") || text.Contains("DIFFERENT") ||
                    text.Contains("DEFECT") || text.Contains("IDENTITY") || text.Contains(" AI "))
                    return "FAIL  face note describes image lighting or states a comparison/identity verdict";
            string rules = File.ReadAllText("unity/Assets/Scripts/Core/Rules/ClipboardObservationRules.cs");
            if (rules.Contains("IdPortraitDiffersFromLive") || rules.Contains("spriteKey"))
                return "FAIL  face notes depend on the hidden ID/live portrait truth flag";
            return "PASS  four localized observations describe brows, eyes, nose and mouth without lighting/truth hints";
        }

        private static string ConfirmationIsFreeAndNeverProof()
        {
            if (ClipboardObservationRules.CostsTime || ClipboardObservationRules.IsProof ||
                ClipboardObservationRules.ChangesDecision)
                return "FAIL  photo inspection acquired a cost, evidentiary weight, or decision effect";
            return "PASS  photo inspection is free and has no proof or decision effect";
        }

        private static string PhysicalDeskClipboardIsARealPointerTarget()
        {
            var desk = new HudModel { ClipboardApplicant = new object() };
            var objects = HudRules.Objects(desk);
            HudObject prop = null;
            foreach (var o in objects) if (o.Id == HudId.Clipboard) prop = o;
            if (prop == null || !prop.Clickable || !string.IsNullOrEmpty(prop.Label) || prop.Flat)
                return "FAIL  the printed clipboard prop lacks a transparent actionable target";
            if (prop.W < 44 || prop.H < 44 || prop.X != HudRules.ClipboardPropX ||
                prop.Y != HudRules.ClipboardPropY)
                return "FAIL  the physical prop's hit target is not a thumb-sized measured rectangle";
            var hit = HudRules.Hit(objects, prop.X + prop.W / 2, prop.Y + prop.H / 2);
            if (hit == null || hit.Id != HudId.Clipboard)
                return "FAIL  HudRules.Hit does not resolve a tap on the physical prop to Clipboard";
            string router = File.ReadAllText("unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs");
            if (router.Contains("if (hx >= 208 && hx < 246") ||
                !router.Contains("ObjectAt(Vector2 screenPoint)") ||
                !router.Contains("_pressStartedOn.Value == releasedOn.Value") ||
                !router.Contains("bootstrap.HudObjects.Click(hx, hy)"))
                return "FAIL  the physical prop is not carried through the real down-same-target-release route";
            string layout = File.ReadAllText("unity/Assets/Content/desk_layout.json");
            if (!layout.Contains("\"id\": \"clipboard\"") || !layout.Contains("\"sprite\": \"art/kit/desk/props_clipboard.png\""))
                return "FAIL  the rule target has no physical clipboard sprite in the desk layout";
            string painter = File.ReadAllText("unity/Assets/Scripts/Game/Desk/ObjectPlate.cs");
            if (!painter.Contains("DrawClipboardCue") || !painter.Contains("int lift = (o.State == HudState.Armed ? 2 : 1) + pressedLift"))
                return "FAIL  the physical clipboard has no visible lifted hover/press cue";
            return "PASS  physical prop hit is in the same pointer down/release route, with hover/press corner lift";
        }

        private static string ClipboardKeyboardActionsAreRoutedAndScoped()
        {
            var router = File.ReadAllText("unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs");
            var rules = File.ReadAllText("unity/Assets/Scripts/Core/Rules/HudRules.cs");
            var hud = File.ReadAllText("unity/Assets/Scripts/Game/Interaction/GameHudObjects.cs");
            int update = router.IndexOf("private void Update()", StringComparison.Ordinal);
            int night = router.IndexOf("private HudId? NightObjectAt", update, StringComparison.Ordinal);
            if (update < 0 || night < update) return "FAIL  could not locate the active input update";
            string body = router.Substring(update, night - update);
            if (body.Contains("Keyboard.current") || body.Contains("kb."))
                return "FAIL  a live keyboard-only clipboard route remains after touch-first conversion";
            if (!rules.Contains("case HudId.ClipboardClose:") || !rules.Contains("case HudId.ClipboardFace:") ||
                !rules.Contains("case HudId.ClipboardLower:") || !rules.Contains("case HudId.ClipboardFlip:"))
                return "FAIL  clipboard touch controls are missing";
            if (!hud.Contains("case HudId.ClipboardFlip: _game.ToggleClipboardPage();"))
                return "FAIL  the physical clipboard page tab is not routed through the shared action table";
            if (!hud.Contains("_pressed == HudId.ClipboardLower") || !hud.Contains("m.ClipboardLowerProgress"))
                return "FAIL  touch hold no longer animates the clipboard lower action";
            if (rules.Contains("Make(HudId.Clipboard, PlateX") || router.Contains("if (hx >= 208 && hx < 246"))
                return "FAIL  generic or hard-coded open button remains instead of the physical prop target";
            return "PASS  clipboard live interaction is touch-first; existing close/photo/hold actions remain on their HUD targets";
        }

        private static string ClipboardControlsAreAvailableAndSeparated()
        {
            var applicant = new object();
            var desk = new HudModel { ClipboardApplicant = applicant };
            var deskObjects = HudRules.Objects(desk);
            bool opens = false;
            foreach (var o in deskObjects)
                if (o.Id == HudId.Clipboard && o.Clickable && string.IsNullOrEmpty(o.Label)) opens = true;
            if (!opens) return "FAIL  the physical clipboard has no clear, invisible-to-art hit area";

            var page = new HudModel { ClipboardOpen = true, ClipboardApplicant = applicant };
            var objects = HudRules.Objects(page);
            HudObject face = null, close = null, lower = null, flip = null;
            foreach (var o in objects)
            {
                if (o.Id == HudId.ClipboardFace) face = o;
                if (o.Id == HudId.ClipboardClose) close = o;
                if (o.Id == HudId.ClipboardLower) lower = o;
                if (o.Id == HudId.ClipboardFlip) flip = o;
            }
            if (face == null || !face.Clickable || face.W < 36 || face.H < 36 || !face.Flat)
                return "FAIL  the face needs four large photo-region hit areas";
            if (close == null || !close.Clickable || lower == null || !lower.Clickable ||
                lower.W < 120 || lower.H < 24 || lower.Label != "HOLD TO LOWER" || close.X >= lower.X)
                return "FAIL  page close/lower controls are missing, too small, or not ordered exit-first";
            if (flip == null || flip.Id != HudId.ClipboardFlip || flip.Label != "TASK >" ||
                flip.X != HudRules.ClipboardFlipX || flip.Y != HudRules.ClipboardFlipY ||
                flip.W < 40 || flip.H < 20 || flip.X < 276 || flip.Y + flip.H > HudRules.MiddleY0)
                return "FAIL  the physical upper-right page tab is missing, too small, or intrudes on the applicant play band";
            if (objects.Count != 4) return "FAIL  desk decision controls remain active under the held clipboard";
            var taskPage = HudRules.Objects(new HudModel { ClipboardOpen = true, ClipboardPageIndex = 1, ClipboardApplicant = applicant });
            bool faceOnTask = false, returnTab = false;
            foreach (var o in taskPage)
            {
                if (o.Id == HudId.ClipboardFace) faceOnTask = true;
                if (o.Id == HudId.ClipboardFlip && o.Label == "< FILE") returnTab = true;
                if (o.Id == HudId.Approve || o.Id == HudId.Reject || o.Id == HudId.Contain)
                    return "FAIL  desk verdict actions remain active under the task sheet";
            }
            if (faceOnTask || !returnTab || taskPage.Count != 3)
                return "FAIL  second sheet does not own its return tab or suppress portrait inspection";
            return "PASS  held clipboard owns record/task sheets with an upper-right tab, close and hold; desk buttons stay hidden";
        }

        private static string ClipboardPageIsAContainedHeldObjectAndSwings()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var person = new ApplicantViewData
            {
                Id = "test_001", FullName = "MARISOL REYES", IdNumber = "12345670", Age = 34,
                Role = "SOC Tier 1 Analyst", RoleSkillRatingRaw = (int)RoleSkillRating.CriticalGap,
                University = "UNIVERSITY OF SAN CARLOS", GraduationYear = 2015,
                Employer = "NORTHWIND LOGISTICS", EmploymentStartYear = 2018,
                YearsExperience = 8, Referral = "PUBLIC POSTING", SpriteKey = "human_solid_a"
            };
            var page = new HudModel { ClipboardOpen = true, ClipboardApplicant = person };
            var controls = HudRules.Objects(page);
            var raised = new Color32[480 * 270];
            ClipboardPage.Draw(raised, 480, 270, palette, glyphs, person, "", 0f, 0, controls);
            if (raised[5 * 480 + 5].a != 0 || raised[265 * 480 + 470].a != 0 ||
                raised[100 * 480 + 200].a == 0)
                return "FAIL  the page is still an opaque full-screen cream panel instead of a contained clipboard";
            int alphaRaised = AlphaCount(raised);
            int ink = MonitorScreenRaster.InkPixelCount(raised, new Color32(0, 0, 0, 0));
            if (alphaRaised < 30000 || ink < 500)
                return "FAIL  the clipboard object or its printed details are too sparse (alpha=" + alphaRaised + ", ink=" + ink + ")";
            if (Contrast(palette["ink"], palette["paper"]) < 4.5)
                return "FAIL  clipboard print does not reach 4.5:1 contrast on paper";

            var taskControls = HudRules.Objects(new HudModel { ClipboardOpen = true, ClipboardPageIndex = 1, ClipboardApplicant = person });
            var taskPage = new Color32[480 * 270];
            ClipboardPage.Draw(taskPage, 480, 270, palette, glyphs, person, "", 0f, 0, taskControls, 1);
            int taskInk = MonitorScreenRaster.InkPixelCount(taskPage, new Color32(0, 0, 0, 0));
            if (taskInk < 350 || taskPage[100 * 480 + 200].a == 0 || taskControls.Count != 3 ||
                taskControls[0].Id != HudId.ClipboardFlip)
                return "FAIL  the second clipboard sheet does not paint a distinct task and assessor-rating page";
            if (taskPage[100 * 480 + 200].r == raised[100 * 480 + 200].r)
                return "FAIL  the task sheet is not visually distinct from the applicant-record front";

            var mid = new Color32[480 * 270];
            ClipboardPage.Draw(mid, 480, 270, palette, glyphs, person, "BROW: SHORT DARK ARCH.",
                               0.5f, 0, controls);
            var lowered = new Color32[480 * 270];
            ClipboardPage.Draw(lowered, 480, 270, palette, glyphs, person, "BROW: SHORT DARK ARCH.",
                               1f, 0, controls);
            if (AlphaCount(lowered) >= alphaRaised || AlphaCount(mid) >= alphaRaised)
                return "FAIL  the pivoted swing does not carry the board out of frame to reveal the applicant";
            if (mid[50 * 480 + 150].a == raised[50 * 480 + 150].a &&
                mid[50 * 480 + 150].r == raised[50 * 480 + 150].r)
                return "FAIL  the swing has no distinct in-between pose";
            if (ClipboardPage.RegionAt(HudRules.ClipboardPhotoX + 1, HudRules.ClipboardPhotoY + 1) != 0 ||
                ClipboardPage.RegionAt(HudRules.ClipboardPhotoX + 55, HudRules.ClipboardPhotoY + 55) != 3 ||
                ClipboardPage.RegionAt(10, 10) != -1)
                return "FAIL  the four face-area hit quadrants do not map to the printed photo";
            return "PASS  clipboard is a contained physical object with real clip/paper, face-feature notes and an eased wrist-pivot swing";
        }

        private static string ClipboardPageTurnAnimatesAndDisablesPageActionsDuringTurn()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var person = new ApplicantViewData
            {
                Id = "turn_test", FullName = "MARA SANTOS", IdNumber = "73910462", Age = 36,
                Role = "Database Administrator", RoleSkillRatingRaw = (int)RoleSkillRating.CriticalGap,
                University = "VISAYAS TECHNICAL COLLEGE", GraduationYear = 2012,
                Employer = "NORTHWIND LOGISTICS", EmploymentStartYear = 2018,
                YearsExperience = 8, Referral = "PUBLIC POSTING", SpriteKey = "human_solid_a"
            };
            var controls = HudRules.Objects(new HudModel { ClipboardOpen = true, ClipboardApplicant = person });
            var start = new Color32[480 * 270];
            var quarter = new Color32[480 * 270];
            var middle = new Color32[480 * 270];
            var threeQuarter = new Color32[480 * 270];
            var finish = new Color32[480 * 270];
            var targetRest = new Color32[480 * 270];
            var startRest = new Color32[480 * 270];
            ClipboardPage.Draw(start, 480, 270, palette, glyphs, person, "", 0f, 0, controls, 0, 1, 0f);
            ClipboardPage.Draw(startRest, 480, 270, palette, glyphs, person, "", 0f, 0, controls, 0);
            ClipboardPage.Draw(quarter, 480, 270, palette, glyphs, person, "", 0f, 0, controls, 0, 1, 0.25f);
            ClipboardPage.Draw(middle, 480, 270, palette, glyphs, person, "", 0f, 0, controls, 0, 1, 0.50f);
            ClipboardPage.Draw(threeQuarter, 480, 270, palette, glyphs, person, "", 0f, 0, controls, 0, 1, 0.75f);
            ClipboardPage.Draw(finish, 480, 270, palette, glyphs, person, "", 0f, 0, controls, 0, 1, 1f);
            ClipboardPage.Draw(targetRest, 480, 270, palette, glyphs, person, "", 0f, 0, controls, 1);
            if (!PixelsDiffer(quarter, middle) || !PixelsDiffer(middle, threeQuarter) ||
                !PixelsDiffer(quarter, threeQuarter) || !PixelsEqual(start, startRest) ||
                !PixelsEqual(middle, targetRest) || !PixelsEqual(finish, targetRest))
                return "FAIL  clipboard flip does not show the outgoing sheet, edge-on destination, incoming face, and settled target consistently";
            string pageSource = File.ReadAllText("unity/Assets/Scripts/Game/Desk/ClipboardPage.cs");
            if (!pageSource.Contains("Math.Cos(Math.PI * turn)") || pageSource.Contains("revealWidth"))
                return "FAIL  clipboard page turn is still a horizontal reveal instead of a cosine-projected binding flip";

            var during = HudRules.Objects(new HudModel
            {
                ClipboardOpen = true, ClipboardApplicant = person, ClipboardPageTurnProgress = 0.5f
            });
            HudObject tab = null, close = null;
            foreach (var o in during)
            {
                if (o.Id == HudId.ClipboardFlip) tab = o;
                if (o.Id == HudId.ClipboardClose) close = o;
            }
            if (tab == null || tab.State != HudState.Disabled || close == null || !close.Clickable)
                return "FAIL  page turn fails to lock another flip while retaining the clipboard's exit";
            string bootstrap = File.ReadAllText("unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs");
            if (!bootstrap.Contains("const float PageTurnSeconds = 0.42f") ||
                !bootstrap.Contains("_clipboardPageTurnProgress + Time.unscaledDeltaTime / PageTurnSeconds") ||
                !bootstrap.Contains("_clipboardPageTurnProgress < 1f) { DenyCue(); return; }"))
                return "FAIL  the 0.42-second unscaled turn clock or repeat-turn guard is not wired to the live clipboard action";
            return "PASS  cosine binding flip contracts to edge-on, reveals the reverse face at mid-turn, settles on the target, and locks repeat turns";
        }

        private static bool PixelsEqual(Color32[] a, Color32[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b || a[i].a != b[i].a) return false;
            return true;
        }

        private static bool PixelsDiffer(Color32[] a, Color32[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return true;
            for (int i = 0; i < a.Length; i++)
                if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b || a[i].a != b[i].a)
                    return true;
            return false;
        }

        private static int AlphaCount(Color32[] pixels)
        {
            int count = 0;
            for (int i = 0; i < pixels.Length; i++) if (pixels[i].a != 0) count++;
            return count;
        }

        private static double Contrast(Color32 a, Color32 b)
        {
            double x = Luminance(a), y = Luminance(b);
            if (x < y) { double t = x; x = y; y = t; }
            return (x + 0.05) / (y + 0.05);
        }

        private static double Luminance(Color32 c)
        {
            double r = Linear(c.r / 255.0), g = Linear(c.g / 255.0), b = Linear(c.b / 255.0);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        private static double Linear(double v)
        {
            return v <= 0.04045 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }
}
