// HR//0D -- AudioRules: what the game sounds like, as arithmetic. No UnityEngine in this file.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine)
//
// WHY THIS IS NOT IN THE VIEW. The mix is a set of numbers with rules attached -- the bed must sit under
// every one-off, the whine must duck while the phone rings, a muted player must get silence rather than
// quiet -- and rules with numbers attached are exactly the things that rot when nobody checks them. So the
// levels live here, in a file CoreTests can run without Unity, and the Unity side only carries out orders.
//
// THE MIX: raw source RMS values are measured in art/kit/audio/audio_manifest.json; this file applies
// runtime gains so the supplied Drive WAVs remain byte-exact while the effective game mix stays controlled.
// Current source RMS: room -17.2 dBFS, CRT -12.3 dBFS, one-shots vary from -26.2 to -12.4 dBFS.
// Effective targets after runtime trims: room -38.1 dBFS, CRT -49.5 dBFS; cue targets are locked in AudioTests.
//
// A cue is never loud in absolute terms; it is loud RELATIVE to the bed, and the bed is felt rather than
// heard. That is the whole design, and it is why this file is mostly subtraction.
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    /// <summary>Every sound the game can make. The enum is the contract; the WAV names are in SoundName.</summary>
    public enum Sfx
    {
        Stamp,
        Phone,
        Drawer,
        Page,
        Step,
        Key,
        Thud,
        Deny
    }

    /// <summary>
    /// WHAT A CUE IS FOR, IN ONE WORD -- the label a sound designer needs before replacing a file.
    /// `Event` is caused once and must land; `Texture` repeats and must not compete; `Bed` is the room.
    /// </summary>
    public enum CueKind { Event, Texture, Bed }

    /// <summary>
    /// ONE AUDIO FILE'S CONTRACT (v130.74). The team asked: *"will the voice lines or narration, sfx, and background
    /// music have a proper label and time length so that the team can simply replace what's in the folders?"*
    ///
    /// This type IS that label. It lives in Core, in code, so that the document the team reads
    /// (`docs/AUDIO-DROPBOX.md`) is GENERATED from it and `tools/check_audio_dropbox.py` can fail the build when a
    /// dropped file does not match. A table in a markdown file drifts; a table in code with a gate does not.
    ///
    /// `MaxSeconds` is the length budget, and it is a GAMEPLAY number, not a taste: a stamp sound longer than 0.8 s
    /// makes stamping feel late no matter how good it is. A bed's budget is `MinSeconds`, because a 2-second loop is
    /// an audible edit.
    /// </summary>
    public sealed class CueSpec
    {
        public Sfx Cue;
        public string File;          // the exact name under Resources/Art/Kit/audio/, no extension
        public string Label;         // one line a sound designer can act on
        public CueKind Kind;
        public bool Loop;
        public float MaxSeconds;     // one-shots: the longest this may be
        public float MinSeconds;     // beds: the shortest this may be before the loop is audible

        public CueSpec(Sfx cue, string file, string label, CueKind kind, bool loop, float maxSeconds, float minSeconds)
        {
            Cue = cue; File = file; Label = label; Kind = kind; Loop = loop;
            MaxSeconds = maxSeconds; MinSeconds = minSeconds;
        }

        /// <summary>The length rule as one sentence, for the document and for a FAIL message.</summary>
        public string LengthRule
        {
            get
            {
                if (Loop) return "loop, at least " + MinSeconds.ToString("0.00") + " s";
                return "one-shot, at most " + MaxSeconds.ToString("0.00") + " s";
            }
        }
    }

    public static class AudioRules
    {
        /// <summary>
        /// THE CUE TABLE (v130.74). Every sound the game can play, what it is for, and how long it may be.
        ///
        /// `Sfx.Deny` is deliberately absent: it is `Sfx.Key` pitched down, so there is no file for the team to
        /// replace -- replacing the key click replaces the denial too, and that is stated rather than hidden.
        /// The bed and the CRT hum are here as `Bed` cues because they ARE files in the same folder.
        /// </summary>
        public static readonly CueSpec[] Cues =
        {
            new CueSpec(Sfx.Stamp,  "stamp",  "the stamp landing on a verdict",        CueKind.Event,   false, 0.80f, 0f),
            new CueSpec(Sfx.Phone,  "phone",  "the desk phone, one ring",              CueKind.Event,   false, 1.60f, 0f),
            new CueSpec(Sfx.Drawer, "drawer", "a desk drawer pulled open",             CueKind.Event,   false, 1.60f, 0f),
            new CueSpec(Sfx.Page,   "page",   "a page turned -- letter, card or walk", CueKind.Event,   false, 0.70f, 0f),
            new CueSpec(Sfx.Step,   "step",   "one footstep on the walk",              CueKind.Texture, false, 0.35f, 0f),
            new CueSpec(Sfx.Key,    "key",    "a key click, and the denial (pitched)", CueKind.Texture, false, 0.15f, 0f),
            new CueSpec(Sfx.Thud,   "thud",   "something heavy set down",              CueKind.Event,   false, 1.20f, 0f),
        };

        /// <summary>The two files that are not cues: the room bed and the monitor's own hum.</summary>
        public static readonly CueSpec Bed = new CueSpec(Sfx.Page, "room", "the office at night, one loop", CueKind.Bed, true, 0f, 6.00f);
        public static readonly CueSpec CrtHum = new CueSpec(Sfx.Page, "crt", "the monitor's hum, one loop", CueKind.Bed, true, 0f, 2.00f);

        /// <summary>Every file name the audio rig loads: the cues plus the two beds. The gate walks THIS.</summary>
        public static IList<string> Files()
        {
            var names = new List<string>();
            for (int i = 0; i < Cues.Length; i++) names.Add(Cues[i].File);
            names.Add(Bed.File);
            names.Add(CrtHum.File);
            return names;
        }

        /// <summary>The spec for a file name, or null.</summary>
        public static CueSpec SpecFor(string file)
        {
            for (int i = 0; i < Cues.Length; i++) if (Cues[i].File == file) return Cues[i];
            if (file == Bed.File) return Bed;
            if (file == CrtHum.File) return CrtHum;
            return null;
        }

        // ---- the master levels, in dB. These are the numbers a mix engineer would turn. -----------------
        public const float MasterDb = 0f;
        // Drive replacement WAVs are used byte-for-byte. These runtime offsets preserve the former
        // effective bed levels without editing the supplied samples: room -17.2 + (-20.9) = -38.1 dBFS.
        public const float BedDb = -20.9f;
        // CRT output: -12.3 + BedDb (-20.9) + CrtDb (-16.3) = -49.5 dBFS.
        public const float CrtDb = -16.3f;
        public const float CueDb = 0f;

        // Runtime trims keep each supplied cue at its former measured target. These are playback gains,
        // not file edits; the same pitch-only Deny uses the key's trim.
        public static float CueTrimDb(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Stamp: return -6.8f;
                case Sfx.Phone: return -10.8f;
                case Sfx.Drawer: return -7.1f;
                case Sfx.Page: return 1.0f;
                case Sfx.Step: return -4.0f;
                case Sfx.Key:
                case Sfx.Deny: return -9.8f;
                case Sfx.Thud: return -8.0f;
                default: return 0f;
            }
        }

        /// <summary>While a cue is sounding, the bed drops by this much. Prevents the room masking a cue.</summary>
        public const float DuckDb = -7f;
        public const float DuckSeconds = 0.35f;
        public const float DuckReleaseSeconds = 0.8f;

        /// <summary>
        /// How much LOUDER an EVENT cue is than the bed. Below this it disappears into the room.
        /// Events are things the player causes once and should feel: the stamp, the phone, the drawer.
        /// </summary>
        public const float MinCueOverBed = 6f;

        /// <summary>
        /// The same floor for TEXTURE cues -- footsteps on the walk, key clicks in a menu. They fire
        /// repeatedly, so they are allowed to sit lower (a footstep as loud as a stamp is a broken game),
        /// but they still have to be audible: below this they are not quiet, they are absent.
        /// </summary>
        public const float MinTextureOverBed = 4f;

        /// <summary>True for cues that repeat during play, which the mix treats as texture rather than events.</summary>
        public static bool IsTexture(Sfx sfx)
        {
            return sfx == Sfx.Step || sfx == Sfx.Key;
        }

        /// <summary>The loudness floor this cue must clear over the bed, in dB.</summary>
        public static float MinOverBed(Sfx sfx)
        {
            return IsTexture(sfx) ? MinTextureOverBed : MinCueOverBed;
        }

        /// <summary>Same cue twice inside this window is one sound, not two (a held key, a double click).</summary>
        public const float MinRepeatSeconds = 0.04f;

        /// <summary>The room bed is the same bed all run; corruption detunes it instead of replacing it.</summary>
        public const float MaxCorruptionSemitones = -1.5f;   // at corruption 3, the bed plays 1.5 semitones flat
        public const float MaxCorruptionHissDb = 3.5f;       // and a little more hiss

        public const int MaxVoices = 6;

        /// <summary>The WAV basename for a cue, under Resources/Art/Kit/audio/.</summary>
        public static string SoundName(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Stamp: return "stamp";
                case Sfx.Phone: return "phone";
                case Sfx.Drawer: return "drawer";
                case Sfx.Page: return "page";
                case Sfx.Step: return "step";
                case Sfx.Key: return "key";
                case Sfx.Thud: return "thud";
                case Sfx.Deny: return "key";     // v105 reuses the key click, pitched down, rather than shipping a file
                default: return "key";
            }
        }

        /// <summary>
        /// A cue's playback pitch. Only one cue is currently pitched: the "denied" sound is the key click
        /// dropped a fifth, which reads as a refusal without inventing a new sample.
        /// </summary>
        public static float Pitch(Sfx sfx)
        {
            return sfx == Sfx.Deny ? 0.667f : 1f;
        }

        /// <summary>Volume in linear gain for a category. Everything is mixed in dB and converted once, here.</summary>
        public static float Gain(float db)
        {
            return (float)Math.Pow(10.0, db / 20.0);
        }

        /// <summary>
        /// The bed's pitch for a corruption level (0..3). Zero corruption is exactly 1.0 -- an untouched run
        /// must sound untouched, so this returns 1f rather than "approximately 1".
        /// </summary>
        public static float BedPitch(int corruptionLevel)
        {
            int c = Clamp(corruptionLevel, 0, 3);
            if (c == 0) return 1f;
            float t = c / 3f;
            return (float)Math.Pow(2.0, (MaxCorruptionSemitones * t) / 12.0);
        }

        /// <summary>Extra hiss in dB on the bed for a corruption level. 0 at level 0, always.</summary>
        public static float BedExtraDb(int corruptionLevel)
        {
            int c = Clamp(corruptionLevel, 0, 3);
            if (c == 0) return 0f;
            return MaxCorruptionHissDb * (c / 3f);
        }

        /// <summary>
        /// True when a cue should be skipped because the SAME cue just played.
        ///
        /// "The same cue" means the same sound: Deny is a pitched key click, so a deny and a key press
        /// inside 40 ms is a double-trigger of one sample, not two events. Everything else is judged by
        /// its own identity -- the first version of this compared Sfx values and a page turn 0 s after a
        /// stamp was reported as "suppressed", which is a rule that would have muted the game's own
        /// transitions. The test caught it before the sound did.
        /// </summary>
        public static bool TooSoon(Sfx sfx, float secondsSinceSameCue)
        {
            if (secondsSinceSameCue < 0f || secondsSinceSameCue >= MinRepeatSeconds) return false;
            return true;
        }

        /// <summary>The identity two cues share when they play the same sample. Used by the voice pool.</summary>
        public static string SampleKey(Sfx sfx)
        {
            return SoundName(sfx) + "@" + Pitch(sfx).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The final linear gain for a cue, with the player's settings applied. Muted means EXACTLY zero:
        /// a muted player must not hear a quiet version of the game, and code that multiplies by 0.0001
        /// still puts bytes on the wire.
        /// </summary>
        public static float CueGain(float sfxVolume, bool muted)
        {
            return BusGain(sfxVolume, muted) * Gain(CueDb);
        }

        /// <summary>Per-file playback gain, preserving the intended mix for the byte-exact replacement set.</summary>
        public static float CueGain(Sfx sfx, float sfxVolume, bool muted)
        {
            return BusGain(sfxVolume, muted) * Gain(CueDb + CueTrimDb(sfx));
        }

        /// <summary>Volume for a bus, 0..1, muted -> 0. Used by MusicRules' sibling and by tests.</summary>
        public static float BusGain(float volume01, bool muted)
        {
            if (muted) return 0f;
            float v = Clamp(volume01, 0f, 1f);
            if (v <= 0.0001f) return 0f;
            // a linear slider is not a linear ear: square it so the middle of the slider sounds like half
            return v * v;
        }

        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
        private static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }
}
