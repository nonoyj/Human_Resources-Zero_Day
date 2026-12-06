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
            int page = router.IndexOf("if (game.ClipboardOpen)", StringComparison.Ordinal);
            int inbox = router.IndexOf("if (game.InboxOpen && !game.HelpVisible)", StringComparison.Ordinal);
            if (page < 0 || inbox < page)
                return "FAIL  clipboard keyboard owner must run before the inbox and ordinary desk actions";
            int branchEnd = router.IndexOf("// ---- THE INBOX", page, StringComparison.Ordinal);
            string owner = branchEnd > page ? router.Substring(page, branchEnd - page) : string.Empty;
            if (!owner.Contains("kb.escapeKey.wasPressedThisFrame") || !owner.Contains("kb.xKey.wasPressedThisFrame") ||
                !owner.Contains("kb.vKey.wasPressedThisFrame") || !owner.Contains("game.CloseClipboard()"))
                return "FAIL  Escape, X, or V does not close the clipboard";
            if (!owner.Contains("kb.spaceKey.isPressed") || !owner.Contains("SetClipboardKeyboardLowered") ||
                !owner.Contains("kb.enterKey.wasPressedThisFrame") || !owner.Contains("game.InspectSelectedClipboardRegion()") ||
                !owner.Contains("game.SelectClipboardRegion(-1)") || !owner.Contains("game.SelectClipboardRegion(1)"))
                return "FAIL  Space hold, arrow selection, or Enter inspection is not routed";
            if (!router.Contains("if (kb.vKey.wasPressedThisFrame) game.ToggleClipboard();"))
                return "FAIL  V does not open the clipboard from the desk";
            if (rules.Contains("Make(HudId.Clipboard, PlateX") || router.Contains("if (hx >= 208 && hx < 246"))
                return "FAIL  generic or hard-coded open button remains instead of the physical prop target";
            if (!rules.Contains("case HudId.ClipboardClose:") || !rules.Contains("case HudId.ClipboardFace:") ||
                !rules.Contains("case HudId.ClipboardLower:"))
                return "FAIL  clipboard page controls are missing";
            return "PASS  V is secondary; Space holds the swing; Enter/arrow inspect; Escape/X/V close";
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
            HudObject face = null, close = null, lower = null;
            foreach (var o in objects)
            {
                if (o.Id == HudId.ClipboardFace) face = o;
                if (o.Id == HudId.ClipboardClose) close = o;
                if (o.Id == HudId.ClipboardLower) lower = o;
            }
            if (face == null || !face.Clickable || face.W < 36 || face.H < 36 || !face.Flat)
                return "FAIL  the face needs four large photo-region hit areas";
            if (close == null || !close.Clickable || lower == null || !lower.Clickable ||
                lower.W < 120 || lower.H < 24 || lower.Label != "LOWER" || close.X >= lower.X)
                return "FAIL  page close/lower controls are missing, too small, or not ordered exit-first";
            if (objects.Count != 3) return "FAIL  desk decision controls remain active under the held clipboard";
            return "PASS  held clipboard has only photo, hold-lower and close actions; no desk buttons underneath";
        }

        private static string ClipboardPageIsAContainedHeldObjectAndSwings()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var person = new ApplicantViewData
            {
                Id = "test_001", FullName = "MARISOL REYES", IdNumber = "12345670", Age = 34,
                Role = "SOC ANALYST", University = "UNIVERSITY OF SAN CARLOS", GraduationYear = 2015,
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
