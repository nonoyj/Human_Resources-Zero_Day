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
            yield return ComparisonIsAuthoredAndHonest();
            yield return ConfirmationIsFreeAndNeverProof();
            yield return ClipboardControlsAreAvailableAndSeparated();
            yield return ClipboardKeyboardActionsAreRoutedAndScoped();
            yield return ClipboardPagePaintsApplicationAndIdCopy();
        }

        private static string ComparisonIsAuthoredAndHonest()
        {
            var clone = new ApplicantRecord { archetypeRaw = (int)Archetype.SyntheticCloned, spriteKey = "synthetic_cloned_a" };
            var normal = new ApplicantRecord { spriteKey = "human_solid_b" };
            if (ClipboardComparisonRules.Compare(clone) != ClipboardComparison.Differs)
                return "FAIL  the authored different-person portrait was reported as matching";
            if (ClipboardComparisonRules.Compare(normal) != ClipboardComparison.Matches)
                return "FAIL  a same-character crop was reported as different";
            if (ClipboardComparisonRules.Compare(null) != ClipboardComparison.Unchecked)
                return "FAIL  a missing applicant produced an invented comparison";
            if (!ClipboardComparisonRules.Feedback(ClipboardComparison.Differs).Contains("DIFFERENT PERSON") ||
                !ClipboardComparisonRules.Feedback(ClipboardComparison.Matches).Contains("MATCHES"))
                return "FAIL  feedback did not answer the player's comparison directly";
            return "PASS  comparison feedback follows the shipped authored portrait pairing";
        }

        private static string ConfirmationIsFreeAndNeverProof()
        {
            if (ClipboardComparisonRules.CostsTime || ClipboardComparisonRules.IsProof)
                return "FAIL  the face confirmation acquired a cost or evidentiary weight";
            return "PASS  the face confirmation is free and cannot count as proof";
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
            if (!owner.Contains("kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame") ||
                !owner.Contains("game.ConfirmClipboardFace()"))
                return "FAIL  Space/Enter does not confirm the face comparison";
            if (!router.Contains("if (kb.vKey.wasPressedThisFrame) game.ToggleClipboard();"))
                return "FAIL  V does not open the clipboard from the desk";
            if (!rules.Contains("case HudId.Clipboard:") || !rules.Contains("case HudId.ClipboardClose:") ||
                !rules.Contains("case HudId.ClipboardFace:"))
                return "FAIL  clipboard controls are missing keyboard-action eligibility in HudRules";
            return "PASS  V opens; Escape/X/V close; Space/Enter confirms, with clipboard keys scoped to its page";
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
            if (pixels.Length != 480 * 270) return "FAIL  clipboard surface changed its canvas bounds";
            return "PASS  the clipboard painter renders its application/ID surface within the 480x270 canvas";
        }

        private static string ClipboardControlsAreAvailableAndSeparated()
        {
            var applicant = new object();
            var desk = new HudModel { ClipboardApplicant = applicant };
            var deskObjects = HudRules.Objects(desk);
            bool opens = false;
            foreach (var o in deskObjects)
                if (o.Id == HudId.Clipboard && o.Clickable) opens = true;
            if (!opens) return "FAIL  the desk has no live ID clipboard control";

            var page = new HudModel { ClipboardOpen = true, ClipboardApplicant = applicant };
            var objects = HudRules.Objects(page);
            HudObject face = null, close = null;
            foreach (var o in objects)
            {
                if (o.Id == HudId.ClipboardFace) face = o;
                if (o.Id == HudId.ClipboardClose) close = o;
            }
            if (face == null || !face.Clickable || face.W < 24 || face.H < 24 || !face.Flat)
                return "FAIL  the face needs one broad, invisible-to-the-art hit target";
            if (close == null || !close.Clickable || face.X + face.W > close.X)
                return "FAIL  close and face controls are missing or overlap";
            if (objects.Count != 2) return "FAIL  the clipboard page left unrelated desk actions live";
            return "PASS  clipboard opens, offers a broad face target, and keeps only face/close controls live";
        }
    }
}
