# Side-view anatomy audit -- walker and NPCs

**Scope:** Audit of the generated 4-pose locomotion cycle, two action poses, and procedural person silhouettes against `SIDE-VIEW-RESEARCH.md`. The four walk poses retain the audited anatomy; the two additional frames reuse the idle anatomy and add a bent-elbow preparation and forward reach. See `docs/130.78-environmental-lighting-office-dressing-motion.md` for the action-timing rationale and verification caveat.

## Measured design used by the shipped 64x96 frames

Canvas H = 96 px. One ideal head unit is 96 / 7.5 = **12.8 px**. The art uses a 13 px head (96 / 13 = **7.38 heads tall**, 1.6% from the ideal), with 11 px width (13:11 = 1.18, close to the researched 1.2:1 oval).

| Landmark | Research target at 96 px | Shipped pixels | Check |
|---|---:|---:|---|
| Head | 12.8 px; oval about 1.2x taller than wide | 11x13 px | Pass: rounded to nearest pixel; one rear ear notch, no eye/mouth |
| Neck | visible, short | 2 px | Pass; directly joins chin to collar |
| Shoulder->hip jacket | 2.5 heads = 32 px | 30 px jacket + 2 px belt = 32 px | Pass exactly when waist/belt is included |
| Hip->knee | 2 heads = 25.6 px | 23 px | Close: -2.6 px due to fixed 96 px canvas |
| Knee->foot | 2 heads = 25.6 px | 20 px shin + 4 px shoe = 24 px | Close: -1.6 px |
| Feet/shoes | flat contact, foot about one head long side-on | 4 px tall, 9-10 px long | Toe/heel length intentionally width-based; contact at row 95 |
| Arm | shoulder to hip/wrist | 13 px upper + 9 px forearm, 2 px cuff, 4 px hand; 25 px shoulder-to-hand span with overlaps | Compact silhouette, attaches at shoulder and ends at waist; simplified to preserve suit/stride readability |
| Whole figure | 7.5 head units | 96 px / 13 px = 7.38 units | Pass within 1.6%; head bobs 2 px peak-to-peak across frames |

The research's ideal 2-head upper + 2-head lower legs would require about 52 vertical px, plus head 13, neck 2, jacket/waist 32, shoes and top margin: over the fixed 96 px sprite budget. The chosen 23 px thigh and 24 px shin+shoe are the closest usable budget fit while preserving the exact 96 px player footprint, a 32 px shoulder-to-hip suit, and readable separate knees. This is a documented stylization, not a claim of photographic anatomy. The 64 px body keeps a front-width suit torso (24 px shoulders tapering to 20 px waist) while arms and legs are side-profile, as noted in research.

## Sprite measurement and render checks

- Source: `art/kit/sweep/sweep_walker_side_64x96.png`, 384x96 RGBA, six 64x96 frames (four walk + prepare/reach).
- Frame 0 rows: head y=1..13; neck/collar y=14..16; jacket y=16..45; belt y=46..47; thigh y=48..70; knee y=71; shin y=72..91; shoes y=92..95. Head bobs by +/-1 px; feet remain anchored.
- Background remains transparent. Dark `wall_0` trouser pixels remain opaque; generator no longer color-keys a valid trouser color as background.
- Arms stay attached at the shoulder, articulate at elbow and end at belt/hip; suit has flat shoulders, visible collar/tie and taper to waist. Far and lead legs are separated and have a knee break.
- The mystery face is a solid void oval with a small rear ear notch; no eye or mouth pixels, matching the written research.

## Procedural people

`unity/Assets/Scripts/Game/Interaction/SweepPeople.cs` uses the same 96 px vertical ledger: top 1, head 13, neck 2, jacket 30, belt 2, upper leg 23, knee 1, lower leg 20, shoe 4. Person heads are rounded and featureless except the ear notch; their arms reach the belt and knees divide the legs. Machine heads remain intentionally slab-like with the warm indicator strip. They use the same height/floor alignment as the walker.

## Source reconciliation

`docs/SIDE-VIEW-RESEARCH.md` remains the ideal proportion reference. Its earlier prose did not account for the 96 px sprite budget (ideal leg segments plus jacket/neck exceed that budget). This audit now records the exact shipped compression and the reason instead of claiming every ideal landmark is pixel-for-pixel exact.
