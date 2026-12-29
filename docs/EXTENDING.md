# Extending HSRTimer

> **中文版**: [zh/EXTENDING.md](zh/EXTENDING.md)

HSRTimer exposes seven extension points for other BepInEx plugins:

- **Custom tag rules** (R3.7) — new validity logic that users opt into by
  enabling the tag id in the settings panel (persisted to `tags.ini`).
- **Settings panel tabs** — register your own IMGUI configuration page as an
  extra tab in HSRTimer's settings panel (one tab per plugin). Tabs can
  optionally follow HSRTimer's language selection (R9.2) and save their own
  config on HSRTimer's `SettingsSaved` event (R9.3).
- **Setting locks** (R1.12.3) — register a setting that must not be changed
  while a predicate holds; HSRTimer's panel and `hsr set` then refuse it
  generically.
- **Unified PB store (`PbStore`)** (R2.1) — always-on personal-best tracking
  for single-level (IL) runs and consecutive Mansion-starting multi-level (ML)
  prefixes.
- **Run & segment lifecycle events** (R2.2) — `TimerCore.SegmentStarted`,
  `SegmentEnded`, `RunEnded`, and `RetryStarted`.
- **Suppression registry** (R2.3) — pause timer progression, boundary hooks,
  PB evaluation, and gameplay keybinds while an external mode (such as replay
  playback) owns the session.
- **HUD display override** — synchronously drive HSRTimer's HUD rows, tags
  line, invalid banner, and `{gametime}`/`{realtime}`/`{category}` custom-text
  templates from an external snapshot without mutating live `TimerCore.State`.

All seven are covered below.

## Custom tag rules

The tag system is extensible (R3.7). Any BepInEx plugin can register a
**custom tag rule** — new validity logic that users opt into by enabling the
tag id in the settings panel (persisted to `tags.ini`). The built-in tags
(`Checkpoint`, `NoCheckpoint`, `Jumpless`, `Voiceline`, `Glitchless`, `NoEC`) are
themselves rules registered this way, so your custom rule runs through the
exact same engine path.

### The `ITagRule` interface

```csharp
public interface ITagRule
{
    string Id { get; }                  // stable tag id, e.g. "NoFall"
    string DisplayNameKey { get; }      // localization key (optional)

    void OnLevelEnter(ValidationContext ctx);  // once when a level starts
    void OnTick(ValidationContext ctx);        // every physics frame while playing
    void OnLevelExit(ValidationContext ctx);   // once when a level ends
}
```

`ValidationContext` carries everything a rule needs: the `RunState`, the current
`Game`, the current and previous checkpoint numbers, the `ValidityFlags` (raise
reasons here), and the `LocalizationService`.

The engine only invokes your rule when the **tag id is enabled** (checked in the
settings panel's Category page).

### Minimal example: a "no drowning" tag

```csharp
using HSRTimer;
using UnityEngine;

public class NoFallRule : ITagRule
{
    public string Id => "NoFall";
    public string DisplayNameKey => "TAG_NO_FALL";

    private bool _fell;

    public void OnLevelEnter(ValidationContext ctx) => _fell = false;

    public void OnTick(ValidationContext ctx)
    {
        // (Illustrative) flag if the local player is in a fall state.
        var me = Human.Localplayer;
        if (me != null && (me.state == HumanState.Fall || me.state == HumanState.FreeFall))
            _fell = true;
    }

    public void OnLevelExit(ValidationContext ctx)
    {
        if (_fell)
            ctx.Flags.Raise((InvalidReason)100); // a custom reason, or reuse a built-in
    }
}
```

### Registering the rule

In your plugin's `Awake` (after HSRTimer has loaded — declare a dependency):

```csharp
[BepInDependency("HSRTimer")]
public class MyPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        TagRuleRegistry.Instance.Register(new NoFallRule());
    }
}
```

Duplicate ids are rejected (logged + ignored) to avoid double-penalizing.

### Enabling the tag

Once registered, `NoFall` appears as a checkbox on the settings panel's
**Category** page alongside the built-in tags. Users simply check it. You can
also enable it directly in `tags.ini`:

```ini
[tags]
enabled = NoFall
```

### Short names (`IShortNamedTagRule`) and `TagDisplay`

Custom tag rules can optionally provide a concise abbreviation (such as a
2-letter code) for compact display surfaces by implementing
`IShortNamedTagRule` (`Tags/ITagRule.cs`), a backward-compatible extension of
`ITagRule`:

```csharp
public interface IShortNamedTagRule : ITagRule
{
    string ShortName { get; }  // e.g. "NF"; null/empty falls back to Id
}
```

If `ShortName` returns `null` or an empty string, HSRTimer falls back to `Id`.
Display mode is controlled by `SettingsModel.UseShortTagNames` (default
`false`, persisted as `use_short_tag_names` in `settings.ini`), which switches
the HUD tags line, `{category}`, and `MarkersPanel` category header between
full canonical IDs and short abbreviations. Storage keys (`tags.ini`,
`pb/records.json`, `subsegment/pb/`, `markers/`) always keep full canonical
tag IDs.

- **Built-in constants (`TagShortNames` in `Tags/TagRuleRegistry.cs`)**:
  - `Checkpoint` = `"CP"`
  - `NoCheckpoint` = `"NC"`
  - `Jumpless` = `"JL"`
  - `Voiceline` = `"VO"`
  - `Glitchless` = `"GL"`
  - `NoEC` = `"NE"`
  - `Coop` (`"Co-op"`) = `"CO"`
  - Untagged fallback remains `"Any"`.
- **Label short names (`TagLabels.ShortName(string tagId)` in `Tags/TagLabels.cs`)**:
  - Returns `"CO"` for `"Co-op"` (case-insensitive), or `null` otherwise.
- **Formatting and resolution (`TagDisplay` static helper in `Tags/TagDisplay.cs`)**:
  - `UseShortNames(ConfigService cfg = null)` — returns whether short names are enabled in settings (defaults to `false`).
  - `ShortName(string tagId)` — returns the registered or built-in short name, falling back to the trimmed input.
  - `CanonicalId(string tagId)` — returns the canonical tag ID, preserving unknown trimmed inputs.
  - `ResolveId(string idOrShort)` — resolves a full ID or short name case-insensitively (ID matches take priority over short-name matches); returns `null` if unmatched.
  - `FormatTag(string tagId, bool useShort)` / `FormatTag(string tagId, ConfigService cfg = null)` — formats a single tag as short name or canonical ID.
  - `FormatTags(IList<string> tagIds, bool useShort, string separator = ", ", string emptyFallback = "")` / `FormatTags(IList<string> tagIds, ConfigService cfg = null, string separator = ", ", string emptyFallback = "")` — formats a list of tag IDs with separator and empty fallback.
  - `FormatCategoryKey(string categoryKey, bool useShort)` / `FormatCategoryKey(string categoryKey, ConfigService cfg = null)` — formats a `+`-delimited category key, returning `"Any"` for null, empty, or `"Any"`.
  - `FormatCategoryKeyShort(string categoryKey)` — always formats a category key using short names.

### Custom invalid reasons

The built-in `InvalidReason` enum covers the standard reasons. For a fully
custom reason, you can either reuse a built-in (e.g. `CheatCode`) or model your own
flag separately and surface it via the HUD custom-text mechanism. (A future
revision will expose a generic reason-registry; for v1, reuse built-ins.)

## Registering a settings panel tab

Any BepInEx plugin that builds its configuration UI with Unity IMGUI can add
that UI as a **new tab** in HSRTimer's settings panel (R9). A plugin may
register **at most one** tab — the registry keys tabs by the owning plugin's
BepInEx GUID and rejects (and logs) a second registration for the same plugin.

### The `ISettingsPanelTab` interface

```csharp
public interface ISettingsPanelTab
{
    string Title { get; }   // tab title shown in the settings panel navigation
    void Draw();            // draw IMGUI content inside HSRTimer's settings panel
}
```

### Minimal example

```csharp
using HSRTimer;
using UnityEngine;

public class MyConfigTab : ISettingsPanelTab
{
    private bool _someOption;

    public string Title => "My Plugin";

    public void Draw()
    {
        GUILayout.Label("Options for My Plugin");
        _someOption = GUILayout.Toggle(_someOption, "Enable something");
    }
}
```

### Registering the tab

In your plugin's `Awake` (after HSRTimer has loaded — declare a dependency):

```csharp
[BepInDependency("HSRTimer")]
public class MyPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        SettingsPanelTabRegistry.Instance.Register(this, new MyConfigTab());
    }
}
```

`Draw` runs inside HSRTimer's settings window and scroll view, so you can use
`GUILayout.*` / `GUI.*` exactly like in any other Unity IMGUI panel. The tab
title may return a localized string that updates live with your plugin's own
language settings. A second registration for the same plugin GUID is rejected
and logged. To have HSRTimer's language selector drive the tab instead, see the
next section.

## Localizing an external tab

A tab can opt into HSRTimer's language selection by implementing
`ILocalizableSettingsPanelTab` instead of `ISettingsPanelTab` (R9.2). HSRTimer
then calls `SetLanguage` once when the tab is registered and again whenever the
user changes the language in **General → Language**. The tab's `Title` and
`Draw` are re-read every frame, so the change is visible immediately without
restarting the game or reopening the panel.

```csharp
using System.Collections.Generic;

namespace HSRTimer
{
    /// <summary>
    /// Optional extension of ISettingsPanelTab for tabs that follow HSRTimer's
    /// language selection.
    /// </summary>
    public interface ILocalizableSettingsPanelTab : ISettingsPanelTab
    {
        // Every BCP 47 code this tab ships. Must contain "en" (English base).
        IEnumerable<string> SupportedLanguages { get; }

        // Called on registration and on every HSRTimer language change.
        // Receives the active HSRTimer code when supported, otherwise "en".
        void SetLanguage(string languageCode);
    }
}
```

### Contract

- **English is mandatory.** `SupportedLanguages` must contain `"en"`. HSRTimer
  logs a warning if it is missing and still uses `"en"` as the fallback for any
  active language the tab does not support, so a tab must ship an English base
  no matter what other languages it provides.
- **Fallback is automatic.** HSRTimer compares its active language with
  `SupportedLanguages`. If the active code is present it is passed through;
  otherwise HSRTimer passes `"en"`. Your tab therefore never receives a language
  it did not declare.
- **Follow the HSRTimer format (R7).** External tab translations use the same
  rules as HSRTimer: one file per language named `<code>.txt` (BCP 47),
  `KEY:Value` lines, `#` comments, `__LANG_NAME__`, UTF-8 without BOM, and the
  lookup order **active language → English → key itself**. Keep the files in
  your own plugin's config directory (for example
  `<BepInEx config dir>/<YourPluginGUID>/lang/`) or embed them as resources in
  your DLL.
- **Resolve every string through your lookup.** `Title` and every label drawn
  by `Draw` must call the same getter so the whole tab switches together.
- **HSRTimer's picker stays authoritative.** Your tab does not add entries to
  HSRTimer's language list; it follows whichever language HSRTimer has selected.

`LanguageFile.Parse(path, out displayName)` and
`LanguageFile.ParseLines(lines, sourceName, out displayName)` are public, so you
can reuse HSRTimer's tolerant parser for your own files instead of writing a
second parser.

### Localizable example

```csharp
using System.Collections.Generic;
using HSRTimer;
using UnityEngine;

public class MyConfigTab : ILocalizableSettingsPanelTab
{
    // In a real plugin, load these from your own lang/*.txt files or embedded
    // resources. English must always be present.
    private static readonly Dictionary<string, Dictionary<string, string>> Texts =
        new Dictionary<string, Dictionary<string, string>>
        {
            ["en"] = new Dictionary<string, string>
            {
                ["TAB_MY_PLUGIN"] = "My Plugin",
                ["OPT_ENABLE"] = "Enable something",
            },
            ["zh-Hans"] = new Dictionary<string, string>
            {
                ["TAB_MY_PLUGIN"] = "我的插件",
                ["OPT_ENABLE"] = "启用某功能",
            },
        };

    private string _lang = "en";
    private bool _someOption;

    public IEnumerable<string> SupportedLanguages => Texts.Keys;

    public void SetLanguage(string languageCode)
    {
        // HSRTimer normally passes a supported code, but keep the fallback
        // here too so the tab is robust if called directly.
        _lang = Texts.ContainsKey(languageCode) ? languageCode : "en";
    }

    public string Title => Get("TAB_MY_PLUGIN");

    public void Draw()
    {
        GUILayout.Label(Get("OPT_ENABLE"));
        _someOption = GUILayout.Toggle(_someOption, Get("OPT_ENABLE"));
    }

    private string Get(string key)
    {
        string value;
        if (Texts[_lang].TryGetValue(key, out value)) return value;
        if (Texts["en"].TryGetValue(key, out value)) return value;
        return key;
    }
}
```

Register the tab exactly as before; `SettingsPanelTabRegistry.Register` accepts
the localizable interface because it extends `ISettingsPanelTab`:

```csharp
[BepInDependency("HSRTimer")]
public class MyPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        SettingsPanelTabRegistry.Instance.Register(this, new MyConfigTab());
    }
}
```

## Saving your tab's configuration

Your tab may have its own config file that is separate from HSRTimer's
`settings.ini`/`tags.ini`/`layout.ini`. To save it at the same moments HSRTimer
saves its own config, subscribe to `SettingsPanelTabRegistry.SettingsSaved`
(R9.3):

```csharp
[BepInDependency("HSRTimer")]
public class MyPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        SettingsPanelTabRegistry.Instance.SettingsSaved += SaveMyConfig;
        SettingsPanelTabRegistry.Instance.Register(this, new MyConfigTab());
    }

    private void OnDestroy()
    {
        // The registry is process-wide; unsubscribe when your plugin unloads.
        SettingsPanelTabRegistry.Instance.SettingsSaved -= SaveMyConfig;
    }

    private void SaveMyConfig()
    {
        // Write your plugin's own config here. This is the same moment
        // HSRTimer writes settings.ini / tags.ini / layout.ini.
    }
}
```

Contract:

- The event fires after HSRTimer's `ConfigService.SaveSettings()` writes its
  config. That covers closing the panel with the settings key, game exit, and
  HSRTimer's own internal auto-saves (for example after a run reset).
- Handlers run one at a time. If your handler throws, HSRTimer logs the
  exception and continues saving/notifying other plugins; a broken handler
  cannot block HSRTimer's own persistence.
- The event is for persistence only. Do not use it to draw UI or to assume a
  particular panel tab is currently visible.
- Unsubscribe in your plugin's `OnDestroy` if your plugin can be unloaded, so a
  stale delegate does not keep your object alive.

## Registering a locked setting

`SettingsLocks` (R1.12.3) is a small public registry for options that must not be
changed while a condition holds — for example HSRTimer's own **Force frame
timing** option, which is locked for the whole run in progress. Registering a
setting makes both of HSRTimer's mutating surfaces honour the lock generically:

```csharp
SettingsLocks.Register(nameof(SettingsModel.SomeOption), () => TimerCore.IsRunInProgress,
    "MY_SETTINGS_SOME_OPTION_LOCKED");
```

- **Key** — the public `SettingsModel` field name (use `nameof`); lookups are
  case-insensitive. Re-registering the same field replaces the entry, so repeated
  wiring is safe.
- **Predicate** — evaluated live by the panel and the console. HSRTimer's shared
  whole-run window is `TimerCore.IsRunInProgress`; any predicate is allowed.
  If the predicate throws, the setting is treated as unlocked (HSRTimer logs a
  warning) so a bug cannot break the panel or console.
- **Hint key** — a localization key in your own language files; it is shown under
  the disabled toggle and included in the console refusal message.

Effects, with no further work from your plugin:

- HSRTimer's settings panel draws a registered toggle disabled and shows the hint
  (that path is only used for HSRTimer's own options; your tab can query
  `SettingsLocks.IsLocked(fieldName)` and disable its own widget the same way).
- `hsr set <key> <value>` is refused while the predicate holds.
- `hsr locks` lists every registered lock with its live state and hint, which is
  also the quickest way to test your registration from the game console.

## Unified PB store (`PbStore`)

`PbStore.Instance` tracks personal bests unconditionally for valid single-player
runs (regardless of whether the Subsegment module is enabled) and persists
atomically to `<BepInEx config dir>/HSRTimer/pb/records.json`. On first startup
when `records.json` does not exist yet, it scans existing `subsegment/pb`
`meta.json` files to seed initial records.

- **Category partitioning**: PBs are keyed by `categoryKey` (sorted enabled tag
  ids joined by `"+"`, or `"Any"` when none are enabled), matching
  `SubsegmentManager`. Use `PbStore.ComputeCategoryKey(enabledTags)`.
- **Validity guard**: runs with any active hard invalid flag
  (`RunState.Flags.IsInvalid`) or `RunState.SuppressPbRecording == true` never
  create or overwrite PB records.
- **Single-level (IL) PBs**: keyed by `(levelKey, categoryKey)` using
  `LevelIdentity.CurrentLevelKey(game, folderFallbackForLocalWorkshop: true)`.
  Compares segment duration in milliseconds.
- **Consecutive multi-level (ML) prefix PBs**: activate when a single-player
  run starts at BuiltIn level `0` (`Mansion` / `Intro`) and advances
  consecutively up to level `12` (`Intro_Reprise`), excluding epilogue and LC
  collection runs. Every consecutive endpoint `1..12` is tracked; standard
  speedrun endpoints map via `PbStore.StandardCategoryForEndLevel(int)`:
  - `8` -> `"Aztec%"`
  - `9` -> `"Dark%"`
  - `10` -> `"Steam%"`
  - `12` -> `"Any%"`
  - Use `PbStore.CoveredStandardCategories(int maxEndLevel)` to list all
    standard categories reached up to `maxEndLevel`.
- **Query and clear APIs**: `GetIlPbMs`, `GetMlPrefixPbMs`, `GetAllIlRecords`,
  `GetAllMlRecords`, `ClearIlPb`, `ClearMlPb`, `ClearAll`, and `Save`.
- **Console inspection**: `hsr pb list [il|ml]`, `hsr pb get il|ml ...`, and
  `hsr pb clear all|il|ml ...`.

## Run & segment lifecycle events

`TimerCore` exposes four static events, each invoked safely per subscriber (an
exception in one subscriber is logged and does not interrupt the engine or other
subscribers):

- **`TimerCore.SegmentStarted`** (`Action<SegmentStartInfo>`): fired when a
  playable segment starts. Carries snapshotted level identity (`LevelKey`,
  `MachineLevelId`, `LevelType`, `LevelNumber`, `WorkshopId`, `LevelFolder`,
  `DisplayName`), `StartTicks`, `StartPause`, `CategoryKey`, `EnabledTags`,
  `IsMansionRunStart`, `IsEpilogue`, and `IsLocal`.
- **`TimerCore.SegmentEnded`** (`Action<SegmentEndInfo>`): fired during
  `EndSegment` **after** tag `OnLevelExit` validation and **after** `PbStore`
  evaluation, before `SubsegmentManager.OnLevelEnd` and
  `MarkersManager.OnLevelEnd`. Carries completion/retry/validity state,
  `InvalidReasons`, `CategoryKey`, `EnabledTags`, snapshotted level identity,
  segment and cumulative ticks/milliseconds, and `PbEvaluationResult`.
- **`TimerCore.RunEnded`** (`Action<RunEndReason>`): fired when a run ends or
  is reset (`MenuExit`, `AutoReset`, `ManualReset`, `CampaignComplete`,
  `StandaloneComplete`, `MenuEntryReset`).
- **`TimerCore.RetryStarted`** (`Action`): fired immediately when
  `RetryAction` accepts a one-key retry, before level unload.

```csharp
TimerCore.SegmentStarted += info => { /* ... */ };
TimerCore.SegmentEnded += info => { /* check info.Pb.IsNewIlPb / IsNewMlPrefixPb */ };
TimerCore.RunEnded += reason => { /* finalize session */ };
TimerCore.RetryStarted += () => { /* discard current attempt */ };
```

Remember to unsubscribe in `OnDestroy` if your plugin can be unloaded.

## Suppression registry

External modes such as replay playback can suppress timer activity without
patching `TimerCore` internals:

```csharp
TimerCore.RegisterSuppression("MyReplayPlugin", () => isPlayingReplay);
// On shutdown:
TimerCore.UnregisterSuppression("MyReplayPlugin");
```

While `TimerCore.IsSuppressed` is true (any registered predicate returns true;
exceptions are logged and treated as false):

- `TimerCore.FixedUpdate()` returns early (no transitions, accumulation, tag
  rules, subsegment ticking, or marker ticking).
- `TimerCore.Update()` skips pause accumulation, real-time accumulation, cheat
  checks, and gameplay keybinds (`ResetKey`, `RetryKey`, `SubsegmentToggleKey`),
  while still allowing `MenuKey` to toggle the settings panel and `HudToggleKey`
  to toggle timer HUD visibility.
- Timing-boundary Harmony patches (`Game.AfterLoad`, `Game.EnterPassZone`,
  `Game.Fall`) become no-ops.
- Live overlays (`LeaderboardHud`, `MarkerOverlay`, and the marker edit-mode
  hint/axis indicator in `TimerHud`) are hidden.

## HUD display override

External modes such as replay playback can drive `TimerHud` synchronously
without mutating live `TimerCore.State`:

```csharp
HudDisplayOverride.Register("MyReplayPlugin", () => currentReplaySnapshot);
// On shutdown:
HudDisplayOverride.Unregister("MyReplayPlugin");
```

`HudDisplaySnapshot` supplies:

- Timing rows: `GameTimeSeconds`, `RealTimeSeconds` (`null` displays `--:--`),
  `RealTimeAtLastSegmentSeconds`, `SegmentSeconds`, `TotalAtLastSegmentSeconds`,
  `LastSegmentSeconds`, `LastRunSeconds` (shown when non-null), and
  `WakeUpSeconds`.
- `CurrentState` (`GameState`, defaults to `GameState.PlayingLevel`).
- `EnabledTags` (`string[]`): `null` falls back to live
  `ConfigService.EnabledTags`; an empty array hides the tags line and renders
  no-tags in `{category}`; a non-empty array renders canonical tag IDs or
  short abbreviations (controlled by `SettingsModel.UseShortTagNames`) instead
  of localized tag names.
- `InvalidReasons` (`string[]`): `null` or empty renders no invalid banner;
  non-empty renders the red `INVALID_RUN` banner using case-insensitive
  `InvalidReason` localization with raw-string fallback. Live
  `TimerCore.State.Flags` is never shown while an override is active.

Behavior:

- Providers are queried in registration order; the first non-null
  `HudDisplaySnapshot` wins for that frame.
- Passing `null` as the provider unregisters the source id; re-registering the
  same source id replaces the provider and clears its error-log throttle.
- Exceptions thrown by a provider are logged once until it succeeds again so
  errors cannot spam warnings every frame.
- Custom texts resolve `{gametime}`, `{realtime}`, and `{category}` against the
  active snapshot.
- `TagExtras`, soft flags, `RetryTargetInvalidHint`, and marker edit-mode
  overlays are skipped while an override is active.
- `LeaderboardHud` and `MarkerOverlay` also stay hidden whenever
  `TimerCore.IsSuppressed` is true.
- `hsr status` reports `suppressed`, `hudOverride`, and active override values.

See [LOCALIZATION.md](LOCALIZATION.md) for the full file format,
[CATEGORIES.md](CATEGORIES.md) for the built-in tags and
[ARCHITECTURE.md](ARCHITECTURE.md) for the engine lifecycle.
