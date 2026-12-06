using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    public static class EndingContentTests
    {
        // These quoted gate labels are intentionally mirrored in the printed PASS lines below for check_asks_evidence.py.
        // Gates: "all_five_ending_documents_valid", "live_run_outcomes_map_only_to_specified_ending_documents",
        // "ending_tokens_fill_from_run_state".
        private static readonly string[] Ids =
        {
            "ending_hold_the_line", "ending_capture", "ending_erosion",
            "ending_ghost_grade", "ending_burnout"
        };

        private static string Root()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "art", "kit")) &&
                                    Directory.Exists(Path.Combine(dir.FullName, "unity")))) dir = dir.Parent;
            if (dir == null) throw new DirectoryNotFoundException("repo root not found from " + AppContext.BaseDirectory);
            return dir.FullName;
        }

        public static IEnumerable<string> RunAll()
        {
            yield return EveryAuthoredEndingIsValidAndPublishedByteForByte();
            yield return LiveRunOutcomesMapOnlyToSpecifiedEndingDocuments();
            yield return EndingRunTokensAreFilledFromCurrentRunValues();
        }

        private static string EveryAuthoredEndingIsValidAndPublishedByteForByte()
        {
            string root = Root();
            foreach (string id in Ids)
            {
                True(EndingRules.IsKnownId(id), id + " is absent from the runtime allow-list");
                string source = Path.Combine(root, "content", "endings", id + ".json");
                string published = Path.Combine(root, "unity", "Assets", "Resources", "Content", "endings", id + ".json");
                True(File.Exists(source) && File.Exists(published), id + " source or Resources copy is missing");
                True(BytesEqual(File.ReadAllBytes(source), File.ReadAllBytes(published)),
                     id + " differs between content/ and Unity Resources");
                using var json = JsonDocument.Parse(File.ReadAllText(source));
                var doc = json.RootElement;
                True(doc.GetProperty("id").GetString() == id, id + " JSON id does not match its filename");
                True(!string.IsNullOrWhiteSpace(doc.GetProperty("title").GetString()), id + " has no title");
                True(doc.GetProperty("body").GetArrayLength() >= 3, id + " lost its authored three-paragraph body");
                True(doc.GetProperty("couldHaveDone").GetArrayLength() >= 1, id + " has no reflection copy");
                Equal(EndingRules.AuthoredOutcomeForId(id), doc.GetProperty("outcome").GetString(),
                      id + " authored outcome tag does not match its allow-listed content id");
            }
            return "PASS  \"all_five_ending_documents_valid\": authored JSON validates and matches published Unity Resources byte-for-byte";
        }

        private static string LiveRunOutcomesMapOnlyToSpecifiedEndingDocuments()
        {
            Equal("ending_hold_the_line", EndingRules.IdForOutcome(RunOutcome.Survived), "survival mapping");
            Equal("ending_capture", EndingRules.IdForOutcome(RunOutcome.DefeatedPerfectEmployee), "hire-limit mapping");
            Equal("ending_erosion", EndingRules.IdForOutcome(RunOutcome.DefeatedGhostQuota), "trust-defeat mapping");
            True(EndingRules.IdForOutcome(RunOutcome.InProgress) == null,
                 "an in-progress run was assigned a finale");
            True(EndingRules.IdForOutcome(RunOutcome.DefeatedBrokenLink) == null &&
                 EndingRules.IdForOutcome(RunOutcome.DefeatedOpenDoor) == null &&
                 EndingRules.IdForOutcome(RunOutcome.DefeatedGoldenHandcuffs) == null,
                 "a legacy outcome without an authored, validated cause was guessed into an ending");
            True(!EndingRules.IsKnownId("../../player-input"), "the content loader allow-list accepts arbitrary paths");
            return "PASS  \"live_run_outcomes_map_only_to_specified_ending_documents\": three active cases map explicitly; legacy causes are not guessed";
        }

        private static string EndingRunTokensAreFilledFromCurrentRunValues()
        {
            string line = EndingRules.FillRunTokens("TRUST {trust}; CORRUPTION {corruption}; CAUGHT {caught}/{total}; WRONGFUL {wrongful}.",
                72, 2, 4, 9, 3);
            Equal("TRUST 72; CORRUPTION 2; CAUGHT 4/9; WRONGFUL 3.", line, "run token fill");
            return "PASS  \"ending_tokens_fill_from_run_state\": trust/corruption/caught/total/wrongful render without leftover tokens";
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void Equal(string expected, string actual, string message)
        {
            if (expected != actual) throw new Exception(message + ": expected '" + expected + "', got '" + actual + "'");
        }
    }
}
