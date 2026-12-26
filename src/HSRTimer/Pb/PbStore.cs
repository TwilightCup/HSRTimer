using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Multiplayer;
using UnityEngine;

namespace HSRTimer
{
    /// <summary>
    /// Always-on unified personal-best (PB) store for single-player runs.
    /// Tracks single-level (IL) PBs and consecutive Mansion-starting
    /// multi-level (ML) prefix PBs independently of whether the Subsegment
    /// module is enabled, partitioned by tag <c>categoryKey</c>.
    ///
    /// Persists atomically to <c>&lt;BepInEx config dir&gt;/HSRTimer/pb/records.json</c>.
    /// </summary>
    public sealed class PbStore
    {
        public const int FormatVersion = 1;
        public const int MaxMansionEndLevel = 12;

        private static readonly string[] StandardCategoryOrder =
            { "Aztec%", "Dark%", "Steam%", "Any%" };

        private static readonly int[] StandardEndLevels =
            { 8, 9, 10, 12 };

        public static PbStore Instance { get; private set; }

        internal static void Init(PbStore store) => Instance = store;

        private PbStoreFile _data = new PbStoreFile();

        // Active Mansion-starting consecutive run tracking.
        private bool _inMansionRun;
        private int _lastCompletedMansionLevel = -1;

        /// <summary>Absolute path to <c>pb/records.json</c>.</summary>
        public string RecordsPath => Path.Combine(PersistenceService.PluginDir, "pb", "records.json");

        // Captured level identity snapshotted at segment start so EndSegment
        // still sees valid metadata even after scene teardown clears Game fields.
        public string CurrentLevelKey { get; private set; } = "";
        public string CurrentMachineLevelId { get; private set; } = "";
        public WorkshopItemSource CurrentLevelType { get; private set; } = WorkshopItemSource.BuiltIn;
        public int CurrentLevelNumber { get; private set; } = -1;
        public ulong CurrentWorkshopId { get; private set; }
        public string CurrentLevelFolder { get; private set; } = "";
        public string CurrentDisplayName { get; private set; } = "";

        /// <summary>True while a consecutive Mansion-starting campaign run is active.</summary>
        public bool IsMansionRunActive => _inMansionRun;

        /// <summary>Highest consecutive BuiltIn level completed in the active Mansion run, or -1.</summary>
        public int LastCompletedMansionLevel => _lastCompletedMansionLevel;

        // ── Static helpers ──────────────────────────────────────────────────

        /// <summary>
        /// Map a Mansion-run endpoint level number to its standard speedrun
        /// category name, or null for non-standard prefixes.
        /// </summary>
        public static string StandardCategoryForEndLevel(int endLevelNumber)
        {
            switch (endLevelNumber)
            {
                case 8: return "Aztec%";
                case 9: return "Dark%";
                case 10: return "Steam%";
                case 12: return "Any%";
                default: return null;
            }
        }

        /// <summary>
        /// Parse a standard category name (case-insensitive) to its BuiltIn
        /// endpoint level number, or null if unrecognized.
        /// </summary>
        public static int? EndLevelForStandardCategory(string standardCategory)
        {
            if (string.IsNullOrEmpty(standardCategory))
                return null;
            if (string.Equals(standardCategory, "Aztec%", StringComparison.OrdinalIgnoreCase)) return 8;
            if (string.Equals(standardCategory, "Dark%", StringComparison.OrdinalIgnoreCase)) return 9;
            if (string.Equals(standardCategory, "Steam%", StringComparison.OrdinalIgnoreCase)) return 10;
            if (string.Equals(standardCategory, "Any%", StringComparison.OrdinalIgnoreCase)) return 12;
            return null;
        }

        /// <summary>
        /// Return all standard speedrun categories whose endpoint is at or below
        /// <paramref name="maxEndLevelNumber"/>, ordered
        /// <c>Aztec%</c>, <c>Dark%</c>, <c>Steam%</c>, <c>Any%</c>.
        /// </summary>
        public static string[] CoveredStandardCategories(int maxEndLevelNumber)
        {
            var list = new List<string>(StandardCategoryOrder.Length);
            for (int i = 0; i < StandardEndLevels.Length; i++)
            {
                if (maxEndLevelNumber >= StandardEndLevels[i])
                    list.Add(StandardCategoryOrder[i]);
            }
            return list.ToArray();
        }

        /// <summary>
        /// Compute the tag category partition key identically to
        /// <see cref="SubsegmentManager"/>: sorted non-empty tag ids joined by
        /// <c>"+"</c>, or <c>"Any"</c> when no tags are enabled.
        /// </summary>
        public static string ComputeCategoryKey(EnabledTagsModel enabledTags)
        {
            if (enabledTags == null || enabledTags.Tags == null || enabledTags.Tags.Count == 0)
                return "Any";
            var sorted = new List<string>(enabledTags.Tags.Count);
            for (int i = 0; i < enabledTags.Tags.Count; i++)
            {
                string tag = enabledTags.Tags[i];
                if (!string.IsNullOrEmpty(tag))
                    sorted.Add(tag);
            }
            if (sorted.Count == 0)
                return "Any";
            sorted.Sort(StringComparer.Ordinal);
            return string.Join("+", sorted.ToArray());
        }

        // ── Persistence ─────────────────────────────────────────────────────

        /// <summary>
        /// Load <c>pb/records.json</c>. When missing, scans existing
        /// <c>subsegment/pb</c> <c>meta.json</c> files to seed initial PBs and
        /// saves atomically if any records were seeded.
        /// </summary>
        public void Load()
        {
            try
            {
                string path = RecordsPath;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, System.Text.Encoding.UTF8);
                    var loaded = JsonUtility.FromJson<PbStoreFile>(json);
                    if (loaded != null)
                    {
                        _data = loaded;
                        if (_data.il == null) _data.il = new List<IlPbRecord>();
                        if (_data.ml == null) _data.ml = new List<MlPbRecord>();
                        if (_data.format_version <= 0) _data.format_version = FormatVersion;
                        return;
                    }
                    LogWarning($"HSRTimer: PbStore '{path}' parsed as null; starting with empty store.");
                }

                _data = new PbStoreFile();
                int seeded = SeedFromSubsegmentPb();
                if (seeded > 0)
                {
                    LogInfo($"HSRTimer: PbStore seeded {seeded} PB record(s) from existing subsegment/pb metadata.");
                    Save();
                }
            }
            catch (Exception ex)
            {
                LogWarning($"HSRTimer: PbStore load failed: {ex.Message}");
                _data = new PbStoreFile();
            }
        }

        /// <summary>Persist <c>pb/records.json</c> atomically.</summary>
        public void Save()
        {
            try
            {
                if (_data == null)
                    _data = new PbStoreFile();
                if (_data.il == null) _data.il = new List<IlPbRecord>();
                if (_data.ml == null) _data.ml = new List<MlPbRecord>();
                _data.format_version = FormatVersion;

                string json = JsonUtility.ToJson(_data, true);
                SubsegmentFileStore.WriteAtomic(RecordsPath, json);
            }
            catch (Exception ex)
            {
                LogWarning($"HSRTimer: PbStore save failed: {ex.Message}");
            }
        }

        // ── Lifecycle hooks (called by TimerCore) ───────────────────────────

        /// <summary>
        /// Snapshot level identity at segment start and update active Mansion
        /// consecutive-run tracking. Returns true when this segment begins a
        /// fresh Mansion-starting consecutive run.
        /// </summary>
        public bool OnLevelStart(Game game, RunState state, bool menuEntryWasPending, bool isEpilogue)
        {
            CurrentLevelKey = LevelIdentity.CurrentLevelKey(game, folderFallbackForLocalWorkshop: true) ?? "";
            CurrentMachineLevelId = LevelIdentity.MachineLevelId(game) ?? "";
            CurrentLevelType = game != null ? game.currentLevelType : WorkshopItemSource.BuiltIn;
            CurrentLevelNumber = game != null ? game.currentLevelNumber : -1;
            CurrentWorkshopId = game != null && game.workshopLevel != null ? game.workshopLevel.workshopId : 0UL;
            CurrentLevelFolder = game != null && game.workshopLevel != null && game.workshopLevel.folder != null
                ? game.workshopLevel.folder
                : "";
            CurrentDisplayName = ResolveDisplayName(game, CurrentLevelKey);

            bool isLocal = NetGame.isLocal;
            bool inCollectionRun = LcIntegration.Instance != null && LcIntegration.Instance.IsInCollectionRun;
            if (!isLocal || isEpilogue || inCollectionRun || game == null)
            {
                _inMansionRun = false;
                _lastCompletedMansionLevel = -1;
                return false;
            }

            bool isMansionStart = CurrentLevelType == WorkshopItemSource.BuiltIn
                && CurrentLevelNumber == 0
                && (menuEntryWasPending || (state != null && state.PlayableTicks == 0UL));
            if (isMansionStart)
            {
                _inMansionRun = true;
                _lastCompletedMansionLevel = -1;
                return true;
            }

            if (_inMansionRun)
            {
                bool consecutive = CurrentLevelType == WorkshopItemSource.BuiltIn
                    && CurrentLevelNumber == _lastCompletedMansionLevel + 1
                    && CurrentLevelNumber <= MaxMansionEndLevel;
                if (!consecutive)
                {
                    _inMansionRun = false;
                    _lastCompletedMansionLevel = -1;
                }
            }

            return false;
        }

        /// <summary>
        /// Evaluate IL and Mansion-prefix ML PBs at segment end using the
        /// level identity snapshotted at segment start. Saves atomically when
        /// any PB is created or beaten.
        /// </summary>
        public PbEvaluationResult OnSegmentEnd(
            Game game,
            RunState state,
            ulong segmentDurationTicks,
            long segmentDurationMs,
            ulong runCumulativeTicks,
            long runCumulativeMs,
            bool completed,
            bool retrying)
        {
            var result = new PbEvaluationResult();
            string categoryKey = ComputeCategoryKey(ConfigService.Instance != null ? ConfigService.Instance.EnabledTags : null);
            bool valid = state != null && !state.Flags.IsInvalid && !state.SuppressPbRecording;
            bool inEpilogue = state != null && state.InEpilogueSegment;
            bool inCollection = state != null && state.InCollectionRunSegment;
            bool isLocal = NetGame.isLocal;
            bool dirty = false;

            if (completed && !retrying && !inEpilogue && isLocal && !string.IsNullOrEmpty(CurrentLevelKey))
            {
                result.PreviousIlPbMs = GetIlPbMs(CurrentLevelKey, categoryKey);
                if (valid && (!result.PreviousIlPbMs.HasValue || segmentDurationMs < result.PreviousIlPbMs.Value))
                {
                    UpsertIlPb(CurrentLevelKey, categoryKey, segmentDurationMs, UtcNowIso());
                    result.IsNewIlPb = true;
                    dirty = true;
                }
            }

            if (completed && !retrying && !inEpilogue && !inCollection && isLocal && _inMansionRun)
            {
                bool consecutive = CurrentLevelType == WorkshopItemSource.BuiltIn
                    && CurrentLevelNumber == _lastCompletedMansionLevel + 1
                    && CurrentLevelNumber <= MaxMansionEndLevel;
                if (consecutive)
                {
                    _lastCompletedMansionLevel = CurrentLevelNumber;
                    result.IsMansionRun = true;
                    result.MansionPrefixEndLevel = CurrentLevelNumber;
                    result.StandardMlCategory = StandardCategoryForEndLevel(CurrentLevelNumber);

                    if (CurrentLevelNumber >= 1)
                    {
                        result.PreviousMlPrefixPbMs = GetMlPrefixPbMs(CurrentLevelNumber, categoryKey);
                        if (valid && (!result.PreviousMlPrefixPbMs.HasValue || runCumulativeMs < result.PreviousMlPrefixPbMs.Value))
                        {
                            UpsertMlPb(CurrentLevelNumber, result.StandardMlCategory, categoryKey, runCumulativeMs, UtcNowIso());
                            result.IsNewMlPrefixPb = true;
                            dirty = true;
                        }
                    }

                    if (CurrentLevelNumber == MaxMansionEndLevel)
                    {
                        _inMansionRun = false;
                        _lastCompletedMansionLevel = -1;
                    }
                }
                else
                {
                    _inMansionRun = false;
                    _lastCompletedMansionLevel = -1;
                }
            }

            if (dirty)
                Save();

            return result;
        }

        /// <summary>Clear active Mansion consecutive-run tracking (reset, exit, retry).</summary>
        public void ResetActiveRun()
        {
            _inMansionRun = false;
            _lastCompletedMansionLevel = -1;
        }

        // ── Queries & mutation ──────────────────────────────────────────────

        public long? GetIlPbMs(string levelKey, string categoryKey)
        {
            if (string.IsNullOrEmpty(levelKey) || string.IsNullOrEmpty(categoryKey) || _data == null || _data.il == null)
                return null;
            for (int i = 0; i < _data.il.Count; i++)
            {
                var r = _data.il[i];
                if (r != null
                    && string.Equals(r.level_key, levelKey, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(r.category_key, categoryKey, StringComparison.OrdinalIgnoreCase))
                {
                    return r.total_ms;
                }
            }
            return null;
        }

        public long? GetMlPrefixPbMs(int endLevel, string categoryKey)
        {
            if (endLevel < 1 || string.IsNullOrEmpty(categoryKey) || _data == null || _data.ml == null)
                return null;
            for (int i = 0; i < _data.ml.Count; i++)
            {
                var r = _data.ml[i];
                if (r != null
                    && r.end_level == endLevel
                    && string.Equals(r.category_key, categoryKey, StringComparison.OrdinalIgnoreCase))
                {
                    return r.total_ms;
                }
            }
            return null;
        }

        public List<IlPbRecord> GetAllIlRecords()
        {
            var copy = new List<IlPbRecord>();
            if (_data == null || _data.il == null)
                return copy;
            for (int i = 0; i < _data.il.Count; i++)
            {
                var r = _data.il[i];
                if (r == null) continue;
                copy.Add(new IlPbRecord
                {
                    level_key = r.level_key,
                    category_key = r.category_key,
                    total_ms = r.total_ms,
                    created_at = r.created_at,
                });
            }
            return copy;
        }

        public List<MlPbRecord> GetAllMlRecords()
        {
            var copy = new List<MlPbRecord>();
            if (_data == null || _data.ml == null)
                return copy;
            for (int i = 0; i < _data.ml.Count; i++)
            {
                var r = _data.ml[i];
                if (r == null) continue;
                copy.Add(new MlPbRecord
                {
                    end_level = r.end_level,
                    standard_category = r.standard_category,
                    category_key = r.category_key,
                    total_ms = r.total_ms,
                    created_at = r.created_at,
                });
            }
            return copy;
        }

        /// <summary>
        /// Remove IL PB record(s) for <paramref name="levelKey"/>. When
        /// <paramref name="categoryKey"/> is null or empty, clears all
        /// categories for that level. Returns true if any record was removed.
        /// </summary>
        public bool ClearIlPb(string levelKey, string categoryKey)
        {
            if (string.IsNullOrEmpty(levelKey) || _data == null || _data.il == null)
                return false;
            bool allCategories = string.IsNullOrEmpty(categoryKey);
            int removed = _data.il.RemoveAll(r =>
                r != null
                && string.Equals(r.level_key, levelKey, StringComparison.OrdinalIgnoreCase)
                && (allCategories || string.Equals(r.category_key, categoryKey, StringComparison.OrdinalIgnoreCase)));
            if (removed > 0)
                Save();
            return removed > 0;
        }

        /// <summary>
        /// Remove ML prefix PB record(s) for <paramref name="endLevel"/>. When
        /// <paramref name="categoryKey"/> is null or empty, clears all
        /// categories for that endpoint. Returns true if any record was removed.
        /// </summary>
        public bool ClearMlPb(int endLevel, string categoryKey)
        {
            if (endLevel < 1 || _data == null || _data.ml == null)
                return false;
            bool allCategories = string.IsNullOrEmpty(categoryKey);
            int removed = _data.ml.RemoveAll(r =>
                r != null
                && r.end_level == endLevel
                && (allCategories || string.Equals(r.category_key, categoryKey, StringComparison.OrdinalIgnoreCase)));
            if (removed > 0)
                Save();
            return removed > 0;
        }

        /// <summary>Remove all IL and ML PB records and save atomically.</summary>
        public void ClearAll()
        {
            if (_data == null)
                _data = new PbStoreFile();
            _data.il.Clear();
            _data.ml.Clear();
            Save();
        }

        // ── Internal helpers ────────────────────────────────────────────────

        private void UpsertIlPb(string levelKey, string categoryKey, long totalMs, string createdAt)
        {
            for (int i = 0; i < _data.il.Count; i++)
            {
                var r = _data.il[i];
                if (r != null
                    && string.Equals(r.level_key, levelKey, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(r.category_key, categoryKey, StringComparison.OrdinalIgnoreCase))
                {
                    r.level_key = levelKey;
                    r.category_key = categoryKey;
                    r.total_ms = totalMs;
                    r.created_at = createdAt;
                    return;
                }
            }
            _data.il.Add(new IlPbRecord
            {
                level_key = levelKey,
                category_key = categoryKey,
                total_ms = totalMs,
                created_at = createdAt,
            });
        }

        private void UpsertMlPb(int endLevel, string standardCategory, string categoryKey, long totalMs, string createdAt)
        {
            for (int i = 0; i < _data.ml.Count; i++)
            {
                var r = _data.ml[i];
                if (r != null
                    && r.end_level == endLevel
                    && string.Equals(r.category_key, categoryKey, StringComparison.OrdinalIgnoreCase))
                {
                    r.standard_category = standardCategory;
                    r.category_key = categoryKey;
                    r.total_ms = totalMs;
                    r.created_at = createdAt;
                    return;
                }
            }
            _data.ml.Add(new MlPbRecord
            {
                end_level = endLevel,
                standard_category = standardCategory,
                category_key = categoryKey,
                total_ms = totalMs,
                created_at = createdAt,
            });
        }

        private int SeedFromSubsegmentPb()
        {
            int seeded = 0;
            try
            {
                string configured = ConfigService.Instance != null && ConfigService.Instance.Settings != null
                    && !string.IsNullOrEmpty(ConfigService.Instance.Settings.SubsegmentPBPath)
                    ? ConfigService.Instance.Settings.SubsegmentPBPath
                    : "subsegment/pb";
                string pbRoot = SubsegmentFileStore.ResolvePath(configured);
                if (string.IsNullOrEmpty(pbRoot) || !Directory.Exists(pbRoot))
                    return 0;

                seeded += SeedIlFromDir(Path.Combine(pbRoot, "IL"));
                seeded += SeedMlFromDir(Path.Combine(pbRoot, "ML"));
            }
            catch (Exception ex)
            {
                LogWarning($"HSRTimer: PbStore seeding from subsegment/pb failed: {ex.Message}");
            }
            return seeded;
        }

        private int SeedIlFromDir(string ilRoot)
        {
            if (!Directory.Exists(ilRoot))
                return 0;
            int count = 0;
            string[] levelDirs = Directory.GetDirectories(ilRoot);
            for (int i = 0; i < levelDirs.Length; i++)
            {
                string levelKey = Path.GetFileName(levelDirs[i]);
                if (string.IsNullOrEmpty(levelKey)) continue;
                string[] catDirs = Directory.GetDirectories(levelDirs[i]);
                for (int j = 0; j < catDirs.Length; j++)
                {
                    string metaPath = Path.Combine(catDirs[j], "meta.json");
                    if (!File.Exists(metaPath)) continue;
                    if (!SubsegmentFileStore.TryLoadMeta(metaPath, out var meta) || meta == null) continue;
                    if (meta.total_ms < 0) continue;
                    string catKey = !string.IsNullOrEmpty(meta.category_key)
                        ? meta.category_key
                        : Path.GetFileName(catDirs[j]);
                    if (string.IsNullOrEmpty(catKey)) continue;
                    long? existing = GetIlPbMs(levelKey, catKey);
                    if (!existing.HasValue || meta.total_ms < existing.Value)
                    {
                        UpsertIlPb(levelKey, catKey, meta.total_ms, meta.created_at ?? UtcNowIso());
                        if (!existing.HasValue) count++;
                    }
                }
            }
            return count;
        }

        private int SeedMlFromDir(string mlRoot)
        {
            if (!Directory.Exists(mlRoot))
                return 0;
            int count = 0;
            for (int i = 0; i < StandardCategoryOrder.Length; i++)
            {
                string stdCat = StandardCategoryOrder[i];
                int endLevel = StandardEndLevels[i];
                string stdDir = Path.Combine(mlRoot, stdCat);
                if (!Directory.Exists(stdDir)) continue;
                string[] catDirs = Directory.GetDirectories(stdDir);
                for (int j = 0; j < catDirs.Length; j++)
                {
                    string metaPath = Path.Combine(catDirs[j], "meta.json");
                    if (!File.Exists(metaPath)) continue;
                    if (!SubsegmentFileStore.TryLoadMeta(metaPath, out var meta) || meta == null) continue;
                    if (meta.total_ms < 0) continue;
                    string catKey = !string.IsNullOrEmpty(meta.category_key)
                        ? meta.category_key
                        : Path.GetFileName(catDirs[j]);
                    if (string.IsNullOrEmpty(catKey)) continue;
                    long? existing = GetMlPrefixPbMs(endLevel, catKey);
                    if (!existing.HasValue || meta.total_ms < existing.Value)
                    {
                        UpsertMlPb(endLevel, stdCat, catKey, meta.total_ms, meta.created_at ?? UtcNowIso());
                        if (!existing.HasValue) count++;
                    }
                }
            }
            return count;
        }

        private static string ResolveDisplayName(Game game, string fallbackKey)
        {
            if (game == null)
                return fallbackKey ?? "";
            if (game.currentLevelType == WorkshopItemSource.BuiltIn
                || game.currentLevelType == WorkshopItemSource.EditorPick)
            {
                string internalName = LevelIdentity.OfficialInternalName(game, game.currentLevelNumber);
                if (!string.IsNullOrEmpty(internalName))
                    return LevelIdentity.EnglishLevelName("LEVEL/" + internalName, internalName);
            }
            if (game.workshopLevel != null && !string.IsNullOrEmpty(game.workshopLevel.title))
                return game.workshopLevel.title;
            return fallbackKey ?? "";
        }

        private static string UtcNowIso()
            => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        private static void LogInfo(string message)
        {
            if (Plugin.Logger != null)
                Plugin.Logger.LogInfo(message);
        }

        private static void LogWarning(string message)
        {
            if (Plugin.Logger != null)
                Plugin.Logger.LogWarning(message);
        }
    }
}
