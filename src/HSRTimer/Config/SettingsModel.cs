using System.Collections.Generic;
using UnityEngine;

namespace HSRTimer
{
    /// <summary>
    /// All user-tunable settings (auto-reset, retry-clear, HUD visibility,
    /// language, current category). Persisted to settings.ini as human-readable
    /// text; missing keys fall back to defaults.
    /// </summary>
    public sealed class SettingsModel
    {
        // ── Timing toggles ──
        // Pause time is always counted and menu/lobby time is never counted;
        // those are no longer user settings. The segment always ends at the
        // Game.Fall pass detection (R1.4.2) — there is no alternative standard.
        // R1.12: force frame timing (default off). When on, all HUD times render
        // as 60-frames-per-second frame counts (MM:SSfFF) and the wall-clock
        // pause supplement is disabled so game time only follows physics frames.
        // The option selects the time unit / pause behavior, so it is locked for
        // the whole run in progress (SettingsLocks + TimerCore.IsRunInProgress).
        public bool ForceFrameTiming = false;

        public bool AutoReset = true;             // R1.7.2 (default on)
        public bool RestartClearsForgivable = false; // R5.4.3 — pause-menu Restart clears forgivable flags (default off); the one-key retry always clears them (R5.4.2, fixed)
        public float RetryMinDwell = 0.5f;        // R6 minimum empty-scene dwell (seconds)

        // R6.5: optional one-key retry target override. When enabled, retry
        // goes to the level named here (English localized name, case-insensitive)
        // or to a Workshop level by numeric id, instead of the current-level /
        // campaign-start target. RetryTargetInvalidHint is a transient HUD flag
        // (never persisted) that is shown when RetryAction cannot resolve the
        // configured override.
        public bool RetryLevelOverrideEnable = false;
        public string RetryLevelOverride = "";
        public bool RetryTargetInvalidHint;

        // Note: there are no user-facing validity/anti-cheat options. The
        // cheat/speed/drift detectors (R5.1) are always on with hardcoded
        // thresholds — none may be tuned or disabled by the player.

        // ── HUD ──
        public bool ShowHud = true;               // R2.5.1

        // The Real Time and Wake Up Time rows are no longer separate settings:
        // they are regular layout rows shown/hidden by placing them in (or
        // removing them from) a column in the Interface → Timer HUD column
        // editor. The Real Time clock still always runs in the background.

        // Wake Up time is a per-level stat: the time from a wake-up measurement
        // start to the local player leaving the soft/spawn state. By default the
        // measurement restarts on each player respawn / pause-menu checkpoint
        // load / level restart. When OnlyRecordFirstWakeUpTime is enabled, it
        // keeps the original behavior: only the first wake-up after a level
        // starts is measured. Shown wherever the WakeUpTime row is placed.
        public bool OnlyRecordFirstWakeUpTime = false;

        // Move the game's own top-right Loading/Saving progress indicator to
        // the top-center of the screen (default off).
        public bool CenterLoadingSaving = false;

        // ── Identity / selection ──
        // Note: there are no category presets; the enabled tag set is stored in
        // tags.ini (see EnabledTagsModel). Only the language choice lives here.
        public string CurrentLang = "en";

        // When false, the HUD tags line, {category}, and marker category headers
        // display canonical tag IDs. When true, they display 2-letter tag
        // abbreviations (such as CP, NC, JL, VO, GL, NE, CO). Persisted
        // category keys and tags.ini always keep full canonical IDs.
        public bool UseShortTagNames = false;

        // ── Keybinds (R1.7.1 reset, R6.1 retry, settings panel, R2.5.1 HUD toggle) ──
        public KeyCode ResetKey = KeyCode.Backspace;
        public KeyCode RetryKey = KeyCode.R;
        public KeyCode MenuKey = KeyCode.Home;
        public KeyCode HudToggleKey = KeyCode.PageUp;

        // ── Subsegment (R8) ─────────────────────────────────────────────
        public bool SubsegmentEnable = true;
        public string SubsegmentPBPath = "subsegment/pb";
        public string SubsegmentLoadPath = "subsegment/load";
        public KeyCode SubsegmentToggleKey = KeyCode.Tab;
        public string SubsegmentMultiProject = "Any%";
        public float SubsegmentPlaneRadius = 50f;
        public float SubsegmentMinMove = 0.5f;
        public float SubsegmentSampleInterval = 1f;
        public float SubsegmentQuietSettleSeconds = 0.5f;
        public float SubsegmentPlaneDebounceSeconds = 0.2f;
        public float SubsegmentRespawnJumpMeters = 100f;
        public int SubsegmentMaxSamplesPerLevel = 480;
        public int SubsegmentMaxLeaderboardEntries = 8;
        public bool SubsegmentDebugLogging = false;

        // Subsegment sources that are hidden from the leaderboard (denylist).
        // The PB entry has the id "PB"; each top-level folder under LoadPath is
        // identified by its folder name. Empty string means everything is shown.
        public string SubsegmentDisabledSources = "";

        // ── Markers (R10) ──────────────────────────────────────────────
        public bool MarkersEnable = true;
        public bool MarkersEditMode = false;
        public string MarkersPath = "markers";
        public bool MarkersDebugLogging = false;

        // Marker overlay appearance (R10.6.1/2): range-cube fill color (with
        // alpha) and the marker-name label color.
        public Color MarkersOverlayFillColor = GradientText.ParseColor("3F7FFF66", new Color(0.25f, 0.5f, 1f, 0.4f));
        public Color MarkersOverlayLabelColor = Color.white;

        // ── Presets (R11) ───────────────────────────────────────────────
        // The currently selected preset. The selection itself is a normal config
        // item so it survives restarts; there is intentionally NO separate
        // "presets initialized" flag (first-load/upgrade is detected by the
        // presence of the presets directory / default preset).
        public string CurrentPreset = PresetStore.DefaultPresetName;

        private const string Section = "settings";
        private const string SubsegmentSection = "Subsegment";
        private const string MarkersSection = "Markers";
        private const string PresetsSection = "Presets";

        public void Load()
        {
            foreach (var p in PersistenceService.Read(PersistenceService.PathFor("settings.ini")))
            {
                if (p.Section == Section)
                {
                    Apply(p.Key, p.Value);
                }
                else if (p.Section == SubsegmentSection)
                {
                    ApplySubsegment(p.Key, p.Value);
                }
                else if (p.Section == MarkersSection)
                {
                    ApplyMarkers(p.Key, p.Value);
                }
                else if (p.Section == PresetsSection)
                {
                    ApplyPresets(p.Key, p.Value);
                }
            }
        }

        private void Apply(string key, string value)
        {
            try
            {
                switch (key)
                {
                    case "auto_reset": AutoReset = ParseBool(value, AutoReset); break;
                    case "force_frame_timing": ForceFrameTiming = ParseBool(value, ForceFrameTiming); break;
                    case "restart_clears_forgivable": RestartClearsForgivable = ParseBool(value, RestartClearsForgivable); break;
                    case "retry_min_dwell": RetryMinDwell = ParseFloat(value, RetryMinDwell); break;
                    case "retry_level_override_enabled": RetryLevelOverrideEnable = ParseBool(value, RetryLevelOverrideEnable); break;
                    case "retry_level_override": RetryLevelOverride = value; break;
                    case "show_hud": ShowHud = ParseBool(value, ShowHud); break;
                    case "show_real_time":
                        // Legacy key (R2.5.3): Real Time is now a column row
                        // toggle, not a settings toggle. Ignored; dropped on the
                        // next save since Save() no longer writes it.
                        break;
                    case "show_wake_up_time":
                        // Legacy key (R2.5.4): Wake Up Time is now a column row
                        // toggle, not a settings toggle. Ignored; dropped on the
                        // next save since Save() no longer writes it.
                        break;
                    case "only_record_first_wake_up_time": OnlyRecordFirstWakeUpTime = ParseBool(value, OnlyRecordFirstWakeUpTime); break;
                    case "center_loading_saving": CenterLoadingSaving = ParseBool(value, CenterLoadingSaving); break;
                    case "language": CurrentLang = value; break;
                    case "use_short_tag_names": UseShortTagNames = ParseBool(value, UseShortTagNames); break;
                    case "reset_key": ResetKey = ParseKeyCode(value, ResetKey); break;
                    case "retry_key": RetryKey = ParseKeyCode(value, RetryKey); break;
                    case "menu_key": MenuKey = ParseKeyCode(value, MenuKey); break;
                    case "hud_toggle_key": HudToggleKey = ParseKeyCode(value, HudToggleKey); break;
                    default:
                        Plugin.Logger.LogWarning($"HSRTimer: settings.ini: unknown key '{key}', ignored.");
                        break;
                }
            }
            catch
            {
                Plugin.Logger.LogWarning($"HSRTimer: settings.ini: bad value for '{key}' = '{value}', kept default.");
            }
        }

        private void ApplySubsegment(string key, string value)
        {
            try
            {
                switch (key)
                {
                    case "Enable": SubsegmentEnable = ParseBool(value, SubsegmentEnable); break;
                    case "PBPath": SubsegmentPBPath = value; break;
                    case "LoadPath": SubsegmentLoadPath = value; break;
                    case "ToggleKey": SubsegmentToggleKey = ParseKeyCode(value, SubsegmentToggleKey); break;
                    case "MultiProject": SubsegmentMultiProject = value; break;
                    case "PlaneRadius": SubsegmentPlaneRadius = ParseFloat(value, SubsegmentPlaneRadius); break;
                    case "MinMove": SubsegmentMinMove = ParseFloat(value, SubsegmentMinMove); break;
                    case "SampleInterval": SubsegmentSampleInterval = ParseFloat(value, SubsegmentSampleInterval); break;
                    case "QuietSettleSeconds": SubsegmentQuietSettleSeconds = ParseFloat(value, SubsegmentQuietSettleSeconds); break;
                    case "PlaneDebounceSeconds": SubsegmentPlaneDebounceSeconds = ParseFloat(value, SubsegmentPlaneDebounceSeconds); break;
                    case "RespawnJumpMeters": SubsegmentRespawnJumpMeters = ParseFloat(value, SubsegmentRespawnJumpMeters); break;
                    case "MaxSamplesPerLevel": SubsegmentMaxSamplesPerLevel = ParseInt(value, SubsegmentMaxSamplesPerLevel); break;
                    case "MaxLeaderboardEntries": SubsegmentMaxLeaderboardEntries = ParseInt(value, SubsegmentMaxLeaderboardEntries); break;
                    case "DebugLogging": SubsegmentDebugLogging = ParseBool(value, SubsegmentDebugLogging); break;
                    case "DisabledLeaderboardSources": SubsegmentDisabledSources = value; break;
                    case "HudFontSize":
                    case "HudOffsetX":
                    case "HudOffsetY":
                    case "HudColorFaster":
                    case "HudColorSlower":
                    case "HudColorTie":
                    case "LeaderboardMode":
                        // Legacy keys: migrated to layout.ini [leaderboard] by ConfigRepair; ignored here.
                        break;
                    default:
                        Plugin.Logger.LogWarning($"HSRTimer: settings.ini: unknown Subsegment key '{key}', ignored.");
                        break;
                }
            }
            catch
            {
                Plugin.Logger.LogWarning($"HSRTimer: settings.ini: bad Subsegment value for '{key}' = '{value}', kept default.");
            }
        }

        private void ApplyMarkers(string key, string value)
        {
            try
            {
                switch (key)
                {
                    case "Enable": MarkersEnable = ParseBool(value, MarkersEnable); break;
                    case "EditMode": MarkersEditMode = ParseBool(value, MarkersEditMode); break;
                    case "Path": MarkersPath = value; break;
                    case "DebugLogging": MarkersDebugLogging = ParseBool(value, MarkersDebugLogging); break;
                    case "LeaderboardTimeMode":
                        // Legacy key: migrated to layout.ini [leaderboard] by ConfigRepair; ignored here.
                        break;
                    case "OverlayFillColor": MarkersOverlayFillColor = GradientText.ParseColor(value, MarkersOverlayFillColor); break;
                    case "OverlayLabelColor": MarkersOverlayLabelColor = GradientText.ParseColor(value, MarkersOverlayLabelColor); break;
                    default:
                        Plugin.Logger.LogWarning($"HSRTimer: settings.ini: unknown Markers key '{key}', ignored.");
                        break;
                }
            }
            catch
            {
                Plugin.Logger.LogWarning($"HSRTimer: settings.ini: bad Markers value for '{key}' = '{value}', kept default.");
            }
        }

        private void ApplyPresets(string key, string value)
        {
            try
            {
                switch (key)
                {
                    case "Current": CurrentPreset = string.IsNullOrEmpty(value) ? PresetStore.DefaultPresetName : value; break;
                    default:
                        Plugin.Logger.LogWarning($"HSRTimer: settings.ini: unknown Presets key '{key}', ignored.");
                        break;
                }
            }
            catch
            {
                Plugin.Logger.LogWarning($"HSRTimer: settings.ini: bad Presets value for '{key}' = '{value}', kept default.");
            }
        }

        public void Save()
        {
            var kv = new Dictionary<string, string>
            {
                ["auto_reset"] = AutoReset ? "true" : "false",
                ["force_frame_timing"] = ForceFrameTiming ? "true" : "false",
                ["restart_clears_forgivable"] = RestartClearsForgivable ? "true" : "false",
                ["retry_min_dwell"] = RetryMinDwell.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                ["retry_level_override_enabled"] = RetryLevelOverrideEnable ? "true" : "false",
                ["retry_level_override"] = RetryLevelOverride,
                ["show_hud"] = ShowHud ? "true" : "false",
                ["only_record_first_wake_up_time"] = OnlyRecordFirstWakeUpTime ? "true" : "false",
                ["center_loading_saving"] = CenterLoadingSaving ? "true" : "false",
                ["language"] = CurrentLang,
                ["use_short_tag_names"] = UseShortTagNames ? "true" : "false",
                ["reset_key"] = ResetKey.ToString(),
                ["retry_key"] = RetryKey.ToString(),
                ["menu_key"] = MenuKey.ToString(),
                ["hud_toggle_key"] = HudToggleKey.ToString(),
            };
            var sub = new Dictionary<string, string>
            {
                ["Enable"] = SubsegmentEnable ? "true" : "false",
                ["PBPath"] = SubsegmentPBPath,
                ["LoadPath"] = SubsegmentLoadPath,
                ["ToggleKey"] = SubsegmentToggleKey.ToString(),
                ["MultiProject"] = SubsegmentMultiProject,
                ["PlaneRadius"] = SubsegmentPlaneRadius.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                ["MinMove"] = SubsegmentMinMove.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                ["SampleInterval"] = SubsegmentSampleInterval.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                ["QuietSettleSeconds"] = SubsegmentQuietSettleSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                ["PlaneDebounceSeconds"] = SubsegmentPlaneDebounceSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                ["RespawnJumpMeters"] = SubsegmentRespawnJumpMeters.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                ["MaxSamplesPerLevel"] = SubsegmentMaxSamplesPerLevel.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["MaxLeaderboardEntries"] = SubsegmentMaxLeaderboardEntries.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["DebugLogging"] = SubsegmentDebugLogging ? "true" : "false",
                ["DisabledLeaderboardSources"] = SubsegmentDisabledSources,
            };
            var markers = new Dictionary<string, string>
            {
                ["Enable"] = MarkersEnable ? "true" : "false",
                ["EditMode"] = MarkersEditMode ? "true" : "false",
                ["Path"] = MarkersPath,
                ["DebugLogging"] = MarkersDebugLogging ? "true" : "false",
                ["OverlayFillColor"] = GradientText.ToHex(MarkersOverlayFillColor),
                ["OverlayLabelColor"] = GradientText.ToHex(MarkersOverlayLabelColor),
            };
            var presets = new Dictionary<string, string>
            {
                ["Current"] = string.IsNullOrEmpty(CurrentPreset) ? PresetStore.DefaultPresetName : CurrentPreset,
            };
            PersistenceService.Write(
                PersistenceService.PathFor("settings.ini"),
                new[]
                {
                    new KeyValuePair<string, IDictionary<string, string>>(Section, kv),
                    new KeyValuePair<string, IDictionary<string, string>>(SubsegmentSection, sub),
                    new KeyValuePair<string, IDictionary<string, string>>(MarkersSection, markers),
                    new KeyValuePair<string, IDictionary<string, string>>(PresetsSection, presets),
                },
                "HSRTimer settings. Lines of the form 'key = value'. Bad lines are ignored.");
        }

        // ── subsegment source visibility helpers ──
        public bool IsSubsegmentSourceEnabled(string id)
        {
            if (string.IsNullOrEmpty(id)) return true;
            foreach (var disabled in GetDisabledSubsegmentSources())
                if (string.Equals(disabled, id, System.StringComparison.OrdinalIgnoreCase))
                    return false;
            return true;
        }

        public void SetSubsegmentSourceEnabled(string id, bool enabled)
        {
            if (string.IsNullOrEmpty(id)) return;
            var disabled = new List<string>(GetDisabledSubsegmentSources());
            disabled.RemoveAll(x => string.Equals(x, id, System.StringComparison.OrdinalIgnoreCase));
            if (!enabled) disabled.Add(id);
            disabled.Sort(System.StringComparer.OrdinalIgnoreCase);
            SubsegmentDisabledSources = string.Join(",", disabled);
        }

        public IEnumerable<string> GetDisabledSubsegmentSources()
        {
            if (string.IsNullOrEmpty(SubsegmentDisabledSources)) yield break;
            foreach (var raw in SubsegmentDisabledSources.Split(','))
            {
                var item = raw.Trim();
                if (item.Length > 0) yield return item;
            }
        }

        // ── parsing helpers (tolerant) ──
        public static bool ParseBool(string s, bool fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            s = s.Trim().ToLowerInvariant();
            if (s == "true" || s == "1" || s == "yes" || s == "on") return true;
            if (s == "false" || s == "0" || s == "no" || s == "off") return false;
            return fallback;
        }

        public static KeyCode ParseKeyCode(string s, KeyCode fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            return System.Enum.TryParse(s, true, out KeyCode kc) ? kc : fallback;
        }

        public static float ParseFloat(string s, float fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            return float.TryParse(s.Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : fallback;
        }

        public static int ParseInt(string s, int fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            return int.TryParse(s.Trim(), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out int i) ? i : fallback;
        }
    }
}
