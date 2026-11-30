# ORDER 10 -- THE INTERFACE STANDARD (v130.31, revised v130.32)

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
| the WAY OUT | the control band, **left-most** of the group | the band is the only part of a sheet that carries no copy |
| the TURNS (PREV / NEXT) | the control band, right of the exit | reading order left to right, and it is where a thumb already rests |
| the flag tabs | the sheet's left gutter, x 14, **24 x 20**, from y 46 | they refer to the prose beside them, so a tab lines up with a line |
| the stamp rack | **not on a page at all** | a stamp is a desk action; a page owns the screen (v130.32) |

`HudRules.ControlRow` holds the band: `Y = 232`, `H = 26`, `Right = 464`, `Gap = 4`, and `BandFor(label)` = 6 px per
character + 10 px of margin. The widest label the game has is CLOSE FILE (70 px). `HudRules.TapMin = 20`: **no target
in this game is smaller than 20 px on either axis.**

**Measured, not chosen.** The sheet is 12..468 x 12..258. Its printed copy stops at y 220 (row 10 of the page's 11-row
budget, `HelpPage.Rows`); the band is the sheet's bottom margin, 232..258, inside the frame. The widest group the game
draws (CLOSE FILE 70 + 4 + PREV 74 + 4 + NEXT 74 = 226 px) starts at x 238, well inside the sheet.

### Why the band is 26 px and not 12 (v130.32, BUG-127)

The v130.31 band was 12 px tall, and the page printed its controls' names in 2x type (20 px of glyph) in the row directly
above it. The player sent a photograph: *"unclickable text prev and next while also having an actual button"*. He pressed
the word, because the word was bigger and it was where his eye already was. **A control that a line of type can cover is
not a control.** The band is now the stamp rack's own height plus its frame, it carries nothing but its own labels, and
the page prints no copy of its controls anywhere.

**The corner was tried and rejected.** CLOSE at the paper's top-left (16,16) put the plaque through the letterhead --
"CLOSE FILE  LETTER  MARIA SANTOS" -- which is the exact fault in the player's second screenshot. The page has 10 px of
spare height in its whole 11-row budget. There is no free corner at 2x type. The player was not asking for a corner; he
was reporting an empty screen (BUG-120).

## 3. A control's words are its own, and they fit

* Every label is measured against the plate it sits on: `type width = cells x 5 x scale`, and it must clear the frame by
  2 px either side. Gate: `EveryControlLabelFitsItsBand`. It failed first on ALERTS (30 px of type in a 32 px plaque,
  touching its own border), which is why the plaques are 38 px now.
* A control that has a name prints it. The five flag tabs printed a numeral -- and then a truncation, `MON~` -- for
  versions. They now print their flag's own three-letter name, complete: **MON / PRE / TEM / REF / SIG**, chosen to be
  unmistakable at three letters. Gate: PageTests.EveryFlagTabPrintsItsName, which fails on a digit, on a `~`, on a label
  too wide for its tab, and on two flags sharing a word. The page's prompt row still names the flag in full while a
  finger is on a tab.

## 4. A page prints NO copy of its controls (v130.32)

This rule has now been wrong twice in the same direction and is written the hard way round.

* v130.30: the pages printed `X DESK   A PREV  D NEXT` -- keys, directly above three real pads. Standing order 42
  (a key is a shortcut, never a control). Gates caught it.
* v130.31: both pages were corrected to print the PADS' names instead, `CLOSE   PREV   NEXT   1/2`. Still a row of 2x
  type, 20 px of glyph, directly above three 1x pads. The player: *"unclickable text prev and next while also having an
  actual button."*
* v130.32: **the row is gone.** A page prints its content, its headings, and its sheet number. The only words about its
  controls are ON the controls.

The sheet number rides the rule under the letterhead (`--------------- 1/3`) on the letter, and the heading row on the
help page -- never a line of its own, never in the band, and never at the cost of a title (the first draft of this fix
cut "MARIA SANTOS" to "MARIA SANT"; a page number may not eat data). Gates: `letter_prints_its_buttons_as_words` (a
fixture **and** sixty generated letters), `help_copy_is_a_second_set_of_buttons`, and
`sheet_number_ate_the_letterhead`.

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

## 6. A page owns the screen (v130.32)

* **No desk object draws or accepts a press while a full-screen page is up.** Not greyed -- absent. APPROVE, REJECT and
  CONTAIN were on the letter's object list until v130.32 and printed over the sheet's prompt and control rows; the
  player reported it three times ("contain, reject, and approve is still visible in the Letter tab"). `HudRules.Objects`
  returns a page's own controls and nothing else for the letter, the help page and the night alike.
* **The press path swallows what the page does not take.** `GameInputRouter` returns before the desk when
  `HelpVisible || LetterOpen`: a press on a sheet of paper is a press on paper, not on the monitor's power switch or the
  applicant behind it. The keys are the page's own too -- A/LEFT is PREV on a page, and must never also be APPROVE
  (that stamped the applicant, BUG-130).
* **A page is the size of a sheet.** 456x246 at (12,12), with the desk visible around it. Gate:
  `TheSheetIsASheetNotTheScreen` paints into a cleared buffer and asserts the painted extent IS the sheet's rect.

## 7. The rules, in the form to check against

1. A page is composed: content first, its own controls last, through `PageSurface.Compose`.
2. A page's objects are its own controls: exit left-most on the band, turns after it, flags in the gutter. No desk pad
   on a page, ever, and the press path swallows what the page does not take.
3. A label fits its plate with 2 px either side; a control with a name prints it; no target is under 20 px.
4. A page prints no copy of its controls -- content, headings and the sheet number only.
5. Every printed pair clears a 3.0 contrast ratio (4.5 for body copy); dead controls stay grey in FILL and readable in
   WORDS.
6. A page is painted at its own sheet's size and leaves the desk visible around it.

## 8. TYPE IS MEASURED AT THE PITCH IT IS DRAWN AT (v130.33, BUG-135)

A font has a **cell** (the glyph: 5x7) and a **pitch** (the pen's step). In this game there are exactly two:

| Step | Value | Where | The constant |
|---|---|---|---|
| prose on a page | 5 + 2 = **7 px** | the letter, the help page | `IGlyphSource.Pitch` |
| a label on a plate | 5 + 1 = **6 px** | stamps, plaques, answer rows, tabs | `HudRules.ControlRow.LabelPitch` |

`ControlRow.BandFor` sizes every band from `LabelPitch` (6 px a character + 5 px either side), so a label painted
at any other step overflows its own frame: at 7 px, `CLOSE FILE` is 69 px of type in a 70 px plate. The reverse is
the bug that shipped eleven versions -- every painter stepped by `CellW` (5), so at 2x the letters touched and the
player read `CLQSE FILE`.

**The rule:** a painter and the gate that checks it must read the SAME constant. If a label's box in a test is
measured at 5 px a cell and the painter draws at 6, the test will call the painter's own ink a second copy of the
words (it did, in `NightCardTests`).
