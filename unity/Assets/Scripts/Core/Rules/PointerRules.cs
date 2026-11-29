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
        /// </summary>
        public const float TapSeconds = 0.30f;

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
    }
}
