# 96 -- THE EMAIL SCREEN (docs/95 row A32)

**His words:** *"make it like a real email screen but above all it works."*

This file records what was built, what was **measured and refused**, and why the refusal is the important part.

---

## 1. What was actually wrong

Not the wording, and not the pagination. The mail was **one stream of rows painted in one ink**:

```
INBOX 1/1 1/2
FROM  Regional Recruitment
      recruitment@company-hr.example
SUBJ  QUOTA TRACKER - WEEK 47

THE TRACKER IS UPDATED EVERY SHIFT...
```

Every row arrived at the painter as a string, and the painter chose its colour by matching the START of that
string (`"PRESS "`, `"ADDR"`). So the sender, its address, the subject and the body were the same pale text, and
the screen read as prose. His screenshot of the tube shows exactly that.

Two things were also true and worth saying plainly:

- **The structure was already there.** `FROM` / `ADDR` / `SUBJ` were labelled and aligned. What was missing was
  any reason for the eye to see them as a block.
- **The ink ladder already existed.** The tube has three ranks of type -- dim, text, signal -- the same three the
  applicant's card uses. The mail used one of them.

---

## 2. What was tried, ported, measured, and REFUSED

The obvious mail-client layout was built in full: a title bar, a rule, a **fixed header block** with a label
gutter, a second rule, then the body.

```
 0 INBOX 1/1 1/6        1 --------------
 2 FROM Operations Desk
 3 ADDR ops.desk@company-hr.
 4 SUBJ ACTION REQUIRED: quo
 5 --------------
 6 ..body..              7 ..body..          8 --------------
 9 PRESS REFUSE         10
```

It was ported faithfully to Python and run against the shipped content **before any C# changed**. It is worse,
twice:

| Failure | Measured |
|---|---|
| The address loses its domain tail | `ops.desk@company-hr.` -- 20 columns, cut at the dot |
| Paging collapses | a 12-line email pages in **6 sheets** instead of 3 |

The second is a stutter. The first is **fatal**, and no restyling fixes it: a 5-column gutter plus a 35-character
address does not fit in 25 columns, and the tail of the domain is precisely where the tell lives
(`company-hr.examp1e`, one character swapped). The layout would have hidden the one thing the player reads the
header *for*.

`MailScreenTests.No_emails_address_loses_its_domain_tail` exists to keep that layout refused.

---

## 3. What shipped

Continuous wrap (unchanged, because it is what lets an address span two rows and stay whole) plus the two things
the glass can afford:

1. **A rule under the heading**, so the screen has a top edge the way a mail pane does.
2. **A rank on every row** (`RankHeading` .. `RankAnswer`), assigned where the row is *built*. The painter maps
   rank to ink in one function, `InboxGlass.InkFor`. There is no string matching left in the renderer.

```
 0 INBOX 1/1 1/2          <- dim
 1 ---------------------- <- dim  (structure, not copy)
 2 FROM  HR IT Support    <- text
 3 ADDR  hr-it@company-hr-  <- signal  (the address is where the tell lives)
 4       support.example
 5 SUBJ  Your session     <- text
 6       credentials expire
 7
 8 Our records show your  <- text
 9 PRESS REFUSE           <- signal  (the only row he must act on)
```

**Four distinct inks, where there was one.**

---

## 4. Two defects found while porting, and fixed

Both were caught by running the layout as a script and reading the output, which is the only compiler this
sandbox has.

- **The screen grew a row when answered.** `PaintedAnswerLines` drops the blank in the unanswered block, so the
  screen was 10 rows unanswered and 11 answered -- the mail shifted under the player's eye the instant they
  judged it. The block's own comment had warned about this since v130.50; nothing enforced it. It is now always
  `AnswerRowsReserved` rows.
- **Two budgets for one number.** `SheetCount` paginated with `GlassContentRows` while the painter laid out with
  its own copy of the sum. They agreed at 7 by luck. `GlassContentRows` now delegates, so there is one budget.

Verified after the fix: **all 15 shipped emails, every sheet, in both answer states, emit exactly 11 rows.**

---

## 5. What is deliberately still not built

**A list of the day's mail.** Three emails, a three-item list, on a glass that would then give two rows to the
body. `A`/`D` and PREV/NEXT already turn through the day. A list here is a table of contents for a three-item
booklet, and it costs the mail its reading room.

If the day grows past three emails, this is the place to notice that the arithmetic has changed.

---

## 6. Gates

`tools/CoreTests/MailScreenTests.cs` -- 7 gates, wired into `Program.cs` and into the `.csproj`'s `<Compile>`
list (a test file that is not listed is never built; `check_project_files.py` now enforces that too).

| Gate | Refuses |
|---|---|
| `The_screen_has_a_rule_under_its_title` | the rule row disappearing |
| `Every_row_carries_a_rank` | a row with no rank, or an unordered ladder |
| `The_mail_is_painted_in_four_inks_not_one` | the ladder collapsing back to one ink |
| `The_screen_fills_the_glass_exactly` | overflow, or the answer row drifting |
| `The_paging_budget_did_not_shrink` | the refused header block coming back |
| `The_body_is_reachable_by_turning` | copy vanishing instead of paging |
| `No_emails_address_loses_its_domain_tail` | the fatal flaw of the refused layout |
