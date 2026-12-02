# 101 -- THE WINDOW IS THE LIGHT, NOT A SURFACE

The player's correction, verbatim, after approving v130.65:

> "keep the sky details on the background window and keep the moon detailed. Only make it look like its glow is
> coming in but don't kill the overall aesthetic of it with light highlights. I believe your lights are too harsh
> and it does not look like a light coming in anymore but it just destroys the image. Do deep research about it."

Sheet: `proof/A12b-window-light.png` -- the pane at 2x three ways, then the room at day / dusk / night, then the numbers.

## 1. What he was looking at, in numbers

Everything below is measured on `art/kit/backgrounds/office_M0.png` (480x270) and on the twin that bakes the same
pixels the game bakes. The pane is the glass rectangle **x28..193, y6..149** -- read off the file: the frame's stiles
are x<=27 and x>=194, the sill is rows 150..157. Inside it are a hazy moon (x132..156, y21..45: halo 39, core 33,
peak 66), sky bands at luma 15 and 26, and a skyline of 11 / 5 / 39.

| the pane | mean | distinct luma | peak |
|---|---|---|---|
| as painted | 16.52 | 10 | 65.9 |
| v130.65 | **22.47** | 14 | **92.7** |
| v130.66 | 16.52 | 10 | 65.9 |

**9621 of the pane's 23904 pixels -- 40.2% -- were being repainted**, and the moon's value set grew from
{33, 39, 66} to {33, 39, 53, 66}: the rig was painting a fourth value into the moon. The peak of 92.7 is the whole
fault in one number: **the pane was being lit brighter than the brightest thing in the painting.** That is what he
called "harsh", and he was right.

## 2. The research, and what it changed

**Object-source lighting, rule 2: a lit area is never brighter than the light that lights it.** The window is the
brightest thing in this room, so nothing the window lights can exceed it -- and the window itself, being the
emitter, is not lit at all. (OSL guides state this as the rule that keeps a lit object reading as an object; lightminiatures.com's OSL tutorial, and the r/minipainting OSL threads that argue the same point from painted work.)

**The classic OSL failure is glazing the emitter.** Paint a translucent wash of its own light over the thing that
emits and it reads as a *colour stain* covering the painting, not as light leaving it. That is exactly the artefact
in the middle panel of the sheet: the moon has a pale ring painted around it and the sky has gone milky.

**A key must not wash out the background it is meant to backlight.** The photography version of the same rule is the
gelled background: a key light placed too close to the backdrop washes the backdrop out, and the standard fix is to
flag the light so none of it lands there. Applied here: the fill is flagged off the glass, and off the wall.

**God rays need a path.** Light that enters through an aperture is drawn as a *shaft* -- bounded by the aperture's
edges and widening with distance -- not as a halo around the frame. A halo says "this area is bright"; a shaft says
"the light came from there and went here". The player asked for the second.

## 3. What was changed

1. **The emitter is not lit.** `LightRig.IsEmitter` / `WindowGlassX0..Y1`, read off the painting. `SumAt` returns 0
   inside the glass. The pane is now byte-for-byte what the artist drew, with every switch on or off.
2. **The light travels.** The window's key and the room fill that stands in for it are only allowed inside
   `LightRig.InsideShaft` -- a trapezoid from the sill (half-width 82 px, spreading 0.55 px/row). The wall above and
   beside the frame is not in the light's path, so it is not lit by it: measured **+0.03** above the sill.
3. **The light lands where light lands.** A `LightKind.Shaft` source carries it down onto the wood, where the ramp is
   dense enough for a step to read as light: **+8.21** on the wood under the window, +3.48 on the floor.
4. **BUG-236: the clock source lit bare wall.** `desk_layout.json` places seven layers and not one is a clock -- the
   room's clock is *painted* into the background at x196..222 (that 240-luma bezel is the brightest pixel in the
   frame, and it is an emitter). The rig carried a `LightKind.Clock` source at (404,40) with strength 1.0: a lamp
   shining on a patch of empty wall 190 px from a clock it could not reach. Strength 0; the source stays, because it
   is a name the tests and the HUD look up.

## 4. The gates, printed by the suite

| gate | holds | fails if |
|---|---|---|
| `window_is_the_emitter` | the glass takes no light, from any source, with any switch | one sampled pane pixel moves off zero light |
| `the_wall_above_the_window_is_not_lit_by_it` | the key stays inside its path | the key puts anything on the wall above or beside the frame |
| `no_lit_pixel_outshines_the_window` | *a lit area is no brighter than its source* | any pixel the window lights exceeds what leaves the glass at the sill. Prints: **"the shaft leaves the glass at 3.35 and no room pixel the window lights exceeds it (0 over, worst none)"** |
| `the_clock_source_lights_nothing` | no source lights a clock nobody drew | the source's strength returns above 0 |

Each was proven able to fail: the emitter rule disabled -> `window_is_the_emitter` and `no_lit_pixel_outshines_the_window`
both FAIL; the fill let back onto the wall -> `the_wall_above_the_window_is_not_lit_by_it` FAILS at (240,20) with 0.89;
the clock put back to 1.0 -> `the_clock_source_lights_nothing` FAILS. Restored, the suite is 393 PASS / 0 FAIL.

## 5. Two faults in the twin, found by doing this honestly

The preview could not have shown any of the above, for two reasons, and both are now fixed:

* **it summed six of the rig's sources.** The two `Glow` fills were missing from `steps_at`, so the room fill was
  invisible in every picture this preview ever produced.
* **it never applied the plane rule.** `LightRig.SumAt` discounts a wood-plane source by `WallShare` (0.72) above the
  desk line; the twin lit the wall at full strength. Every wall number this preview printed before v130.66 was up to
  39% too bright -- which is why a fill that measured 0.30 in the rig still painted visible patches here.

Both are the same class as BUG-232: a twin reciting numbers instead of reading them.

## 6. What this round did not do

No art file was edited. `office_M0.png` is read by every tool here and written by none. The palette and alpha gates
are untouched and still zero-violation. The menu's painter was not touched -- a HEAD render and this tree's render
differ by **0 px** -- but the reference *was* refreshed, because it had been stale since v130.11 and that is a
separate matter; see BUG-237 and `tools/check_menu_copy.py`.
