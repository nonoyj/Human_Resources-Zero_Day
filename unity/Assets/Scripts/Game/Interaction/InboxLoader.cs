// HR//0D -- InboxLoader: the emails on disk, as a list the rules can use.
// Assembly: HRZeroDay.Game  (UnityEngine only for Resources -- no layout, no drawing)
//
// THE FILE: content/emails/*.json, published to Resources/Content/emails/*.json by
// tools/art/publish_to_unity.py (it already mirrors content/ -> Resources/Content, which is why the 15
// templates have been sitting inside the Unity project for months with nothing reading them).
//
// WHY ONE FILE OF SOURCE CODE AND NOT A NEW ASSET TYPE
//     A `Resources.LoadAll<TextAsset>` over a folder is the one way to read "every email the game ships"
//     without a list that can go stale. There is no index file to forget to update, and a new template dropped
//     into content/emails/ is picked up by the next publish with no C# change at all.
//
// EVERY FAILURE IS THE SAME FAILURE: no inbox, and the desk plays as it always has. A missing folder, bad JSON,
// a template with no id, or a template whose body is too long for the page -- each logs ONE line naming the
// file and the reason, and is then left out. Reading the inbox must never be the reason the game does not run
// (the same rule IntroLoader was built on, and for the same reason).
using System.Collections.Generic;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class InboxLoader
    {
        /// <summary>Resources folder, no trailing slash. Resources.LoadAll takes a folder, not a path.</summary>
        public const string ResourceFolder = "Content/emails";

        // Safe live references are explicitly allow-listed. A matching but arbitrary host is not enough to
        // present a third-party destination as official; add a host only after checking its actual ownership.
        private static readonly HashSet<string> ApprovedSafeLinkHosts = new HashSet<string>(System.StringComparer.Ordinal)
        {
            "www.nist.gov"
        };

        private static List<InboxItem> _cached;
        private static string _problem;

        /// <summary>Why the inbox is empty, when it is. Empty when it loaded.</summary>
        public static string Problem { get { if (_cached == null) Load(); return _problem; } }

        /// <summary>Every template the game ships. Never null; may be empty. Read once per process.</summary>
        public static List<InboxItem> All()
        {
            if (_cached == null) Load();
            return _cached;
        }

        /// <summary>Forgets the cache. The editor menu calls this after a publish so a fix needs no domain reload.</summary>
        public static void Forget() { _cached = null; _problem = null; }

        private static void Load()
        {
            _cached = new List<InboxItem>();
            _problem = string.Empty;
            var assets = Resources.LoadAll<TextAsset>(ResourceFolder);
            if (assets == null || assets.Length == 0)
            {
                _problem = "no emails at Resources/" + ResourceFolder + " -- the inbox stays shut (not an error)";
                Debug.Log("[HR//0D] inbox: " + _problem);
                return;
            }

            int skipped = 0;
            string firstProblem = string.Empty;
            foreach (var asset in assets)
            {
                if (asset == null) continue;
                InboxItem item = null;
                try { item = JsonUtility.FromJson<InboxItem>(asset.text); }
                catch (System.Exception e)
                {
                    skipped++; if (firstProblem.Length == 0) firstProblem = asset.name + " is not valid JSON (" + e.GetType().Name + ")";
                    continue;
                }
                string why = Reject(item);
                if (why.Length != 0)
                {
                    skipped++; if (firstProblem.Length == 0) firstProblem = asset.name + ": " + why;
                    continue;
                }
                _cached.Add(item);
            }

            // stable order, so a day's selection is a function of the CONTENT and not of the loader's order
            _cached.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            if (skipped > 0) _problem = skipped + " template(s) skipped, first: " + firstProblem;
            if (_cached.Count == 0) _problem = "every template was skipped; first: " + firstProblem;
            if (_problem.Length != 0) Debug.LogWarning("[HR//0D] inbox: " + _problem);
            else Debug.Log("[HR//0D] inbox: " + _cached.Count + " template(s) loaded");
        }

        /// <summary>
        /// THE ONE PLACE AN EMAIL IS ALLOWED IN. Empty string means "use it". Everything rejected here is a
        /// template that would be unfair or unpaintable, and each rejection names itself so the content team can
        /// fix the file instead of guessing.
        /// </summary>
        public static string Reject(InboxItem item)
        {
            if (item == null) return "no item";
            if (string.IsNullOrEmpty(item.id)) return "no id";
            if (string.IsNullOrEmpty(item.kind)) return "no kind";
            if (string.IsNullOrEmpty(item.from)) return "no sender name";
            if (string.IsNullOrEmpty(item.subject)) return "no subject";
            if (string.IsNullOrEmpty(item.body)) return "no body";
            if (item.body.Length < 10) return "body under the schema's 10 characters";
            if (item.malicious && string.IsNullOrEmpty(item.TellText))
                return "hostile with no tell -- it could not be caught by reading it";
            if (InboxRules.Vocabulary(item.kind) == InboxVerdict.None) return "unknown kind '" + item.kind + "'";
            if (!string.IsNullOrEmpty(item.linkUrl))
            {
                System.Uri uri;
                if (!System.Uri.TryCreate(item.linkUrl, System.UriKind.Absolute, out uri) ||
                    !string.Equals(uri.Scheme, System.Uri.UriSchemeHttps, System.StringComparison.OrdinalIgnoreCase) ||
                    !string.IsNullOrEmpty(uri.UserInfo) || string.IsNullOrEmpty(uri.Host))
                    return "link must be an inert, inspectable HTTPS URL without user-info";
                string host = uri.Host.ToLowerInvariant();
                if (item.malicious && !host.EndsWith(".invalid", System.StringComparison.Ordinal))
                    return "hostile simulation links must use the reserved .invalid suffix";
                if (!item.malicious && !string.Equals(host, (item.expectedDomain ?? string.Empty).ToLowerInvariant(),
                                                       System.StringComparison.Ordinal))
                    return "safe link host does not equal its canonical expectedDomain";
                if (!item.malicious && !ApprovedSafeLinkHosts.Contains(host))
                    return "safe link host is not in the reviewed official-host allow-list";
                if (item.malicious && (string.IsNullOrEmpty(item.expectedDomain) ||
                    string.Equals(host, item.expectedDomain.ToLowerInvariant(), System.StringComparison.Ordinal)))
                    return "hostile link needs a visible, different expectedDomain";
            }
            return string.Empty;
        }
    }
}
