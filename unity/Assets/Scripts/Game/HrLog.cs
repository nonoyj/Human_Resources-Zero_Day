// HR//0D -- say a thing once, not once per frame.
// Assembly: HRZeroDay.Game
//
// WHY THIS EXISTS (v130.40, BUG-154). The player: "The console is repeatedly spamming this and I can't hover
// or tap anything in the screen."
//
// Two different problems were wearing one sentence. The unclickable screen was BUG-152 (a camera with no
// tag). The SPAM was this: `MenuView.Paint` runs at up to 12 fps because the front door's tubes flicker, and
// it contains one `Debug.LogError` on its fallback path and one `Debug.Log` on its light-measurement path.
// A message inside a paint is a message at sixty per second, which buries the one line that would have named
// the real cause -- and a console you cannot read is a bug you cannot report.
//
// The rule: a diagnostic describes a STATE, and a state is announced when it changes. Anything that needs to
// print from a paint, an Update or a timer goes through here.
//
// Deliberately NOT a Dictionary keyed by arbitrary strings built at call time: every key is a compile-time
// constant at the call site, and the set of keys is small (< 40). A string concat per frame to look up a
// cache would be its own small leak.
using System.Collections.Generic;
using UnityEngine;

namespace HRZeroDay.Game
{
    public static class HrLog
    {
        private static readonly HashSet<string> Said = new HashSet<string>();

        /// <summary>The first call with this key logs; every later call is silent until <see cref="Reset"/>.</summary>
        public static void Once(string key, string message)
        {
            if (key == null) key = message;
            if (Said.Contains(key)) return;
            Said.Add(key);
            Debug.Log("[HR//0D] " + message);
        }

        public static void WarnOnce(string key, string message)
        {
            if (key == null) key = message;
            if (Said.Contains(key)) return;
            Said.Add(key);
            Debug.LogWarning("[HR//0D] " + message);
        }

        /// <summary>First call with this key logs as an ERROR. For a fallback that must be loud exactly once.</summary>
        public static void ErrorOnce(string key, string message)
        {
            if (key == null) key = message;
            if (Said.Contains(key)) return;
            Said.Add(key);
            Debug.LogError("[HR//0D] " + message);
        }

        /// <summary>
        /// Logs when `value` differs from the last value for this key. For a measured quantity that a paint
        /// recomputes every frame (the menu's "N of M surface px moved a step"): the number is a report on the
        /// build, and a report that repeats identically 700 times is not a report.
        /// </summary>
        public static void WhenChanged(string key, string value, string message)
        {
            if (key == null) key = message;
            string seen;
            if (Said.Contains(key) && Changed.TryGetValue(key, out seen) && seen == value) return;
            Said.Add(key);
            Changed[key] = value;
            Debug.Log("[HR//0D] " + message);
        }

        private static readonly Dictionary<string, string> Changed = new Dictionary<string, string>();

        /// <summary>Forgets everything. Called when a new run starts, so a second play still reports.</summary>
        public static void Reset()
        {
            Said.Clear();
            Changed.Clear();
        }

        /// <summary>True once per key -- for a caller that has its own logging to do and only wants the branch.</summary>
        public static bool FirstTime(string key)
        {
            if (key == null) return false;
            return Said.Add(key);
        }
    }
}
