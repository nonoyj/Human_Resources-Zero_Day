# v130.179 research + scoped design proposal -- after-hours sweep

**Status:** research/design only. No game source, generated art, or v130.178 bundle has been changed in this pass. This is a proposed implementation plan, not a Unity-verified visual design.

## What the screenshots and source actually establish

- The current source does have a per-pixel light pass for the walker (`LitWalkerSprite`) and room raster (`ApplyRoomLighting`), plus fixed-source colored shading and a mild glow spill in `SweepLighting`. The v130.178 offline compositor proof exists at `proof/A44-v130.178-fixed-source-glow-offline.png`; it is not a Unity capture. The two screenshots supplied in this conversation are not labeled with a build/version, so they cannot prove whether they came from v130.178.
- The current desk-room asset has four dark window panels near the top of the room, but the initial vertical camera starts at `CameraY = 258`; the windows are drawn around rows 60-183. That puts them above the opening viewport. This explains why the supplied starting image does not establish the high-rise through its windows, even though the room source contains windows.
- `WalkState` begins at the desk. Its far-room `Door` currently reports that the walk is over; the corridor is a separate floor. `Sweep.Floors(0)` currently returns only the desk, while higher corruption levels add corridor/records/server/lift. This means the intended room -> hall -> elevator route is not currently guaranteed, especially on a clean run.
- At 64x96 source scale the current walker uses 6 px trouser legs, a 20 px hip width, 28 px jacket length, and fixed shoe row. At 75% display scale each trouser leg is only about 4.5 screen pixels wide. The user-provided images show the walker small in the scene; they are not sufficient to prove a particular v130.178 lighting result.

## Proposed design (default implementation)

### 1. Discoverable inspection targets

Use two levels of affordance, with no persistent billboard clutter:

1. A tiny, restrained two- or three-frame glint at real interactable anchors only (desk object, people, doors/elevator), with low contrast and slow timing.
2. When the player is within the existing interaction range, show the actual verb as a short floating/contextual prompt (for example `INSPECT`, `TALK`, `USE LIFT`); keep the current bottom action strip as the authoritative control instruction. Do not use a permanently visible literal `CLICK ME` label: it reads like debug UI, and the game also supports keyboard/touch.

This is a Discover cue that activates contextually, and the instruction is redundantly encoded by the current action strip. The visual-cue study groups cues by purpose, markedness, and trigger; the accessibility guideline recommends consistent style/contrast/glow/icon signifiers for interactables. [Dillman et al. 2018](https://ricelab.github.io/papers/dillman2018visualinteractioncue/) - [Game Accessibility Guidelines](https://gameaccessibilityguidelines.com/give-a-clear-indication-that-interactive-elements-are-interactive/)

### 2. Unsettling shadow zones + character response

Build a few deliberately architectural shadow shapes, not arbitrary dark decals: window-mullion bands and a fluorescent-failure/overhead structural shadow. Keep enough ambient fill to read the floor and walker, then smoothly ramp the blue suit/shirt and skin into the same shadow as the feet cross it. Add the selected subtle audio layer as a quiet, brief environmental texture on entering a zone (rate-limited; no damage, movement slowdown, control lock, or jump change). Make the audio optional through the existing mute/SFX setting.

The linework must match the room geometry and a named outside/source direction. Lighting guidance warns that random shadow patterns conflict with architecture and can hide hazards; a moon-like hard source can create crisp night shadows, while softer city spill can retain a low-contrast fill. [Design for Sight -- luminance placement](http://www.designforsight.com/luminanceplacement.html) - [PremiumBeat -- day-for-night interiors](https://www.premiumbeat.com/blog/lighting-day-for-night-interiors/)

### 3. Make the high-rise/night cue visible in the opening view

Recompose or reposition the desk-room windows so the opening camera actually sees them; retain the side-view room geometry and floor datum. Through the panes, show a deep blue-black city void with only a few varied neighboring-office lights. Add a restrained, directional window spill that projects the mullion pattern onto the interior wall in the visible camera band. Keep existing UV/green fixtures as the indoor sources; use the window as a distinct cool outside source, not another full-screen tint. Add soft glass/source bloom only around the brightest pane/city pixels.

Unity's URP 2D lighting is explicitly not physically based; it composes light/shadow textures and needs an enabled light and caster for engine shadows. The existing project instead uses a custom pixel-space CPU renderer, so this should remain source-determined and tested in the project's own composition path rather than introducing unverified URP scene components. [Unity URP 2D lighting](https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/2d-urp/2d-index/lights-2d-intro) - [Unity Shadow Caster 2D](https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/2d-urp/2d-index/2d-shadows/2dshadows)

### 4. Walker proportions

For a first measured art pass, retain the 64x96 six-pose strip and the shoe baseline, but test an 8 px trouser width (from 6 px), bring the legs inward by roughly 2 source pixels, and lengthen the jacket by about 4 px while removing the same vertical amount from the trouser run. This directly addresses the reported thin/spread/long-leg read without changing the player's in-world collision footprint or overall height. Re-check the silhouette at the real 48x72 display scale and across all four walk poses before approval. The research does not define one ideal for this particular pixel-art style; it supports measuring proportions consistently and judging silhouette/readability at target size. [Bogin & Varela-Silva, 2010, review of leg length/body proportion](https://pmc.ncbi.nlm.nih.gov/articles/PMC2872302/)

### 5. Enforce the room -> hallway -> elevator route

Keep the walk's starting location and opening desk inspection. Change the far door from a terminal fire exit into the actual room exit: action at that door transitions into the hallway. Keep the hallway as the mandatory next location even on a clean run; place the elevator lobby in that hallway. For higher floors, the player must physically reach and use the elevator anchor; do not let page/keyboard shortcuts silently climb floors. Preserve the existing corruption-driven list for which records/server floors are available after the hallway. This uses diegetic circulation: the space should communicate horizontal movement through the corridor and vertical movement through the lift, rather than treating room names as a slideshow. [The Level Design Book -- circulation](https://book.leveldesignbook.com/process/layout/flow/circulation)

## Verification planned before any bundle

- Pure-rule tests: contextual cue eligibility, shadow-zone entry/exit and rate-limited audio event, mandatory desk->hall transition, lift-only floor transitions, and clean-run route shape.
- Source/art checks: actual sprite readback across all six poses; fixed floor/shoe row; measured windows inside the initial camera crop; coherent shadow polygons; no off-palette pixels; same lighting inputs for walker and room props.
- Offline render review: actual game compositor at opening room, hallway, and elevator; compare materials (blue suit, shirt, skin, desk props) with the fixed-source pass and show the shadow transition. This is still not Unity evidence.
- Unity evidence remains required after handover: Editor import/Play, room/hall/elevator route, target cues, light/shadow behavior, and Console/build output.

## Research sources

- Dillman, Mok, Tang, Oehlberg & Mitchell (2018), *A Visual Interaction Cue Framework from Video Game Environments for Augmented Reality*, CHI 2018, [research page](https://ricelab.github.io/papers/dillman2018visualinteractioncue/).
- [Game Accessibility Guidelines -- clear indication that interactive elements are interactive](https://gameaccessibilityguidelines.com/give-a-clear-indication-that-interactive-elements-are-interactive/).
- Unity 6.3, [Introduction to 2D lighting in URP](https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/2d-urp/2d-index/lights-2d-intro) and [Add shadows from 2D lights in URP](https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/2d-urp/2d-index/2d-shadows/2dshadows).
- [Design for Sight -- Luminance Placement](http://www.designforsight.com/luminanceplacement.html), on architecture-coherent light distribution and avoiding misleading shadows in circulation.
- [PremiumBeat -- Tips on Lighting Day for Night Interiors](https://www.premiumbeat.com/blog/lighting-day-for-night-interiors/), on hard night-source shadows, cool outside spill, and keeping shadow detail visible.
- Bogin & Varela-Silva (2010), [Leg Length, Body Proportion, and Health: A Review with a Note on Beauty](https://pmc.ncbi.nlm.nih.gov/articles/PMC2872302/), *International Journal of Environmental Research and Public Health* 7(3):1047-1075, DOI 10.3390/ijerph7031047.
- [The Level Design Book -- Circulation](https://book.leveldesignbook.com/process/layout/flow/circulation), on primary/horizontal/vertical and diegetic movement paths.
