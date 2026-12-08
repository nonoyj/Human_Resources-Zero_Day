// HR//0D -- the player's notebook: only what the player actually opened counts.
// Pure C#: no UnityEngine references. The scoring service receives these lists instead of the
// hidden record, so a right answer for the wrong reason is still teachable (see ScoringService).
// Owner: Agent (interaction layer).
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Interaction
{
    /// <summary>What happened when the player inspected one artifact or document surface.</summary>
    public sealed class ObservationResult
    {
        public string Artifact;
        public string TellId;                 // null unless a catalog-backed tell was proven
        public RevealStyle Style;
        public RevealSurface Surface;
        public bool Proven;                   // true only for a tell present on this applicant
        public bool Changed;                  // false on a repeat inspection (no double counting)
        public bool PreviouslyInspected;      // this artifact was already opened before this tap
        public bool PreviouslyRecorded;       // this catalog tell was already proven on another route
        public bool RequiresMoreTime;         // timed tells such as no_blink need a longer look
        public string Wording;                // plain language, from TellCatalog (Dev C owns final copy)

        public bool IsEvidence { get { return Proven && TellId != null; } }
    }

    /// <summary>One notebook line. Kept for the Field Manual and the debrief.</summary>
    public sealed class EvidenceNote
    {
        public string Artifact;
        public string TellId;
        public string Wording;
        public RevealStyle Style;
        public RevealSurface Surface;

        public EvidenceNote(string artifact, string tellId, string wording,
                            RevealStyle style, RevealSurface surface)
        {
            Artifact = artifact; TellId = tellId; Wording = wording; Style = style; Surface = surface;
        }
    }

    public sealed class EvidenceLedger
    {
        private ApplicantRecord _applicant;
        private readonly List<EvidenceNote> _notes = new List<EvidenceNote>();
        private readonly HashSet<string> _tells = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _artifacts = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<RevealSurface> _surfaces = new HashSet<RevealSurface>();

        public IEnumerable<EvidenceNote> Notes { get { return _notes; } }
        public ICollection<string> InspectedTells { get { return _tells; } }
        public ICollection<string> ObservedArtifacts { get { return _artifacts; } }
        public ICollection<RevealSurface> OpenedSurfaces { get { return _surfaces; } }

        /// <summary>Proven tells the player actually found. Never the full tellsPresent list.</summary>
        public int FoundCount { get { return _tells.Count; } }

        public void Begin(ApplicantRecord applicant)
        {
            _applicant = applicant;
            _notes.Clear();
            _tells.Clear();
            _artifacts.Clear();
            _surfaces.Clear();
        }

        /// <summary>Inspects one hotspot on the applicant. Returns what can honestly be shown.</summary>
        public ObservationResult InspectArtifact(string artifact, int day, float observedSeconds = 0f)
        {
            var result = new ObservationResult();
            result.Artifact = artifact;
            result.Style = RevealStyle.Callout;
            result.Surface = RevealSurface.ApplicantStage;

            var target = EvidenceMap.ForArtifact(artifact);
            if (target == null) return result;

            result.Style = target.Style;
            result.Surface = target.Surface;

            // Behaviour alone is not evidence: the timed artifact needs a long enough look and
            // never gets a tell id of its own.
            if (artifact == EvidenceMap.NoBlinkArtifact &&
                observedSeconds < EvidenceMap.NoBlinkObserveSeconds)
            {
                result.RequiresMoreTime = true;
                return result;
            }

            bool firstArtifact = _artifacts.Contains(artifact) == false;
            result.PreviouslyInspected = !firstArtifact;
            result.PreviouslyRecorded = target.TellId != null && _tells.Contains(target.TellId);
            _artifacts.Add(artifact);
            _surfaces.Add(RevealSurface.ApplicantStage);

            if (target.TellId == null)
            {
                result.Changed = firstArtifact;         // art-only observation, not a tell
                return result;
            }
            if (TryRevealTell(target.TellId, day))
            {
                result.Proven = true;
                result.TellId = target.TellId;
                result.Wording = TellCatalog.Get(target.TellId).Wording;
                result.Changed = true;
            }
            else
            {
                result.Changed = firstArtifact;
            }
            return result;
        }

        /// <summary>
        /// HOW MANY PEOPLE WILL STILL TAKE THIS DESK'S CALL (v130.18). `note` is the run's RelationshipRuin --
        /// 4 per real person the player contained. A real reference line is a favour, and a favour is a thing
        /// people withdraw. THE DOOR THIS CLOSES: the player asked for consequences that "affect the game", so
        /// the -4 must not be a number printed on a summary -- it must be a phone that stops being answered.
        /// It is drawn from the run and the applicant, never from a clock, so a resume cannot reroll it.
        /// </summary>
        public List<ObservationResult> OpenSurface(RevealSurface surface, int day, int relationshipRuin = 0)
        {
            var results = new List<ObservationResult>();
            if (_applicant == null || TellCatalog.IsUnlocked(day, surface) == false) return results;
            _surfaces.Add(surface);

            // THE REFERENCE LINE, AND WHAT A WRONGFUL CONTAINMENT DID TO IT. A phone that is not answered
            // proves nothing -- it is not evidence, so it must not be PROVEN evidence either: it is the
            // absence of a check, which is exactly what the player bought with someone else's job.
            if (surface == RevealSurface.ReferenceTool && ReferenceIsSilent(relationshipRuin))
            {
                var silence = new ObservationResult();
                silence.Artifact = "reference_tool";
                silence.Style = RevealStyle.ToolResult;
                silence.Surface = surface;
                silence.Proven = false;
                silence.Changed = true;
                silence.Wording = relationshipRuin >= RunLedger.RelationshipRuinEach
                    ? "NOBODY PICKS UP ANY MORE. THE TWO PEOPLE YOU CONTAINED DO NOT VOUCH FOR ANYONE."
                    : "THE LINE RINGS OUT. SOMEONE YOU CONTAINED HAS BEEN TALKING.";
                results.Add(silence);
                return results;
            }

            foreach (var id in _applicant.tellsPresent)
            {
                if (TellCatalog.Has(id) == false) continue;
                if (TellCatalog.Get(id).Surface != surface) continue;
                bool first = TryRevealTell(id, day);
                var r = new ObservationResult();
                r.Artifact = EvidenceMap.ForTell(id).Artifact;
                r.TellId = id;
                r.Style = TellCatalog.Get(id).Surface == RevealSurface.IdTool ||
                          TellCatalog.Get(id).Surface == RevealSurface.ReferenceTool
                              ? RevealStyle.ToolResult : RevealStyle.DocumentRow;
                r.Surface = surface;
                r.Proven = true;
                r.Wording = TellCatalog.Get(id).Wording;
                r.Changed = first;
                results.Add(r);
            }
            return results;
        }

        /// <summary>
        /// Does this desk's reference line ring out for THIS applicant? A deterministic function of the run's
        /// relationship ruin and the applicant's own id -- no clock, no random, so the same person always gets
        /// the same answer, and a save/resume cannot reroll it looking for a friendlier witness.
        ///
        /// One contained person (-4) silences ONE applicant in three; two (-8) two in three; it never reaches
        /// "nobody ever answers", because a tool that is always dead is a tool the player stops using, and the
        /// cap keeps the tool teachable however badly the player has behaved. The gate measures BOTH ends: the
        /// line goes quiet for somebody, and never for everybody.
        /// </summary>
        public bool ReferenceIsSilent(int relationshipRuin)
        {
            if (relationshipRuin <= 0) return false;
            if (_applicant == null) return false;
            // THE KEY IS THE PERSON, not one field. `id` can be empty on a generated record (the run hands
            // identities out downstream), and hashing an empty string made every applicant on the day land on
            // the same residue -- the whole line went quiet, which the gate caught. So the key is the record's
            // own identity, whatever of it exists, and a record with NO identity is answered rather than
            // silenced: a missing key must never be a punishment the player cannot see the reason for.
            string key = (_applicant.id ?? "") + "|" + (_applicant.fullName ?? "") + "|" +
                         (_applicant.role ?? "") + "|" + (_applicant.idNumber ?? "");
            if (key.Replace("|", "").Length == 0) return false;
            int who = 0;
            for (int i = 0; i < key.Length; i++) who = (who * 31 + key[i]) & 0x7fffffff;
            int silenced = Math.Min(2, relationshipRuin / RunLedger.RelationshipRuinEach);   // 1 or 2 of 6
            // 'who' is a positive 12-RADIX number rolled from the applicant's id. A 12-radix reservoir is
            // deliberately coprime-ish with 6, so a day's five ids do not all land on the same residue -- the
            // first cut of this used mod 5 on the running sum and every id in a day collided.
            return (who % 6) < silenced;
        }

        /// <summary>Builds the exact input the pure scoring service needs. No ground truth here.</summary>
        public DecisionInput BuildDecision(Decision decision, EvidenceCategory? reason, int secondsOnCard)
        {
            var input = new DecisionInput();
            input.Applicant = _applicant;
            input.Decision = decision;
            input.Reason = decision == Decision.Approve ? null : reason;
            input.TellsInspected = new List<string>(_tells);
            input.SurfacesOpened = new List<RevealSurface>(_surfaces);
            input.SecondsOnCard = secondsOnCard;
            return input;
        }

        public bool HasInspected(string tellId)
        {
            return tellId != null && _tells.Contains(tellId);
        }

        /// <summary>Records a tell only if it is present on this applicant and reachable today.</summary>
        private bool TryRevealTell(string tellId, int day)
        {
            if (_applicant == null || TellCatalog.Has(tellId) == false) return false;
            var tell = TellCatalog.Get(tellId);
            if (TellCatalog.IsUnlocked(day, tell.Surface) == false) return false;
            if (_applicant.tellsPresent.Contains(tellId) == false) return false;
            if (_tells.Contains(tellId)) return false;

            _tells.Add(tellId);
            _notes.Add(new EvidenceNote(EvidenceMap.ForTell(tellId).Artifact, tellId,
                                        tell.Wording, EvidenceMap.ForTell(tellId).Style, tell.Surface));
            return true;
        }
    }
}
