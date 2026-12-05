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
            yield return ObservationIsLocalizedAndNonVerdict();
            yield return ConfirmationIsFreeAndNeverProof();
            yield return ClipboardControlsAreAvailableAndSeparated();
            yield return ClipboardKeyboardActionsAreRoutedAndScoped();
            yield return ClipboardPagePaintsApplicationAndIdCopy();
        }

        private static string ObservationIsLocalizedAndNonVerdict()
        {
            string authored = ClipboardObservationRules.Observation("synthetic_cloned_a", 0);
            string ordinary = ClipboardObservationRules.Observation("human_solid_b", 0);
            if (string.IsNullOrEmpty(authored) || !authored.Contains("HAIRLINE") ||
                !ordinary.Contains("HAIRLINE"))
                return "FAIL  photo inspection did not return a localized art observation";
            var observations = new[]
            {
                ClipboardObservationRules.Observation("human_solid_b", 1),
                ClipboardObservationRules.Observation("human_solid_b", 2),
                ClipboardObservationRules.Observation("human_solid_b", 3)
            };
            if (!observations[0].Contains("TEMPLE") || !observations[1].Contains("CHEEK") ||
                !observations[2].Contains("JAW"))
                return "FAIL  photo quadrants do not produce region-local observations";
            string[] all = new[] { authored, ordinary, observations[0], observations[1], observations[2] };
            foreach (string text in all)
                if (text.Contains("MATCH") || text.Contains("DIFFERENT") || text.Contains("DEFECT") ||
                    text.Contains("PERSON") || text.Contains(" AI ") || text.StartsWith("AI "))
                    return "FAIL  photo observation states an identity/defect/AI verdict";
            return "PASS  photo inspection gives authored local observations without a comparison verdict";
        }

        private static string ConfirmationIsFreeAndNeverProof()
        {
            if (ClipboardObservationRules.CostsTime || ClipboardObservationRules.IsProof ||
                ClipboardObservationRules.ChangesDecision)
                return "FAIL  photo inspection acquired a cost, evidentiary weight, or decision effect";
            return "PASS  photo inspection is free and has no proof or decision effect";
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
            if (rules.Contains("Make(HudId.Clipboard, PlateX"))
                return "FAIL  a generic on-screen clipboard open button remains";
            if (!router.Contains("if (hx >= 208 && hx < 246 && hy >= 168 && hy < 214)"))
                return "FAIL  the physical desk prop no longer opens the clipboard";
            if (!rules.Contains("case HudId.ClipboardClose:") || !rules.Contains("case HudId.ClipboardFace:") ||
                !rules.Contains("case HudId.ClipboardLower:"))
                return "FAIL  clipboard page controls are missing";
            return "PASS  desk prop opens; V remains secondary; Space holds lower; Enter inspects; Escape/X/V close";
        }

        private static string ClipboardPagePaintsApplicationAndIdCopy()
        {
            var palette = new Dictionary<string, Color32>
            {
                { "paper", new Color32(200, 180, 120, 255) }, { "panel", new Color32(30, 36, 46, 255) },
                { "ink", new Color32(10, 10, 10, 255) }, { "line", new Color32(90, 90, 90, 255) },
                { "text", new Color32(20, 20, 20, 255) }, { "textdim", new Color32(70, 70, 70, 255) },
                { "warn", new Color32(140, 90, 30, 255) }
            };
            var person = new ApplicantViewData
            {
                Id = "test_001", FullName = "MARISOL REYES", IdNumber = "12345670", Age = 34,
                Role = "SOC ANALYST", University = "UNIVERSITY OF SAN CARLOS", GraduationYear = 2015,
                Employer = "NORTHWIND LOGISTICS", EmploymentStartYear = 2018,
                YearsExperience = 8, Referral = "PUBLIC POSTING", SpriteKey = "human_solid_a"
            };
            var pixels = new Color32[480 * 270];
            int painted = ClipboardPage.Draw(pixels, 480, 270, palette, HelpPageTests.RealAtlas(), person, "");
            if (painted <= 0) return "FAIL  the clipboard page produced no ink";
            int changed = MonitorScreenRaster.InkPixelCount(pixels, new Color32(30, 36, 46, 255));
            if (changed < 500) return "FAIL  application/ID page painted too little content: " + changed;
            if (Contrast(palette["ink"], palette["paper"]) < 4.5)
                return "FAIL  clipboard text does not reach 4.5:1 contrast on paper";
            int darkInk = 0;
            foreach (var px in pixels) if (px.r == palette["ink"].r && px.g == palette["ink"].g && px.b == palette["ink"].b) darkInk++;
            if (darkInk < 100) return "FAIL  the page did not use the high-contrast ink for its text";
            if (pixels.Length != 480 * 270) return "FAIL  clipboard surface changed its canvas bounds";
            var raised = new Color32[480 * 270];
            ClipboardPage.Draw(raised, 480, 270, palette, HelpPageTests.RealAtlas(), person, "", false);
            var lowered = new Color32[480 * 270];
            ClipboardPage.Draw(lowered, 480, 270, palette, HelpPageTests.RealAtlas(), person, "", 1f, 0);
            if (lowered[5 * 480 + 5].a != 0 || raised[5 * 480 + 5].a == 0)
                return "FAIL  lowering does not create a transparent reveal strip above the clipboard";
            var mid = new Color32[480 * 270];
            ClipboardPage.Draw(mid, 480, 270, palette, HelpPageTests.RealAtlas(), person, "", 0.5f, 0);
            if (mid[50 * 480 + 5].a != 0 || raised[50 * 480 + 5].a == 0)
                return "FAIL  the clipboard lower motion has no intermediate eased state";
            if (ClipboardPage.RegionAt(25, 61) != 0 || ClipboardPage.RegionAt(119, 155) != 3 ||
                ClipboardPage.RegionAt(10, 10) != -1)
                return "FAIL  photo regions do not map to their four localized tap areas";
            return "PASS  clipboard painter is readable, has four selectable photo regions, and lowers to reveal the scene";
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

        private static string ClipboardControlsAreAvailableAndSeparated()
        {
            var applicant = new object();
            var desk = new HudModel { ClipboardApplicant = applicant };
            var deskObjects = HudRules.Objects(desk);
            bool opens = false;
            foreach (var o in deskObjects)
                if (o.Id == HudId.Clipboard && o.Clickable) opens = true;
            if (opens) return "FAIL  the generic desk ID button remains instead of the physical prop";

            var page = new HudModel { ClipboardOpen = true, ClipboardApplicant = applicant };
            var objects = HudRules.Objects(page);
            HudObject face = null, close = null, lower = null;
            foreach (var o in objects)
            {
                if (o.Id == HudId.ClipboardFace) face = o;
                if (o.Id == HudId.ClipboardClose) close = o;
                if (o.Id == HudId.ClipboardLower) lower = o;
            }
            if (face == null || !face.Clickable || face.W < 24 || face.H < 24 || !face.Flat)
                return "FAIL  the face needs one broad, invisible-to-the-art hit target";
            if (close == null || !close.Clickable || face.X + face.W > close.X)
                return "FAIL  close and face controls are missing or overlap";
            if (lower == null || !lower.Clickable || lower.W < 160 || lower.H < 24 || lower.Label != "LOWER")
                return "FAIL  the page lacks a prominent hold-to-lower control";
            if (objects.Count != 3) return "FAIL  the clipboard page left unrelated desk actions live";
            return "PASS  clipboard page provides a broad photo target, close, and large hold-to-lower control";
        }
    }
}
