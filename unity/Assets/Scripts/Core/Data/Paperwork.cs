// HR//0D -- Paperwork: the letter is read ONCE, and what you flagged is what you carry to the stamp.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine)
// Owner: Agent (written) / Dev A (owns the letter UI). Started 2026-11-26.
//
// USER DECISION 2026-11-26, question 2: a letter CANNOT be reopened after the stamp.
//   "One read, then commit." That is the whole weight of the flag choice -- if you can re-read, you
//   can also re-decide, and the flags become a scouting report instead of a judgement.
//
// WHAT LIVES HERE AND NOT IN THE VIEW
//   The letter body is GENERATED FROM THE RECORD (deterministic, invariant I7) rather than stored, so
//   a save file does not have to carry five days of prose. The one thing that must be stored is the
//   RUN'S LORE SEED -- and that is derived from the seed that is already in the save.
using System;
using System.Collections.Generic;
using System.Text;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Data
{
    /// <summary>
    /// The one applicant-specific false identification claim paired with a shipped, inspectable face artifact.
    /// This is authored data, not a truth classifier: the sprite variant selects the clue and the corresponding
    /// generated letter line. Human applicants never receive a profile.
    /// </summary>
    public sealed class ApplicantContradiction
    {
        public readonly string SpriteKey;
        public readonly string Artifact;
        public readonly string TellId;
        public readonly string Claim;

        private ApplicantContradiction(string spriteKey, string artifact, string tellId, string claim)
        {
            SpriteKey = spriteKey;
            Artifact = artifact;
            TellId = tellId;
            Claim = claim;
        }

        private static readonly Dictionary<string, ApplicantContradiction> Profiles =
            new Dictionary<string, ApplicantContradiction>(StringComparer.Ordinal)
        {
            { "synthetic_polished_a", new ApplicantContradiction("synthetic_polished_a", "seam",
                TellCatalog.PortraitBlendSeam, "The edge of my hair in the submitted photo is soft and uneven, not a straight cut.") },
            { "synthetic_polished_b", new ApplicantContradiction("synthetic_polished_b", "skin_band",
                TellCatalog.PortraitSkinBand, "The shading from my jaw into my neck changes gradually.") },
            { "synthetic_polished_c", new ApplicantContradiction("synthetic_polished_c", "mirror",
                TellCatalog.PortraitAsymmetry, "My submitted photo shows one small beauty mark on my right cheek only.") },
            { "synthetic_cloned_a", new ApplicantContradiction("synthetic_cloned_a", "ear",
                TellCatalog.PortraitEarRectangle, "The visible ear in my submitted photo has a rounded outer edge.") },
            { "synthetic_cloned_b", new ApplicantContradiction("synthetic_cloned_b", "seam",
                TellCatalog.PortraitBlendSeam, "The edge of my hair in the submitted photo is soft and uneven, not a straight cut.") },
            { "synthetic_collusion_a", new ApplicantContradiction("synthetic_collusion_a", "mirror",
                TellCatalog.PortraitAsymmetry, "My submitted photo shows one small beauty mark on my right cheek only.") },
            { "synthetic_collusion_b", new ApplicantContradiction("synthetic_collusion_b", "shadow",
                TellCatalog.PortraitNeckShadow, "The photograph shows a clear shadow beneath my jaw.") }
        };

        public static ApplicantContradiction ForSprite(string spriteKey)
        {
            ApplicantContradiction profile;
            return !string.IsNullOrEmpty(spriteKey) && Profiles.TryGetValue(spriteKey, out profile) ? profile : null;
        }
    }

    /// <summary>Deterministic, offline-safe application links used to teach visible domain comparison.</summary>
    public static class ApplicationLinkRules
    {
        public const string DomainSuffix = ".example";

        public static string OfficialDomainFor(ApplicantRecord applicant)
        {
            string employer = applicant == null ? string.Empty : applicant.employer ?? string.Empty;
            switch (employer)
            {
                case "Northwind Logistics": return "northwind.example";
                case "Cebu Pacific Data Services": return "cebupacific.example";
                case "Meridian Bank": return "meridian.example";
                case "Pacific Ridge Health": return "pacificridge.example";
                case "Ayala Systems Group": return "ayala.example";
                case "Kalayaan Telecom": return "kalayaan.example";
                case "Veritas Compliance": return "veritas.example";
                case "Sampaguita Foods": return "sampaguita.example";
                case "Bisaya Freight": return "bisayafreight.example";
                case "Tala Insurance": return "talainsurance.example";
                default: return "employer.example";
            }
        }

        private static uint StableHash(ApplicantRecord applicant, int seed)
        {
            unchecked
            {
                uint hash = 2166136261;
                hash = (hash ^ (uint)seed) * 16777619;
                string id = applicant == null ? string.Empty : applicant.id ?? string.Empty;
                for (int i = 0; i < id.Length; i++) hash = (hash ^ id[i]) * 16777619;
                return hash;
            }
        }

        private static string LookalikeDomain(string domain, uint hash)
        {
            // Keep the deception to inspectable host patterns: one-character swaps, or a misleading brand
            // label embedded under another reserved example host. No live brand or domain is used.
            string brand = domain.EndsWith(DomainSuffix, StringComparison.Ordinal)
                ? domain.Substring(0, domain.Length - DomainSuffix.Length) : domain;
            switch ((hash >> 3) % 3u)
            {
                case 1:
                {
                    int at = brand.IndexOf('i');
                    if (at >= 0) return brand.Substring(0, at) + "1" + brand.Substring(at + 1) + DomainSuffix;
                    at = brand.IndexOf('o');
                    if (at >= 0) return brand.Substring(0, at) + "0" + brand.Substring(at + 1) + DomainSuffix;
                    return "secure-" + domain;
                }
                case 2:
                    return brand + ".careers.example";
                default:
                    return "careers-" + brand + DomainSuffix;
            }
        }

        private static string RoleSlug(string role)
        {
            var slug = new StringBuilder();
            bool dash = false;
            string source = (role ?? "open role").ToLowerInvariant();
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                if (c >= 'a' && c <= 'z' || c >= '0' && c <= '9')
                {
                    if (dash && slug.Length > 0) slug.Append('-');
                    slug.Append(c);
                    dash = false;
                }
                else dash = true;
            }
            return slug.Length == 0 ? "open-role" : slug.ToString();
        }

        private static string ApplicationPath(ApplicantRecord applicant, uint hash)
        {
            string role = RoleSlug(applicant.role);
            string req = (1000u + ((hash >> 8) % 9000u)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            switch ((hash >> 5) % 3u)
            {
                case 1: return "/jobs/" + role + "/application?source=careers&ref=" + req;
                case 2: return "/talent/openings/" + role + "/submit?posting=" + req;
                default: return "/careers/jobs/" + role + "/apply?req=" + req;
            }
        }

        /// <summary>
        /// Give one applicant in three a link, using a stable hash so the established generation RNG stream is
        /// untouched. Human/bait links use the stated employer host. Synthetic links use a visible host mismatch.
        /// All examples are reserved .example addresses; every URL is printed inertly and is never opened.
        /// </summary>
        public static string ForApplicant(ApplicantRecord applicant, int seed)
        {
            if (applicant == null) return string.Empty;
            uint hash = StableHash(applicant, seed);
            if (hash % 3u != 0u) return string.Empty;
            string official = OfficialDomainFor(applicant);
            string host = applicant.Truth == GroundTruth.Synthetic ? LookalikeDomain(official, hash) : official;
            return "https://" + host + ApplicationPath(applicant, hash);
        }

        /// <summary>The ASCII hostname shown as a separate, explicit comparison row beside the full inert URL.</summary>
        public static string HostFor(string url)
        {
            Uri parsed;
            return !string.IsNullOrEmpty(url) && Uri.TryCreate(url, UriKind.Absolute, out parsed)
                ? parsed.Host.ToLowerInvariant() : string.Empty;
        }

        public static bool IsDomainMismatch(string url, string officialDomain)
        {
            Uri parsed;
            return !string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(officialDomain) &&
                   Uri.TryCreate(url, UriKind.Absolute, out parsed) &&
                   string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(parsed.UserInfo, string.Empty, StringComparison.Ordinal) &&
                   !string.Equals(parsed.Host, officialDomain, StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class Paperwork
    {
        /// <summary>Name of the company the player works for. Fixed, because it is on every wall.</summary>
        public const string Company = "NORTHSTAR LOGISTICS";

        public ApplicantRecord applicant;
        public string title;
        public string body;
        public string signature;
        public List<FlagOption> flags = new List<FlagOption>();
        public HashSet<string> flagged = new HashSet<string>();

        /// <summary>Set at the stamp. After this the letter can never be opened again (user decision).</summary>
        public bool readClosed;
        public int pageIndex;

        public bool CanOpen => !readClosed;
        public bool HasOpenFlags => flagged.Count > 0;

        /// <summary>Returns the authored body-clue profile for a generated synthetic, never for a human.</summary>
        public static ApplicantContradiction ContradictionFor(ApplicantRecord a)
        {
            if (a == null || !a.IsSynthetic) return null;
            return ContradictionForSprite(Appearances.KeyFor(a));
        }

        public static ApplicantContradiction ContradictionForSprite(string spriteKey)
        {
            return ApplicantContradiction.ForSprite(spriteKey);
        }

        /// <summary>
        /// +1 for every flag that was true, -1 for every flag that was not. Named flags reach the
        /// debrief; the number never appears on the glass (the CRT does not grade the player).
        /// </summary>
        public int Score
        {
            get
            {
                int s = 0;
                foreach (var f in flags)
                {
                    if (!flagged.Contains(f.id)) continue;
                    s += f.isReal ? 1 : -1;
                }
                return s;
            }
        }

        /// <summary>Trust owed back (right flags) or taken (wrong flags), applied when the stamp lands.</summary>
        public int TrustDelta
        {
            get
            {
                int d = 0;
                foreach (var f in flags)
                    if (flagged.Contains(f.id)) d += f.isReal ? f.trustDelta : -f.trustDelta;
                return d;
            }
        }

        public bool Toggle(string flagId)
        {
            if (readClosed) return false;                 // no edit after the stamp either
            if (!flagged.Remove(flagId)) flagged.Add(flagId);
            return true;
        }

        public void CloseForStamp() { readClosed = true; }

        // ------------------------------------------------------------------ generation
        /// <summary>
        /// Builds the letter for one applicant. Deterministic in (seed, applicant.id): the same run
        /// always produces the same letter, and the tells in the prose match the flags offered.
        /// </summary>
        public static Paperwork For(ApplicantRecord a, int runSeed)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            var p = new Paperwork { applicant = a };
            var rng = new Random(Hash(runSeed, a.id));
            bool fake = a.IsSynthetic || a.Truth == GroundTruth.HumanBait;

            p.title = "COVER LETTER  " + (a.fullName ?? "APPLICANT").ToUpperInvariant();
            p.body = fake ? FakeBody(a, rng) : RealBody(a, rng);
            var contradiction = ContradictionFor(a);
            if (contradiction != null)
                p.body += "\n\nIDENTIFICATION NOTE: " + contradiction.Claim;
            p.signature = Signature(a, fake, rng);
            // A fair reference point is printed on every application, whether or not a link is present.
            // The link itself is inert text; the player compares its complete host without leaving the game.
            p.body += "\n\nOFFICIAL DOMAIN: " + ApplicationLinkRules.OfficialDomainFor(a);
            if (!string.IsNullOrEmpty(a.applicationUrl))
            {
                p.body += "\nLINK HOST: " + ApplicationLinkRules.HostFor(a.applicationUrl);
                p.body += "\nAPPLICATION LINK: " + a.applicationUrl;
            }
            // The signature is part of the letter the player reads, so it is part of the text the flags
            // are derived from. Passing the body alone made "NO SIGNATURE" true on EVERY letter --
            // caught by the 40-seed test, not by reading the code.
            p.flags = LetterFlags.Build(a, p.body + "\n" + p.signature);
            return p;
        }

        private static int Hash(int seed, string id)
        {
            unchecked
            {
                int h = seed * 397;
                foreach (char c in id ?? string.Empty) h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }

        private static string RealBody(ApplicantRecord a, Random rng)
        {
            var sb = new StringBuilder();
            sb.Append(Pick(rng, new[]
            {
                "Dear Hiring Team,", "Hello Hiring Team,", "To the Northstar Hiring Team,"
            })).Append("\n\n");
            sb.Append("I am applying for the ").Append((a.role ?? "open").ToLowerInvariant())
              .Append(" position at ").Append(Company).Append(". ");
            if (!string.IsNullOrEmpty(a.employer))
                sb.Append("I have spent ").Append(a.yearsExperience).Append(" years at ")
                  .Append(a.employer).Append(" and I am looking for work closer to home. ");
            if (!string.IsNullOrEmpty(a.university))
                sb.Append("I finished my studies at ").Append(a.university).Append(" in ")
                  .Append(a.graduationYear).Append(". ");
            sb.Append(Pick(rng, new[]
            {
                "I am available to start on short notice.",
                "I can provide references from my previous supervisor.",
                "I work well with a fixed daily list and I do not need to be chased."
            }));
            sb.Append("\n\n").Append(Pick(rng, new[]
            {
                "Thank you for your time.",
                "Thank you for considering my application.",
                "I appreciate your consideration."
            }));
            return sb.ToString();
        }

        private static string FakeBody(ApplicantRecord a, Random rng)
        {
            // A synthetic writes a letter that flatters the reader, not one that answers the job.
            // A human bait writes one that pressures. Both carry paper tells on purpose.
            var sb = new StringBuilder();
            if (a.Truth == GroundTruth.HumanBait)
            {
                sb.Append(Pick(rng, new[]
                {
                    "Dear Sir/Madam,\n\nYour application was selected immediately. To activate your slot, pay a processing fee of 500 pesos and send a deposit today. This offer is urgent and expires in two hours, so reply now.\n\nThank you",
                    "Dear Sir/Madam,\n\nSelected immediately: activate your slot with a processing fee of 500 pesos and a deposit today. The offer is urgent; it expires in two hours, so reply now.\n\nThank you",
                    "Dear Sir/Madam,\n\nYour application was selected immediately. A processing fee of 500 pesos and a deposit today will activate the slot. This urgent offer expires in two hours; reply now.\n\nThank you"
                }));
            }
            else
            {
                sb.Append(Pick(rng, new[]
                {
                    "Dear [NAME],\n\nI have reviewed your requirements and I meet every one of them. My records are complete and my references are available immediately. I can start today and require no training.\n\nThank you",
                    "Dear [NAME],\n\nEvery requirement has been reviewed and met. My records are complete; references are available immediately. I can begin today and require no training.\n\nThank you",
                    "Dear [NAME],\n\nI meet each requirement on your list. My records are complete, references are available immediately, and I can start today without training.\n\nThank you"
                }));
            }
            return sb.ToString();
        }

        private static string Signature(ApplicantRecord a, bool fake, Random rng)
        {
            // The missing-signature tell has to be a real absence, so the fake letters drop it
            // deterministically -- not at random, or the same applicant would sign on one run and
            // not the next, breaking invariant I7.
            if (fake && rng.Next(2) == 0) return string.Empty;
            return "Regards,\n" + (a.fullName ?? string.Empty);
        }

        private static string Pick(Random rng, string[] options) => options[rng.Next(options.Length)];
    }
}
