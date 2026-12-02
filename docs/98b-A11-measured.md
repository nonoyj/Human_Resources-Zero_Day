# A11 -- THE LIGHTING, MEASURED AGAIN, AND THE ONE NUMBER THAT WAS NEVER IN THE LIST

Written 2026-12-03, v130.64. This is the measurement the round is built on. Nothing in the game has changed yet.

## 1. The tool was lying, and that is why four rounds said "no change"

`tools/comp/preview_screenlight.py` is the offline twin of `ScreenLight.cs`. It carried the tube's constants at
the **pre-move left-hand values**, and `ScreenLight.cs` now has `TubeCoreStrength` 1.50 and `TubeSpillStrength`
0.80. So every picture this tool produced was a picture of the *old* light. I corrected the two constants first
(`TUBE_CORE` 1.05 -> 1.50, `TUBE_SPILL` 0.25 -> 0.80), and only then measured.

That is the same class as BUG-222 (a check that can only fail on somebody else's machine): **a twin that is
behind the thing it twins cannot be evidence.**

## 2. The numbers, from the corrected tool, on the shipped rule

| frame | mean | p25 | p50 | p75 | p90 | wall rows 0..172 | the wood | the floor slip | pixels over 30% |
|---|---|---|---|---|---|---|---|---|---|
| **MENU (approved)** | **9.90** | **3.19** | 6.41 | 11.15 | 20.71 | **10.95** | 11.37 | 5.83 | 5.1 % |
| **DESK now** | **11.50** | **1.93** | 7.29 | 17.08 | 25.68 | **9.20** | **23.26** | 10.03 | 4.9 % |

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

## 3. So the fix is not "more light". It is three changes, each with a number to move.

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
