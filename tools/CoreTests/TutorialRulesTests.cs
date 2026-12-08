// HR//0D -- first-run guided practice rules and integration gates.
using System;
using System.Collections.Generic;
using System.IO;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Tests
{
    internal static class TutorialRulesTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return RulesRequireSafePracticeAnswers();
            yield return PainterDrawsThePracticeDockAndControls();
            yield return FirstRunReplayAndModalHooksAreWired();
        }

        private static string RulesRequireSafePracticeAnswers()
        {
            True(TutorialRules.StepCount == 6, "guided practice step count changed");
            True(!TutorialRules.CanAdvance(1, TutorialRules.Continue), "choice step advanced without an answer");
            True(!TutorialRules.CanAdvance(1, TutorialRules.ChoiceSecond), "wrong inspect answer advanced");
            True(TutorialRules.CanAdvance(1, TutorialRules.ChoiceFirst), "correct inspect answer was blocked");
            True(!TutorialRules.CanAdvance(3, TutorialRules.ChoiceSecond), "host-mismatch allow answer advanced");
            True(TutorialRules.CanAdvance(3, TutorialRules.ChoiceFirst), "host mismatch report was blocked");
            True(TutorialRules.CanAdvance(4, TutorialRules.ChoiceFirst), "matching official reference was blocked");
            True(TutorialRules.IsActionValid(2, TutorialRules.Skip), "skip is unavailable during practice");
            True(TutorialRules.ClampStep(-10) == 0 && TutorialRules.ClampStep(999) == TutorialRules.StepCount - 1,
                 "step bounds are not safe");
            for (int step = 0; step < TutorialRules.StepCount; step++)
                foreach (string line in TutorialRules.Lines(step))
                {
                    True(!line.Contains("http://") && !line.Contains("https://"), "practice copy contains a live URL");
                    True(line == line.ToUpperInvariant(), "practice copy is not in the monitor's authored case");
                }
            return "PASS  tutorial rules gate answers, bounded navigation, local-only practice and skip";
        }

        private static string PainterDrawsThePracticeDockAndControls()
        {
            var buffer = new Color32[480 * 270];
            var palette = new Dictionary<string, Color32>();
            int pixels = TutorialView.DrawFrame(buffer, 480, 270, 3, TutorialRules.Continue, palette, new TestGlyphs());
            True(pixels > 0, "tutorial painter returned an empty frame");
            True(buffer[TutorialView.ChoiceY * 480 + TutorialView.ChoiceLeftX].a != 0,
                 "tutorial choice plate did not paint into the page");
            True(TutorialView.DrawFrame(buffer, 479, 270, 0, -1, palette, new TestGlyphs()) == 0,
                 "tutorial painter accepted a canvas narrower than its authored layout");
            return "PASS  tutorial practice painter draws a compact frame, answer controls and rejects undersized canvas";
        }

        private static string FirstRunReplayAndModalHooksAreWired()
        {
            string rules = File.ReadAllText(Path.Combine(RepoRoot(), "unity/Assets/Scripts/Core/Rules/MenuRules.cs"));
            string layout = File.ReadAllText(Path.Combine(RepoRoot(), "unity/Assets/Scripts/Core/Rules/MenuLayout.cs"));
            string bootstrap = File.ReadAllText(Path.Combine(RepoRoot(), "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs"));
            string router = File.ReadAllText(Path.Combine(RepoRoot(), "unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs"));
            True(rules.Contains("MenuAction.ReplayTutorial, \"PRACTICE AGAIN\""), "settings has no replay action");
            True(layout.Contains("Row(MenuAction.ReplayTutorial, \"PRACTICE AGAIN\""), "settings replay row is not painted");
            var settings = MenuRules.Settings(false);
            int settingsStep = MenuLayout.RowStep(settings.Count);
            int finalRowBottom = MenuLayout.PillTop + (settings.Count - 1) * settingsStep + MenuLayout.PillH;
            True(settings.Count == 6 && settings[4].Action == MenuAction.ReplayTutorial && settings[5].Action == MenuAction.Back,
                 "settings does not expose replay and a visible way back");
            True(finalRowBottom <= MenuLayout.GlassY + MenuLayout.GlassH &&
                 MenuLayout.SettingsFooterTop + MenuLayout.GlyphH < MenuLayout.PillTop,
                 "settings' six full-height controls or footer overlap the CRT glass");
            True(MenuLayout.RowAt(MenuLayout.PillX + 4, MenuLayout.PillTop + 5 * settingsStep + 5, settings.Count) == 5,
                 "the compact sixth settings row does not hit BACK");
            True(bootstrap.Contains("Save.profile.tutorialDone") && bootstrap.Contains("TryStartTutorial(false)"),
                 "first-run tutorial trigger/profile completion is not wired");
            True(bootstrap.Contains("case MenuAction.ReplayTutorial:") && bootstrap.Contains("TryStartTutorial(true)"),
                 "settings replay does not open practice");
            True(bootstrap.Contains("ShowingTutorial) return;"), "live desk clock is not frozen during practice");
            True(router.Contains("if (game.ShowingTutorial)") && router.Contains("game.Tutorial.Pointer"),
                 "practice screen does not own pointer input");
            return "PASS  first-run tutorial, profile completion, settings replay and modal input/freeze are integrated";
        }

        private sealed class TestGlyphs : IGlyphSource
        {
            public int CellW { get { return 5; } }
            public int CellH { get { return 7; } }
            public int Pitch { get { return 7; } }
            public bool InkAt(char ch, int gx, int gy) { return gx == 0 || gy == 0; }
            public Color32 Colour(string key) { return new Color32(255, 255, 255, 255); }
        }

        private static string RepoRoot()
        {
            string p = Directory.GetCurrentDirectory();
            while (!string.IsNullOrEmpty(p) && !File.Exists(Path.Combine(p, "docs/02-tech-stack.md")))
                p = Directory.GetParent(p) == null ? string.Empty : Directory.GetParent(p).FullName;
            if (string.IsNullOrEmpty(p)) throw new DirectoryNotFoundException("repository root not found");
            return p;
        }

        private static void True(bool condition, string message)
        { if (!condition) throw new Exception(message); }
    }
}
