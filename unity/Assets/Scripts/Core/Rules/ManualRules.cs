// HR//0D -- the artifact-and-link Field Manual, in short, player-readable observations.
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    /// <summary>One authored observation guide; it never identifies a person or decides an applicant.</summary>
    public sealed class ManualEntry
    {
        public readonly string Artifact;
        public readonly string Label;

        public ManualEntry(string artifact, string label)
        {
            Artifact = artifact;
            Label = label;
        }
    }

    /// <summary>
    /// The nine inspection regions plus the link-domain check, taught as observations rather than verdicts.
    /// Two entries fit on one menu page; navigation remains ordinary, tappable menu rows.
    /// </summary>
    public static class ManualRules
    {
        public const int EntriesPerPage = 2;
        public static readonly ManualEntry[] Entries =
        {
            new ManualEntry("seam", "SEAM: CHECK LAYER EDGE"),
            new ManualEntry("mirror", "MIRROR: COMPARE SIDES"),
            new ManualEntry("ear", "EAR: TRACE OUTER EDGE"),
            new ManualEntry("hands", "HANDS: CHECK JOINTS"),
            new ManualEntry("straight_badge", "BADGE: CHECK ITS LINE"),
            new ManualEntry("shadow", "SHADOW: CHECK JAW JOIN"),
            new ManualEntry("glasses_merge", "GLASSES: CHECK JOIN"),
            new ManualEntry("skin_band", "SKIN BAND: CHECK EDGE"),
            new ManualEntry("no_blink", "NO BLINK: WATCH 6 SEC"),
            new ManualEntry("application_link", "LINK: CHECK COMPANY HOST")
        };

        public static int PageCount
        {
            get { return (Entries.Length + EntriesPerPage - 1) / EntriesPerPage; }
        }

        public static int ClampPage(int page)
        {
            if (page < 0) return 0;
            return page >= PageCount ? PageCount - 1 : page;
        }

        public static int StartIndex(int page)
        {
            return ClampPage(page) * EntriesPerPage;
        }

        public static int CountOnPage(int page)
        {
            int remaining = Entries.Length - StartIndex(page);
            return remaining < EntriesPerPage ? remaining : EntriesPerPage;
        }

        public static ManualEntry Entry(string artifact)
        {
            if (string.IsNullOrEmpty(artifact)) return null;
            for (int i = 0; i < Entries.Length; i++)
                if (string.Equals(Entries[i].Artifact, artifact, StringComparison.Ordinal)) return Entries[i];
            return null;
        }
    }
}
