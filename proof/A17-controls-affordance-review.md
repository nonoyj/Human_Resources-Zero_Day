# A17 - touch-first diegetic action props (v137 source candidate)

## User direction

The user says this is an Android phone game and wants Letter, Alerts, Help, Inbox, and every action to read as visibly clickable in-world objects; keyboard prompts must not be the primary route.

## Change made

The shared `ObjectPlate` painter now places a compact, pixel-art prop next to its unchanged action label where the current authored rectangle has measured spare room. The silhouettes include paper/file, alarm bell, open manual, mail tray, approval/rejection stamp, containment shield, close latch, page-turn arrows, forward lever and clipboard-lower control. Larger plates receive a 2x pixel-art prop when its actual object rectangle and label margins permit; compact upper-right plaques get a smaller 4-7 px form. The prop has a contact shadow and lit face. The resting state visibly shows the object; hover lifts it, press depresses it, keyboard focus remains separate, and disabled controls remain visible and muted.

The large night-answer rows keep their existing paper-card treatment and text raster. The flat hint row gets a manual silhouette without a plate; readings and explanatory Field Manual prose remain noninteractive. Existing menu CRT rows, applicant brackets, actual clipboard prop/selection, walk anchors and prompt surfaces retain their own interaction semantics. No keyboard binding or keyboard-only requirement was added.

No hitboxes, labels, action meanings, input timing/routing, page ownership, gameplay/reward/inspection behavior or Field Manual meaning changed. No Android build or signing was performed.

## Evidence and gates

`dotnet run --project tools/CoreTests -c Release` - **ALL TESTS PASSED**, including 19 prop/label cases, constrained-label cases, distinct pointer rasters, and passive-reading distinctions.

Offline shared-painter output on a 480x270 source canvas. `RenderDump` uses the menu room as the backdrop; it is not a composite of the photographed applicant desk:

- `proof/A17-control-painter-idle.png` - Letter, Alerts, Help, Inbox, Approve, Reject and Contain in idle/disabled states.
- `proof/A17-control-painter-alerts-open.png` - Alert panel and its close latch.
- `proof/A17-control-painter-letter-open.png` - page exit and turn controls.

These are offline source-painter renders, not Unity Editor screenshots or target-phone evidence. The 12 px top-right plaques and all device-scale hit targets still need measurement in the real Unity render. Do not treat the image from before this pass as acceptance evidence.
