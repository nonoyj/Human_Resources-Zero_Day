# MP-07 + MP-09 source audit and bounded change

Date: 2026-11-25 (workspace task date)

## Added monitor appearance fix -- lower bezel was covered by the live glass

The attached desk screenshot showed the tube nearly flush with the monitor's bottom edge, making the lower bezel appear absent. Source tracing now establishes a concrete geometry mismatch: `desk_layout.json` authors the live glass as monitor-local `(x=20, y=9, w=175, h=116)` in bottom-left/y-up coordinates, but `MonitorScreenView` creates a centre-pivot sprite and left its child transform at local zero. At 200x143 art size, the centered sprite therefore began at `(12,13)` top-left pixels, while the authored rectangle begins at `(20,18)`. The overlay was 8 px too far left and 5 px too low, covering the control-strip/lower bezel. This matches the screenshot symptom; no Unity runtime reproduction was supplied.

The source patch positions the child renderer at the centre-pivot offset computed from the authored rect and monitor art dimensions, on both initial construction and saved-scene healing. With 16 PPU, the current offset is `(0.46875, -0.28125)` local units. A `MonitorScreenTests` regression checks that the resulting sprite bounds exactly recover the layout rect. An offline art composition was rendered to `art/monitor_glass_corrected_preview.png`; it confirms a lower bezel strip remains visible in the corrected alignment. It is an offline structural preview, not a Unity screenshot.

**v176 source gates and user HANDOVER:** CoreTests (`ALL TESTS PASSED`), Editor/Player CompileCheck (0 warnings/errors), Test-ArtPipeline, publish/twin, fresh-install, document/source gates, and agent-side `check_menu_copy --require` passed. The user then confirmed original-project apply/build at clean `ba6c73d` (1,997 manifest files) and supplied approved Credits/live-monitor captures. This proves visual review for MP-07/BUG-284, not device QA. User-side `check_menu_copy` remains explicitly UNCHECKED. MP-09 still has no full Unity route recording; the hotspot acknowledgement gap remains a source observation, not a user-confirmed defect.

## MP-07 -- Credits wording and names

### Change made

The Credits screen now reads the canonical tagline from `MenuScreenText.CreditsTagline` and paints all four canonical names on their own lines. It uses the existing CRT `Centre`/bitmap-atlas renderer, the existing `BACK` row, and the normal footer. The Credits divider and `BACK` row are moved down only on Credits; pointer hit testing uses that same row top. No other menu screen geometry was changed.

Exact source copy:

- `Assisted by Arena AI Agent`
- `Madredano, Ilczar June;`
- `Amarante, John Kyle;`
- `Arabaca, Monica Sophia;`
- `Dela Cruz, Jrome.`

The monitor font is an uppercase atlas, so the renderer normalizes characters to uppercase in pixels while preserving the supplied exact case and punctuation in the source strings. This matches the existing monitor face; if the request is for mixed-case pixels rather than exact copy, a lowercase atlas would be a separate scope decision.

### Layout bounds

The 480x270 canvas has a 228x152 glass with a 4 px tube inset; the body-copy area is 220 px wide. The four names are centered at `CreditsNamesTop` with a 9 px baseline step; the bottom of line four precedes `CreditsRuleTop`, which precedes the Credits-only `BACK` target at `CreditsPillTop`. The standard footer stays at its existing position. The new CoreTests check exact strings, atlas glyph availability, body-text width/center bounds, pixels emitted by the live `MenuView.Centre`/`DrawScaled` path, vertical bounds, divider and footer clearance, and BACK paint/hit-test alignment. These are deterministic headless raster/source checks, not a Unity Play screenshot.

### Remaining proof

- Run all repository gates on the resulting change.
- In the original Unity project, open Credits from the root menu and capture the entire glass at the supported landscape viewport. Verify tagline, all four names and punctuation visually, plus the visible BACK row/footer. Return screenshot and Unity Console/build result. `check_menu_copy` remains UNCHECKED until the user's HANDOVER explicitly reports a pass.

## MP-09 -- Action/decision feedback route inventory (source only)

### Shared HUD-object route

`GameInputRouter` routes canvas pointer-down to `GameHudObjects.Press`; the same component stores `Pressed`/held time, includes the press phase in its repaint signature, then `ObjectPlate.DrawObjects` paints the common clamped 120 ms press acknowledgement on **every enabled HUD object** (BUG-281). `GameHudObjects.Click` resolves the live `HudRules.Hit`, then `Act` routes the action. That preserves a clear separation between pointer receipt and completed state/result.

Mapped action groups and result owners:

| Route group | Mapped IDs/actions | Source acknowledgement / completed result |
|---|---|---|
| Main desk / decisions | `Letter`, `Flag1..5`, `Approve`, `Reject`, `Contain`, `Alerts`, `Help`, `Hint`, `Incident`, `PauseMenu` | Common enabled-object 120 ms plate movement; state changes/pages/panels update via `Act`. Approve/reject also go through `DecisionInputController.Commit` and `StampAnimator`, then the committed impression/debrief; existing stale-impression and callback guards are BUG-272/273/274. |
| Cover-letter controls | `PrevPage`, `NextPage` | Common HUD pointer acknowledgement; `LetterTurn(-1/+1)` produces the changed page. |
| Help controls | `HelpPage`, `HelpPrev`, `HelpNext` | Common HUD pointer acknowledgement; page open/close or page index change is the result. |
| Clipboard controls | `Clipboard`, `ClipboardClose`, `ClipboardFace`, `ClipboardFlip`, `ClipboardLower` | Common HUD acknowledgement. Toggle/close/page flip update the physical clipboard; face inspection produces the existing observation/callout; lower is intentionally a hold gesture with a 0.36 s physical lowering animation and raises on release. |
| Staff controls | `Staff`, `StaffClose`, `StaffPrev`, `StaffNext`, `StaffFire` | Common HUD acknowledgement; roster/page/selection/termination receipt is owned by staff state/page. |
| Inbox controls | `Inbox`, `InboxClose`, `InboxPrev`, `InboxNext`, `InboxAllow`, `InboxRefuse`, `InboxReport`, `InboxSimOpen` | Common HUD acknowledgement; existing mail/receipt/answer/simulation state is the committed result. |
| Incident answer / reason controls | `Answer1..3`, `Reason1..6` | Common HUD acknowledgement; answer outcome or reason selection updates the incident/debrief state. |
| Full-screen continuation | `Continue` | Common HUD acknowledgement; calls the existing transition owner for debrief/summary/ending. |
| Applicant evidence hotspots | `HotspotInteractor` artifact targets | Mouse hover can brighten the bracket; `OnPointerDown` only raises the artifact event. There is no dedicated touch-down/held animation in `HotspotInteractor`. A valid inspect opens the existing evidence callout after the action. |

The inventory above follows the currently declared `HudId` action switch in `GameHudObjects.Act` and the distinct applicant hotspot route in `GameInputRouter`. Disabled objects are not considered actionable; the shared visual acknowledgement is intentionally for enabled objects.

### Concrete gap found; no effect proposed or added

**Evidence hotspots have no explicit pressed/held state in their own route.** `HotspotInteractor` exposes only a hover outline (`SetHover`) and `OnPointerDown` immediately raises `Tapped(artifact)`; the router's outline update is conditional on `Mouse.current != null`, not a separate hotspot press state. A mouse can get the hover bracket, but the source has no dedicated touch-down/held acknowledgement for an evidence hotspot before the existing observation result/callout. This is source-backed, not a claim that users noticed a failure or that every phone lacks a Mouse device. Do not add an animation or change hit areas/results based on source alone.

### Evidence limitations / next check

No Unity runtime capture was supplied for MP-09. Source establishes route structure and intended 120 ms state, but cannot establish whether the acknowledgement is visible/noticed at actual device scale, whether every route completes exactly once in play, or how fast the result receipt arrives. Next authorized Play check: capture a short landscape recording that includes (1) one hotspot touch-down and its observation callout, (2) one ordinary openable HUD plate, (3) an enabled CONTAIN or incident answer plate, (4) Approve/Reject through stamp and debrief, and (5) a second applicant after the debrief. Keep `check_menu_copy` UNCHECKED. If hotspot acknowledgement remains a gap in the recording, propose an isolated touch-down-only affordance within the existing collider, then test input-down vs result frames, one action/one receipt, and next-applicant reset before changing behavior.


## 2026-11-25 image-only review update: MP-08/09/10

See `docs/mp08-mp09-mp10-still-image-review.md` for the still inventory and boundaries. Key MP-08 finding: screenshot `image-76.png` shows `SECURE 92` and three filled/two outlined pips; `image-75.png` shows ALERTS `SECURITY 67` / `SHAKY`, TRUST contribution 39 with raw value 92, and HUMAN RUIN 0. Source confirms the HUD text uses `BoardLine(m.Trust)` while pips use `m.Security`. The visible surface therefore pairs the trust band/number with security pips, while the panel gives security 67. This is screenshot + source evidence of a semantic mismatch, separate from the fixed shared-HumanRuin source path; no positive-loss or save/resume proof is present. MP-09 remains static-only; no feedback effect proposed. MP-10 page 3/4 and 4/4 stills show copy fit; actions remain unproven. The user later selected a bounded UI correction for MP-08; see `docs/v177-hud-security-display.md` for the uncompiled source candidate and gate blocker.
