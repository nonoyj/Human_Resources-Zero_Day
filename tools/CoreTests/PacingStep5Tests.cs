// HR//0D -- pacing plan Step 5: one authored letter/body contradiction per synthetic.
// Test-only assertions exercise the production RunGenerator, Paperwork and EvidenceLedger paths.
using System;
using System.Collections.Generic;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Game.Interaction;

namespace HRZeroDay.Tests
{
    internal static class PacingStep5Tests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return GeneratedClaimsMatchOneReachableBodyTell();
            yield return HonestApplicantsHaveNoContradictionClaim();
            yield return LetterAndProfileStayDeterministic();
        }

        private static string GeneratedClaimsMatchOneReachableBodyTell()
        {
            var seenSprites = new HashSet<string>(StringComparer.Ordinal);
            int syntheticCount = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var generator = new RunGenerator(seed);
                for (int day = 1; day <= 5; day++)
                {
                    foreach (var applicant in generator.GenerateDay(day))
                    {
                        if (!applicant.IsSynthetic) continue;
                        syntheticCount++;
                        var profile = Paperwork.ContradictionFor(applicant);
                        if (profile == null)
                            return "FAIL  pacing_step5  synthetic " + applicant.id + " has no contradiction profile";
                        seenSprites.Add(Appearances.KeyFor(applicant));
                        if (!applicant.tellsPresent.Contains(profile.TellId))
                            return "FAIL  pacing_step5  " + applicant.spriteKey + " lacks its paired tell " + profile.TellId;

                        var letter = Paperwork.For(applicant, seed);
                        if (Count(letter.body, "IDENTIFICATION NOTE:") != 1 ||
                            Count(letter.body, profile.Claim) != 1)
                            return "FAIL  pacing_step5  " + applicant.id + " must print exactly one paired claim";

                        var ledger = new EvidenceLedger();
                        ledger.Begin(applicant);
                        var observation = ledger.InspectArtifact(profile.Artifact, day, 10f);
                        if (observation == null || !observation.IsEvidence || observation.TellId != profile.TellId)
                            return "FAIL  pacing_step5  " + applicant.id + " claim is not returned by " + profile.Artifact;

                        foreach (var artifact in ApplicantHotspots)
                        {
                            if (artifact == profile.Artifact) continue;
                            var other = ledger.InspectArtifact(artifact, day, 10f);
                            if (other != null && other.IsEvidence && other.TellId == profile.TellId)
                                return "FAIL  pacing_step5  " + applicant.id + " claim resolves at more than one hotspot";
                        }
                    }
                }
            }

            foreach (var archetype in new[]
            {
                Archetype.SyntheticPolished, Archetype.SyntheticCloned, Archetype.SyntheticCollusion
            })
            {
                foreach (var sprite in Appearances.For(archetype))
                {
                    if (!seenSprites.Contains(sprite))
                        return "FAIL  pacing_step5  no generated applicant exercised sprite profile " + sprite;
                    if (Paperwork.ContradictionForSprite(sprite) == null)
                        return "FAIL  pacing_step5  missing profile for shipped synthetic sprite " + sprite;
                }
            }

            return "PASS  pacing step 5: " + syntheticCount +
                   " generated synthetics each have one letter claim matched to exactly one live face hotspot; all 7 sprite profiles exercised";
        }

        private static string HonestApplicantsHaveNoContradictionClaim()
        {
            int honestCount = 0, baitCount = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                var generator = new RunGenerator(seed);
                for (int day = 1; day <= 5; day++)
                {
                    foreach (var applicant in generator.GenerateDay(day))
                    {
                        if (applicant.Truth != GroundTruth.Human && applicant.Truth != GroundTruth.HumanBait)
                            continue;
                        var profile = Paperwork.ContradictionFor(applicant);
                        if (profile != null)
                            return "FAIL  pacing_step5  non-synthetic " + applicant.id + " received a synthetic contradiction profile";
                        var letter = Paperwork.For(applicant, seed);
                        if (letter.body.IndexOf("IDENTIFICATION NOTE:", StringComparison.Ordinal) >= 0)
                            return "FAIL  pacing_step5  non-synthetic " + applicant.id + " received a false identification note";
                        if (applicant.Truth == GroundTruth.HumanBait)
                        {
                            baitCount++;
                            continue;
                        }

                        string expectedRole = "applying for the " + (applicant.role ?? "open").ToLowerInvariant() +
                                              " position at " + Paperwork.Company;
                        if (letter.body.IndexOf(expectedRole, StringComparison.OrdinalIgnoreCase) < 0)
                            return "FAIL  pacing_step5  honest letter " + applicant.id + " lost its role/company facts";
                        if (!string.IsNullOrEmpty(applicant.employer))
                        {
                            string employment = "I have spent " + applicant.yearsExperience + " years at " + applicant.employer;
                            if (letter.body.IndexOf(employment, StringComparison.Ordinal) < 0)
                                return "FAIL  pacing_step5  honest letter " + applicant.id + " contradicts its employer/tenure record";
                        }
                        if (!string.IsNullOrEmpty(applicant.university))
                        {
                            string education = "I finished my studies at " + applicant.university + " in " + applicant.graduationYear;
                            if (letter.body.IndexOf(education, StringComparison.Ordinal) < 0)
                                return "FAIL  pacing_step5  honest letter " + applicant.id + " contradicts its education record";
                        }
                        honestCount++;
                    }
                }
            }
            return "PASS  pacing step 5 negative control: " + honestCount +
                   " honest-human letters agree with their role/employment/education records and contain no false note; " +
                   baitCount + " human-bait letters also receive no synthetic face claim";
        }

        private static string LetterAndProfileStayDeterministic()
        {
            var first = new RunGenerator(711);
            var second = new RunGenerator(711);
            for (int day = 1; day <= 5; day++)
            {
                var a = first.GenerateDay(day);
                var b = second.GenerateDay(day);
                if (a.Count != b.Count) return "FAIL  pacing_step5  same-seed roster count changed";
                for (int i = 0; i < a.Count; i++)
                {
                    if (a[i].id != b[i].id || a[i].spriteKey != b[i].spriteKey)
                        return "FAIL  pacing_step5  same seed changed applicant identity or sprite";
                    var p = Paperwork.For(a[i], 711);
                    var q = Paperwork.For(b[i], 711);
                    if (p.body != q.body || p.signature != q.signature)
                        return "FAIL  pacing_step5  same seed changed the paired letter";
                }
            }
            return "PASS  pacing step 5 claim text is stable for the same run seed and applicant";
        }

        private static int Count(string value, string needle)
        {
            if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(needle)) return 0;
            int count = 0, at = 0;
            while ((at = value.IndexOf(needle, at, StringComparison.Ordinal)) >= 0)
            {
                count++;
                at += needle.Length;
            }
            return count;
        }

        private static readonly string[] ApplicantHotspots =
        {
            "seam", "mirror", "ear", "glasses_merge", "skin_band", "hands",
            "straight_badge", "shadow", EvidenceMap.NoBlinkArtifact
        };
    }
}
