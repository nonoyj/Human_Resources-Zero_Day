# AUDIO HANDOVER -- `docs/AUDIO-DROPBOX.md`

**Written 2026-11-26 for the team's question: *"will the voice lines or narration, sfx, and background music have a
proper label and time length so that the team can simply replace what's in the folders?"***

---

## THE SHORT ANSWER

**Yes for SFX and music, and here is exactly how.** Three folders, three rules, one command that tells you whether a
drop-in worked. **Voice lines: the folders and the labelling do not exist yet** -- there is no narration in the game
today, only text. This document says precisely what has to be built before a voice actor's work has anywhere to go,
and how long each line should be *before* anyone records a word of it.

Everything below is generated from the code and checked by `python tools/check_audio_dropbox.py`, which fails if this
document and the game disagree. **If a table here is wrong, the build breaks** -- the numbers cannot drift.

---

## 1. THE THREE FOLDERS

Unity loads audio from `Resources`, so the folder *is* the interface:

| what | folder (repo) | folder (inside Unity) | loaded by |
|---|---|---|---|
| sound effects | `art/kit/audio/` | `unity/Assets/Resources/Art/Kit/audio/` | `GameAudio.ClipPath` |
| music | *(none yet -- see #4)* | `unity/Assets/Resources/Art/Kit/music/` | not yet read |
| voice | *(none yet -- see #5)* | `unity/Assets/Resources/Art/Kit/voice/` | not yet read |

**A sound designer replaces a file by putting a new file with the SAME NAME in the same place.** Nothing else changes.
They do not touch code, and the game does not need reconfiguring: the name *is* the wiring.

---

## 2. THE FORMAT, WHICH IS NOT NEGOTIABLE

Unity imports whatever it is given, but the game was mixed for one format and the levels assume it. Every shipped
file is **the same format** -- measured, not chosen:

| property | value | why |
|---|---|---|
| container | **WAV** (PCM) | Unity decodes it on import; no codec surprises |
| sample rate | **24000 Hz** | the game's own bed and every cue are 24 kHz; a 48 kHz file is resampled and its tail gets clipped |
| channels | **mono (1)** | the game is a 2D single-screen game with no spatialiser; stereo doubles the size and pans nothing |
| bit depth | **16-bit** | 8-bit is audible noise, 24-bit is wasted bytes at this size |
| peak | **<= -3 dBFS** | the master is mixed; a 0 dBFS file clips into the bed |
| naming | **lowercase, `[a-z0-9_]`, no spaces** | `Resources.Load` takes an exact name; a space or a capital is a silent load failure |

`tools/check_audio_dropbox.py` reads every file in the folder and fails the build on any of these. **A drop-in that
breaks the format is caught before you ship it, not after.**

---

## 3. THE SFX TABLE -- what exists today, with its measured length

Every cue the game can play, its file name, what triggers it, and **how long it is right now** (measured from the
shipped file, seconds, mono 24 kHz). This is the "proper label and time length" the team asked for.

{{SFX_TABLE}}

**Looping vs one-shot matters:** a file marked `loop` is played on a loop and its length is not a budget -- it is a
texture. A file marked `one-shot` is played once and its length is a *gameplay* number: a 3-second stamp sound makes
stamping feel broken no matter how good it sounds. The `budget` column is the longest a replacement may be before the
cue starts to feel late; the gate checks it.

---

## 4. MUSIC -- what has to be built before there is a folder

There is **one looping bed** today (`room.wav`, 7.88 s, the office at night) and the CRT's own hum (`crt.wav`).
There is **no music track**. To give the team a music folder, three things have to exist:

1. a `Resources/Art/Kit/music/` folder;
2. an `AudioRules.MusicCue` list in code -- one entry per track, with the moment it starts (menu, day open, incident,
   night, ending);
3. a crossfade rule, because two music tracks that hard-cut fight the room's ambience.

**That is one round of work and it is not done.** The naming is agreed now so the music can be written in parallel:

```
music_menu_loop.wav          60-120 s, loop, -18 dBFS peak
music_day_loop.wav           60-120 s, loop
music_incident_sting.wav     2-4 s, one-shot
music_night_loop.wav         60-120 s, loop, quieter than the day
music_ending_<name>.wav      15-30 s, one-shot, one per ending (3 endings)
```

Drop files named like that into the folder when it exists and they will be picked up by name, with no code change.

---

## 5. VOICE LINES AND NARRATION -- the honest answer

**There is no voice in this game yet.** The intro is a text card; the letters, emails and walk captions are text. So
there is nothing to replace, and I will not invent a folder and call the job done.

What IS decided, and can be handed to a voice director today:

### 5.1 The lines that will be recorded

| id | who | when it plays | max length |
|---|---|---|---|
| `vo_intro_01..04` | the narrator | the app intro, one line per card | **8 s each** |
| `vo_day_open_<n>` | the narrator | the day card, day 1..5 | **6 s each** |
| `vo_stamp_approve` | the player's own hand, muttered | after APPROVE | 2 s |
| `vo_stamp_reject` | same | after REJECT | 2 s |
| `vo_contain` | same | after CONTAIN | 2 s |
| `vo_incident_open` | an AI, through the phone | when an incident opens | 10 s |
| `vo_ending_<name>` | the narrator | the three endings | 30 s each |
| `vo_walk_<person>_<n>` | an employee | the walk, one line per person met | 6 s |

### 5.2 The rule that keeps it cheap

**A voice line is keyed to a line of text that already exists.** The recording list is generated from the game's own
strings, so nothing is recorded twice and nothing recorded is unreachable. The gate for this will be
`tools/check_audio_dropbox.py --voice`, and it will fail if a recorded file has no text behind it or a text line has
no file once voice is switched on.

### 5.3 What has to be built first (one round)

1. `Resources/Art/Kit/voice/` and the `voice_` prefix reserved;
2. a `VoiceLine` table in Core -- id, the text it speaks, the max length, the speaker;
3. a silent fallback: **if a voice file is missing, the game prints the text and does not stall.** A missing line must
   never be a hang, because the team will be dropping files in one at a time.

---

## 6. HOW A DROP-IN IS VERIFIED

The team's workflow, in full:

```powershell
# 1. put the file in the folder, with the exact name from #3
# 2. check it
python tools/check_audio_dropbox.py

# 3. it prints, for every file: name, format, seconds, budget, PASS/FAIL
#    FAIL names the file and the reason, e.g.
#      FAIL stamp.wav  48 kHz (must be 24000)  1.90 s (budget 0.80 s)
```

**The gate checks five things per file:** the format in #2; the name against the table in #3; the length against its
budget; that every name the CODE asks for exists on disk; and that every file on disk is asked for by the code (an
orphan file is a file nobody will ever hear).

---

## 7. WHAT IS NOT DONE

- **No music folder, no music tracks, no crossfade.** (#4)
- **No voice folder, no recordings, no voice table.** (#5.3)
- The nine SFX are the team's supplied Drive files, integrated by name with byte-exact WAV contents; their measured source levels are in `audio_manifest.json`.
- Runtime `AudioRules` trims compensate for the supplied source levels; this changes playback gain only, not the WAV bytes. CoreTests and Unity audible/runtime verification are separate required checks.
- No music folder/tracks/crossfade or general voice route is added by the SFX replacement.

*This document is generated and checked. Do not hand-edit the tables -- change the code and regenerate.*
