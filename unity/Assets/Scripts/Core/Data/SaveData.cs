// HR//0D -- Save file schema (docs/02-tech-stack.md) + version for migrations.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine)
// Writer lives in SaveSystem (Unity side) and must write tmp -> replace (BUG prevention rule 1).
using System;
using System.Collections.Generic;

namespace HRZeroDay.Core.Data
{
    [Serializable]
    public class AvatarConfig
    {
        public int body;
        public int hair;
        public int skin;
        public int outfit;
        public string accent = "#18e0b0";
    }

    [Serializable]
    public class PlayerProfile
    {
        public string displayName = "OFFICER";
        public AvatarConfig avatar = new AvatarConfig();
        public bool consentGiven;            // legacy (pre-v110): kept so old saves load
        /// <summary>
        /// The research-ethics decision (v110, ADR-016). `consentDecided` separates "said no" from "was never
        /// asked" -- without it, a decline is indistinguishable from silence and the game would nag forever.
        /// `consentVersion` records which version of the notice they agreed to, so a changed promise is re-asked.
        /// </summary>
        public bool consentDecided;
        public bool consentGranted;
        public int consentVersion;
        public bool introSeen;
        public bool tutorialDone;

        // ---- audio (v105). Volumes are 0..1 sliders; `muted` is the player's one switch. ----
        // A fresh save starts with sound ON and the levels the mix was designed at (docs/15-art-bible.md),
        // because a game whose first minutes are silent reads as broken rather than as tasteful.
        public float bedVolume = 0.8f;         // the room
        public float sfxVolume = 0.9f;         // stamp, phone, drawer, page, steps
        public bool muted;
    }

    [Serializable]
    public class DayRecord
    {
        public int day;
        public bool completed;
        public int approved;
        public int rejected;
        public int wrongfulRejections;
        public int syntheticsHired;
        public int trustAtEnd;
    }

    [Serializable]
    public class InboxMessageSave
    {
        public string templateId;
        public int snapshotDay;
        public int arrivalDay;
        public int deadlineDay;
        public int answered;
        public bool linkOpened;
        public string linkReceipt = string.Empty;
        public bool deadlinePenaltyApplied;
    }

    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2;

        public int saveVersion = CurrentVersion;
        public string saveId = Guid.NewGuid().ToString("N");
        public int runSeed;
        public PlayerProfile profile = new PlayerProfile();

        public int day = 1;

        // A09: shared day budget and the between-interview choice must survive resume.
        public bool sideWorkBudgetInitialized;
        public int shiftMinutesRemaining;
        public bool sideWorkForkOpen;
        public bool sideWorkUsedThisFork;
        public int sideWorkForkApplicantIndex = -1;
        public List<string> claimedSideWorkEvidenceIds = new List<string>();
        public string latestSideWorkEvidenceText = "";
        public int applicantIndex;                 // resume exactly where the player was
        public int trust = 100;
        public int corruptionLevel;                // 0..3 (ADR-003)
        public int wrongfulRejections;
        public int syntheticsHired;
        public int syntheticsCaught;
        public int dayApproved;
        public int dayRejected;
        public int dayWrongful;                    // day-scoped counters, so a resumed day
        public int daySyntheticHired;              // reports the same summary it would have
        public int daySyntheticCaught;
        public int employeesFired;
        public int dayEmployeesFired;
        public List<string> hiredEmployeeIds = new List<string>();

        // ---- v130.18: THE RUN'S HUMAN COST AND ITS CORRUPTION MUST SURVIVE A RESUME.
        //   Both are DERIVED from these two counters (RunLedger.TrustRuin and ShiftController.CorruptionLevel),
        //   so only the causes are stored. Without them a player could close the game after containing two
        //   people and come back to a clean floor -- the one bug that would make the whole punishment optional.
        public int peopleContained;
        public int incidentCorruption;

        // v130.196: the slow-burn identity investigation. 0 = none, 1 = prior-walk clue carried to next
        // shift, 2 = a later investigation event has corroborated it. The lead text is non-identifying.
        public int identityInvestigationStage;
        public string identityInvestigationLead = "";

        // v161: the independent skills/access-to-exfil chain survives a quit before the next night.
        public bool criticalGapDataAccessHireSeen;
        public bool grantDatabaseAccessBreachSeen;
        public bool dataExfilTriggerPending;
        public bool dataExfilTriggerUsed;

        public List<string> approvedIds = new List<string>();
        public List<string> rejectedIds = new List<string>();
        public List<string> pendingApplicantIds = new List<string>();
        /// <summary>Current actionable inbox plus unresolved carryover; replaced atomically with each save.</summary>
        public List<InboxMessageSave> inboxMessages = new List<InboxMessageSave>();
        public List<DayRecord> days = new List<DayRecord>();
        public List<string> manualSeen = new List<string>();
        public List<string> unlockedSurfaces = new List<string>();
        public int runOutcomeRaw;                  // (int)RunOutcome
        public string savedAtUtc = "";

        /// <summary>Applies forward migrations. Returns false if the save is from a newer build.</summary>
        public bool Migrate()
        {
            if (saveVersion > CurrentVersion) return false;
            if (saveVersion < 1) saveVersion = 1;
            return true;
        }

        public RunOutcome Outcome
        {
            get { return (RunOutcome)runOutcomeRaw; }
            set { runOutcomeRaw = (int)value; }
        }
    }
}
