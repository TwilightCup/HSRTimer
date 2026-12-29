using System;
using System.Collections.Generic;

namespace HSRTimer
{
    /// <summary>
    /// Reason a tracked run ended or was reset (reported by
    /// <see cref="TimerCore.RunEnded"/>).
    /// </summary>
    public enum RunEndReason
    {
        MenuExit,
        AutoReset,
        ManualReset,
        CampaignComplete,
        StandaloneComplete,
        MenuEntryReset,
    }

    /// <summary>Persisted personal-best record for a single level (IL).</summary>
    [Serializable]
    public sealed class IlPbRecord
    {
        public string level_key;
        public string category_key;
        public long total_ms;
        public string created_at;
    }

    /// <summary>
    /// Persisted personal-best record for a consecutive Mansion-starting
    /// multi-level prefix ending at <see cref="end_level"/> (1..12).
    /// </summary>
    [Serializable]
    public sealed class MlPbRecord
    {
        public int end_level;
        public string standard_category;
        public string category_key;
        public long total_ms;
        public string created_at;
    }

    /// <summary>On-disk JSON envelope for <c>pb/records.json</c>.</summary>
    [Serializable]
    internal sealed class PbStoreFile
    {
        public int format_version = 1;
        public List<IlPbRecord> il = new List<IlPbRecord>();
        public List<MlPbRecord> ml = new List<MlPbRecord>();
    }

    /// <summary>
    /// Result of evaluating a completed segment against <see cref="PbStore"/>.
    /// </summary>
    public sealed class PbEvaluationResult
    {
        public bool IsNewIlPb;
        public long? PreviousIlPbMs;
        public bool IsMansionRun;
        public int MansionPrefixEndLevel = -1;
        public bool IsNewMlPrefixPb;
        public long? PreviousMlPrefixPbMs;
        public string StandardMlCategory;
    }

    /// <summary>
    /// Payload emitted by <see cref="TimerCore.SegmentStarted"/> when a
    /// playable segment begins.
    /// </summary>
    public sealed class SegmentStartInfo
    {
        public string LevelKey;
        public string MachineLevelId;
        public WorkshopItemSource LevelType;
        public int LevelNumber;
        public ulong WorkshopId;
        public string LevelFolder;
        public string DisplayName;
        public ulong StartTicks;
        public double StartPause;
        public string CategoryKey;
        public string[] EnabledTags;
        public bool IsMansionRunStart;
        public bool IsEpilogue;
        public bool IsLocal;
    }

    /// <summary>
    /// Payload emitted by <see cref="TimerCore.SegmentEnded"/> after tag
    /// <c>OnLevelExit</c> validation and <see cref="PbStore"/> evaluation.
    /// </summary>
    public sealed class SegmentEndInfo
    {
        public bool Completed;
        public bool Retrying;
        public bool Valid;
        public InvalidReason[] InvalidReasons;
        public string CategoryKey;
        public string[] EnabledTags;
        public string LevelKey;
        public string MachineLevelId;
        public WorkshopItemSource LevelType;
        public int LevelNumber;
        public ulong WorkshopId;
        public string LevelFolder;
        public string DisplayName;
        public ulong SegmentDurationTicks;
        public long SegmentDurationMs;
        public ulong RunCumulativeTicks;
        public long RunCumulativeMs;
        public PbEvaluationResult Pb;
    }
}
