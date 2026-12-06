// HR//0D -- feeds the shift clock into RoomLighting once per frame.
// Assembly: HRZeroDay.Game
//
// Kept separate from RoomLighting so the lighting can be built and tested without a shift, and so a
// missing ShiftController degrades to a static "day" room instead of throwing during scene build.
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game
{
    public class DeskLightDriver : MonoBehaviour
    {
        public RoomLighting lighting;
        public ShiftController shift;
        /// <summary>Seconds left on the CURRENT applicant; MonitorScreenView owns that timer.</summary>
        public MonitorScreenView screen;
        /// <summary>The surface baker that actually holds the lit pixels (v130.5). The lamp's switch has to
        /// reach the thing that owns the room's lit surfaces, or it only changes the light's formula.</summary>
        public ScreenLight surfaces;
        /// <summary>Seconds left in the current applicant's visual clock slice. DeskSession owns and updates
        /// it; tint, M0 stage art, exposure and wall clock all derive from the resulting same progress.</summary>
        public double currentApplicantRemaining = ShiftClock.SecondsPerApplicant;
        /// <summary>The wall clock's hands (v130). Fed the SAME progress the room light gets.</summary>
        public RoomClockView clock;
        /// <summary>The lamp's level (v130): 0 when it is off, 1 when it is on, ramped over a second.</summary>
        public LampView lamp;
        public bool lampOn = true;

        /// <summary>
        /// Shift progress 0..1. The day is a fixed number of applicants (ShiftController.Today), and each
        /// applicant is worth ShiftClock.SecondsPerApplicant, so progress is applicants finished plus the
        /// fraction of the current one. The HUD clock and the room light read the same two numbers.
        /// </summary>
        public static double ProgressOf(ShiftController controller, double currentApplicantRemaining)
        {
            if (controller == null) return 0.0;
            var today = controller.Today;
            int count = today == null ? 0 : today.Count;
            if (count <= 0) return 0.0;
            double per = ShiftClock.SecondsPerApplicant;
            double remaining = Mathf.Clamp((float)currentApplicantRemaining, 0f, (float)per);
            double elapsed = controller.CurrentIndex * per + (per - remaining);
            double total = count * per;
            // Daylight.Progress accepts REMAINING seconds, not elapsed seconds. Passing `elapsed` directly
            // inverted the whole shift: elapsed=0 at applicant 1 became progress=1, so the room opened at night.
            // Ease the corrected progress so applicant 5/15 stays in the early-morning portion of the
            // 08:40-to-midnight wall clock; the later part still accelerates through dusk and night.
            double linear = Daylight.Progress(total - elapsed, total);
            return Daylight.EaseShiftProgress(linear);
        }

        void Update()
        {
            double progress = ProgressOf(shift, currentApplicantRemaining);
            if (lighting != null) lighting.Apply(progress);
            // The same clock now controls the CPU-baked window/floor contribution as well as tint and stages.
            // ScreenLight quantizes its exposed roomLevel and repaints only when a visible ramp step changes.
            if (surfaces != null) surfaces.roomLevel = Daylight.RoomExposure(progress);
            // ONE progress, four readers: room tint/stage, baked room exposure, lamp level, and wall-clock hands.
            if (clock != null) clock.progress = (float)progress;
            if (lamp != null)
            {
                lamp.SetOn(lampOn);
                // THE FIXTURE AND THE ROOM MUST AGREE (v130.5, BUG-040). The lamp's level is ramped over a
                // second, so the room crossfades with it instead of snapping: the wood under the shade gains
                // its step as the shade brightens, and loses it as the shade goes dull. This one line is what
                // was missing between the switch and the light.
                if (surfaces != null) surfaces.lampOn = lampOn;
            }
        }
    }
}
