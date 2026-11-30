# ORDER 10 -- THE INTERFACE STANDARD (v130.31)

The player asked for this on 2026-12-03, in the same message as four bug reports:

> "Run a full standardization through out the game interfaces and make it a rule"
> "Study color contradiction and text alignment and color harmony for texts and backgrounds for games"

So it is a rule, in this folder, and every line below is either a measured number or an executed gate.

## 1. A full-screen page is CONTENT; its controls are OBJECTS

The order is fixed and there is one place that enforces it: `PageSurface.Compose` (Game/Desk/PageSurface.cs).

```
content        the page's own surface (paper, card, panel)
then           ObjectPlate.DrawObjects -- every control HudRules answered for that page
```

`GameHudObjects.PaintPage` is the only function that paints a page, and it is a function (it was a branch inline in
`Paint` until v130.31, and that is exactly why BUG-120 shipped: the help page's three controls were drawn by the rules,
asserted by three gates, and painted by nobody, because the branch returned early).

**Do not add a page anywhere else.** A new full-screen screen calls `PaintPage`, which composes; if it paints its own
surface and returns, its controls are invisible and no rules test can see it.

## 2. Where a page's controls live

| what | where | why |
|---|---|---|
| the WAY OUT | the control row, **left-most** of the group | the row is the only band on a full-screen page that carries no copy in any state |
| the TURNS (PREV / NEXT) | the control row, right of the exit | reading order left to right, and it is where a thumb already rests |
| the flag tabs (1-5) | the paper's left spine, x 6, 13 px wide | they refer to the prose beside them; the row is 200 px away from it |
| the stamp rack | unchanged, y 240 h 24 | read-flag-stamp is one gesture; a stamp is not a page action |

`HudRules.ControlRow` holds the row: `Y = 240`, `H = 12`, `Right = 464`, `Gap = 4`, and `BandFor(label)` = 6 px per
character + 10 px of margin. The widest label the game has is CLOSE FILE (70 px).

**Measured, not chosen.** The paper is 12..468 x 12..258. The prose's last row ends at y 232. The row starts at y 240,
6 px above the paper's bottom edge, and the widest group the game draws (CLOSE FILE 70 + 4 + PREV 74 + 4 + NEXT 74 =
226 px) starts at x 238, well inside the paper's left inset at x 20.

**The corner was tried and rejected.** CLOSE at the paper's top-left (16,16) put the plaque through the letterhead --
"CLOSE FILE  LETTER  MARIA SANTOS" -- which is the exact fault in the player's second screenshot. The page has 10 px of
spare height in its whole 11-row budget. There is no free corner at 2x type. The player was not asking for a corner; he
was reporting an empty screen (BUG-120).

## 3. A control's words are its own, and they fit

* Every label is measured against the plate it sits on: `type width = cells x 5 x scale`, and it must clear the frame by
  2 px either side. Gate: `EveryControlLabelFitsItsBand`. It failed first on ALERTS (30 px of type in a 32 px plaque,
  touching its own border), which is why the plaques are 38 px now.
* A control that has a name prints it. The five flag tabs printed a numeral and nothing else for 26 versions; the page's
  **prompt row** now names the flag the player is on (`1 ASKING FOR MONEY / FEES`) at no cost to the row budget, and
  goes back to `> FLAG WHAT IS WRONG` when he lifts off.

## 4. A page's printed rows name its PADS, never bare keys

Standing order 42, applied to copy. The letter read `X DESK   A PREV  D NEXT  1/3` and the help page the same, directly
above (v130.31) three pads a thumb can press. Both now read `CLOSE   PREV   NEXT   1/2`. The keys are still honoured;
they are simply not what the page promises. Gate: `PagesNameTheirPadsNotTheirKeys`, which fails on `A PREV`, `D NEXT`
or `X DESK` anywhere in a page's copy, and fails the other way if a pad exists that the copy does not name.

## 5. Colour: the study, measured

Method: WCAG relative luminance and contrast ratio (`(L1+0.05)/(L2+0.05)`), computed over every pair the game
actually prints -- not a sample. Gate: `DeskReadTests.EveryPrintedPairClearsTheFloor` -- **95 pairs measured, worst
3.13** (REJECT idle: `void` on `amber_3`).

### What was wrong, and what it cost

| pair | before | after | note |
|---|---|---|---|
| a DEAD control's words on its own fill | `steel_3` on `steel_0` = **2.10** | `muted` on `steel_0` = **4.48** | the one control whose words explain WHY it is dead was the only unreadable one |
| ...and on its own 1 px border | **1.79** | **4.48** | the border is the same pair on the frame |
| the letter's secondary ink | `paperdim` on `paper` = 3.99 | unchanged -- **deliberate** | it is below 4.5 for body copy on purpose: title and prompt are `warn`, the way out is `muted`; hierarchy, not a fault |

### What the study says about harmony (and what the game already does)

* **Two temperaments, one ink rule.** The tube and the room are dark and cold; the letter and the help page are cream
  paper with dark ink. That is not a contradiction, it is a deliberate material change, and it is why `LetterView.
  PaperInks` remaps the letter's six ink keys instead of the page reaching into the palette and recolouring the game
  (BUG-046). **One surface, one ink set, remapped at the surface, never in the shared palette.**
* **Ink goes the opposite way from the fill.** Not "bright pads get dark ink" -- measured per state. The stamp pads are
  the only objects whose fill is bright enough to need dark ink in every state, and that is why they are on the list.
* **One temperature per meaning.** Cold = the player's own tools (approve, continue, the board). Warm = the applicant's
  pressure and the alarm (reject, warn, amber). A warm control is never a neutral one.
* **Alignment: every page's type starts at the same x.** The paper's inset is 8 px, so type starts at x 20 at 2x and x 8
  at 1x; the hint row, the prose, the title and the rule all share that edge. A page whose rows start at different x is
  the "untidy" the player reported across three rounds.
* **Nothing prints on nothing.** Every reading has a band behind it (`DrawReadBand`) sized to its own longest line --
  never a fixed panel, which was the retired greeting chip that cut the day line in half.

## 6. The four rules, in the form to check against

1. A page is composed: content first, its own controls last, through `PageSurface.Compose`.
2. The way out is the first control on the control row; the turns follow it; nothing else moves.
3. A label fits its plate with 2 px either side, and a control with a name prints it.
4. Every printed pair clears a 3.0 contrast ratio (4.5 for body copy); dead controls stay grey in FILL and readable in
   WORDS.
