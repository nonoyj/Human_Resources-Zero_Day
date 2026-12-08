using System;
using System.Collections.Generic;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;

namespace HRZeroDay.Tests
{
    internal static class LinkTellTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("application_link_rule_is_seeded_and_visible", ApplicationLinkRuleIsSeededAndVisible);
            yield return Check("synthetic_link_mismatch_is_always_inspectable", SyntheticMismatchIsInspectable);
            yield return Check("link_mismatch_is_a_supported_impersonation_reason", LinkMismatchIsSupportedReason);
        }

        private static void ApplicationLinkRuleIsSeededAndVisible()
        {
            int linkedHumans = 0, linkedSynthetics = 0;
            var paths = new HashSet<string>(StringComparer.Ordinal);
            var syntheticHosts = new HashSet<string>(StringComparer.Ordinal);
            for (int seed = 1; seed <= 120; seed++)
            {
                var left = new RunGenerator(seed);
                var right = new RunGenerator(seed);
                for (int day = 1; day <= 5; day++)
                {
                    var a = left.GenerateDay(day);
                    var b = right.GenerateDay(day);
                    True(a.Count == b.Count, "same-seed applicant count drifted");
                    for (int i = 0; i < a.Count; i++)
                    {
                        True(a[i].id == b[i].id && a[i].applicationUrl == b[i].applicationUrl && a[i].officialDomain == b[i].officialDomain,
                             "link assignment changed on replay seed " + seed + " day " + day + " index " + i);
                        bool mismatch = ApplicationLinkRules.IsDomainMismatch(a[i].applicationUrl, a[i].officialDomain);
                        if (!string.IsNullOrEmpty(a[i].applicationUrl))
                        {
                            var uri = new Uri(a[i].applicationUrl);
                            paths.Add(uri.AbsolutePath + uri.Query);
                            True(uri.Scheme == Uri.UriSchemeHttps && uri.AbsolutePath.Split('/').Length >= 4,
                                 "application link lacked a plausible HTTPS careers path");
                            True(ApplicationLinkRules.HostFor(a[i].applicationUrl) == uri.Host.ToLowerInvariant(),
                                 "host parser did not return the normalized link host");
                        }
                        if (a[i].Truth == GroundTruth.Synthetic && !string.IsNullOrEmpty(a[i].applicationUrl))
                        {
                            linkedSynthetics++;
                            syntheticHosts.Add(ApplicationLinkRules.HostFor(a[i].applicationUrl));
                            True(mismatch, "synthetic link did not use a visible mismatch host");
                        }
                        else if (a[i].Truth != GroundTruth.Synthetic && !string.IsNullOrEmpty(a[i].applicationUrl))
                        {
                            linkedHumans++;
                            True(new Uri(a[i].applicationUrl).Host == a[i].officialDomain,
                                 "human/bait application received a deceptive URL");
                            True(!a[i].tellsPresent.Contains(TellCatalog.ApplicationLinkMismatch),
                                 "human/bait received the hard link tell");
                        }

                        var paper = Paperwork.For(a[i], seed);
                        True(paper.body.Contains("OFFICIAL DOMAIN: " + a[i].officialDomain),
                             "the applicant did not see a comparison domain on their own letter");
                        if (!string.IsNullOrEmpty(a[i].applicationUrl))
                        {
                            True(paper.body.Contains("LINK HOST: " + ApplicationLinkRules.HostFor(a[i].applicationUrl)),
                                 "the letter did not print the parsed link host as its own comparison row");
                            True(paper.body.Contains("APPLICATION LINK: " + a[i].applicationUrl),
                                 "the complete application URL is missing from the letter");
                            var lines = LetterLayout.Wrap(paper.body, LetterLayout.Cols);
                            string prefix = "APPLICATION LINK:";
                            int prefixAt = lines.IndexOf(prefix);
                            True(prefixAt >= 0 && prefixAt + 1 < lines.Count,
                                 "the complete application URL is missing from the letter page");
                            var addressLines = new List<string>();
                            for (int line = prefixAt + 1; line < lines.Count && lines[line].Length > 0; line++)
                                addressLines.Add(lines[line]);
                            True(string.Concat(addressLines) == a[i].applicationUrl,
                                 "letter layout clipped or altered URL text: " + a[i].applicationUrl);
                            True(TextWrap.AddressFitsWhole(a[i].applicationUrl, LetterLayout.Cols),
                                 "a complete URL address segment does not fit on the letter: " + a[i].applicationUrl);
                        }
                    }
                }
            }
            True(linkedHumans > 100 && linkedSynthetics > 20,
                 "paired human/synthetic link examples were too sparse: humans=" + linkedHumans + " synthetics=" + linkedSynthetics);
            True(paths.Count >= 3, "the application links did not exercise distinct realistic route shapes: " + paths.Count);
            True(syntheticHosts.Count >= 2, "synthetic hostname examples did not vary across inspectable patterns: " + syntheticHosts.Count);
        }

        private static void SyntheticMismatchIsInspectable()
        {
            int withLink = 0;
            for (int seed = 1; seed <= 120; seed++)
            {
                var generator = new RunGenerator(seed);
                for (int day = 1; day <= 5; day++)
                foreach (var applicant in generator.GenerateDay(day))
                {
                    if (string.IsNullOrEmpty(applicant.applicationUrl) || applicant.Truth != GroundTruth.Synthetic) continue;
                    withLink++;
                    True(applicant.tellsPresent.Contains(TellCatalog.ApplicationLinkMismatch),
                         "printed lookalike URL is not in tellsPresent: " + applicant.id);
                    True(TellCatalog.Get(TellCatalog.ApplicationLinkMismatch).Surface == RevealSurface.CoverLetter,
                         "link tell is not inspectable on the cover letter");
                    True(TellCatalog.IsUnlocked(day, RevealSurface.CoverLetter),
                         "cover-letter link appears on a locked surface");
                    True(TellCatalog.IsHardTell(TellCatalog.ApplicationLinkMismatch),
                         "the mismatch tell is not classified as a hard synthetic tell");
                }
            }
            True(withLink > 20, "no seeded synthetic link examples were generated");
        }

        private static void LinkMismatchIsSupportedReason()
        {
            var applicant = new ApplicantRecord
            {
                id = "link-reason-fixture",
                groundTruthRaw = (int)GroundTruth.Synthetic,
                applicationUrl = "https://n0rthwind.example/careers/apply",
                officialDomain = "northwind.example",
                tellsPresent = new List<string> { TellCatalog.ApplicationLinkMismatch }
            };
            var result = ScoringService.Evaluate(new DecisionInput
            {
                Applicant = applicant,
                Decision = Decision.Reject,
                Reason = EvidenceCategory.Impersonation,
                TellsInspected = new List<string> { TellCatalog.ApplicationLinkMismatch },
                SurfacesOpened = new List<RevealSurface> { RevealSurface.CoverLetter }
            });
            True(result.IsCorrect, "domain mismatch rejection was not correct");
            True(result.Quality == DecisionQuality.CorrectRightReason,
                 "Impersonation did not recognize the visible link mismatch as its evidence");
        }

        private static string Check(string name, Action test)
        {
            try { test(); return "PASS  " + name; }
            catch (Exception ex) { return "FAIL  " + name + ": " + ex.Message; }
        }

        private static void True(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }
    }
}
