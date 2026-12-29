# Changelog

This file contains user-facing release notes for HSRTimer. Only changes that plugin users can observe belong here.

## 0.0.0

- **Release Date:** Unreleased
- **Highlights:** _To be filled during version branch preparation._
- **Details:**
- **External Contributions:** _To be filled from PRs merged into dev._

## 1.11.0

- **Release Date:** _29 Dec 2026_
- **Highlights:**
  - Added a **"Force frame timing"** option in **General → Timing** that displays all game-time values as 60 FPS physics-frame counts (`MM:SSfFF`) and freezes the game clock while paused (leaving Real Time unchanged).
  - Removed the **"Use plcc timing standard"** option: segments now always end at the game's `Game.Fall` pass detection as the sole timing standard.
  - Added a rebindable **Toggle Timer HUD Key** (default `PageUp`, under **General → Keybinds**) to show or hide the timer HUD on the fly.
  - Added replay-plugin support, including an always-on unified personal-best store (`pb/records.json`), an external HUD display override API for synchronized replay rendering, and optional 2-letter tag abbreviations (`CP`, `VO`, etc., under **Category → Tag display**).
- **Details:**
  - Added a **Toggle Timer HUD Key** keybind (default `PageUp`, `hud_toggle_key` in `settings.ini`, rebindable under **General → Keybinds**) that toggles the **Show timer HUD** (`show_hud`) setting and persists the change.
  - Added a **"Force frame timing"** option at the top of **General → Timing** (`force_frame_timing` in `settings.ini`, default off). With it on, every **game-time** value shown by the plugin becomes an integer physics-frame count at 60 frames per second: `MM:SSfFF` (for example `00:11f25`), `H:MM:SSfFF` for runs of an hour or more, `SSfFF` for **Wake Up Time** (which still shows no minutes/hours), and `±MM:SSfFF` for leaderboard differences. The wall-clock pause supplement is disabled in this mode, so the game clock only follows physics frames and **freezes while paused**. **Real Time and Prev RT are unchanged**: they keep counting wall-clock time (including through pauses) and keep their millisecond `MM:SS.mmm` display. Subsegment and marker times are still stored and compared in milliseconds (the frame count is converted at 60 frames = 1 second), so existing PB files and comparisons are unaffected. The option is locked for the whole run in progress — the panel toggle is disabled with a hint and `hsr set force_frame_timing` is refused until the run ends (complete it, return to the menu/lobby, or reset).
  - Removed the **"Use plcc timing standard"** option (and its HUD indicator line): a segment now always ends at the game's `Game.Fall` pass detection, the sole timing standard. The settings-panel toggle and the `hsr set use_plcc_timing_standard` console command are gone, and any `use_plcc_timing_standard` key left in `settings.ini` is ignored.
  - The timer now keeps showing milliseconds for runs of an hour or more: in the classic layout an hour-length time renders as `H:MM:SS.mmm` (for example `1:01:01.500`) instead of dropping the millisecond field (`H:MM:SS`).
  - Added an always-on unified personal-best (PB) store (`pb/records.json`) that tracks single-level (IL) PBs and consecutive Mansion-starting multi-level (ML) prefix PBs regardless of whether the Subsegment module is enabled (seeded from existing `subsegment/pb` metadata on first load), along with `hsr pb` console commands (`list`, `get`, `clear`) to inspect and manage records.
  - Added a `HudDisplayOverride` API (`HudDisplaySnapshot`) so replay plugins can synchronously drive HSRTimer's HUD rows, tags line, invalid banner, and custom-text template variables without altering live run state, while suppressing live `LeaderboardHud` and `MarkerOverlay` overlays during external suppression.
  - Added 2-letter tag abbreviations (`TagShortNames`: `Checkpoint`→`CP`, `NoCheckpoint`→`NC`, `Jumpless`→`JL`, `Voiceline`→`VO`, `Glitchless`→`GL`, `NoEC`→`NE`, `Co-op`→`CO`; untagged remains `Any`; custom `ITagRule` plugins can optionally implement `IShortNamedTagRule`) and a **Use short tag names (e.g. CP, VO)** toggle under **Category → Tag display** (`use_short_tag_names` in `settings.ini`, default off). The timer HUD tags line, `{category}` template variable, and the Markers level page `[category]` header now always show canonical full tag IDs (default, e.g. `Checkpoint, Voiceline`) or 2-letter abbreviations (when enabled, e.g. `CP, VO`) instead of localized tag names, while **Category** tab checkboxes continue showing the localized name alongside `[ID / Short]` (e.g. `检查点  [Checkpoint / CP]`). All storage keys (`tags.ini`, `pb/records.json`, `subsegment/pb/`, `markers/`, `category_key`) remain full canonical tag IDs. Updated the dev console with `hsr get/set use_short_tag_names`, short-name/mode output in `hsr tag list` and `hsr status`, and case-insensitive short-name acceptance in `hsr tag enable|disable|set`.
  - #1: feat(pb): add unified PB store and replay lifecycle APIs (@HeyBlack233)
  - #2: feat(hud): add external HUD display override API for replay sync (@HeyBlack233)
  - #3: feat(tags): add 2-letter tag abbreviations and display toggle (@HeyBlack233)

## 1.10.0

- **Release Date:** _30 Sep 2026_
- **Highlights:**
  - Added a **Prev RT** HUD row showing the Real Time at the previous level's completion.
  - Reworked the settings panel's **Interface** page into sub-pages: **Timer HUD** now holds the HUD settings and a per-column editor for the new multi-column timer HUD.
  - Added **Interface → Leaderboard** (moved out of its own top-level tab) and **Interface → Custom Text** sub-pages.
  - Deleting a preset now asks for confirmation.
- **Details:**
  - Added a **Prev RT** HUD row (Chinese: `上关RT`) showing the Real Time value frozen at the moment the previous level completed — the real-time counterpart of the "Total at Last Segment" row. It defaults directly below **Real Time** in the second column.
  - The timer HUD now supports multiple columns: `layout.ini` uses `[column.N]` sections (drawn left-to-right by number, an empty column is hidden) where each key is the row's 1-based position, and `RealTime` defaults into `[column.2]`. Every row type — including **Real Time**, **Last Run** and **Wake Up Time** — is a regular row you can place in any column; the old `show_real_time` / `show_wake_up_time` toggles are gone. The settings panel's **Interface** tab now opens a **Timer HUD** sub-page (Chinese: `计时器HUD`, with a **Back** button) holding the HUD general settings and a per-column editor: each **Column N** dropdown lists every row type with an integer **position** field (`0` hides the row, `N > 0` places it at the N-th line, so the same field enables and orders), with a per-column **Delete** button and a **New column** button at the bottom. Old `[rows]` configs still load but are no longer migrated or auto-repaired at boot; the default layout (now including a third column with `LastRun` / `WakeUpTime`) is written once on a fresh install.
  - Deleting a preset now asks for confirmation: the **Delete preset** button expands into a **Confirm delete** / **Cancel** pair, and the confirmation is dismissed when you switch tabs or close/reopen the settings panel.
  - The settings panel's **Leaderboard** tab is now the **Interface → Leaderboard** sub-page (Chinese: `界面 → 排行榜`), opened by a **Leaderboard** button next to **Timer HUD** and closed with a **Back** button. Every leaderboard option — content mode, HUD size/offset, entry colors, marker time display, and the subsegment source toggles — is unchanged and still applies live; the separate top-level tab is gone.
  - Added an **Interface → Custom Text** sub-page (Chinese: `界面 → 自定义文本`) for editing the on-screen custom texts (`layout.ini` `[custom.<n>]`). Each text is a collapsible dropdown holding its **Content** box (template variables such as `{gametime}` / `{date}` / `{version}` substitute live), a **Font size** slider, **Offset X** / **Offset Y**, and its two-color gradient, plus a **Delete** button with confirmation. The page ends with a **New text** button that appends an empty text and opens it. The `hsr layout text` console command gained `set <index> <x|y|text|font_size|color_a|color_b> <value>` for the same edits.

## 1.9.0

- **Release Date:** _29 Sep 2026_
- **Highlights:**
  - Added a **"Use plcc timing standard"** option in **General → Timing** that ends each segment when the game leaves the level, matching the plcc Timer standard.
  - Glitchless glitches (SSG / Prop Fly / Footsie) are now **soft flags** with a per-trigger count instead of turning the run's red "invalid" banner on.
  - The subsegment **Plane radius** setting now applies to loaded reference data, so changing it also affects your existing PB and manually-loaded reference samples.
- **Details:**
  - Added a **"Use plcc timing standard"** option at the top of **General → Timing** (default off). Off (the default) keeps the previous timing: a segment ends when the game detects the pass. On switches to the plcc Timer standard: a segment ends when the game leaves the level (`Game.state` leaves `PlayingLevel`). Both modes record the end tick from the game's authoritative code path, so segment and total times stay jitter-free; your recorded times change only when you enable the option. While the option is on, the timer HUD shows a `plcc timing mode` line (Chinese: `plcc计时模式`) under the time rows so the active timing mode is always visible.
  - The **"Use plcc timing standard"** option is now locked for the whole run in progress: the settings panel disables the toggle (its note explains why) and the `hsr set use_plcc_timing_standard` console command refuses the change, so a run can never straddle two timing standards. Complete the run, return to the menu, or reset the run to switch it.
  - Glitchless glitches (SSG / Prop Fly / Footsie) are now **soft flags** just like the NoEC `EC` violation: they no longer turn the run's red "invalid" banner on. Instead all active soft flags share a single HUD line in normal text color, each with its own trigger count (e.g. `SSG x2`), and **every** occurrence in a level is counted — not just the first per level. When one flag triggers again, only that flag's own segment on the line flashes red, so several co-occurring flags flash independently; the flags are cleared by a one-key retry and a full timer reset, but not by a pause-menu restart.
  - The subsegment **Plane radius** setting now applies when reference data is loaded instead of being frozen into each recorded sample, so changing it also affects your existing PB and manually-loaded reference samples (no need to re-record them). Sample files written from now on no longer contain a per-sample radius; existing files keep loading as before and are replaced the next time a PB is written.

## 1.8.0

- **Release Date:** _26 Sep 2026_
- **Highlights:**
  - Added a **Co-op** category tag that is active only during multiplayer and cannot be toggled manually: as a co-op client Subsegment is disabled automatically, markers can be triggered by any player, and only the host writes marker PBs.
  - Improved the leaderboard switching mechanism: the mode-cycle key now skips disabled modes.
- **Details:**
  - The leaderboard mode-cycle key now skips modes whose module is disabled: when Subsegment or Markers is off (your setting, or auto-disabled — e.g. as a co-op client Subsegment is off), the cycle only rotates between hidden and the remaining available modes instead of always walking hidden → Subsegment → Markers → hidden.
  - Subsegment and Markers now report "disabled by your setting" separately from "auto-disabled by another mechanism" (e.g. the co-op client gate for Subsegment); `hsr status`, `hsr sub status`, `hsr marker status`, and `hsr leaderboard status` expose both axes and the active reasons.
  - Added a "Co-op" category label (shown as "多人" in the Chinese UI) that is active automatically during multiplayer sessions: it has no rule or validity impact, is not listed on the Category page, and turns off again when you return to single-player.
  - Subsegment now respects co-op roles: as a multiplayer client the module is disabled entirely (no sampling, leaderboard, or PB writes); as the host it runs normally and only uses your own (host) character for detection.
  - Markers now respect co-op roles: any player can trigger a marker during a multiplayer session, but only the host writes marker PBs — a co-op client never does.

## 1.7.1

- **Release Date:** _26 Sep 2026_
- **Highlights:**
  - Fixed the markers leaderboard not resetting when the next level is the same level again (a repeated campaign level).
- **Details:**
  - Fixed the markers leaderboard keeping the previous attempt's rows when the next level is the same level again: the feed is now reset per attempt, so the first marker trigger of a new attempt replaces the stale rows instead of appending to them.

## 1.7.0

- **Release Date:** _25 Sep 2026_
- **Highlights:**
  - Fixed the timer gaining a random physics frame (≈16.7 ms) at level completion, times are now exact and repeatable.
- **Details:**
  - Stopped writing a "level restarted" message to the BepInEx log on every one-key retry; successful retries are now silent in the log, and only refused (blocked) retries report their reason.
  - Stopped writing a "level loaded with N marker(s)" message to the BepInEx log on every level load; marker level-start info now appears only when markers debug logging is enabled.
  - Fixed a random one-physics-frame (±1 tick) offset at level load and level completion: the game clock is now a pure integer physics-tick clock and the start/end boundaries are recorded from the game's authoritative load and pass code paths, so the same inputs always produce the same segment and total times. Pause time, retry, reset, subsegment/marker timestamps, and PB comparisons keep their previous behavior.
  - Added the `hsr clock` console command (`status` / `history [n]` / `clear`) so the integer tick clock and the exact segment start/end ticks can be inspected in-game; `hsr clock history` is the quickest way to verify that repeated runs no longer jitter.

## 1.6.1

- **Release Date:** _23 Sep 2026_
- **Highlights:**
  - Fixed the "you are up to date" message on the About tab showing the version as `vv1.6.0` instead of `v1.6.0`.
- **Details:**
  - Fixed the "you are up to date" message on the About tab showing the version as `vv1.6.0` instead of `v1.6.0`.

## 1.6.0

- **Release Date:** _23 Sep 2026_
- **Highlights:**
  - Added an **About** page and a **Check Update** feature to the settings panel.
- **Details:**
  - Added an in-game dev console command set (`hsr ...`, opened with `~` / `F1`) so every feature — timer, reset/retry, settings, tags, HUD/layout, localization, presets, subsegments, markers, validity flags, and LevelCollections integration — can be inspected and tested from inside the game. See `TESTS.md`.
  - Fixed the manual reset and one-key retry hotkeys still firing while a text input was open (for example the in-game chat), which could silently reset or restart a run while typing.
  - Fixed the settings panel showing a horizontal scrollbar when the "Specify retry level" option is enabled — the input row was wider than the panel's scroll area.
  - Removed the Save and Close buttons and the hint line from the bottom of the settings panel. Edits still apply live and are written to disk when the panel is closed (settings key) or the game exits.
  - Added an **About** tab as the first entry in the settings panel navigation, showing the plugin name, version, the first two lines of the MIT license, and a **GitHub Repository** button that opens the project page. The `hsr about` console command prints the same information.
  - Added a **Check Update** button on the About tab that checks GitHub Releases (via the project's releases feed, so it works without GitHub API rate limits): it shows the latest release's title and a short summary (release date + Highlights), an **Open Release Page** button for the full notes, and can download and install the new plugin DLL (replacing older copies), prompting you to restart the game after a successful update. The `hsr update ...` console commands expose the same flow for testing.

## 1.5.0

- **Release Date:** _21 Sep 2026_
- **Highlights:**
  - Added **Presets** for HUD layout and marker snapshots.
  - Added the `NoEC` tag with extended climbing detection. Note that EC is `soft invalid flag`, which means that it wont mark the run as invalid since it might misjudge, final judgement should be made by human.
- **Details:**
  - Moved the shared leaderboard HUD appearance and display-mode settings from `settings.ini` into `layout.ini` under a new `[leaderboard]` section; existing settings are migrated automatically.
  - Added **Presets**: save and switch whole HUD layout + marker snapshots from the General tab. The built-in `default` preset is created automatically on first load or when upgrading from an older version; a preset can be created, selected, loaded, saved, and (except `default`) deleted. The current selection is stored in `settings.ini` under `[Presets] Current`.
  - Added **soft invalid flags**: soft flags render on their own HUD line in normal text color with a trigger count (e.g. `EC x3`), flash red on each new trigger, are cleared by one-key retry and a full timer reset, and are not cleared by pause-menu restart.
  - Added the `NoEC` tag to the Category page with extended climbing detection: when the player leaves the ground, the first grab height of that airborne period is the baseline; any new grab more than 0.2 m above it is EC (debounced to at most once per 0.2 s). The `Ec` violation is a soft flag.

## 1.4.0

- **Release Date:** _19 Sep 2026_
- **Highlights:**
  - Added the `Glitchless` category tag, including SSG, Prop Fly, and Footsie detection.
- **Details:**
  - Pressing the manual reset key while a level is already playing now clears and stops the timer instead of immediately starting a new segment; the Wake Up Time display is also cleared, forgivable invalid flags stay cleared, and leaving the level no longer re-triggers those invalid checks.
  - Added a configurable cap (`MaxSamplesPerLevel`, default 480) on the number of subsegment samples recorded in one level; once a level exceeds the cap, sampling stops for that level and its buffered samples are discarded so the level does not count toward a PB.
  - Added the `Glitchless` tag to the Category page, with SSG, Prop Fly, and Footsie detection.

## 1.3.1

- **Release Date:** _12 Sep 2026_
- **Highlights:**
  - Fixed subsegment and marker persistence.
  - Fixed the Voiceline tag.
- **Details:**
  - Subsegment and marker PBs are no longer recorded when a run has any invalid flag (e.g. cheat codes, skipped checkpoints, missed voicelines), including invalid flags that are only detected at level exit.
  - The Voiceline tag now shows a live `Voice: triggered/total` progress line in the HUD, similar to the Checkpoint tag display.
  - The Voiceline tag's old "all voicelines triggered" green hint was removed; the progress line is now the only Voiceline display.
  - Fixed hidden easter-egg voicelines being included in the Voiceline total but not incrementing the triggered count when played.

## 1.3.0

- **Release Date:** _11 Sep 2026_
- **Highlights:**
  - New **Markers** feature: create per-level trigger markers, record their trigger times, and compare them against your local PB.
  - Added a wake-up time display mode that restarts on respawns and pause-menu loads/restarts, with an optional "only record first wake-up time" setting.
  - Optimized the leaderboard HUD with a fixed top edge, a Subsegment/Markers content switch, and a one-key mode cycle.
- **Details:**
  - Wake Up Time now restarts its measurement whenever the player respawns, loads a checkpoint from the pause menu, or restarts the level from the pause menu, so it shows how long the latest respawn took to get up; a new "Only record first wake-up time" option (visible only while Wake Up Time display is on) restores the previous first-wake-up-only behavior.
  - New **Markers** feature: create per-level trigger markers (range / checkpoint / grab-object) from a new **Markers** settings tab (Main Dreams / Extra Dreams / Workshop), record each marker's first segment-time trigger, and compare it against the level's own local PB (no external data import). A marker edit mode shows a HUD hint plus in-game blue translucent cubes and grab-object highlights. The leaderboard HUD gains a content switch (Subsegment / Markers) and shows a newest-first marker feed with absolute or relative times; faster/slower colors apply in both modes.
  - The leaderboard top edge is now fixed at the screen center (plus the configured Y offset) so rows always extend downward instead of re-centering when the number of entries changes.
  - The leaderboard toggle key now cycles the shared HUD through hidden → Subsegment → Markers → hidden, so you can switch between the two content modes without opening the settings panel.
  - Settings-panel dropdown buttons now show expand/collapse arrows, making open/closed state clearer.

## 1.2.2

- **Release Date:** _10 Sep 2026_
- **Highlights:**
  - Fixed subsegment leaderboard ordering, IL comparisons, and EditorPick/Workshop PB persistence.
  - Fixed one-key retry so menu-entered EditorPick and Workshop levels retry the current level, with repeated Workshop retries working reliably.
- **Details:**
  - The subsegment leaderboard now lists settled entries from slowest to fastest (descending diff), keeping no-data entries at the bottom.
  - In IL mode the subsegment leaderboard compares against the current segment time instead of cumulative game time, so IL references stay correct even during a multi-level run.
  - Passing a level now keeps the subsegment leaderboard on screen until the next level settles its first subsegment, in both single-level (IL) and multi-run (ML) modes.
  - Fixed subsegment PB persistence for EditorPick and Workshop levels: they previously collapsed into a single `E-1` / `W-1` record that overwrote every level, and are now stored under their own per-level id.
  - Subsegment level IDs now follow the game's own identification scheme: single-level (IL) records use the English localized level name for BuiltIn and EditorPick levels and the raw numeric workshop id for Workshop levels (multi-run per-level files keep their `B{number}` timeline numbering).
  - Fixed one-key retry so EditorPick and Workshop levels entered from the menu retry the current level instead of jumping back to a previously played built-in level; Workshop retries now preserve the full Steam Workshop id and keep working on every press.

## 1.2.1

- **Release Date:** _09 Sep 2026_
- **Highlights:**
  - Improved integration for other plugins.
- **Details:**
  - Settings-panel tabs from other plugins can now follow HSRTimer's language selection, with English as the mandatory fallback language.
  - Other plugins can now subscribe to `SettingsPanelTabRegistry.SettingsSaved` to persist their own settings whenever HSRTimer saves its configuration.

## 1.2.0

- **Release Date:** _08 Sep 2026_
- **Highlights:**
  - Mouse side buttons can now be bound to hotkeys.
  - Improved the subsegment leaderboard experience.
- **Details:**
  - The settings panel can now bind mouse side buttons (Mouse3–Mouse6).
  - Other plugins can now register one IMGUI configuration tab each in the settings panel.
  - Added a Leaderboard settings tab with the subsegment HUD appearance options and three configurable entry-state colors (faster/ahead, slower/behind, tie/no-data).
  - Added per-source display toggles on the Leaderboard tab so PB and each load-directory reference can be individually hidden/shown on the subsegment leaderboard.
  - Moved the subsegment leaderboard toggle key into General → Keybinds.
  - The subsegment leaderboard now shows a title row at the top.
  - During a multi-run, the subsegment leaderboard starts from the configured category and can auto-upgrade for the current session when the run passes that category's endpoint (Aztec% → Dark% → Steam% → Any%); the switch occurs at the first settled subsegment of the new level.
  - When entering multi-run mode, if the selected category (other than Aztec%) has no data at all, the leaderboard falls back to the smallest category that has data for the current session (Aztec% → Dark% → Steam% → Any%).

## 1.1.0

- **Release Date:** _06 Sep 2026_
- **Highlights:**
  - Redesigned the settings panel with a language dropdown, left-side navigation, and clearer input fields.
  - Added a "Specify retry level" option so one-key retry can target a chosen level by English name (e.g., Mansion. Case-insensitive) or Workshop ID, and can be triggered directly from the menu.
- **Details:**
  - Settings panel input descriptions now appear next to the fields.
  - Added a language dropdown to the settings panel; the configured language name is honored.
  - Category tabs moved to the left sidebar and the settings panel was widened.
  - Updated the default HUD gradient colors.
  - Grouped subsegment detailed parameters under their own section.
  - Added an optional "Specify retry level" setting to retry (or directly enter from the menu) a chosen level by English name or Workshop ID.
  - The subsegment load directory is now created automatically when the plugin loads.
