using System;
using System.Collections.Generic;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class DecisionReceiptTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return ReceiptCopyVariesWithoutLeakingTruthOrCorrectness();
            yield return RuntimeReceiptVariantIsSeededByRunAndDay();
        }

        private static string ReceiptCopyVariesWithoutLeakingTruthOrCorrectness()
        {
            var lines = new HashSet<string>();
            for (int variant = 0; variant < 4; variant++)
            {
                string expected = DecisionReceipt.ForVariant(variant);
                lines.Add(expected);
                foreach (GroundTruth truth in new[] { GroundTruth.Human, GroundTruth.Synthetic, GroundTruth.HumanBait })
                foreach (Decision decision in new[] { Decision.Approve, Decision.Reject, Decision.Contain })
                {
                    var applicant = new ApplicantRecord
                    {
                        id = "receipt-" + truth,
                        groundTruthRaw = (int)truth,
                        tellsPresent = new List<string>(),
                        distractorsPresent = new List<string>()
                    };
                    var result = ScoringService.Evaluate(new DecisionInput
                    {
                        Applicant = applicant,
                        Decision = decision,
                        ReceiptVariant = variant
                    });
                    if (result.DebriefLine != expected)
                        return "FAIL  receipt text changed with verdict or hidden ground truth: " + result.DebriefLine;
                    var upper = result.DebriefLine.ToUpperInvariant();
                    foreach (var forbidden in new[] { "HUMAN", "SYNTHETIC", "TELL", "EVIDENCE", "CORRECT", "WRONG", "CAUGHT", "TRUTH" })
                        if (upper.Contains(forbidden)) return "FAIL  receipt reveals " + forbidden + ": " + upper;
                }
            }
            if (lines.Count != 4) return "FAIL  the four neutral post-verdict receipts are not distinct";

            var trueApplicant = new ApplicantRecord { groundTruthRaw = (int)GroundTruth.Human };
            var fakeApplicant = new ApplicantRecord { groundTruthRaw = (int)GroundTruth.Synthetic };
            var trueCall = ScoringService.Evaluate(new DecisionInput { Applicant = trueApplicant, Decision = Decision.Approve });
            var fakeCall = ScoringService.Evaluate(new DecisionInput { Applicant = fakeApplicant, Decision = Decision.Approve });
            if (trueCall.IsCorrect == fakeCall.IsCorrect)
                return "FAIL  hiding the receipt also changed the underlying correctness rule";

            string root = HelpPageTests.RepoRoot();
            string bootstrap = System.IO.File.ReadAllText(System.IO.Path.Combine(root,
                "unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs"));
            if (!bootstrap.Contains("\"DECISION RECORDED\"") || bootstrap.Contains("result.IsCorrect ? correctHeading"))
                return "FAIL  the debrief heading still depends on correctness";
            return "PASS  four seeded procedural receipts vary while remaining identical across approve/reject/contain and all truths; scoring is unchanged";
        }

        private static string RuntimeReceiptVariantIsSeededByRunAndDay()
        {
            var first = new DeskSession(712);
            var same = new DeskSession(712);
            var firstResult = first.Stamp(Decision.Approve, null, 0);
            var sameResult = same.Stamp(Decision.Approve, null, 0);
            if (firstResult.DebriefLine != sameResult.DebriefLine)
                return "FAIL  the same run produced different receipt text for the same first applicant";

            var variants = new HashSet<string>();
            for (int seed = 1; seed <= 32; seed++)
            {
                var session = new DeskSession(seed);
                variants.Add(session.Stamp(Decision.Approve, null, 0).DebriefLine);
            }
            if (variants.Count < 3)
                return "FAIL  different run seeds repeat one receipt line too often (" + variants.Count + " variants)";
            return "PASS  receipt copy is deterministic within a run and varies across run seeds";
        }
    }
}
