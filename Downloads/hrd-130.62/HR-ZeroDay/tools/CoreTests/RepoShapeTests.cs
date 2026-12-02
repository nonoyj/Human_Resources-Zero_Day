// HR//0D -- the two whole-tree facts a compile-only gate can never see.
//
// Every check in this file exists because a round shipped green here and failed on the player's machine:
//
//   * BUG-157: `noEngineReferences: true` in an .asmdef. The editor then has no UnityEngine assembly for that
//     folder, every file under it that names a UnityEngine type is a compile error, and the player gets
//     "All compiler errors have to be fixed before you can enter playmode!" with 25 errors and no cause. The
//     stub build is named UnityEngine too, so `dotnet build CompileCheck` was green on the identical tree.
//     tools/check_asmdefs.py is the gate; this is the regression test that the gate keeps its teeth.
//
//   * no .meta for a script or a .json. Inside a generated .unity file every object needs a fileID, and a
//     script's fileID is derived from a GUID that only exists in a committed .meta. Re-importing an asset
//     changes it. The scene is built from code (so the repo never ships a .unity), which means the metas are
//     the only thing standing between a fresh clone and a scene full of missing components.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace HRZeroDay.Tests
{
    internal static class RepoShapeTests
    {
        private const string Assets = "unity/Assets";

        public static IEnumerable<string> RunAll()
        {
            yield return EveryAssemblyBracesForTheEngine();
            yield return EveryTestAssemblyIsEditorOnly();
            yield return EverySourceFileUnderAssetsHasAMeta();
            yield return NoEditorFileIsHiddenByAGuard();
            yield return AssetExistenceIsAskedTheWayUnityAnswersIt();
        }

        /// <summary>
        /// The rule this file exists for: an .asmdef that every file inside it puts a UnityEngine type behind,
        /// imported into an assembly with no engine reference, is a project that cannot compile. This is the
        /// mechanical half of check_asmdefs.py -- deliberately the same question, asked with a parser the C#
        /// side can run so it fails during `dotnet run` as well, on the machine that has no python either.
        /// </summary>
        private static string EveryAssemblyBracesForTheEngine()
        {
            var defs = Directory.Exists(Assets)
                ? Directory.GetFiles(Path.Combine(Assets, "Scripts"), "*.asmdef", SearchOption.AllDirectories)
                : new string[0];
            if (defs.Length == 0) return "FAIL  no .asmdef under unity/Assets/Scripts -- everything lands in Assembly-CSharp";

            var bad = new List<string>();
            foreach (var def in defs)
            {
                var text = File.ReadAllText(def);
                if (!text.Contains("\"noEngineReferences\": true")) continue;
                var folder = Path.GetDirectoryName(def);
                // COMMENTS DO NOT COUNT. The first version of this check flagged five Core files that only
                // MENTION UnityEngine in a sentence -- and a gate that cries wolf is a gate that gets disabled.
                // The python gate (tools/check_asmdefs.py) is the authority; this is the same question asked
                // with a comment stripper so the answer cannot differ.
                var offenders = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                    .Where(f => Regex.IsMatch(StripComments(File.ReadAllText(f)),
                                               @"\busing\s+UnityEngine\b|\bUnityEngine\."))
                    .Select(Path.GetFileName).ToList();
                if (offenders.Count > 0)
                    bad.Add(Path.GetFileName(def) + " (" + offenders.Count + " file(s), first: " + offenders[0] + ")");
            }
            if (bad.Count > 0)
            {
                bad.Sort(StringComparer.Ordinal);
                return "FAIL  " + bad.Count + " asmdef declares noEngineReferences: true while the code inside " +
                       "it uses UnityEngine: " + string.Join(", ", bad.ToArray()) +
                       ". In the editor that is one compile error PER FILE -- the player's 25 errors and the " +
                       "blocked Play mode. Run: python tools/check_asmdefs.py";
            }
            return "PASS  no asmdef denies the engine the code inside it uses (" + defs.Length + " assemblies)";
        }

        /// <summary>Everything after `//` on a line, removed. Enough for this file: no string literals here
        /// contain the text it looks for, and an over-eager stripper can only make the check quieter, never
        /// louder.</summary>
        private static string StripComments(string text)
        {
            return Regex.Replace(text, @"//[^\n]*", string.Empty);
        }

        /// <summary>
        /// includePlatforms must be ["Editor"] for anything that names UnityEditor, and for a test assembly
        /// always -- a test folder compiled into a player build is the 0xc0000005 editor crash of v130.39.
        /// </summary>
        private static string EveryTestAssemblyIsEditorOnly()
        {
            var tests = Directory.Exists(Assets)
                ? Directory.GetFiles(Path.Combine(Assets, "Scripts"), "*.Tests.asmdef", SearchOption.AllDirectories)
                : new string[0];
            if (tests.Length == 0) return "PASS  no test assembly in this project (nothing to scope)";
            var bad = new List<string>();
            foreach (var t in tests)
            {
                var text = File.ReadAllText(t).Replace(" ", string.Empty).Replace("\r", string.Empty);
                if (!text.Contains("\"includePlatforms\":[\"Editor\"]")) bad.Add(Path.GetFileName(t));
            }
            if (bad.Count > 0)
                return "FAIL  test assembly not Editor-only: " + string.Join(", ", bad.ToArray()) +
                       ". A test folder compiled for the player is the editor crash, not a test failure.";
            return "PASS  every test assembly is Editor-only (" + tests.Length + ")";
        }

        /// <summary>
        /// BUG-161: a file in an Editor-only assembly wrapped in `#if UNITY_EDITOR`. The player's editor honours
        /// the symbol and compiles the body; a local gate that does not define it compiles NOTHING and reports
        /// 0 errors about an empty file. That is exactly how v130.41 shipped `CompilationPipeline` broken while
        /// its own CompileCheck said "Game + Editor compile: 0 Error(s)". The asmdef already scopes the folder,
        /// so the guard buys nothing and blinds the gate.
        /// </summary>
        private static string NoEditorFileIsHiddenByAGuard()
        {
            var editor = Path.Combine(Assets, "Scripts", "Editor");
            if (!Directory.Exists(editor)) return "PASS  no Editor assembly on disk";
            var bad = new List<string>();
            var guard = new Regex(@"^[ \t]*#[ \t]*if[ \t]+!?[ \t]*(UNITY_EDITOR|UNITY_STANDALONE|DEVELOPMENT_BUILD)",
                                  RegexOptions.Multiline);
            foreach (var f in Directory.GetFiles(editor, "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(f);
                // Only guards INSIDE the Editor assembly are the bug: the asmdef already scopes the folder, and
                // a guard there is how v130.41 hid a whole file from this gate. `#if UNITY_EDITOR` in Game/ is
                // legitimate -- it is compiled by BOTH passes now (CompileCheck and CompileCheckPlayer).
                var m = guard.Match(text);
                if (m.Success) bad.Add(Path.GetFileName(f) + " (#if " + m.Groups[1].Value + ")");
            }
            if (bad.Count > 0)
            {
                bad.Sort(StringComparer.Ordinal);
                return "FAIL  " + bad.Count + " Editor file(s) are wrapped in a preprocessor guard the local gate " +
                       "does not define: " + string.Join(", ", bad.ToArray()) + ". Your editor compiles the body " +
                       "and mine compiles nothing, so a green gate is a statement about an empty file (BUG-161).";
            }
            return "PASS  no Editor file hides behind a preprocessor guard";
        }

        /// <summary>
        /// BUG-162: `AssetDatabase.LoadAssetAtPath<TextureImporter>(path)` is ALWAYS null. A TextureImporter is
        /// the import settings object for an asset, reached with AssetImporter.GetAtPath; it is never the asset
        /// itself. The pipeline self-check asked exactly that and printed "art not imported at all" over a desk
        /// that was visibly drawing, sending the player to re-import art that was fine. A check that cannot
        /// distinguish pass from fail is worse than no check.
        /// </summary>
        private static string AssetExistenceIsAskedTheWayUnityAnswersIt()
        {
            if (!Directory.Exists(Assets)) return "FAIL  unity/Assets is missing";
            var bad = new List<string>();
            var wrong = new Regex(@"LoadAssetAtPath<[ \t]*(TextureImporter|AssetImporter|TextureImporterSettings|MonoImporter|TrueTypeFontImporter)[ \t]*>",
                                  RegexOptions.Multiline);
            foreach (var f in Directory.GetFiles(Assets, "*.cs", SearchOption.AllDirectories))
            {
                // COMMENTS DO NOT COUNT (learned in v130.41 when the asmdef check flagged five prose mentions):
                // the file that documents this bug must not trip the check that guards against it.
                var m = wrong.Match(StripComments(File.ReadAllText(f)));
                if (m.Success) bad.Add(Path.GetFileName(f) + " (" + m.Value + ")");
            }
            if (bad.Count > 0)
            {
                bad.Sort(StringComparer.Ordinal);
                return "FAIL  " + bad.Count + " file(s) ask LoadAssetAtPath for an IMPORTER, which is always " +
                       "null: " + string.Join(", ", bad.ToArray()) + ". Use AssetImporter.GetAtPath, or ask " +
                       "for the Sprite/Texture2D the game actually loads (BUG-162).";
            }
            return "PASS  every asset-existence check asks for an asset, not for an importer";
        }

        /// <summary>
        /// A committed asset with no committed .meta is an asset Unity re-imports with a NEW guid on every
        /// machine, which silently breaks every reference that was baked against the old one.
        /// </summary>
        private static string EverySourceFileUnderAssetsHasAMeta()
        {
            if (!Directory.Exists(Assets)) return "FAIL  unity/Assets is missing";
            var missing = new List<string>();
            foreach (var path in Directory.GetFiles(Assets, "*.*", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(path);
                if (name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if (name.StartsWith(".", StringComparison.Ordinal)) continue;   // Unity never imports a dot-file
                var ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".cs" && ext != ".json" && ext != ".asmdef") continue;
                if (!File.Exists(path + ".meta")) missing.Add(Path.GetFileName(path));
            }
            if (missing.Count > 0)
            {
                missing.Sort(StringComparer.Ordinal);
                return "FAIL  " + missing.Count + " committed asset(s) have no .meta (first: " + missing[0] +
                       "). Unity will invent a new guid for each on import, so any reference already baked " +
                       "against the old one breaks -- and a fresh clone gets a different project from mine.";
            }
            return "PASS  every .cs/.json/.asmdef under Assets has a committed .meta";
        }
    }
}
