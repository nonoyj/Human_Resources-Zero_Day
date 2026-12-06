// HR//0D -- ScoringService: judges one decision against the hidden truth.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine) -> unit-testable, no scene needed.
// Design: "right call for the wrong reason" still counts as correct, but is flagged so the
// debrief can teach. See docs/05-design-suggestions.md (reason dropdown) + docs/10-analytics-spec.md.
using System.Collections.Generic;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    public sealed class DecisionInput
    {
        public ApplicantRecord Applicant;
        public Decision Decision = Decision.None;
        /// <summary>Null when the player approved.</summary>
        public EvidenceCategory? Reason;
        /// <summary>Tells the player actually opened the surface for (not merely present).</summary>
        public List<string> TellsInspected = new List<string>();
        public List<RevealSurface> SurfacesOpened = new List<RevealSurface>();
        public List<string> ToolsUsed = new List<string>();
        public int SecondsOnCard;
        public int StampsUndone;
        /// <summary>
        /// Trust owed/taken by the paperwork flags the player committed before stamping.
        /// Default 0 keeps every existing caller and test unchanged. Added 2026-11-26 so the
        /// letter mechanic can pay trust through the one place trust is changed (Submit).
        /// </summary>
        public int PaperworkTrustDelta;
        /// <summary>Seeded neutral post-verdict copy variant; never derived from the applicant's truth or score.</summary>
        public int ReceiptVariant;
    }

    public sealed class DecisionResult
    {
        public bool IsCorrect;
        public DecisionQuality Quality;
        /// <summary>Tells that were present but the player never looked at.</summary>
        public List<string> MissedEvidence = new List<string>();
        /// <summary>Neutral procedural acknowledgement; deliberately does not disclose truth, tells, or correctness.</summary>
        public string DebriefLine;
        public int TrustDelta;
        public int WrongfulRejection;   // +1 when a human was rejected
        public int SyntheticHired;      // +1 when a synthetic was approved
        // ---- v130.16, the contain verdict (docs/20) ------------------------------------------------
        /// <summary>+1 when a synthetic was actually contained: it leaves the run.</summary>
        public int SyntheticContained;
        /// <summary>+1 when a REAL PERSON was contained. The worst result in the game.</summary>
        public int HumanContained;
        /// <summary>True when the player pressed CONTAIN without having opened a single surface.</summary>
        public bool ContainWasBlind;
    }

    public static class DecisionReceipt
    {
        private static readonly string[] Lines =
        {
            "DECISION FILED. THE NEXT RECORD IS READY.",
            "ENTRY RECORDED. CONTINUE WHEN READY.",
            "REVIEW CLOSED. THE QUEUE IS UPDATED.",
            "STAMP LOGGED. THE NEXT FILE AWAITS."
        };

        public static string ForVariant(int variant)
        {
            int index = variant % Lines.Length;
            if (index < 0) index += Lines.Length;
            return Lines[index];
        }
    }

    public static class ScoringService
    {
        /// <summary>Trust economy: tuned so one bad day does not end a run, three do.</summary>
        public const int TrustCorrectHuman = 2;      // approving an honest human
        public const int TrustCorrectReject = 4;     // rejecting a synthetic
        public const int TrustWrongfulReject = -8;   // rejecting a human
        public const int TrustSyntheticHired = -12;  // approving a synthetic
        public const int TrustInsufficientReason = -2;
        // v130.16 (docs/20 section 2 and 6): a contain pays more than a rejection because it needs evidence,
        // and a wrongful contain costs more than any other mistake because it lands on a person.
        public const int TrustCorrectContain = 6;
        public const int TrustWrongfulContain = -10;
        public const int TrustBlindContain = -4;

        public static DecisionResult Evaluate(DecisionInput input)
        {
            var result = EvaluateCore(input);
            result.TrustDelta += input.PaperworkTrustDelta;
            result.DebriefLine = DecisionReceipt.ForVariant(input.ReceiptVariant);
            return result;
        }

        private static DecisionResult EvaluateCore(DecisionInput input)
        {
            var a = input.Applicant;
            var r = new DecisionResult();
            bool playerHired = input.Decision == Decision.Approve;
            bool playerRejected = input.Decision == Decision.Reject || input.Decision == Decision.Fire;

            // What the evidence actually supports.
            bool shouldHire = a.Truth == GroundTruth.Human && a.tellsPresent.Count == 0;
            bool shouldReject = a.Truth == GroundTruth.Synthetic || a.Truth == GroundTruth.HumanBait;

            // Missed evidence: present, but never inspected.
            foreach (var t in a.tellsPresent)
                if (!input.TellsInspected.Contains(t)) r.MissedEvidence.Add(t);

            if (playerHired)
            {
                r.IsCorrect = shouldHire;
                r.Quality = r.IsCorrect ? DecisionQuality.CorrectRightReason : DecisionQuality.WrongCall;
                r.TrustDelta = r.IsCorrect ? TrustCorrectHuman : TrustSyntheticHired;
                if (!r.IsCorrect)
                {
                    r.SyntheticHired = 1;
                    r.DebriefLine = "You approved a record that could not be verified. Evidence you never opened: " +
                                    Describe(r.MissedEvidence);
                }
                else
                {
                    r.DebriefLine = "Approved an honest applicant. No tell was present.";
                }
                return r;
            }

            // ---- CONTAIN (v130.16). It is a separate verdict with its own gate, its own prices, and one
            // rule the rest of the game does not have: it needs a surface the player actually opened. Not a
            // tell that happens to be present -- a surface they LOOKED AT. That is the whole lesson: you may
            // not call something a machine because it feels wrong.
            if (input.Decision == Decision.Contain)
            {
                return EvaluateContain(input, r, shouldReject);
            }

            if (playerRejected)
            {
                r.IsCorrect = shouldReject;
                if (!r.IsCorrect)
                {
                    r.Quality = DecisionQuality.WrongCall;
                    r.TrustDelta = TrustWrongfulReject;
                    r.WrongfulRejection = 1;
                    r.DebriefLine = "You rejected a real person. Nothing in this record was contradictory" +
                                    (a.distractorsPresent.Count > 0
                                        ? "; the flags you saw were explained in the cover letter."
                                        : ".");
                    return r;
                }

                // Right call. Was the stated reason actually supported?
                bool reasonSupported = input.Reason.HasValue && IsReasonSupported(a, input.Reason.Value);
                r.Quality = reasonSupported ? DecisionQuality.CorrectRightReason
                                            : DecisionQuality.CorrectWrongReason;
                r.TrustDelta = TrustCorrectReject;
                if (input.Reason.HasValue && input.Reason.Value == EvidenceCategory.Insufficient)
                {
                    r.TrustDelta += TrustInsufficientReason;
                    r.DebriefLine = ExplainReasonMismatch(a, input.Reason.Value);
                }
                else if (!reasonSupported)
                {
                    r.DebriefLine = ExplainReasonMismatch(a, input.Reason.HasValue
                        ? input.Reason.Value : EvidenceCategory.Insufficient);
                }
                else
                {
                    r.DebriefLine = "Correct. You caught: " + Describe(a.tellsPresent);
                }
                return r;
            }

            // No decision was made (should not happen in play).
            r.IsCorrect = false;
            r.Quality = DecisionQuality.WrongCall;
            r.DebriefLine = "No decision recorded.";
            return r;
        }

        /// <summary>
        /// The contain verdict, isolated so its three outcomes cannot leak into the approve/reject economy.
        /// </summary>
        private static DecisionResult EvaluateContain(DecisionInput input, DecisionResult r, bool shouldReject)
        {
            var a = input.Applicant;
            foreach (var t in a.tellsPresent)
                if (!input.TellsInspected.Contains(t)) r.MissedEvidence.Add(t);

            // Blind: no surface opened at all. Refused by the HUD too (docs/20 section 7, step 7.2), but the
            // rule is enforced here as well, because a pad that refuses and a rule that refuses are two
            // different promises and only one of them can be tested headlessly.
            if (input.SurfacesOpened == null || input.SurfacesOpened.Count == 0)
            {
                r.IsCorrect = false;
                r.Quality = DecisionQuality.WrongCall;
                r.TrustDelta = TrustBlindContain;
                r.ContainWasBlind = true;
                r.HumanContained = a.Truth == GroundTruth.Human ? 1 : 0;
                r.WrongfulRejection = a.Truth == GroundTruth.Human ? 1 : 0;
                r.DebriefLine = "You contained a record you never opened. You may not call something a machine " +
                                "because it feels wrong.";
                return r;
            }

            if (shouldReject)
            {
                // A synthetic (or its bait) was contained: the run loses one of them.
                r.IsCorrect = true;
                bool reasonSupported = input.Reason.HasValue && IsReasonSupported(a, input.Reason.Value);
                r.Quality = reasonSupported ? DecisionQuality.CorrectRightReason
                                            : DecisionQuality.CorrectWrongReason;
                r.TrustDelta = TrustCorrectContain;
                r.SyntheticContained = 1;
                r.DebriefLine = reasonSupported
                    ? "Contained. It will not be back: the pool it came from is one smaller. You caught: " +
                      Describe(a.tellsPresent)
                    : ExplainReasonMismatch(a, input.Reason.HasValue
                        ? input.Reason.Value : EvidenceCategory.Insufficient);
                return r;
            }

            // A real person, contained. The loudest result in the game, and counted for the ending.
            r.IsCorrect = false;
            r.Quality = DecisionQuality.WrongCall;
            r.TrustDelta = TrustWrongfulContain;
            r.HumanContained = 1;
            r.WrongfulRejection = 1;
            r.DebriefLine = "THEY WERE A PERSON. You flagged a real person as a machine; the pad said the " +
                            "evidence was there. " + Describe(a.tellsPresent);
            return r;
        }

        /// <summary>
        /// A compact, specific comparison for a correct verdict with an unsupported reason. It names the
        /// selected category and a short, concrete wording of one actual supporting tell. This changes only
        /// the teaching line; the caller has already computed quality and trust.
        /// </summary>
        private static string ExplainReasonMismatch(ApplicantRecord a, EvidenceCategory chosen)
        {
            string selected = EvidenceReasonCopy.Label(chosen);
            if (a != null && a.tellsPresent != null)
            {
                foreach (var id in a.tellsPresent)
                {
                    if (!TellCatalog.Has(id)) continue;
                    var tell = TellCatalog.Get(id);
                    if (tell.Category == chosen) continue;
                    return "You chose " + selected + "; tell: " + tell.DebriefWording + ".";
                }
            }
            return "You chose " + selected + "; no supporting tell was recorded.";
        }

        /// <summary>True when at least one tell of the claimed category is actually present.</summary>
        public static bool IsReasonSupported(ApplicantRecord a, EvidenceCategory reason)
        {
            foreach (var t in a.tellsPresent)
            {
                if (!TellCatalog.Has(t)) continue;
                if (TellCatalog.Get(t).Category == reason) return true;
            }
            return false;
        }

        public static string Describe(List<string> tellIds)
        {
            if (tellIds == null || tellIds.Count == 0) return "nothing";
            var parts = new List<string>();
            foreach (var t in tellIds)
                parts.Add(TellCatalog.Has(t) ? TellCatalog.Get(t).Wording : t);
            return string.Join(" / ", parts.ToArray());
        }
    }
}
