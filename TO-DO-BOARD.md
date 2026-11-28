# HR//0D -- THE TO-DO BOARD

**What this is.** The player asked: "Give me to do list to see what we will be doing so that I know what to
complain about. Also tell me once we finished something or rule it as actually done."

So every line has an owner and a state, and **a line only says DONE when a gate or the player's own eyes
confirmed it.** There are two DONE words, and they are not the same:

| State | Means |
|---|---|
| **DONE (gated)** | I built it and a gate proves it. Nobody has looked at it. |
| **DONE (seen)** | The player looked at it and said it is right. |
| **IN PROGRESS** | Being worked on now. |
| **NEXT** | Agreed, not started. |
| **BLOCKED** | Waiting on the player (a paste, a screenshot, a decision). |

---

## A. Waiting on the player -- nothing else can close these

**Five v130.6 verdicts came back: three yes, two no.** Yes: the text is readable, F/tap swaps the card on the
desk monitor, the menu's monitors switch. Those are **DONE (seen)** and moved to §B. The two no's -- the
objects still do not change, and the lamp's halo covers everything -- are what v130.7 is.

| # | Item | State |
|---|---|---|
| A1 | Run the **v130.7** paste, send `gate-v130.7.log` | **BLOCKED (player)** |
| A2 | **The objects**: with **K** off/on, do the mug, the forms, the keyboard and the wood change -- and does the console print `[HR//0D] the lamp's light baked N surface(s): ...## B. Closed this round (v130.7) -- and what the player has now confirmed

**Confirmed by his eyes (DONE (seen)):** text readable · F/tap swaps the desk monitor's card · the menu's
monitors switch on/off. These three are closed and come off the board unless he reports a regression.

| # | Item | State | Why it was happening |
|---|---|---|---|
| B1 | **Text became hard to see again** (v130.6) | **DONE (seen)** | `LetterView` recoloured the SHARED cached palette dictionary, so building the letter turned every other view's text near-black. It gets its own copy now. |
| B2 | **The desk monitor never changed on F/tap** (v130.6) | **DONE (seen)** | Three objects answered to "the monitor": the room's light, the card on the glass, the menu's cluster. All three are wired; OFF draws a dead tube. His console shows `MonitorScreenView:set_Lit`. |
| B3 | **The menu's monitor cluster did not turn on** (v130.6) | **DONE (seen)** | It was painted once and frozen. Now live at 12 fps, switchable by click or **M**. |
| B4 | **Every light must change the objects around it** (BUG-047) | **DONE (gated)** | The bake moved 57 % of the desk's pixels and was NEVER DRAWN: `Bind` swapped `sr.sprite` for a sprite around the lit texture, and the monitor / the applicant / the menu all re-assign that slot, orphaning it silently. `Part` now carries its renderer and `Upload` re-attaches on every frame; `Bind` prints how many surfaces it lit, by name. **This is the fix I have been failing to make for four rounds.** |
| B5 | **K / tap felt random** (BUG-048) | **DONE (gated)** | One click reached `DispatchPointer` twice (legacy `mousePresent` + Input System), so a toggle flipped on and straight back off. A 0.12 s press debounce at the router's front door. |
| B6 | **The lamp's halo covered everything** | **DONE (gated)** | 96x120 of four solid warm bands (a second, smaller lamp) is now 64x88: three steps, and only 4 of every 16 rim cells filled. Gated: `the_lamp_itself_lights_up`. |
| B7 | **The menu's MAIN monitor must light the objects around it** | **DONE (gated)** | The tube's source sat in the middle of the GLASS, 98 px above the desk. Now two sources: a wash laid flat on the wood (+1.96 steps on the keyboard, +1.23 mouse, +1.78 forms, +1.30 cup, tube alone) and a short glow on the bezel. The menu re-lights its room at 6 fps so it is drawn, not only computed. Gated: `the_main_monitor_lights_the_menu_desk`, `menu_switch_agrees_with_the_rig`. |
| B8 | **Applicant frames / ART PIPELINE** | **DONE (gated)** | `extract_frames.py --check` runs on every build and compares pixels; the art gate prints `ART PIPELINE OK` with no `(could not run)` on my run. |

## C. Next, in order (smallest first)

| # | Item | State |
|---|---|---|
| C1 | **The props, if §A2 is still "no".** The next step is NOT a parameter: it is a one-pixel dump of the mug with the lamp on and off, read from the player's own screenshot, plus the `baked N surface(s)` line to see which renderer the light thinks it reached. | **NEXT** |
| C2 | **Game-time clock wording** (hands vs `RoomClock` vs the HUD minute, on screen). | **NEXT** |
| C3 | **The clock on the menu screen** (`menu/clock.png` does not exist yet). | **NEXT** |
| C4 | **More outfits + hair.** Six looks, verified 36-48 % of pixels differ per pair. | **NEXT** |
| C5 | **P6 content:** the remaining 5 of 8 items. | **NEXT** |

## D. Standing rules added this round (orders/09)

- H14 a file that exists is not a file that is current
- H15 a control with no acknowledgement reads as a dead control
- H16 a light under one ramp step is not a light
- H17 two lists of one screen will disagree, and the player presses the one he can see
- H18 a shared cache is a write path nobody reviewed (BUG-046: one view's ink recoloured the game)
- H19 a bake that depends on an import flag is not a bake (BUG-040: three rounds of the same report)
- H20 "it works" and "it looks like it works" are one requirement -- and the second one is the player's
- **H21 a lit texture is not a lit screen** (BUG-047: 57 % of the desk was baked and never drawn; a bake must
  name the renderers it landed on, out loud)
- **H22 measure the complaint in the player's geometry** (BUG-047's menu half: a light's source belongs where
  the light LANDS, not in the middle of the thing that emits it)
- **H23 one press must be one event, whichever of the two input systems delivers it** (BUG-048)
