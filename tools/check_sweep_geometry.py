#!/usr/bin/env python3
"""Check side-view room props against their real support surfaces and live camera crop."""
from __future__ import annotations

import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools", "art"))
from art_palette import PALETTE  # noqa: E402
from pngcheck import read_rgba  # noqa: E402
import make_sideview_office as rooms  # noqa: E402


def fail(message: str) -> int:
    print("FAIL:", message)
    return 1


def pixel(path: str, x: int, y: int) -> tuple[int, int, int]:
    w, h, data = read_rgba(path)
    if not (0 <= x < w and 0 <= y < h):
        raise ValueError(f"sample ({x},{y}) outside {w}x{h}: {path}")
    return data[y * w + x][:3]


def main() -> int:
    floor = rooms.FLOOR_Y
    rules_path = os.path.join(ROOT, "unity/Assets/Scripts/Core/Rules/WalkRules.cs")
    rules = open(rules_path, encoding="utf-8").read()
    import re
    def int_rule(name: str) -> int:
        match = re.search(rf"\b{name}\s*=\s*(\d+)\s*;", rules)
        if not match:
            raise ValueError(f"could not read {name} from WalkRules.cs")
        return int(match.group(1))
    floor_row = int_rule("FloorRow")
    screen_h = int_rule("ScreenH")
    walker_h = int_rule("WalkerH")
    scale_match = re.search(r"\bWalkerScale\s*=\s*([0-9.]+)f?\s*;", rules)
    if not scale_match:
        return fail("could not read the runtime WalkerScale from WalkRules.cs")
    walker_scale = float(scale_match.group(1))
    camera_top = floor_row - (screen_h * 3) // 4  # mirrors WalkState.CameraY while grounded
    drawn_walker_h = round(walker_h * walker_scale)
    rack_top = floor - rooms.SERVER_ROOM_RACK_HEIGHT
    visible_before = floor - camera_top
    visible_now = floor - max(camera_top, rack_top)
    shrink = (visible_before - visible_now) / visible_before
    if not (rack_top >= camera_top and 0.40 <= shrink <= 0.50):
        return fail(f"server rack camera-visible height is {visible_now}px, expected 40-50% less than the old {visible_before}px span")
    ratio = visible_now / drawn_walker_h
    if not (1.40 <= ratio <= 1.65):
        return fail(f"server rack / drawn walker height ratio is {ratio:.2f}, expected around 1.5x the runtime-scaled {drawn_walker_h}px walker")
    if rooms.DATABASE_RACK_HEIGHT != rooms.SERVER_ROOM_RACK_HEIGHT:
        return fail("database and server rack heights differ; the same cabinet type should keep one visual scale")

    server = os.path.join(ROOT, "art/kit/sweep/sweep_server_960x540.png")
    corridor = os.path.join(ROOT, "art/kit/sweep/sweep_corridor_960x540.png")
    database = os.path.join(ROOT, "art/kit/sweep/sweep_database_960x540.png")
    desk = os.path.join(ROOT, "art/kit/sweep/sweep_desk_960x540.png")
    for path in (server, corridor, database, desk):
        w, h, _ = read_rgba(path)
        if (w, h) != (960, 540):
            return fail(f"side-view room changed size unexpectedly: {path}")

    # The rack's toe kick occupies the last solid row before the floor line.
    if pixel(server, 26, floor - 1) != tuple(PALETTE["steel_2"][:3]):
        return fail("server rack toe-kick does not reach the floor datum")
    # Both service-cart wheels must touch the same floor row, not hang above the aisle.
    for x in (804, 854):
        if pixel(server, x, floor - 1) != tuple(PALETTE["steel_0"][:3]):
            return fail(f"maintenance-cart wheel at x={x} floats above the floor datum")

    # The visible waiting bench has two feet on the floor; the paper stack in the corridor rests on its desk.
    if pixel(corridor, 432, floor - 1) != tuple(PALETTE["steel_3"][:3]) or pixel(corridor, 493, floor - 1) != tuple(PALETTE["steel_3"][:3]):
        return fail("waiting bench legs do not meet the floor at both ends")
    if pixel(corridor, 716, 406) != tuple(PALETTE["paper_1"][:3]):
        return fail("corridor paper stack does not meet the desk top")

    # Archive paper is on the filing cabinet top (x=436, y=328), and cartons touch the floor.
    if pixel(database, 448, floor - 132) != tuple(PALETTE["paper_1"][:3]):
        return fail("records-room paper stack is not resting on the filing cabinet")
    if pixel(database, 573, floor - 1) != tuple(PALETTE["wood_3"][:3]):
        return fail("records carton does not meet the floor datum")

    # The old Terraria writer targeted the same filenames as the live side-view generator; it must not overwrite them.
    retired = open(os.path.join(ROOT, "tools/art/make_sweep_terraria.py"), encoding="utf-8").read()
    if "RETIRED: make_sweep_terraria.py" not in retired or "make_sideview_office.py" not in retired:
        return fail("duplicate 960x540 writer is not retired; it can replace the live room art")

    print(f"PASS: server racks occupy {visible_now}/{visible_before}px in the active camera crop ({shrink:.0%} shorter; {ratio:.2f}x runtime-scaled walker); rack bases, cart wheels, bench feet, and floor/desk paper contacts are grounded; obsolete writer is retired")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
