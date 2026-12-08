// HR//0D -- standardized, role-relevant work-sample evidence. Identity truth and skill readiness are separate axes.
using System;
using System.Globalization;
using System.Text;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    public enum RoleSkillRating
    {
        Ready = 0,
        Coaching = 1,
        CriticalGap = 2
    }

    public static class RoleSkillRules
    {
        public const int Columns = 24;

        /// <summary>
        /// Stable rating from an independent key. It does not consume the applicant generator's RNG and does not
        /// receive archetype, truth, age, school, employer, referral, or name as inputs.
        /// </summary>
        public static RoleSkillRating RatingFor(int runSeed, string stableApplicantKey, string role)
        {
            unchecked
            {
                uint hash = 2166136261u;
                Add(ref hash, runSeed.ToString(CultureInfo.InvariantCulture));
                Add(ref hash, stableApplicantKey ?? string.Empty);
                Add(ref hash, role ?? string.Empty);
                return (RoleSkillRating)(hash % 3u);
            }
        }

        private static void Add(ref uint hash, string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                hash ^= (byte)(c & 0xff);
                hash *= 16777619u;
                hash ^= (byte)(c >> 8);
                hash *= 16777619u;
            }
            hash ^= 0xffu;
            hash *= 16777619u;
        }

        public static string RoleLabel(string role)
        {
            switch (role)
            {
                case "SOC Tier 1 Analyst": return "SOC TIER 1";
                case "Systems Administrator": return "SYSTEMS ADMIN";
                case "Data Engineer": return "DATA ENGINEER";
                case "Compliance Officer": return "COMPLIANCE";
                case "Network Technician": return "NETWORK TECH";
                case "Incident Responder": return "INCIDENT RESP";
                case "Database Administrator": return "DATABASE ADMIN";
                case "Helpdesk Specialist": return "HELPDESK";
                default: return "OPEN ROLE";
            }
        }

        public static string Task(string role)
        {
            switch (role)
            {
                case "SOC Tier 1 Analyst": return "FLAG UNUSUAL OUTBOUND DATA; PRESERVE LOGS.";
                case "Systems Administrator": return "SCOPE TEMP ACCESS TO LEAST PRIVILEGE.";
                case "Data Engineer": return "MINIMIZE FIELDS; VERIFY EXPORT DESTINATION.";
                case "Compliance Officer": return "VERIFY PURPOSE AND AUTHORITY BEFORE RELEASE.";
                case "Network Technician": return "BLOCK UNAPPROVED EGRESS; KEEP LOGS.";
                case "Incident Responder": return "CONTAIN EGRESS; PRESERVE THE TIMELINE.";
                case "Database Administrator": return "GRANT READ ONLY TO REQUIRED TABLES; SET EXPIRY.";
                case "Helpdesk Specialist": return "CALL A KNOWN CONTACT BEFORE ACCESS CHANGES.";
                default: return "VERIFY NEED, SCOPE, AND SAFE DATA HANDLING.";
            }
        }

        /// <summary>The applicant's standardized submitted work sample for the role task.</summary>
        public static string WorkSample(string role, RoleSkillRating rating)
        {
            switch (role)
            {
                case "SOC Tier 1 Analyst":
                    if (rating == RoleSkillRating.Ready) return "FLAGGED EGRESS; SAVED LOGS; ESCALATED.";
                    if (rating == RoleSkillRating.Coaching) return "FLAGGED EGRESS; LOG PRESERVATION MISSING.";
                    return "MARKED UNKNOWN DESTINATION SAFE.";
                case "Systems Administrator":
                    if (rating == RoleSkillRating.Ready) return "READ ONLY; TIME LIMITED; TICKETED.";
                    if (rating == RoleSkillRating.Coaching) return "APPROVAL ASKED; EXPIRY LEFT OPEN.";
                    return "GRANTED ADMIN ACCESS WITHOUT NEED.";
                case "Data Engineer":
                    if (rating == RoleSkillRating.Ready) return "REMOVED IDS; VERIFIED DESTINATION.";
                    if (rating == RoleSkillRating.Coaching) return "IDS REMOVED; DESTINATION UNCHECKED.";
                    return "EXPORTED FULL IDENTIFIABLE DATA.";
                case "Compliance Officer":
                    if (rating == RoleSkillRating.Ready) return "MATCHED PURPOSE, AUTHORITY, AND SCOPE.";
                    if (rating == RoleSkillRating.Coaching) return "PURPOSE CHECKED; AUTHORITY NOT VERIFIED.";
                    return "RELEASED DATA ON UNSIGNED REQUEST.";
                case "Network Technician":
                    if (rating == RoleSkillRating.Ready) return "BLOCKED UNKNOWN EGRESS; KEPT FLOW LOGS.";
                    if (rating == RoleSkillRating.Coaching) return "EGRESS BLOCKED; LOG RETENTION UNCLEAR.";
                    return "WHITELISTED UNVERIFIED HOST.";
                case "Incident Responder":
                    if (rating == RoleSkillRating.Ready) return "CUT FEED; PRESERVED LOGS AND TIMELINE.";
                    if (rating == RoleSkillRating.Coaching) return "CUT FEED; LOG PRESERVATION OMITTED.";
                    return "RESTARTED HOST; EVIDENCE LOST.";
                case "Database Administrator":
                    if (rating == RoleSkillRating.Ready) return "READ ONLY; TABLE SCOPED; EXPIRING GRANT.";
                    if (rating == RoleSkillRating.Coaching) return "READ ONLY; SCOPE OR EXPIRY MISSING.";
                    return "GRANTED BROAD PRODUCTION ROLE.";
                case "Helpdesk Specialist":
                    if (rating == RoleSkillRating.Ready) return "CALLED KNOWN NUMBER; VERIFIED REQUESTER.";
                    if (rating == RoleSkillRating.Coaching) return "TICKET CHECKED; NO CALLBACK.";
                    return "RESET CREDENTIALS FROM UNVERIFIED MAIL.";
                default:
                    if (rating == RoleSkillRating.Ready) return "VERIFIED REQUEST; LIMITED DATA ACCESS.";
                    if (rating == RoleSkillRating.Coaching) return "REQUEST CHECKED; ONE SAFEGUARD MISSING.";
                    return "GRANTED BROAD ACCESS WITHOUT A VERIFIED NEED.";
            }
        }

        public static string RatingLabel(RoleSkillRating rating)
        {
            switch (rating)
            {
                case RoleSkillRating.Ready: return "READY";
                case RoleSkillRating.Coaching: return "COACHING";
                case RoleSkillRating.CriticalGap: return "CRITICAL GAP";
                default: return "UNRATED";
            }
        }

        public static string RatingMeaning(RoleSkillRating rating)
        {
            switch (rating)
            {
                case RoleSkillRating.Ready: return "MEETS THE TASK SAFEGUARD CHECK.";
                case RoleSkillRating.Coaching: return "SUPERVISION OR TRAINING NEEDED.";
                case RoleSkillRating.CriticalGap: return "A CRITICAL CONTROL WAS MISSED.";
                default: return "ASSESSMENT NOT AVAILABLE.";
            }
        }

        /// <summary>Roles whose routine duties can directly grant, prepare, or constrain access to company data.</summary>
        public static bool IsDataAccessRole(string role)
        {
            return role == "Systems Administrator" || role == "Data Engineer" ||
                   role == "Database Administrator";
        }

        public static bool IsKnownRole(string role)
        {
            return role == "SOC Tier 1 Analyst" || role == "Systems Administrator" || role == "Data Engineer" ||
                   role == "Compliance Officer" || role == "Network Technician" || role == "Incident Responder" ||
                   role == "Database Administrator" || role == "Helpdesk Specialist";
        }

        public static bool IsValidRating(int raw)
        {
            return raw >= (int)RoleSkillRating.Ready && raw <= (int)RoleSkillRating.CriticalGap;
        }

        public static RoleSkillRating RatingFromRaw(int raw)
        {
            return IsValidRating(raw) ? (RoleSkillRating)raw : RoleSkillRating.CriticalGap;
        }

        public static string[] Wrap(string text, int columns = Columns)
        {
            if (string.IsNullOrEmpty(text) || columns < 1) return new string[0];
            var rows = new System.Collections.Generic.List<string>();
            var words = text.ToUpperInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var line = new StringBuilder();
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Length > columns)
                {
                    if (line.Length > 0) { rows.Add(line.ToString()); line.Length = 0; }
                    for (int j = 0; j < words[i].Length; j += columns)
                        rows.Add(words[i].Substring(j, Math.Min(columns, words[i].Length - j)));
                    continue;
                }
                int needed = line.Length == 0 ? words[i].Length : line.Length + 1 + words[i].Length;
                if (needed > columns) { rows.Add(line.ToString()); line.Length = 0; }
                if (line.Length > 0) line.Append(' ');
                line.Append(words[i]);
            }
            if (line.Length > 0) rows.Add(line.ToString());
            return rows.ToArray();
        }
    }
}
