// HR//0D -- fixed touch-control layout for the after-hours walk.
// Geometry is in the 480x270 page's top-down pixel space; it does not alter WalkState hit/reach rules.
namespace HRZeroDay.Core.Rules
{
    public struct WalkTouchRect
    {
        public readonly float X, Y, Width, Height;
        public WalkTouchRect(float x, float y, float width, float height)
        { X = x; Y = y; Width = width; Height = height; }
        public bool Contains(float x, float y)
        { return x >= X && y >= Y && x < X + Width && y < Y + Height; }
    }

    public static class WalkTouchLayout
    {
        public const int PageWidth = 480;
        public const int PageHeight = 270;
        public const int StripHeight = 48;
        public const int StripTop = PageHeight - StripHeight;

        // Fixed, visible, one-axis joystick in the lower-left room area. Values are canvas px, not dp.
        public const float StickCenterX = 52f;
        public const float StickCenterY = 184f;
        public const float StickRadius = 22f;       // visible medallion; smaller than its padded touch area
        public const float StickHitRadius = 28f;
        public const float StickTravel = 18f;
        public static WalkTouchRect StickBounds
        { get { return new WalkTouchRect(StickCenterX - StickHitRadius, StickCenterY - StickHitRadius,
                                         StickHitRadius * 2f, StickHitRadius * 2f); } }

        // Compact RPG-inspired pixel medallions on the right, sized in reference-canvas px (not verified dp).
        public const float ClockOutCenterX = 365f, ClockOutCenterY = 186f, ClockOutRadius = 20f;
        public const float InteractCenterX = 428f, InteractCenterY = 186f, InteractRadius = 22f;
        public const float CheckCenterX = 442f, CheckCenterY = 94f, CheckRadius = 18f;
        // Keep a 48px circular hit target around each smaller visual medallion; verify dp on device.
        public const float ButtonHitRadius = 24f;
        public static WalkTouchRect ClockOutButton
        { get { return new WalkTouchRect(ClockOutCenterX - ButtonHitRadius, ClockOutCenterY - ButtonHitRadius,
                                         ButtonHitRadius * 2f, ButtonHitRadius * 2f); } }
        public static WalkTouchRect ContextActionButton
        { get { return new WalkTouchRect(InteractCenterX - ButtonHitRadius, InteractCenterY - ButtonHitRadius,
                                         ButtonHitRadius * 2f, ButtonHitRadius * 2f); } }
        public static WalkTouchRect CheckButton
        { get { return new WalkTouchRect(CheckCenterX - ButtonHitRadius, CheckCenterY - ButtonHitRadius,
                                         ButtonHitRadius * 2f, ButtonHitRadius * 2f); } }
        public const float LegendX = 6f;
        public const float LegendWidth = 268f;

        public const int None = 0, Stick = 1, ClockOut = 2, ContextAction = 3,
                         LegacyLeftStep = 4, LegacyRightStep = 5, LegacyCenterAction = 6,
                         CheckBoard = 7;

        private static bool InCircle(float x, float y, float cx, float cy, float radius)
        {
            float dx = x - cx, dy = y - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        /// <summary>Returns the control that owns a press; legacy room taps remain for compatibility.</summary>
        public static int ControlAt(float x, float y)
        {
            if (StickBounds.Contains(x, y)) return Stick;
            if (InCircle(x, y, CheckCenterX, CheckCenterY, ButtonHitRadius)) return CheckBoard;
            if (InCircle(x, y, ClockOutCenterX, ClockOutCenterY, ButtonHitRadius)) return ClockOut;
            if (InCircle(x, y, InteractCenterX, InteractCenterY, ButtonHitRadius)) return ContextAction;
            if (x < 160f) return LegacyLeftStep;
            if (x > 320f) return LegacyRightStep;
            return LegacyCenterAction;
        }

        /// <summary>Maps horizontal thumb travel to -1..1; dead-zone stops drift at the visual centre.</summary>
        public static float HorizontalAxis(float pointerX)
        {
            float value = (pointerX - StickCenterX) / StickTravel;
            if (value > 1f) value = 1f;
            if (value < -1f) value = -1f;
            if (value > -0.18f && value < 0.18f) return 0f;
            return value;
        }
    }
}
