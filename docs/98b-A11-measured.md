# A11 -- THE LIGHTING, MEASURED AGAIN, AND THE ONE NUMBER THAT WAS NEVER IN THE LIST

Written 2026-12-03, v130.64. This is the measurement the round is built on. Nothing in the game has changed yet.

## 1. The tool was lying, and that is why four rounds said "no change"

`tools/comp/preview_screenlight.py` is the offline twin of `ScreenLight.cs`. It carried the tube's constants at
the **pre-move left-hand values**, and `ScreenLight.cs` now has `TubeCoreStrength` 1.50 and `TubeSpillStrength`
0.80. So every picture this tool produced was a picture of the *old* light. I corrected the two constants first
(`TUBE_CORE` 1.05 -> 1.50, `TUBE_SPILL` 0.25 -> 0.80), and only then measured.

That is the same class as BUG-222 (a check that can only fail on somebody else's machine): **a twin that is
behind the thing it twins cannot be evidence.**

## 1b. AND THEN I GOT IT WRONG THE OTHER WAY (the same day, caught by the file)

The correction in section 1 was made from MEMORY: I wrote "the rig has 1.50 / 0.80". It does not. `LightRig.cs`
ships **`TubeCoreStrength = 1.05f`** and **`TubeSpillStrength = 0.25f`**, with the comment above them saying in
so many words that 1.5 + 0.8 was the pair v130.8 REPLACED because it pinned the desk at the ceiling.

So the whole of section 2 below was measured on a desk brighter than the game's, and every "it is not darker,
it is harsher" conclusion in v130.64's first draft was drawn from a picture the player cannot see. Measured
against the file, the desk's wall is **8.09%** (the menu's 10.94) and its p50 is **5.72** (the menu's 6.41) --
the desk IS darker than the approved look in the middle of the frame, which is what he said all along.

**The rule this costs:** a twin's constants are copied FROM the file with the line quoted, never from memory of
what the file should say. `tools/comp/preview_screenlight.py` now carries the file's values and the comment
above them says which round they came from. This is BUG-232.

## 2. The numbers, from the twin that follows the file

| frame (480x270, applicant excluded as the game excludes him) | mean | p25 | p50 | p75 | p90 | wall rows 0..168 | the wood | the floor | under 3 % |
|---|---|---|---|---|---|---|---|---|---|
| **MENU (approved)** | 9.90 | 3.19 | **6.41** | 11.15 | 20.71 | **10.94** | 10.94 | 5.83 | 24.5 % |
| **DESK as shipped (v130.63)** | 10.29 | 1.93 | 5.72 | 15.38 | 25.68 | 8.09 | 20.05 | 9.51 | 29.2 % |
| **DESK as v130.64 ships (A, chosen)** | 11.17 | 1.93 | **6.41** | 17.08 | 25.84 | **10.29** | 17.41 | 8.89 | 28.8 % |

**The desk is not dark. It is brighter than the menu overall, and still reads as dark, and the numbers say why:**

1. **The wall behind the person is darker than the menu's wall by 1.75 points** (9.20 against 10.95) -- and the
   band where the applicant sits, rows 120..172, is the darkest fifth of the frame: **65 % of it is under 3 %
   luma**, against the menu's 41 % in its own darkest band. The eye has nothing to read the face against.
2. **The wood is twice the menu's wood** (23.26 against 11.37) and **4.9 % of the frame is over 30 % luma** while
   the menu has 5.1 % -- so the highlights are not more, they are **concentrated in one place**: the strip under
   the lamp and the tube. That contrast is what reads as "harsh", and it is why raising the key made it worse.
3. **p25 is 1.93 against the menu's 3.19.** A quarter of the frame is under 2 % luma. Those pixels are `void`
   (4,5,7) -- 32,562 of them, **86 % of everything dark** -- and `void` has **no key above it in the palette**, so
   no light in the rig can ever lift them. The room's darkest fifth is not under-lit, it is **unlightable**.

## 3. What was actually done (the player chose the room-fill candidate, "A")

| change | the number it moved |
|---|---|
| **The room's own fill** on the wall (`GlowWall`, 1.10 steps at its centre, always on, scaled by `roomLevel`) | wall **8.09 -> 10.29** against the menu's 10.94 |
| **One plane rule** in `LightRig.SumAt`: a wood-plane source keeps `WallShare` (0.72) above the desk line; wall-plane sources are not cut. The renderer's `n = n / 3` is gone | p50 **5.72 -> 6.41**, which is the menu's own number |
| **`KeyFader` 0.90** over the tube and the lamp, and the lamp's pool 2.00 -> 1.60 | wood **20.05 -> 17.41**, still inside the menu's band, and the lamp and tube switches still land (+1 each) |
| the applicant is NOT baked (the game's own rule, now the twin's too) | the face is drawn, never lit, exactly as in Unity |

`MaxLift` stays 1 and `Levels` stays 3. A ceiling of 4 was candidate B, which the player did not choose; the cost
of that is written on `LightRig.Levels`.

## 3b. The old draft of this section, kept because the reasoning is still the reasoning.

| # | Change | The number it must move | Why |
|---|---|---|---|
| 1 | **A room fill on the wall side**: the same source the menu calls `Glow`, taken onto the desk's wall rows at full share instead of the 0.55 the wall gets | **wall rows 0..172 from 9.20 to at least the menu's 10.95** | the menu's own room fill is what keeps its wall readable at 10.95 |
| 2 | **The renderer's ceiling from 3 steps to 4** (`LightRig.Levels`), with the key and the lamp's pool scaled down so the ceiling is headroom, not a brightness dial | **p50 from 7.29 toward the menu's 6.41 while the wood does NOT rise above 23.26** | at cap 3 every lit pixel pins; that is why more light only ever moved the bright parts |
| 3 | **`void` stays `void` -- and it is measured instead of ignored** | **the share of the frame that is `void` and inside the room fill: 32,562 px today, and the fill must not try to lift them** | a fill that cannot move a colour must not be counted as if it did |

**`MaxLift` stays 1.** The desk already reaches p90 25.68 against the menu's 20.71; nothing here raises it.

## 4. The four pictures

`proof/A11-three-panels.png` -- the menu, the desk as it ships, and the candidate. `proof/A11-frame-c3.png` is
the candidate alone at 2x. The candidate moves change 1 and 2 together and is quoted in the round's reply with
its numbers beside the two it must beat.

## 5. What is NOT decided here

- Whether change 2 lands at all. A ceiling of 4 is a bigger change than a fill, and it is the player's call,
  because it changes how every switch in the room reads.
- A12 (art consistency) is the same round, and its sheet is `proof/A12-consistency-sheet.png` when it exists.
