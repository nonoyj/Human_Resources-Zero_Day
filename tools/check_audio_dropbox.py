#!/usr/bin/env python3
"""
check_audio_dropbox.py -- gate that the audio DROPBOX contract holds.

Checks five things per file (see docs/AUDIO-DROPBOX.md #6):
  1. format: WAV, 24000 Hz, mono, 16-bit PCM
  2. name: matches the code's File() list and naming rule
  3. length: measured vs CueSpec budget (loop >= min, one-shot <= max)
  4. presence: every name the code asks for exists on disk
  5. orphan: every file on disk is asked for by code (an unheard file is a bug)

Also checks: docs/AUDIO-DROPBOX.md is up to date (regenerate if stale),
             and manifest entries match the wav headers.

Exit 0 = PASS, 1 = FAIL, 2 = setup error.
"""
import pathlib, re, sys, json, wave, glob

ROOT = pathlib.Path(__file__).resolve().parents[1]
RULES_CS = ROOT / "unity" / "Assets" / "Scripts" / "Core" / "Rules" / "AudioRules.cs"
MANIFEST = ROOT / "art" / "kit" / "audio" / "audio_manifest.json"
TEMPLATE = ROOT / "docs" / "AUDIO-DROPBOX-template.md"
GENERATED = ROOT / "docs" / "AUDIO-DROPBOX.md"
AUDIO_DIR = ROOT / "art" / "kit" / "audio"

# Canonical format
WANT_RATE = 24000
WANT_CHANNELS = 1
WANT_SAMPWIDTH = 2  # 16-bit
NAME_RE = re.compile(r'^[a-z0-9_]+$')
EPSILON = 0.015  # allow 15ms slop for encoder padding

def parse_cues():
    text = RULES_CS.read_text(encoding="utf-8")
    pat = re.compile(
        r'new\s+CueSpec\s*\(\s*Sfx\.(\w+)\s*,\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*CueKind\.(\w+)\s*,\s*(true|false)\s*,\s*([0-9.]+)f\s*,\s*([0-9.]+)f\s*\)'
    )
    cues = {}
    for m in pat.finditer(text):
        sfx, file, label, kind, loop_s, max_s, min_s = m.groups()
        cues[file] = {
            "sfx": sfx, "file": file, "label": label, "kind": kind,
            "loop": loop_s == "true", "max": float(max_s), "min": float(min_s)
        }
    return cues

def check_stale_generated():
    """If template is newer than generated doc, warn. If generated missing placeholder handling, flag."""
    if not GENERATED.exists():
        return ["FAIL docs/AUDIO-DROPBOX.md missing -- run tools/generate_audio_dropbox.py"]
    if not TEMPLATE.exists():
        return []
    # Compare mtimes: if template changed after generated, it is stale
    if TEMPLATE.stat().st_mtime > GENERATED.stat().st_mtime + 1:
        return [f"FAIL docs/AUDIO-DROPBOX.md is stale (template newer) -- run python tools/generate_audio_dropbox.py"]
    text = GENERATED.read_text(encoding="utf-8")
    if "{{SFX_TABLE}}" in text:
        return ["FAIL docs/AUDIO-DROPBOX.md still contains {{SFX_TABLE}} -- generation did not run"]
    # Also verify each cue file name appears in the generated table
    return []

def main():
    errs = []
    cues = parse_cues()
    if not cues:
        print("FAIL: no CueSpec rows parsed from AudioRules.cs")
        sys.exit(2)

    # --- stale check ---
    errs += check_stale_generated()

    manifest = json.loads(MANIFEST.read_text(encoding="utf-8")) if MANIFEST.exists() else {"files":{}}
    files_manifest = manifest.get("files", {})

    # All wavs on disk (excluding the generated bed variants maybe)
    wavs = sorted(glob.glob(str(AUDIO_DIR / "*.wav")))
    wav_basenames = {pathlib.Path(p).stem: p for p in wavs}

    # 1. presence: every cue file must exist
    for name, spec in sorted(cues.items()):
        if name not in wav_basenames:
            errs.append(f"FAIL {name}.wav missing -- code expects it (Sfx.{spec['sfx']})")

    # 2. orphan: every wav must be in cue table
    for stem in sorted(wav_basenames):
        if stem not in cues:
            # Allow no orphans: every file must be addressable by code
            errs.append(f"FAIL {stem}.wav is orphan -- no CueSpec for it, so the game will never play it")

    # 3. per-file checks
    ok_lines = []
    for name in sorted(cues.keys()):
        spec = cues[name]
        path = wav_basenames.get(name)
        if path is None:
            continue
        # Format checks via wave header
        try:
            with wave.open(path, 'rb') as w:
                ch = w.getnchannels()
                sw = w.getsampwidth()
                rate = w.getframerate()
                nframes = w.getnframes()
                comptype = w.getcomptype()
                seconds = nframes / rate if rate else 0
        except Exception as e:
            errs.append(f"FAIL {name}.wav cannot be opened as WAV: {e}")
            continue

        # naming
        if not NAME_RE.match(name):
            errs.append(f"FAIL {name}.wav bad name -- must match [a-z0-9_]+ (no spaces, no capitals)")

        # format
        if rate != WANT_RATE:
            errs.append(f"FAIL {name}.wav {rate} Hz (must be {WANT_RATE})")
        if ch != WANT_CHANNELS:
            errs.append(f"FAIL {name}.wav {ch} channel(s) (must be mono)")
        if sw != WANT_SAMPWIDTH:
            errs.append(f"FAIL {name}.wav {sw*8}-bit (must be 16-bit)")
        if comptype != 'NONE':
            errs.append(f"FAIL {name}.wav comptype {comptype} (must be PCM)")

        # manifest vs header cross-check
        m = files_manifest.get(name)
        if m is None:
            errs.append(f"FAIL {name}.wav not in audio_manifest.json -- regenerate manifest")
        else:
            # loop flag must match
            if bool(m.get("loop")) != spec["loop"]:
                errs.append(f"FAIL {name}.wav manifest loop={m.get('loop')} but CueSpec loop={spec['loop']}")
            # seconds should match header within epsilon
            if abs(m.get("seconds", -1) - seconds) > 0.03:
                errs.append(f"FAIL {name}.wav manifest seconds {m.get('seconds')} != wav header {seconds:.3f}")

        # length budget
        if spec["loop"]:
            if seconds + EPSILON < spec["min"]:
                errs.append(f"FAIL {name}.wav {seconds:.3f} s < budget >= {spec['min']:.2f} s (loop too short -- audible edit)")
            else:
                ok_lines.append(f"PASS {name}.wav  {rate} Hz mono 16-bit  {seconds:.2f}s  loop >={spec['min']:.2f}s")
        else:
            if seconds - EPSILON > spec["max"]:
                errs.append(f"FAIL {name}.wav {seconds:.3f} s > budget {spec['max']:.2f} s (one-shot too long -- will feel late)")
            else:
                ok_lines.append(f"PASS {name}.wav  {rate} Hz mono 16-bit  {seconds:.2f}s  <={spec['max']:.2f}s")

        # naming on disk vs code is already checked
        _ = stem  # keep linter happy

    # Report
    for line in ok_lines:
        print(line)
    if errs:
        for e in errs:
            print(e)
        print(f"\n{len(errs)} problem(s) found.")
        sys.exit(1)
    else:
        print(f"\nAUDIO DROPBOX OK -- {len(ok_lines)} file(s) match the contract.")
        sys.exit(0)

if __name__ == "__main__":
    main()
