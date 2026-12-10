# Drive audio metadata audit -- 2026-11-25

**Scope:** inspect the existing audio files in Drive for file/format/duration/peak correctness only. No import, implementation, normalization, editing, or playback changes were made.

## Folders inspected

- [VFX/audio asset folder](https://drive.google.com/drive/folders/15UDZfgAxPWkMAOP7K9DWC6z6zHncJtCg)
- [Dialogue folder](https://drive.google.com/drive/folders/1YGWGxLH3AwcVojUpamDGGECOtdkPhQ1Q)
- [Music folder](https://drive.google.com/drive/folders/1FT9hHyfEHKPmQw-7cqA3I2ardyh550UY)
- [VFX/DIALOGUES parent](https://drive.google.com/drive/folders/1XmC5E38GwfB9ApY3OzCqIsvJ9IpzdNL9)

## Existing SFX candidate WAVs

The expected nine names are present. I downloaded the Drive copies for header/sample-peak inspection and compared their MD5s against the current source copies in `art/kit/audio/`. All nine Drive hashes differ from the current repository files. These are therefore **replacement candidates**, not byte-identical copies of the game's current SFX. The Drive SFX folder did not contain a per-file audio manifest; the repository's local `audio_manifest.json` describes the current source set, not these Drive candidate bytes.

| File | Drive duration | Peak | Contract | Metadata result |
|---|---:|---:|---|---|
| `stamp.wav` | 0.760 s | -3.5 dBFS | <=0.80 s | Pass |
| `phone.wav` | 1.550 s | -3.5 dBFS | <=1.60 s | Pass |
| `drawer.wav` | 1.560 s | -3.5 dBFS | <=1.60 s | Pass |
| `page.wav` | 0.620 s | -3.5 dBFS | <=0.70 s | Pass |
| `step.wav` | 0.280 s | -3.5 dBFS | <=0.35 s | Pass |
| `key.wav` | 0.110 s | -3.5 dBFS | <=0.15 s | Pass |
| `thud.wav` | 1.180 s | -3.5 dBFS | <=1.20 s | Pass |
| `room.wav` | 12.000 s | -6.0 dBFS | loop >=6.00 s | Pass |
| `crt.wav` | 4.000 s | -6.0 dBFS | loop >=2.00 s | Pass |

Every candidate is PCM WAV, 24,000 Hz, mono, 16-bit; all peaks satisfy the SFX ceiling of -3 dBFS. **Metadata-only result: all nine meet the stated name, format, peak, and duration gates.** This is not approval of their timbre or game mix.

The existing repository files separately pass `python tools/check_audio_dropbox.py` (nine source files, `AUDIO DROPBOX OK`). That gate was run on the repo's current files, not on the Drive replacements.

## Music assets (not implemented in the game)

The Drive Music folder contains seven WAV candidates, all 44.1 kHz, 16-bit: `music_menu_loop.wav` (80.000 s, mono, -5.9 dBFS), `music_day_loop.wav` (85.333 s, mono, -7.9 dBFS), `music_night_loop.wav` (96.000 s, mono, -10.5 dBFS), `music_incident_sting.wav` (3.600 s, mono, -6.0 dBFS), `music_ending_contained.wav` (27.429 s, mono, -3.2 dBFS), `music_ending_trust_defeat.wav` (28.000 s, mono, -3.2 dBFS), and `music_ending_survived.wav` (41.143 s, stereo, -0.3 dBFS).

Against the handoff's **draft** durations, the loops and sting fit their ranges; the contained/trust endings fit 15-30 s, but the survived ending exceeds its 15-30 s range. The menu track's -5.9 dBFS peak also differs substantially from the draft -18 dBFS menu target. The survived file is stereo and peaks at -0.3 dBFS; flag it for a later designer review rather than treating it as ready. Music playback, mixing, looping, and crossfades are not implemented.

## Dialogue/VO candidates (not implemented in the game)

The Dialogue folder contains `day_open_01.wav` (3.335 s, stereo, -9.4 dBFS), `stamp_approved.wav` (1.080 s, stereo, -15.6 dBFS), `stamp_reject.wav` (1.223 s, stereo, -11.4 dBFS), `contain.wav` (1.366 s, stereo, -11.4 dBFS), and `walk_ambient_01.wav` (1.920 s, stereo, -10.1 dBFS). These exceed the optional draft VO maxima in the handoff (2.5, 0.7, 1.0, 1.2, and 1.8 seconds respectively). Those lines are expressly draft examples, not approved in-game copy; no general VO system is implemented.

The approved five DISPATCH intro clips were not returned by the targeted Drive filename search; that search result alone does not establish they are absent from every Drive location. They are present in the local source tree, where the handoff describes them as wired but not yet independently playback-verified in Unity.

## Limits and outcome

I inspected WAV headers and calculated sample peaks/durations; I did **not** subjectively listen to the sounds. Consequently, timbre, intelligibility, loop clicks/seams, relative mix against room/CRT, repeated-cue behavior, mute silence, and in-game playback remain unverified. No audio was changed or copied into the project. The temporary downloaded inspection files were removed after measurement.

## 2026-11-25 folder recheck: inventory versus project integration

A new read-only Google Drive listing of the project `MUSIC`, `DIALOGUE`, and `VFX` folders returned 7, 6, and 9 files respectively. `MUSIC` lists `music_day_loop.wav`, `music_ending_contained.wav`, `music_ending_survived.wav`, `music_ending_trust_defeat.wav`, `music_incident_sting.wav`, `music_menu_loop.wav`, and `music_night_loop.wav`. `DIALOGUE` lists `contain.wav`, `day_open_01.wav`, `dispatch_dialogue.wav`, `stamp_approved.wav`, `stamp_reject.wav`, and `walk_ambient_01.wav`. `VFX` lists the nine contract-named SFX WAVs: `crt.wav`, `drawer.wav`, `key.wav`, `page.wav`, `phone.wav`, `room.wav`, `stamp.wav`, `step.wav`, and `thud.wav`. The current listing differs from the earlier metadata snapshot: it has six dialogue WAV entries and no `dispatch1.mp3`-`dispatch5.mp3` entries in that folder. Folder listing is inventory evidence only.

Integration check against the current repository: the 9 project SFX are in `art/kit/audio/` and mirrored under `unity/Assets/Resources/Art/Kit/audio/`; their Drive MD5 checksums differ from the current source files, so they are not byte-identical integrated copies and remain replacement candidates. The repository also has five intro `dispatch_beat_*.wav` source clips mirrored under `unity/Assets/Resources/Content/intro/audio/`; none of the six current Drive DIALOGUE filenames appears in the source/resource tree. The repository has no `Resources/Art/Kit/music`, `Resources/Art/Kit/voice`, or dialogue/voice Resources folder, and no music cue/playback route was found. Therefore the listed music and DIALOGUE assets are not integrated, and none of the new DIALOGUE WAV contents were listened to or transcribed. Applicant interview dialogue remains text-only by design; no VO asset was added.
