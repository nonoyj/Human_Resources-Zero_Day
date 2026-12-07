// HR//0D -- ONE PRESS, ONE THING, AND HOVER IS NOT A PRESS (v130.25, BUG-105)
//
// THE PLAYER'S REPORT, verbatim: "Btw make a full run on the UI to make it more visible and clean later,
// okay?" and "For the alert tab btw can you put a hover animation if its being long pressed or hovered".
//
// Asking for a HOVER animation and a LONG PRESS is the same finding from the other side: the pads looked
// static, so the player pressed one to see it react -- and the press did the thing. Every target in this
// game must therefore answer THREE gestures differently:
//
//   hover      -- the pointer is over it and no button is down. Nothing happens to the game. The plate lights.
//   long press -- the pointer has been held down on it for `LongPressSeconds`. Still nothing happens to the
//                 game: the plate ARMS, which is the loudest state a plate has, and the player learns that
//                 holding is not the door. The commit only happens on release.
//   press      -- down AND up on the same object, inside `TapSeconds`. That is the only thing that acts.
//
// WHY THIS LIVES IN Core. Press-vs-hold is arithmetic and a resource (seconds), so it can be tested headlessly
// against a fake clock -- and the two places that read the pointer (the object layer and the router's night
// path) ask THESE functions rather than keeping a second copy of the threshold, which is how BUG-050 got in.
namespace HRZeroDay.Core.Rules
{
    public static class PointerRules
    {
        /// <summary>How long a hold has to last before the plate answers "I can see you" instead of "pressed".</summary>
        public const float LongPressSeconds = 0.45f;

        /// <summary>
        /// How long a press may last and still be a press. A release after this is not a click: it is the end of
        /// a hold, and the object's job is to look like it was held, not to fire.
        ///
        /// ---- 0.30 LEFT A DEAD ZONE, AND THAT IS WHY THE TWO PLATES IN THE CORNER NEVER ANSWERED
        /// ---- (v130.47, BUG-173).
        ///
        /// The player reported the LETTER and HELP plates dead FIVE TIMES running, across five rounds, while
        /// APPROVE, REJECT and CONTAIN on the same screen worked. Every one of those rounds went looking for
        /// the fault in the GEOMETRY: the plate's rect, the canvas conversion, the letterbox, the pivot. A
        /// probe this round measured all three at his own window shape and found them correct to the pixel --
        /// the LETTER rect is drawn exactly where the rules put it (canvas y 26 -> screen y 83, measured 83),
        /// and the router's own conversion round-trips it to itself.
        ///
        /// The bug was not where the plate was. It was that a press released between THIS number (0.30) and
        /// <see cref="LongPressSeconds"/> (0.45) was neither one thing nor the other:
        ///
        ///     released < 0.30 s   a tap    -> commits
        ///     held     >= 0.45 s  a hold   -> arms the plate, commits nothing
        ///     released 0.30..0.45 NOTHING  -> no tap, no hold, just the deny cue
        ///
        /// A 150 ms dead band, and it is the short targets that fall into it: LETTER is 74x16 and HELP is
        /// 46x12, while the pads that always worked are 74x24 and 74x20. Aiming at a 12 px plate makes a hand
        /// settle before it clicks, which is exactly how you land in the band. That is the five-round pattern:
        /// not a plate that was never hit, but a press that was thrown away after it was hit.
        ///
        /// The window now matches the hold threshold, so there is no band left to fall into: every press is
        /// either a tap (it commits) or a hold (the plate arms and the desk says so out loud). A hold still
        /// commits nothing -- the one press that acts is the one that comes UP inside this window.
        /// </summary>
        public const float TapSeconds = LongPressSeconds;

        /// <summary>
        /// How far the pointer may slide between the down and the up and still be the same press, in CANVAS
        /// pixels (v130.47, BUG-173, the second half of the same report).
        ///
        /// A press had to come up on the exact same object it went down on, and every press on the room and on
        /// the pads was resolved by hit-test twice -- once on the way down, once on the way up. A 12 px plate
        /// with a 6 px finger shake is a press that "started on HELP" and "ended on the desk", so it was thrown
        /// away as a drag. 6 canvas px is the same tolerance the hotspots already use for a touch, and it is
        /// measured in canvas pixels so it means the same thing on a phone and on his 881x382 editor window.
        /// </summary>
        public const float PressSlopCanvasPx = 6f;

        /// <summary>Is the pointer resting on the object with no button down?</summary>
        public static bool IsHover(bool over, bool buttonDown)
        {
            return over && !buttonDown;
        }

        /// <summary>Has a hold on this object lasted long enough to be shown as a hold?</summary>
        public static bool IsLongPress(bool over, bool buttonDown, float heldSeconds)
        {
            return over && buttonDown && heldSeconds >= LongPressSeconds;
        }

        /// <summary>
        /// The one question that commits anything: the button came up ON the object, and it was held for less
        /// than <see cref="TapSeconds"/>. Down-in-one-place, up-in-another is not a press -- it is a drag, and a
        /// drag off a pad must never stamp a person.
        /// </summary>
        public static bool IsTap(bool releasedOverSameObject, float heldSeconds)
        {
            return releasedOverSameObject && heldSeconds < TapSeconds;
        }

        /// <summary>
        /// A room/world tap is not a HUD-object tap: it starts and ends outside the HUD layer, so there is no
        /// object id to compare. The desk router uses this for applicant hotspots and other world interactions.
        /// Require the release to remain outside HUD and within press slop, or dragging off a plate could also
        /// trigger an interaction behind it.
        /// </summary>
        public static bool IsWorldTap(bool endedOverHud, float dx, float dy, float heldSeconds)
        {
            return !endedOverHud && StayedOnTarget(true, true, dx, dy) && heldSeconds < TapSeconds;
        }

        /// <summary>
        /// Did the press stay on the thing it started on? (v130.47, BUG-173.)
        ///
        /// `IsTap` asks whether it started and ended on the same OBJECT. This asks the same question with a
        /// hand's worth of tolerance around it, because the alternative is what the corner plates lived with:
        /// down on HELP, up six pixels lower on the desk, and the press is thrown away as a drag by a player
        /// who believes they clicked the plate they were aiming at.
        /// </summary>
        public static bool StayedOnTarget(bool startedOnObject, bool endedOnObject, float dx, float dy)
        {
            if (!startedOnObject || !endedOnObject) return false;
            return dx * dx + dy * dy <= PressSlopCanvasPx * PressSlopCanvasPx;
        }

        /// <summary>
        /// Suppress duplicate delivery of one physical pointer release without suppressing a fast, intentional
        /// second tap. The previous router used a 120 ms global lockout, which also ate legitimate clicks on the
        /// next screen/applicant. Input backends can duplicate one release in adjacent frames; only a near-identical
        /// point inside this tiny frame window is treated as the same event.
        /// </summary>
        public static bool IsDuplicateDispatch(int frame, int previousFrame, float dx, float dy,
                                               int frameWindow, float positionSlop)
        {
            if (previousFrame < 0 || frame < previousFrame || frame - previousFrame > frameWindow) return false;
            return dx * dx + dy * dy <= positionSlop * positionSlop;
        }
    }
}
