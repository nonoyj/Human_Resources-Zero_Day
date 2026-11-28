# 04 -- IMPORTANT MEMORY: the player's words, verbatim

The player asked for this on 2026-11-28: *"put it in your most important memory that you HAVE to always check
before making response. In fact make a folder for it that you will always check and it will contain EACH AND
EVERY instructions I have given to you all this time."*

Newest first. Each line is quoted, not paraphrased, so it cannot drift.

## 2026-11-29 (v130.7 -- the list, and the window that closed)

- "Confirm if this is right the additions we are processing or will be making that is still missing" -> answered
  item by item in `docs/88-your-list-confirmed.md` (23 items, each BUILT / PARTLY / PLANNED / NOT STARTED, with
  the file that proves it).
- "The powershell automatically closes after pasting this command" -> BUG-049. The handover now runs in a
  window started with `-NoExit` and holds at the end with `Read-Host`. A paste has no file, so the paste hands
  step 4 to the handover FILE in that window; the handover re-launches itself if it is started any other way.
- "Don't forget to always update reading files when you receive important information you should always read
  before responding" -> this file, `orders/09`, the bug log and `docs/88` are updated in the same round as the
  information, never "later".
- The list itself, as the player wrote it (these are now the backlog of record):
  intro with backstory; HUD notes on every finding; evidence counter; notes that write every finding; lighting;
  **day->night by applicant position (first = morning, middle = noon, last = night, then clock out)**; the walk
  as a floor with AIs scattered, scaled by breaches; NPC interactions on the walk; NPCs unnamed until
  investigated at clock-in; trap emails (AI vs human) with difficulty and consequences; access requests
  (rooms, passwords, database) with the same judgement; room colour per breach; stamp animation + real stamp
  art; applicant conversation; per-day limited validations; more applicants per day; a clickable clipboard
  with the application form; emails live on the monitor; ALERTS explaining how security is measured; security
  percentage; a better HUD (research-backed); **drop face-clicking in favour of a clipboard with the ID that
  zooms beside the face, where tapping the face means "I spotted a difference"**; a menu button.

## 2026-11-29 (v130.7 round -- the drive split and the branch)

- "If its possible, only put files here that we are currently working on and the rest of very important files
  will be on the drive, create a new branch maybe called front end so error files we have will not merge with
  main instantly and you can compare both."
  -> `front-end` is the working branch; `main` stays at the round the player has run; compare with
  `git diff main..front-end --stat`. The Drive folder `HR-ZeroDay` is the archive (bundles, gate logs,
  copies of the living docs); the repo remains the source of truth.
- "I connected drive, create a folder for our files." -> `HR-ZeroDay/` with `bundles/`, `gate-logs/`,
  `living-docs/` and a `START-HERE.txt` that says which branch is which.
- "You forgot the powershell command. Did you not look at or read the MUST READ files? Always read those
  whenever you reply remember?" -> the four headings AND the paste block are mandatory in every reply, and the
  `orders/` checklist is walked before the reply is written, not after.

## 2026-11-29 (v130 round)

- "Keep the repo in undeletable memory."
- "What we talked about are non-deletable memories even if asked, unless there is a unnecessary part of it that
  needs to be updated/removed."
- "Redo a deep research" -- on texturing / the 16-bit style / colour harmony / hue / balance / contrast /
  saturation / lighting dynamics / game aspects, player needs, HUDs, UIs, overall look -- "and make it an
  instilled part of memory that always reminds you".
- Second research: "angles/perspective, how objects react with each other, hover for mobile, mobile-game user
  needs, interactions that keep it interesting, animation, natural placement of keyboard, mouse, clipboard,
  monitor-as-light-source, a person sitting behind a table."
- "Add multiple light source on the menu screen."
- "Don't forget about the monitor being able to turn on and produce light that affects the desk in front of it,
  its sides, the coffee cup, the keyboard, the mouse, meaning shadow intensity will increase on the side
  against the monitor once its turned on."
- "Also add multiple light source on the in game look and a clock on the wall that tells the player what time
  it is."
- "More features" / "add varieties of the applicant" / "implement everything we have discussed".
- "Also make a undeletable what we learned list that lists important things we encountered and should not do
  again which you check from time to time or when an error comes and you are looking for solutions."

## 2026-11-28 (v129 round)

- "Again, you did not give me the powershell command for extraction and making everything proper and providing
  you with the results you need."
- "For what you did it means what YOU did not mine, and what I will do is YOUR INSTRUCTIONS FOR ME of what to do
  including the powershell command."
- "I will not extract it because of what you did."
- "I agree with the new applicants look, kindly put them further back like they are sitting beside the table,
  they look like they are under the table with only the head visible."
- "Swap the coffee with the keyboard and mouse."
- "Also just a confirmation, we'll still change the computers display with the staffs we have talked about
  during the mechanics right?"
- "Remove the random monitors and servers underneath the table IN THE GAME version since thats only for the menu
  version."
- "I know we are smarter and better than this."
- "Refine the work, recheck everything, check for alignment, be systematic, be accurate, always take into
  accounts possible bugs and errors, put it in your most important memory that you HAVE to always check before
  making response."
- "I have said COPY what's in the menu art and just change things that's necessary for the game but you kept on
  making a totally different one which has the same vibes."
- "Don't forget we have a day night cycle still on pending, recheck what's on the to do list to see what's more
  to do and prepare for it rather than making things for today and not taking those into account."
- "I remind you to tell me the list of the phase we are in, the phases left, the steps in each phase, what's
  left to implement."

## 2026-11-28 (v128 round)

- "The windows does not look like to be the one in the menu."
- "our monitor is literally behind the table"
- "the objects are on the edge of the table and does not look like they are ON the table based on their angles."
- "You did not do the What you did, What I did, What's to expect, What's next pattern."
- "Fix everything first. Make sure everything is proper."
- "Remove unnecessary junk files from the workspace storage."

## Standing, from earlier rounds

- "The menu screen is approved -- it is the standard for everything else."
- "In-game art and applicants must be redone using the same layout and art as the ones in the menu."
- "Monitor on the right, applicant on the left, window behind the applicant."
- "The applicant must not look the same" -- repeated over four rounds.
- "No claim of 'it works' without a matching render or executed check."
- "Stop guessing and do something" -- about the lamp.
- "The HUD should not be displayed as text but rather as clickable objects."
- "Clicking the lamp in the menu must light the desk and papers, not the wall behind it."
- Do not rely on the player to push; the repo is `https://github.com/nonoyj/Human_Resources-Zero_Day`.
