#!/usr/bin/env python3
"""Static/source-art gate for the v130.179 mandatory room -> hallway -> lift route and opening-window cue."""
from __future__ import annotations

import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools", "art"))
from pngcheck import read_rgba  # noqa: E402


def fail(message: str) -> int:
    print("FAIL:", message)
    return 1


def main() -> int:
    sweep = open(os.path.join(ROOT, "unity/Assets/Scripts/Core/Rules/Sweep.cs"), encoding="utf-8").read()
    walk = open(os.path.join(ROOT, "unity/Assets/Scripts/Core/Rules/WalkRules.cs"), encoding="utf-8").read()
    view = open(os.path.join(ROOT, "unity/Assets/Scripts/Game/Interaction/SweepView.cs"), encoding="utf-8").read()
    tests = open(os.path.join(ROOT, "tools/CoreTests/WalkTests.cs"), encoding="utf-8").read()
    lighting = open(os.path.join(ROOT, "unity/Assets/Scripts/Core/Rules/SweepLighting.cs"), encoding="utf-8").read()
    audio = open(os.path.join(ROOT, "unity/Assets/Scripts/Game/Audio/GameAudio.cs"), encoding="utf-8").read()
    roomgen = open(os.path.join(ROOT, "tools/art/make_sideview_office.py"), encoding="utf-8").read()

    for required in ("if (level <= 0) return 2", "if (level == 1) return 2",
                     "new List<string> { \"desk\", \"corridor\", \"database\", \"server\", \"lift\" }"):
        if required not in sweep:
            return fail("corruption-independent clean-route shape or existing upper-floor order changed: " + required)
    for required in ("ENTER THE HALLWAY", "Climb(1)", "THE WORK ROOM DOOR OPENS INTO THE HALLWAY",
                     "THE LIFT OPENS ON FLOOR", "THERE IS NO UPPER STOP TONIGHT"):
        if required not in walk:
            return fail("walk rules do not implement the required physical exit/lift interaction: " + required)
    advance = view.split("public void Advance()", 1)[1].split("/// <summary>", 1)[0]
    if ".Climb(" in advance:
        return fail("legacy advance callback can still skip the room door/elevator interaction")
    if "TheMandatoryCleanRunReachesTheElevatorLobby" not in tests or "TheLiftIsAPlace" not in tests:
        return fail("headless tests do not drive the clean lobby and an upper-floor elevator route")
    if "elevator_shaft(img,880)" not in roomgen or "case \"corridor\"" not in walk:
        return fail("the walkable hallway does not have its authored elevator landing")

    # The opening viewport is room rows 258..527. The player's post-update Unity view rejected the
    # frameless menu silhouettes as a wall painting; require the original side-view frame/mullion treatment.
    for required in ("top, bottom = 282, 402", "frame(img,wx,top,wx+90,bottom,'line')",
                     "rect(img,wx+44,top,wx+46,bottom,'line')", "rect(img,wx,340,wx+90,342,'line')"):
        if required not in roomgen:
            return fail("the side-view office window rollback is incomplete; missing: " + required)
    if "silhouette=True" in roomgen or "menu_art.window" in roomgen:
        return fail("the side-view office is still using menu-window silhouettes")
    if "WindowShadowTop = 402" not in lighting or "WindowShadowBottom = 460" not in lighting or "IsInArchitecturalShadow" not in lighting:
        return fail("the directional mullion shade is not anchored to the window sill/floor rows")
    if "_shadowCueCooldown" not in view or "ShadowCueCooldownSeconds = 3.2f" not in view:
        return fail("shadow ambience is not rate-limited across repeated zone entries")
    if "ShadowCue() { Play(Sfx.Step, 0.30f); }" not in audio:
        return fail("subtle shadow audio does not reuse the muted/settings-controlled audio path at reduced gain")
    if "SweepLighting.IsInArchitecturalShadow" not in view or "ShadeRgb(rgb, roomX, roomY, 0)" not in view:
        return fail("the walker does not cross the same coordinate-anchored shadow field as room pixels")

    desk_path = os.path.join(ROOT, "art/kit/sweep/sweep_desk_960x540.png")
    w, h, pixels = read_rgba(desk_path)
    if (w, h) != (960, 540):
        return fail("the opening desk room no longer uses its measured 960x540 canvas")
    wall = pixels[220 * w + 160][:3]
    # Read the actual rendered opening: it must contain the city glazing, including its frame, in the crop.
    visible_rows = range(282, 405)
    differs = sum(1 for y in visible_rows for x in range(80, 171) if pixels[y * w + x][:3] != wall)
    if differs < 500:
        return fail("the framed desk-room night glazing is not visible in the first camera crop")

    print("PASS: corruption 0 and 1 require desk + corridor/lobby; room exit and upper lift are proximity-gated; opening crop restores the framed side-view night glazing; architectural shade and muted zone cue remain; walker shares the visual zone with a 3.2 s / 30% audio accent")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
