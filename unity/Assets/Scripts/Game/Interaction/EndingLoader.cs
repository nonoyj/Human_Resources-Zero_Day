// HR//0D -- the authored ending documents, loaded from the same Resources content pack as the intro.
// The runtime loader is deliberately a thin boundary: map known run outcomes, load a typed TextAsset,
// validate the document, then let the HUD render the returned pure data.
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class EndingLoader
    {
        private const string Root = "Content/endings/";
        private static readonly Dictionary<string, EndingCopy> Cache = new Dictionary<string, EndingCopy>();
        private static readonly HashSet<string> ReportedMissing = new HashSet<string>();

        public static EndingCopy LoadForOutcome(RunOutcome outcome)
        {
            return LoadById(EndingRules.IdForOutcome(outcome));
        }

        /// <summary>Loads one of the five authored documents. Path is an allow-listed content ID, never player input.</summary>
        public static EndingCopy LoadById(string id)
        {
            if (!EndingRules.IsKnownId(id)) return null;
            EndingCopy cached;
            if (Cache.TryGetValue(id, out cached)) return cached;

            string path = Root + id;
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                WarnOnce(id, "missing Resources/" + path + ".json");
                return null;
            }

            EndingFile file;
            try { file = JsonUtility.FromJson<EndingFile>(asset.text); }
            catch (System.Exception e)
            {
                WarnOnce(id, "invalid JSON (" + e.GetType().Name + ")");
                return null;
            }

            var copy = file == null ? null : new EndingCopy
            {
                Id = file.id,
                Title = file.title,
                Outcome = file.outcome,
                Body = file.body == null ? null : new List<string>(file.body),
                CouldHaveDone = file.couldHaveDone == null ? null : new List<string>(file.couldHaveDone)
            };
            if (!EndingRules.IsValid(copy))
            {
                WarnOnce(id, "document is missing its id, title, outcome, body or couldHaveDone copy");
                return null;
            }
            Cache[id] = copy;
            return copy;
        }

        private static void WarnOnce(string id, string detail)
        {
            if (ReportedMissing.Add(id)) Debug.LogWarning("[HR//0D] ending " + id + ": " + detail + "; using legacy fallback copy");
        }

        [System.Serializable]
#pragma warning disable 649
        private sealed class EndingFile
        {
            public string id;
            public string title;
            public string outcome;
            public string[] body;
            public string[] couldHaveDone;
        }
#pragma warning restore 649
    }
}
