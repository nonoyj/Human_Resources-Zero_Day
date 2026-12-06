# v151 -- Full handled-stamp swing: research and implementation record

## User request and preserved behavior

The user asked for **"the full stamping animation when approve or reject is clicked where the stamp swings to stamp the button like an actual stamp"**, and specified that both verdicts keep their existing meanings and scoring. This is limited to the visual feedback and its art. `DecisionInputController` still commits the same `Decision.Approve` / `Decision.Reject` through the existing session/scoring route; the current 74x24 hit rectangles, printed words, input routing, persistent verdict mark, and stamp-completion/debrief callback are unchanged.

## Findings from primary/practitioner sources

1. **A conventional mounted hand stamp has a handle, wooden mount/block, and rubber die; it is a separate tool used with a pad.** The StampMaker's product specification identifies its wood hand stamp body, rubber die, separate pad, and a 31/4x11/4x21/2 inch body. The new sprite therefore shows a turned wood handle, collar, block/platen, rubber die, and a compact redundant verdict mark--not an independent word overlay. [The StampMaker, Wood Rubber Stamp](https://www.thestampmaker.com/Products/Wood-Rubber-Stamp-L3-x-H5__I-WH3X-prd-5.aspx)
2. **For a crisp real impression, the tool contacts evenly and lifts straight; rocking/sliding during contact risks smearing.** Rubber Stamp Champ's illustrated instructions say to press lightly onto a separate pad, lift straight, and press straight down/up on the receiving surface without rocking. Woodruff & Co likewise recommend firm even pressure and a straight lift, warning against side-to-side movement. This informed a swing *before* contact, then a flat die, one compressed contact, and a small straight lift/settle; no repeated rocking or sideways wobble is used during the impact. [Rubber Stamp Champ, How to Use Your Hand Stamp and Ink Pad](https://www.rubberstampchamp.com/how-to-use-your-hand-stamp) - [Woodruff & Co, Perfecting your stamping technique](https://woodruffandco.com.au/blogs/news/perfecting-your-stamping-technique)
3. **Interaction-triggered motion should be purposeful and user-disableable when non-essential.** W3C WCAG 2.2 SC 2.3.3 (Level AAA) says motion animation triggered by interaction can be disabled unless essential; its guidance notes vestibular discomfort and recommends avoiding unnecessary motion or respecting a reduced-motion preference. The stamp flourish remains one short user-triggered event, not ambient/looping motion, and the existing `reduceMotion` code path still skips it and invokes the same completion callback. The component flag is not currently wired to an in-game/OS preference; that limitation remains open and is not described as a player-facing setting. [W3C WAI, Understanding SC 2.3.3](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html)

## Concrete design choices

- Two dedicated 40x56 point-filtered pixel-art sprites (`handstamp_approve`, `handstamp_reject`) use the existing game palette and differ by redundant verdict mark plus the already-established teal/red accent. The old 56x20 verdict imprint assets remain untouched.
- The runtime hierarchy animates a parent pivot and child sprite as **one handled object**. The die face starts raised and tilted, anticipates briefly, follows an inward/downward arc while rotating flat, gives one restrained compression at contact, then lifts a fraction and settles. The animation uses unscaled time and ends once; no repeated bounce or rocking occurs on contact.
- The transient art may extend beyond the control plate while moving, as a physical tool must, but its target remains the existing target center and the click/hit bounds never move or grow. Labels, scoring, meaning, routing, and the existing completion/debrief callback are untouched.
- `StampMotion.SampleSwing` is deterministic and headless-testable. Tests cover APPROVE and REJECT separately, anticipation/arc/flat contact/follow-through, screen bounds, the unchanged 74x24 verdict targets, sprite choice, callback exactly-once behavior, cancellation, reduce-motion bypass, and the same verdict routing path.

## Validation boundaries

This work must be reported as source/offline evidence unless the user's new v151 HANDOVER explicitly confirms apply/build/tests. The offline swing preview is not Unity rendering, sprite import proof, device-scale/touch behavior, audio proof, or a first-time-player comprehension test. `check_menu_copy` remains **UNCHECKED** unless the user's own HANDOVER output says it passed.

## Source links

- [The StampMaker -- Wood Rubber Stamp](https://www.thestampmaker.com/Products/Wood-Rubber-Stamp-L3-x-H5__I-WH3X-prd-5.aspx)
- [Rubber Stamp Champ -- How to Use Your Hand Stamp and Ink Pad](https://www.rubberstampchamp.com/how-to-use-your-hand-stamp)
- [Woodruff & Co -- Perfecting your stamping technique](https://woodruffandco.com.au/blogs/news/perfecting-your-stamping-technique)
- [W3C WAI -- Understanding WCAG 2.2 SC 2.3.3 Animation from Interactions](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html)
