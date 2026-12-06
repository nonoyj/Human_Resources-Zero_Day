#!/usr/bin/env python3
"""Pixel-level guard for the gameplay-only morning/dusk/night window treatments.

The v149 clock test passed while the day painting still showed a cool moon over a near-black city.
This checks what the pixel art actually communicates, not just what its filename says.
"""
from pathlib import Path
import sys

try:
    from PIL import Image
except ImportError:
    print("SKIP: Pillow is not installed; gameplay daypart pixels were not inspected")
    raise SystemExit(3)

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "art" / "kit" / "backgrounds"
# office_M0's gameplay pane is the shared 176x164 window at (24, 0); exclude its frame/sill.
PANE = (29, 5, 194, 150)


def pane_luma(path: Path):
    image = Image.open(path).convert("RGB")
    x0, y0, x1, y1 = PANE
    samples = []
    upper_sky = []
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b = image.getpixel((x, y))
            luma = 0.2126 * r + 0.7152 * g + 0.0722 * b
            samples.append(luma)
            if y < 70:
                upper_sky.append(luma)
    samples.sort()
    upper_sky.sort()
    median = samples[len(samples) // 2]
    p90 = samples[int(len(samples) * 0.90)]
    bright = sum(value > 70 for value in samples)
    warm = 0
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b = image.getpixel((x, y))[:3]
            luma = 0.2126 * r + 0.7152 * g + 0.0722 * b
            if r > g * 1.12 and g > b * 1.08 and luma > 50:
                warm += 1
    return median, p90, bright, warm, upper_sky[len(upper_sky) // 2]


def main():
    metrics = {}
    for stage in ("day", "dusk", "night"):
        path = ART / ("office_M0_" + stage + ".png")
        if not path.is_file():
            print("FAIL: missing gameplay stage " + str(path.relative_to(ROOT)))
            return 1
        metrics[stage] = pane_luma(path)

    day, dusk, night = metrics["day"], metrics["dusk"], metrics["night"]
    # A visible dawn needs a strong value cue: the old moon/night-like daylight had no pixels above
    # this threshold in the upper pane and its median was equal to the night asset.
    if day[0] < 50 or day[1] < 70 or day[2] < 2000 or day[3] < 1000 or day[4] < 55:
        print("FAIL: morning pane is still too night-like: median %.1f, p90 %.1f, bright pixels %d, warm sunrise pixels %d, upper-sky median %.1f" % day)
        return 1
    if not (day[0] > dusk[0] > night[0]):
        print("FAIL: pane luminance order must be MORNING > DUSK > NIGHT; got %.1f / %.1f / %.1f" %
              (day[0], dusk[0], night[0]))
        return 1
    if dusk[1] > day[1] or night[1] > dusk[1]:
        print("FAIL: high-percentile window light does not step down through the cycle")
        return 1
    print("PASS: gameplay pane reads morning -> dusk -> night (median luma %.1f -> %.1f -> %.1f; "
          "morning upper-sky median %.1f, p90 %.1f, %d bright pixels, %d warm sunrise pixels)" %
          (day[0], dusk[0], night[0], day[4], day[1], day[2], day[3]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
