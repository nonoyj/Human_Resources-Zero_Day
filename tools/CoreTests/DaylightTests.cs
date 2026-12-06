// HR//0D -- the room's time of day, tested as a rule (user request 2026-11-26: "start at day, then as the
// time moves until night time where the shift ends"). The light is a function of the shift clock, so it
// can be wrong in exactly two ways: it can go the wrong direction, or it can leave the palette.
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;

namespace HRZeroDay.Tests
{
    internal static class DaylightTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return CheckStartsAtDay();
            yield return CheckFirstFiveApplicantsStayInMorning();
            yield return CheckLiveApplicantClockFeedsDaylight();
            yield return CheckGetsDarkerMonotonically();
            yield return CheckStaysInPaletteSafeRange();
            yield return CheckClampedOutsideTheShift();
            yield return CheckClockLabelMatchesProgress();
            yield return CheckStageOrder();
            yield return CheckExposureTracksTheClock();
            yield return CheckStageAssetsAreM0Only();
            yield return CheckMenuIdleRerollThresholds();
        }

        private static string CheckMenuIdleRerollThresholds()
        {
            const long now = 700000000000000000L;
            long tenMinutes = MenuAppearanceRules.RerollAfterTicks;
            if (!MenuAppearanceRules.ShouldReroll(now, now - tenMinutes, 0))
                return "FAIL  menu-close inactivity did not reroll at exactly ten minutes";
            if (!MenuAppearanceRules.ShouldReroll(now, 0, now - tenMinutes))
                return "FAIL  app inactivity did not reroll at exactly ten minutes";
            if (MenuAppearanceRules.ShouldReroll(now, now - tenMinutes + 1, now - tenMinutes + 1))
                return "FAIL  menu rerolled before ten full minutes had elapsed";
            if (MenuAppearanceRules.ShouldReroll(now, now + 1, 0))
                return "FAIL  a future timestamp was treated as elapsed inactivity";
            if (MenuAppearanceRules.AppWasInactiveLongEnough(now, now - tenMinutes + 1))
                return "FAIL  app-resume rule rerolled before the ten-minute threshold";
            return "PASS  menu appearance rerolls at ten minutes, not before, for app-away or outside-menu time";
        }

        private static string CheckStartsAtDay()
        {
            var a = Daylight.At(0.0);
            if (a.R < 0.99f || a.WindowGlow < 0.8f)
                return "FAIL  the shift does not start at day (r=" + a.R + " glow=" + a.WindowGlow + ")";
            return "PASS  the shift starts at day: window glow " + a.WindowGlow;
        }

        private static string CheckFirstFiveApplicantsStayInMorning()
        {
            var shift = new ShiftController(150);
            if (shift.Today == null || shift.Today.Count != 15)
                return "FAIL  applicant day is not the expected 15-person shift";

            double start = DeskLightDriver.ProgressOf(shift, ShiftClock.SecondsPerApplicant);
            if (RoomStage.SpriteIndex(start) != 0)
                return "FAIL  live desk-light progress does not open applicant 1/15 on morning (index=" +
                       shift.CurrentIndex + " progress=" + start + " stage=" + RoomStage.SpriteIndex(start) + ")";

            for (int applicant = 2; applicant <= 5; applicant++)
            {
                shift.Submit(new DecisionInput
                {
                    Applicant = shift.Current,
                    Decision = Decision.Reject,
                    Reason = EvidenceCategory.Insufficient,
                    TellsInspected = new System.Collections.Generic.List<string>()
                });
                double progress = DeskLightDriver.ProgressOf(shift, ShiftClock.SecondsPerApplicant);
                if (RoomStage.SpriteIndex(progress) != 0 ||
                    RoomStage.Label(RoomStage.SpriteIndex(progress)) != "MORNING")
                    return "FAIL  live desk-light progress left morning by applicant " + applicant + "/15";
                if (applicant == 5)
                {
                    string label = Daylight.ClockLabel(progress);
                    string wallClock = RoomClock.TwentyFour(RoomClock.MinuteOfDay((float)progress));
                    if (progress <= 0.0 || progress >= 0.10 || label.CompareTo("10:00") >= 0 || wallClock != label)
                        return "FAIL  applicant 5/15 is not still early morning on the shared room clock";
                }
            }

            for (int applicant = 6; applicant <= 10; applicant++)
            {
                shift.Submit(new DecisionInput
                {
                    Applicant = shift.Current,
                    Decision = Decision.Reject,
                    Reason = EvidenceCategory.Insufficient,
                    TellsInspected = new System.Collections.Generic.List<string>()
                });
            }
            double later = DeskLightDriver.ProgressOf(shift, ShiftClock.SecondsPerApplicant);
            if (RoomStage.SpriteIndex(later) != 1 || RoomStage.Label(RoomStage.SpriteIndex(later)) != "DUSK")
                return "FAIL  later live applicant progress did not advance into dusk";
            return "PASS  applicant 1 starts morning, 5/15 stays before 10:00, and later applicants advance to dusk";
        }

        private static string CheckLiveApplicantClockFeedsDaylight()
        {
            var session = new HRZeroDay.Game.Interaction.DeskSession(151);
            if (session.ApplicantSecondsRemaining != ShiftClock.SecondsPerApplicant)
                return "FAIL  a new applicant did not start with a full visual clock slice";
            double atStart = DeskLightDriver.ProgressOf(session.Shift, session.ApplicantSecondsRemaining);
            session.Tick(90f, ClockState.Running);
            if (session.ApplicantSecondsRemaining != 90.0)
                return "FAIL  active desk time did not advance the live applicant clock";
            double midApplicant = DeskLightDriver.ProgressOf(session.Shift, session.ApplicantSecondsRemaining);
            if (!(midApplicant > atStart && RoomStage.SpriteIndex(midApplicant) == 0))
                return "FAIL  fractional applicant time did not progress inside morning";
            session.Tick(20f, ClockState.Paused);
            if (session.ApplicantSecondsRemaining != 90.0)
                return "FAIL  paused desk state advanced the daypart clock";
            session.Tick(20f, ClockState.Reading);
            if (session.ApplicantSecondsRemaining != 85.0)
                return "FAIL  reading did not slow the daypart clock to the authored quarter speed";

            var bootstrap = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs");
            if (!bootstrap.Contains("Session.Tick(Time.unscaledDeltaTime, clockState)") ||
                !bootstrap.Contains("lightDriver.currentApplicantRemaining = Session.ApplicantSecondsRemaining"))
                return "FAIL  live applicant clock is not wired from the desk session into DeskLightDriver";

            session.Shift.Submit(new DecisionInput
            {
                Applicant = session.Shift.Current,
                Decision = Decision.Reject,
                Reason = EvidenceCategory.Insufficient,
                TellsInspected = new System.Collections.Generic.List<string>()
            });
            session.BeginCurrent();
            if (session.ApplicantSecondsRemaining != ShiftClock.SecondsPerApplicant)
                return "FAIL  the live visual clock did not reset when the next applicant began";

            return "PASS  active/reading/paused clock reaches DeskLightDriver, then resets on the next applicant";
        }

        private static string CheckGetsDarkerMonotonically()
        {
            float prevGlow = 2f, prevLum = 9f;
            for (int i = 0; i <= 20; i++)
            {
                var s = Daylight.At(i / 20.0);
                float lum = s.R + s.G + s.B;
                if (s.WindowGlow > prevGlow + 0.0001f) return "FAIL  window brightens at progress " + (i / 20.0);
                if (lum > prevLum + 0.0001f) return "FAIL  room brightens at progress " + (i / 20.0);
                prevGlow = s.WindowGlow; prevLum = lum;
            }
            return "PASS  day -> night only ever gets darker, at every step of the shift";
        }

        private static string CheckStaysInPaletteSafeRange()
        {
            for (int i = 0; i <= 40; i++)
            {
                var s = Daylight.At(i / 40.0);
                if (s.R < 0.55f || s.R > 1.05f || s.G < 0.55f || s.G > 1.05f || s.B < 0.55f || s.B > 1.05f)
                    return "FAIL  tint leaves the palette-safe range at progress " + (i / 40.0) +
                           " (" + s.R + "," + s.G + "," + s.B + ")";
            }
            return "PASS  the tint stays inside 0.55..1.05 on every channel -- dark, never mangled";
        }

        private static string CheckClampedOutsideTheShift()
        {
            if (Daylight.At(-0.5).R != Daylight.Day.R) return "FAIL  a negative progress does not clamp to day";
            if (Daylight.At(1.5).R != Daylight.Night.R) return "FAIL  an overrun shift does not clamp to night";
            return "PASS  progress is clamped: overrun stays at night, never beyond it";
        }

        private static string CheckClockLabelMatchesProgress()
        {
            var start = Daylight.ClockLabel(0);
            var end = Daylight.ClockLabel(1);
            if (start != "08:40") return "FAIL  shift starts at " + start + ", expected 08:40";
            if (end != "00:00") return "FAIL  shift ends at " + end + ", expected 00:00";
            if (Daylight.ClockLabel(0.5).CompareTo(start) <= 0)
                return "FAIL  the clock does not advance with progress";
            return "PASS  clock runs 08:40 -> 00:00 and advances with progress";
        }

        private static string CheckStageOrder()
        {
            if (RoomStage.SpriteIndex(0) != 0) return "FAIL  the shift does not open on the day room";
            if (RoomStage.SpriteIndex(1) != 2) return "FAIL  the shift does not close on the night room";
            if (RoomStage.SpriteIndex(0.5) != 1) return "FAIL  the middle of the shift is not dusk";
            return "PASS  rooms go M0 day -> M0 dusk -> M0 night in that order";
        }

        private static string CheckExposureTracksTheClock()
        {
            if (Daylight.RoomExposure(0) != Daylight.Day.WindowGlow ||
                Daylight.RoomExposure(0.5) != Daylight.Dusk.WindowGlow ||
                Daylight.RoomExposure(1) != Daylight.Night.WindowGlow)
                return "FAIL  the room exposure curve is disconnected from the authored day/dusk/night stops";
            float prior = 2f;
            for (int i = 0; i <= 40; i++)
            {
                float now = Daylight.RoomExposure(i / 40.0);
                if (now > prior + 0.0001f) return "FAIL  the baked room exposure brightens at " + i / 40.0;
                prior = now;
            }
            var driver = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Desk/DeskLightDriver.cs");
            var baker = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Desk/ScreenLight.cs");
            if (!driver.Contains("surfaces.roomLevel = Daylight.RoomExposure(progress)") ||
                !baker.Contains("public float roomLevel") || !baker.Contains("Repaint();"))
                return "FAIL  the shift driver is not sending exposure to the repainting ScreenLight surface baker";
            return "PASS  the authored 0.85 -> 0.45 -> 0.15 exposure curve reaches ScreenLight and is monotone";
        }

        private static string CheckStageAssetsAreM0Only()
        {
            var expected = new[] { "office_M0_day", "office_M0_dusk", "office_M0_night" };
            for (int i = 0; i < expected.Length; i++)
            {
                if (RoomStage.SpriteFileName(i) != expected[i])
                    return "FAIL  room stage " + i + " maps to " + RoomStage.SpriteFileName(i) + " instead of " + expected[i];
                if (!System.IO.File.Exists("art/kit/backgrounds/" + expected[i] + ".png"))
                    return "FAIL  the authored time-stage art is missing: " + expected[i];
            }
            var builder = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Desk/DeskSceneBuilder.cs");
            if (!builder.Contains("RoomStage.SpriteFileName(i)"))
                return "FAIL  the desk scene builder does not load the M0 shift-stage assets";
            return "PASS  time stages resolve to dedicated office_M0 day/dusk/night art, not L0/L1/L2 breach art";
        }
    }
}
