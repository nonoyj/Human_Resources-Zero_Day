// HR//0D -- EDITOR DIAGNOSTICS: turn "All compiler errors have to be fixed" into a file I can read.
// Assembly: HRZeroDay.Editor  (Editor-only)
//
// WHY THIS FILE EXISTS (v130.41)
//
// The player pressed Play and the editor answered with one sentence that names nothing:
//
//     All compiler errors have to be fixed before you can enter playmode!
//
// The Console said 25 errors. He sent a screenshot of the Console's VISIBLE LINES, which were the three
// lines of a successful setup -- the errors were filtered out or scrolled past. Diagnosing that took a full
// round of guessing, and guessing about a compile error is the most expensive thing this project does.
//
// So the editor now offers two menus that produce text:
//
//   HR//0D > Write Diagnostics File   writes  Library/HRZeroDay-diagnostics.txt
//   HR//0D > Copy Errors to Clipboard copies every error line, ready to paste
//
// and, because the file is in Library/ and he should not have to hunt for it, the compile hook below writes
// the same file AUTOMATICALLY the first time a compile fails in a session. Nothing here can itself fail to
// compile: it uses EditorApplication.update, LogEntries-free APIs (Reflection for the internals) and is
// wrapped so that any exception is swallowed and reported in one line.
//
// v130.42, BUG-161 -- NO `#if UNITY_EDITOR` WRAPPER, EVER, IN THIS FOLDER. v130.41 shipped this file wrapped
// in one. The player's editor honours that symbol, so the file compiled for him and failed with
//     Assets\Scripts\Editor\Diagnostics.cs(44,19): error CS0103: The name 'CompilationPipeline' does not exist
// while THIS project's compile gate never saw the file at all, because the stub build does not define
// UNITY_EDITOR: the entire body compiled to nothing and "Game + Editor compile: 0 Error(s)" was a true
// statement about an empty file. Everything in Assets/Scripts/Editor is already Editor-only through
// HRZeroDay.Editor.asmdef's includePlatforms, so the guard bought nothing and hid everything.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
// v130.42, BUG-161: CompilationPipeline lives in UnityEditor.Compilation, a separate UNITY assembly. It is
// named in full below rather than `using`-ed, because a bare `using` of it is how the last version failed to
// resolve on the player's box. The type is still resolved by the compiler, not by reflection: a compile error
// at build time is the whole point.


namespace HRZeroDay.EditorTools
{
    [InitializeOnLoad]
    public static class Diagnostics
    {
        private const string FileName = "HRZeroDay-diagnostics.txt";

        static Diagnostics()
        {
            // CompilationPipeline.compilationFinished fires for BOTH success and failure, and it is the only
            // reliable hook: EditorApplication.update polled for compile errors burns a frame per poll and
            // still cannot tell a fresh failure from a stale one.
            try { UnityEditor.Compilation.CompilationPipeline.compilationFinished += OnCompileFinished; }
            catch (Exception) { /* an older/newer editor without the event: the menus above still work */ }
        }

        private static void OnCompileFinished(object context)
        {
            try
            {
                if (EditorUtility.scriptCompilationFailed) Write(false);
            }
            catch (Exception) { }
        }

        /// <summary>Every error/warning line the console holds, as text. Public so the menu and the hook agree.</summary>
        public static List<string> ErrorLines(out int warningCount)
        {
            var lines = new List<string>();
            warningCount = 0;
            var logEntries = FindType("UnityEditor.LogEntries");
            var entry = FindType("UnityEditor.LogEntry");
            if (logEntries == null || entry == null) return lines;
            var start = logEntries.GetMethod("StartGettingEntries", BindingFlags.Public | BindingFlags.Static);
            var end = logEntries.GetMethod("EndGettingEntries", BindingFlags.Public | BindingFlags.Static);
            var get = logEntries.GetMethod("GetEntryInternal", BindingFlags.Public | BindingFlags.Static);
            var count = logEntries.GetProperty("count", BindingFlags.Public | BindingFlags.Static);
            if (start == null || end == null || get == null || count == null) return lines;
            int n = Convert.ToInt32(count.GetValue(null));
            var messageField = entry.GetField("message", BindingFlags.Public | BindingFlags.Instance);
            var modeField = entry.GetField("mode", BindingFlags.Public | BindingFlags.Instance);
            start.Invoke(null, null);
            try
            {
                for (int i = 0; i < n; i++)
                {
                    var e = Activator.CreateInstance(entry);
                    if (!(bool)get.Invoke(null, new object[] { i, e })) continue;
                    var text = messageField == null ? "" : (string)messageField.GetValue(e);
                    // LogEntry.mode is a bitfield; 1<<0 Error, 1<<1 Assert, 1<<2 Warning, 1<<7 ScriptingError.
                    int mode = modeField == null ? 0 : Convert.ToInt32(modeField.GetValue(e));
                    bool isError = (mode & 1) != 0 || (mode & 2) != 0 || (mode & 128) != 0;
                    bool isWarning = (mode & 4) != 0;
                    if (isError) lines.Add("ERROR  " + text);
                    else if (isWarning) { warningCount++; lines.Add("WARN   " + text); }
                }
            }
            finally { end.Invoke(null, null); }
            return lines;
        }

        /// <summary>
        /// THE RUNTIME HALF OF THE DIAGNOSTICS (v130.45). The file above is about the EDITOR: what compiled,
        /// what the console said. Six of this round's faults are about the RUNNING SCENE -- a lamp with no
        /// renderer, a glass with nothing to print, pads drawn and unpressable -- and none of those can be
        /// read from source or from the asset database. So there are two files now, and this one is asked
        /// WHILE PLAYING.
        /// </summary>
        [MenuItem("HR//0D/Write Runtime State File (while playing)", false, 61)]
        public static void WriteRuntimeState()
        {
            var game = UnityEngine.Object.FindFirstObjectByType<HRZeroDay.Game.Interaction.DeskBootstrap>();
            if (game == null)
            {
                EditorUtility.DisplayDialog("HR//0D",
                    "This writes what the RUNNING game has, so it has to be asked while Play is on.\n\n" +
                    "Press Play, wait a moment, then run this again.", "OK");
                return;
            }
            game.showStateDump = true;      // the game dumps on its next frame, from the main thread
            Debug.Log("[HR//0D] runtime state will be written on the next frame -- read it in the Console, " +
                      "or open Library/" + HRZeroDay.Game.Interaction.RuntimeStateDump.FileName);
        }

        [MenuItem("HR//0D/Write Diagnostics File", false, 60)]
        public static void WriteFromMenu()
        {
            var path = Write(true);
            if (path == null) return;
            EditorUtility.RevealInFinder(path);
            Debug.Log("[HR//0D] diagnostics written to " + path + " -- send me that file.");
        }

        [MenuItem("HR//0D/Open Runtime Log", false, 62)]
        public static void OpenRuntimeLog()
        {
            var path = Path.Combine(Directory.GetCurrentDirectory(), "Library", "HRZeroDay-runtime.txt");
            if (!File.Exists(path))
            {
                Debug.Log("[HR//0D] no runtime log yet -- press Play once, then open this again.");
                return;
            }
            EditorUtility.RevealInFinder(path);
            Debug.Log("[HR//0D] runtime log: " + path + " -- send me this file.");
        }

        [MenuItem("HR//0D/Copy Errors to Clipboard", false, 61)]
        public static void CopyFromMenu()
        {
            int warns;
            var lines = ErrorLines(out warns);
            var text = lines.Count == 0 ? "(no errors or warnings in the console)" : string.Join("\n", lines.ToArray());
            EditorGUIUtility.systemCopyBuffer = text;
            Debug.Log("[HR//0D] " + lines.Count + " error/warning line(s) copied to the clipboard. Paste them to me.");
        }

        /// <summary>Writes the file and returns its path, or null when there is nothing to write.</summary>
        public static string Write(bool always)
        {
            var project = Directory.GetCurrentDirectory();
            int warns;
            var lines = ErrorLines(out warns);
            if (lines.Count == 0 && !always) return null;

            var sb = new StringBuilder();
            sb.AppendLine("HR//0D editor diagnostics");
            sb.AppendLine("written   " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("unity     " + Application.unityVersion + "   platform " + Application.platform);
            sb.AppendLine("project   " + project);
            sb.AppendLine("errors    " + Count(lines, "ERROR") + "   warnings " + warns);
            sb.AppendLine();
            sb.AppendLine("--- the console, in the order the editor raised it -------------------------------");
            if (lines.Count == 0) sb.AppendLine("(empty)");
            for (int i = 0; i < lines.Count; i++) sb.AppendLine(lines[i]);
            sb.AppendLine();
            sb.AppendLine("--- the assemblies, as this editor sees them ------------------------------------");
            var defs = Directory.GetFiles(Path.Combine(project, "Assets", "Scripts"), "*.asmdef", SearchOption.AllDirectories);
            for (int i = 0; i < defs.Length; i++)
            {
                sb.AppendLine(Path.GetFileName(defs[i]) + ":");
                sb.AppendLine(File.ReadAllText(defs[i]));
            }
            sb.AppendLine();
            sb.AppendLine("--- what to do with this file ------------------------------------------------");
            sb.AppendLine("Send it back. Every line above is a fact about YOUR editor; none of it can be guessed from here.");

            string path;
            try
            {
                var dir = Path.Combine(project, "Library");
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, FileName);
                File.WriteAllText(path, sb.ToString());
            }
            catch (Exception ex)
            {
                // Library can be read-only on a locked profile; the project root always works.
                path = Path.Combine(project, FileName);
                try { File.WriteAllText(path, sb.ToString()); }
                catch (Exception) { Debug.LogError("[HR//0D] could not write diagnostics: " + ex.Message); return null; }
            }
            return path;
        }

        private static int Count(List<string> lines, string prefix)
        {
            var n = 0;
            for (int i = 0; i < lines.Count; i++) if (lines[i].StartsWith(prefix, StringComparison.Ordinal)) n++;
            return n;
        }

        private static Type FindType(string fullName)
        {
            var t = Type.GetType(fullName + ", UnityEditor");
            if (t != null) return t;
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                t = asms[i].GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }
    }

    /// One-shot: a failed compile writes the file without being asked. Separate from Diagnostics so that a
    /// method with [InitializeOnLoad] is the only thing that runs on load, and it cannot throw.
    [InitializeOnLoad]
    public static class DiagnosticsOnFailedCompile
    {
        static DiagnosticsOnFailedCompile()
        {
            EditorApplication.delayCall += () =>
            {
                try { if (EditorUtility.scriptCompilationFailed) Diagnostics.Write(false); }
                catch (Exception) { }
            };
        }
    }
}
