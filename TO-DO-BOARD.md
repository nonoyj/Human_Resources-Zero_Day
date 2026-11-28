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

| # | Item | State |
|---|---|---|
| A1 | Run the **v130.6** paste, send `gate-v130.6.log` | **BLOCKED (player)** |
| A2 | **Text**: is the debrief / read-out / HUD text readable now? (This is the one I got wrong three times.) | **BLOCKED (player)** |
| A3 | **In game**: press **F** / tap the glass -- does the monitor's PICTURE go dark and come back? | **BLOCKED (player)** |
| A4 | **Lamp**: does the shade now have a visible warm halo of its own when it is on? | **BLOCKED (player)** |
| A5 | **Menu**: click the six monitors (or **M**) -- do they go dark and come back? | **BLOCKED (player)** |

## B. Closed this round (v130.6) -- gated, not yet seen

| # | Item | State | Why it was happening |
|---|---|---|---|
| B1 | **"Text became hard to see again"** -- the debrief body was `#14100c` on a `#131926` panel, a 0.03 luma gap | **DONE (gated)** | `LetterView` recoloured its OWN copy of the palette... except it was THE shared cached dictionary. Building the letter turned every other view's text near-black for the whole run. His screenshot measured it; no gate could see it because the gates read the palette FILE. |
| B2 | **The monitor never changed on F/tap** | **DONE (gated)** | Two objects: `ScreenLight` (the room's light) and `MonitorScreenView` (the card ON the glass). The switch only told the first. The second also had no `Update`, was never given the run (`shift` was `null`), and never refreshed. All three fixed. |
| B3 | **The menu's monitor cluster "does not turn on"** | **DONE (gated)** | The cluster was painted once and frozen: `Update` only repainted when a transient was moving. It is live at 12 fps now, switchable by click or **M**, and OFF draws a dead tube. |
| B4 | **The lamp itself now lights up** | **DONE (gated)** | A 96x120 halo of `amber_4/3/2` behind the shade, 0.45 luma over the wall (measured). The old "on" state was one ramp step of the fixture's own tint. |
| B5 | **The light bake depended on a Unity import checkbox** | **DONE (gated)** | `GetPixels32` throws unless Read/Write is enabled, and that flag lives only in a `.meta`. The pass now falls back to the published PNG under `Resources/Art/Kit` and says so if both fail. This is the third round this flag was "fixed" -- so the pass no longer depends on it. |
| B6 | **ART PIPELINE printed no verdict on your machine** | **DONE (gated)** | `make_menu_room.py` still imported Pillow at the top; the Traceback made the gate call `D`, which stops the suite before `ART PIPELINE OK`. It now prints `SKIP` and passes. |
| B7 | **Applicant frames can never go stale again** | **DONE (gated)** | `extract_frames.py --check` is now part of the art gate on every run, and it compares PIXELS. Proven to bite: I corrupted one frame, the gate failed, I restored it, it passed. |
| B8 | **Paste honesty (mine)** | **DONE (gated)** | The in-bundle paste printed `[ok] sha256 matches` on a run where no hash was compared. One branch per outcome now. |

## C. Next, in order (smallest first)

| # | Item | State |
|---|---|---|
| C1 | **Your three light reports, verified.** Every light now measures at least one full ramp step on the thing it exists to light (keyboard +3 steps, mouse +3 when the tube switches). If your eye still says no, the next step is a per-pixel dump of one prop with the light on and off -- not another parameter. | **NEXT** |
| C2 | **Game-time clock wording** (hands vs `RoomClock` vs the HUD minute, on screen). | **NEXT** |
| C3 | **The clock on the menu screen** (`menu/clock.png` does not exist yet). | **NEXT** |
| C4 | **More outfits + hair.** Six looks, verified 36-48 % of pixels differ per pair. | **NEXT** |
| C5 | **P6 content:** the remaining 5 of 8 items. | **NEXT** |

## D. Standing rules added this round (orders/09)

- H14 a file that exists is not a file that is current
- H15 a control with no acknowledgement reads as a dead control
- H16 a light under one ramp step is not a light
- H17 two lists of one screen will disagree, and the player presses the one he can see
- **H18 a shared cache is a write path nobody reviewed** (BUG-046: one view's ink recoloured the game)
- **H19 a bake that depends on an import flag is not a bake** (BUG-040: three rounds of the same report)
- **H20 "it works" and "it looks like it works" are one requirement** -- and the second one is the player's
