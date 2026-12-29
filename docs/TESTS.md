# TESTS

This document explains how to test every HSRTimer feature from inside the game
using the built-in dev console (default keys **`~`** or **F1**).

## What this gives you

HSRTimer registers an `hsr ...` command family with the game's `Shell` console
at plugin load. You can inspect live state, toggle settings, mutate config,
switch tags, edit the HUD layout, manage presets, exercise subsegments and
markers, and simulate validity flags — all without restarting the game or
editing files by hand.

All `hsr` commands are safe to run from the console. Most mutations call the
same `ConfigService.SaveSettings()` path used by the settings panel, so they
persist to the normal `settings.ini` / `tags.ini` / `layout.ini` files.

## Opening the console

1. Launch Human: Fall Flat with HSRTimer installed.
2. Press **`~`** (backquote) or **F1** to open the game's dev console.
3. Type `hsr` and press Enter to see the command list.
4. Type `hsr help <topic>` for detailed help on one command.

> If the console does not appear, the game version may have moved the key
> binding. The plugin still logs "HSRTimer: dev-console commands registered" to
> the BepInEx log at startup.

> **Note on case:** the game's console lowercases the whole line before a
> command runs. HSRTimer therefore treats identifiers (tag ids, language codes,
> preset names, leaderboard modes) case-insensitively and canonicalizes them.
> Free-text values (e.g. a custom text or a marker name) are stored as typed by
> the console, i.e. lowercased.

## Command reference

| Command | Description |
|---|---|
| `hsr` | Print the full command summary |
| `hsr help [topic]` | Print help for one topic |
| `hsr status` | Dump live timer/config/HUD/subsegment/marker/LC state |
| `hsr clock [status\|history [n]\|clear\|format <seconds>]` | Inspect the pure-tick game clock, segment boundaries, and the classic/frame format of one duration (R1.11, R2.6) |
| `hsr keys` | List every settable settings/layout key |
| `hsr locks` | List the registered setting locks with their live state (R1.12.3) |
| `hsr get <key>` / `hsr get all` | Read one config value, or all values |
| `hsr set <key> <value>` | Set and save a config value (a locked setting is refused) |
| `hsr reload` | Re-read all config + language files from disk |
| `hsr save` | Save current in-memory config |
| `hsr reset` | Full-run reset (same as the reset key) |
| `hsr retry` | One-key retry (same as the retry key, R6) |
| `hsr pass [real]` | Simulate a level-completion flow: default sets `Game.passedLevel` then dispatches `Game.Fall`; `real` clears momentum, releases grabs and teleports the player into the pass zone so the game's own triggers complete the level. No subsegment/marker PB is written |
| `hsr hud [on\|off\|toggle\|status]` | Control timer HUD visibility |
| `hsr panel [open\|close\|toggle\|status]` | Control the settings panel |
| `hsr leaderboard [cycle\|show\|hide\|mode <Subsegment\|Markers>\|status]` | Control the leaderboard HUD |
| `hsr layout [status\|row ...\|column ...\|text ...\|get <key>\|set <key> <value>]` | Inspect/edit the HUD layout (columns use 1-based row positions) |
| `hsr tag [list\|label <status\|on\|off\|auto>\|enable <id\|short>\|disable <id\|short>\|set <id\|short> <on\|off>]` | Toggle enabled tag rules (by full ID or short abbreviation); inspect/force the auto Co-op label |
| `hsr lang [list\|set <code>\|reload\|current]` | Manage localization |
| `hsr preset [list\|current\|create <name>\|apply [name]\|save\|delete <name>]` | Manage presets (R11) |
| `hsr sub [status\|entries\|clear\|clientmode <status\|on\|off\|auto>]` | Inspect/clear the subsegment module; inspect/force the co-op client gate |
| `hsr marker [list\|feed\|add ...\|remove <id>\|toggle <id>\|clientmode <status\|on\|off\|auto>\|pb <ms>\|pbclear\|clear\|save\|reload]` | Inspect/edit markers (R10); inspect/force the co-op PB role |
| `hsr flags [list\|raise <Reason>\|clear [forgivable\|soft\|all]]` | Inspect/mutate validity flags (R5) |
| `hsr lc [status\|restart]` | Inspect LevelCollections integration or dispatch `lc restart` |
| `hsr config [path\|files]` | Print HSRTimer config paths |
| `hsr about` | Print plugin name, version, license notice, and repository URL (R12) |
| `hsr update [status\|check\|apply\|cancel\|base [url]]` | Check for / install plugin updates from GitHub releases (R13) |

## Keys accepted by `hsr get` / `hsr set`

The command uses snake_case versions of the public fields in `SettingsModel`
and `LayoutModel`. Common examples:

- `auto_reset`, `force_frame_timing`, `restart_clears_forgivable`, `retry_min_dwell`
- `retry_level_override_enabled`, `retry_level_override`
- `show_hud`, `use_short_tag_names`
- `only_record_first_wake_up_time`, `center_loading_saving`, `language`
- `reset_key`, `retry_key`, `menu_key`, `hud_toggle_key`
- `subsegment_enable`, `subsegment_pb_path`, `subsegment_load_path`,
  `subsegment_toggle_key`, `subsegment_multi_project`,
  `subsegment_debug_logging`
- `markers_enable`, `markers_edit_mode`, `markers_path`,
  `markers_debug_logging`, `markers_overlay_fill_color`,
  `markers_overlay_label_color`
- Layout: `offset_x`, `offset_y`, `font_size`, `color_a`, `color_b`,
  `leaderboard_font_size`, `leaderboard_offset_x`, `leaderboard_offset_y`,
  `leaderboard_mode`, `leaderboard_markers_time_mode`

Boolean values accept `true/false`, `1/0`, `on/off`, `yes/no`. KeyCodes accept
Unity `KeyCode` names (e.g. `Backspace`, `R`, `Home`, `Tab`). Colors accept
`RRGGBB` or `RRGGBBAA` hex.

## Feature-by-feature test guide

### 1. Timer core / run controls

```text
hsr status                 # see game/app state, game time, segment, real time
hsr clock                  # pure-tick clock: PlayableTicks, segment start/end ticks
hsr clock history          # last segment start/end ticks (jitter check, R1.11)
hsr clock clear            # clear the boundary history
hsr reset                  # verify timers zero and flags clear
hsr retry                  # verify one-key retry reloads the level
hsr pass                   # simulate passing the current level (过关)
hsr pass real              # teleport into the pass zone and let the game complete it
```

While playing a level, `hsr status` should show `segment=True`, `timing=True`
and an increasing `gameTime`. After `hsr reset`, `gameTime` should be `0` and
`inSegment` should be `False` (or the transition cache is preserved so the
level does not restart).

`hsr pass` drives the real completion flow without touching the exit zone: it
sets `Game.passedLevel` (like `Game.EnterPassZone`), waits one frame for the
engine to latch `LevelPassed`, then calls `Game.Fall` — so a BuiltIn campaign
level advances via `PassLevel` → `StartNextLevel`, and a Workshop/EditorPick
level leaves via `PauseLeave`. Afterwards `hsr status` should show the final
segment time and (for the last level of a run) a `lastRun` value. It requires
an active segment with a local player and is a no-op for clients / during
replays. **Subsegment and marker PBs are deliberately not written** (it is a
test pass), so real PB files stay untouched.

**Prev RT (R1.10.7).** After a level completes, `hsr status` shows a frozen
`prevRt=` (the Real Time value at that level's end) and the HUD's `Prev Rt`
row (Chinese `上关RT`) updates to the same value — the run's cumulative Real
Time, not the level's own duration. Before the first completed level it reads
`--` (unset). It is cleared by `hsr reset` and by leaving to the menu, but
kept across `hsr retry`.

`hsr pass real` exercises the actual trigger chain instead of forcing the
flag: it zeroes the player's momentum (linear + angular on every body part),
releases both hand grabs, and teleports the local player to the center of the
current level's `LevelPassTrigger` (the 通关判定箱). The game's own flow then
takes over — the pass zone latches `passedLevel`, the player drops into the
`FallTrigger` below and `Game.Fall` completes the level. PBs are suppressed
exactly as in default mode. If the command reports that `LevelPassed` was not
latched, the level's pass trigger could not be entered (collider/tag/layout).

**Boundary determinism (R1.11).** `hsr clock` prints the raw integer tick clock
(`playableTicks`, `segmentStartTicks`, `pendingEndTicks`, …). `hsr clock
history` lists each segment start/end tick. Both boundaries are latched by
authoritative hooks, so they do not depend on the polling loop's cadence or on
Unity script execution order: `load` is the `Game.AfterLoad` start tick and
`pass` (the `Game.Fall` pass detection) carries the latched end tick, including
the pass frame itself — the sole authoritative segment end (R1.4.2).

`hsr clock clear` resets the history before a measurement run. Each history
`end` line carries `src=hook` when a latched end tick was used and `step=`, the
global physics step on which the poll consumed it; the segment value therefore
stays independent of poll timing.

The `pass` line is the `Game.Fall` pass detection tick carrying the latched end
tick; it *is* the end tick. A `zone` line marks `Game.EnterPassZone`, which
normally latches `LevelPassed` *before* `Game.Fall` runs.

The start side works the same way: `load` is the `Game.AfterLoad` hook frame
(the authoritative segment start) and the following `start` line is the polling
loop consuming that latch. A `start tick` equal to `load tick` with a larger
`step=` proves the start boundary no longer depends on when the poll noticed it.

**Frame timing (R1.12/R2.6).** `force_frame_timing` switches the displayed
**game-time** rows to a 60-frames-per-second frame count and disables the pause
wall-clock supplement. Real Time / Prev RT are deliberately excluded.

```text
hsr set force_frame_timing true     # allowed at the menu / after a run ends
hsr get force_frame_timing          # true
hsr status                          # frameTiming=on frameTimingLocked=off
hsr locks                           # ForceFrameTiming locked=on/off + reason
hsr clock                           # frameTiming=on framesPerSecond=60; playableTicks
hsr clock format 59.999             # carry:  normal=00:59.999   frames=01:00f00
hsr clock format 3661.5             # hour:   normal=1:01:01.500 frames=1:01:01f30
hsr clock format 75.5               # wake-up frames=75f30 (no minutes/hours)
hsr set force_frame_timing false    # refused while a run is in progress
```

- The game-time HUD rows show `MM:SSfFF` (`H:MM:SSfFF` at/over one hour); the
  frame count equals the run's `playableTicks` for a frame-timed run.
- `RealTime`, `PrevRt` and `{realtime}` keep their wall-clock value and their
  `MM:SS.mmm` display (R2.6.4).
- Wake Up Time shows `SSfFF` with no minute/hour breakdown.
- Pausing freezes the game-time rows (no tick advances) while Real Time keeps
  advancing; resuming continues from the frozen tick.
- Mid-run, both `hsr set force_frame_timing` and the panel toggle are locked with
  the same hint until the run completes, returns to the menu/lobby, or is reset.
- Subsegment/marker PB files keep millisecond values (`t_ms` / `total_ms`
  unchanged); the recorded ms matches the frame count at 60 Hz
  (`round(frames × 1000 / 60)`), and the leaderboard renders those values as
  `±MM:SSfFF`.

### 2. Validity flags (R5)

```text
hsr flags list
hsr flags raise CheatCode            # unforgivable
hsr flags raise CheckpointSkip       # forgivable
hsr flags raise Ec                   # soft, increments count
hsr flags raise Ssg                  # soft (Glitchless), increments count
hsr flags raise PropFly              # soft (Glitchless), increments count
hsr flags raise Footsie              # soft (Glitchless), increments count
hsr flags clear forgivable
hsr flags clear soft
hsr flags clear all
```

`hsr status` should show the hard reasons in the `flags:` line and soft flags
as `Ec xN` / `Ssg xN` etc.

### 3. Tags / category (R3)

```text
hsr tag list
hsr tag enable Checkpoint
hsr tag enable vo                  # accepts short abbreviation (case-insensitive)
hsr tag set cp on
hsr tag set NoEC on
hsr tag disable Jumpless
hsr tag set NoCheckpoint off
hsr get use_short_tag_names
hsr set use_short_tag_names true   # HUD tags line + {category} show e.g. CP, VO
hsr set use_short_tag_names false  # back to full IDs e.g. Checkpoint, Voiceline
hsr status                         # tags: ... | mode=<short|full> display=<formatted>
```

Tag changes persist to `tags.ini` immediately (always as full canonical tag
IDs). `hsr tag list` prints `mode: <short|full> | display: <formatted>` and
shows each tag's short abbreviation alongside its ID (e.g.
`Checkpoint(CP) [on]`, `Co-op(CO) [off]`). `hsr tag enable`, `disable`, and
`set` accept either the full tag ID or its short abbreviation case-insensitively
(exact/case-insensitive ID matches take priority over short-name matches).
`hsr status` appends `| mode=<short|full> display=<formatted>` on the `tags:`
line.

**Auto label `Co-op` (R3.10).** `hsr tag list` shows label tags on their own
`labels (auto):` line with their live state — `Co-op(CO) [on]` only while a
multiplayer session is active (`server=` / `client=` in `hsr status`), `[off]`
in single-player. The label cannot be toggled like a rule tag:

```text
hsr tag set Co-op on      # rejected: "is an auto label ... cannot be toggled manually"
```

To test the label's display without an actual multiplayer session, force it
with `hsr tag label` (session-only; `auto` restores the multiplayer-driven
state):

```text
hsr tag label status      # effective / net / override
hsr tag label on          # force the label on (HUD tags line + {category} show "Co-op" or "CO")
hsr tag label off
hsr tag label auto        # back to auto (on only while in multiplayer)
```

Verify the real cycle: host or join a co-op game → `hsr tag list` shows
`Co-op(CO) [on]` and the HUD "Tags" line / `{category}` template include
"Co-op" (`use_short_tag_names = false`) or "CO" (`use_short_tag_names = true`);
leave the session → it turns `[off]` again. The label is never persisted:
`hsr get all` (tags section) and `tags.ini` never contain `Co-op`.

### 4. HUD / layout (R2)

```text
hsr hud off
hsr hud on
hsr layout status
hsr layout row list
hsr layout row add 1 CurrentState
hsr layout row add 1 CurrentState 2
hsr layout row remove 1 2
hsr layout row add 2 RealTime
hsr layout row add 2 PrevRt
hsr layout row clear 2
hsr layout column list
hsr layout column new
hsr layout row add 4 WakeUpTime
hsr layout column remove 4
hsr layout text add 20 400 "Hello {gametime}"
hsr layout text list
hsr layout text set 0 x 320
hsr layout text set 0 y 240
hsr layout text set 0 font_size 24
hsr layout text set 0 text "Level: {category}"
hsr layout text set 0 color_a 00FF00FF
hsr layout text set 0 color_b 0000FFFF
hsr layout text remove 0
hsr layout set font_size 24
hsr layout set offset_x 30
hsr layout set color_a FF0000FF
```

The HUD should update on the next frame and the changes should persist to
`layout.ini`. `layout.ini` `[column.N]` keys are 1-based row positions.
`PrevRt` is a valid row type for `hsr layout row add` (the previous level's
Real Time snapshot; it shows `--:--` until the first level is completed), as
are `LastRun` and `WakeUpTime` — every row type is a regular column row now, and
`show_real_time` / `show_wake_up_time` are no longer settings (`hsr set` no
longer lists them). `hsr layout row add <column> <type> [position]` appends at
the end when the position is omitted; `hsr layout column new` appends an empty
column and `hsr layout column remove <n>` deletes one. `hsr layout text set
<index> <x|y|text|font_size|color_a|color_b> <value>` edits one field of an
existing custom text (the text value may contain spaces).

The settings panel's **Interface** page mirrors this editor: **Center
Loading/Saving** at the top, then the **Timer HUD** button (Chinese:
`计时器HUD`) opens the sub-page with **HUD general settings** (Show timer HUD,
Offset, Font size, Color, and Only-record-first-wake-up) and one collapsible
**Column N** dropdown per column listing every row type with an integer
**position** field (`0` = hidden, `N > 0` = the N-th line), a per-column
**Delete** button (with confirmation), and a **New column** button at the
bottom. The same page also has a **Leaderboard** button that opens the shared
leaderboard HUD sub-page (content mode, HUD size/offset, entry colors, marker
time display, and the subsegment source toggles) and a **Custom Text** button
(Chinese: `自定义文本`) that opens a sub-page listing every custom text as a
collapsible dropdown (Content box, Font size, Offset X/Y, Color A/B, **Delete**
with confirmation) plus a **New text** button at the bottom, each with a **Back**
button at the top.

### 5. Settings panel / general settings

```text
hsr panel open
hsr panel close
hsr set auto_reset false
hsr set auto_reset true
hsr set language zh-Hans
hsr lang list
hsr lang set en
hsr reload
```

`hsr panel open` should show the same IMGUI settings panel as the Home key.
The **About** tab is the first entry in the panel navigation; it shows the
plugin name, version, the first two lines of the MIT license, a **GitHub
Repository** button, and a **Check Update** button (R13); when a newer release
is found it shows the release title, its date + Highlights summary, and
**Open Release Page** / **Update** buttons. `hsr about` prints
the same identity/license/repository text so it can be checked without a
screenshot:

```text
hsr panel open
hsr about
```

### 6. Presets (R11)

```text
hsr preset list
hsr preset create test-preset
hsr layout set font_size 30
hsr preset save
hsr preset apply default
hsr preset apply test-preset
hsr preset delete test-preset
```

After `apply`, the HUD should reflect the preset's saved layout/markers.

### 7. Subsegment module (R8)

```text
hsr sub status
hsr sub entries
hsr sub clear
```

`hsr sub status` prints the enabled flag, co-op gate state, paths, multi-run
state and current leaderboard entry count. `hsr sub entries` lists each loaded
reference and its latest settled diff.

**Co-op gate (R8.9).** As a multiplayer client the module is disabled entirely
(`active=off`, `coopClientGate=on` in `hsr sub status`); as the host it runs
normally using only your own (host) character. Without a real client session,
force the gate with `hsr sub clientmode` (session-only; `auto` restores):

```text
hsr sub clientmode status    # effective / net / override
hsr sub clientmode on        # treat as co-op client -> subsegment disabled
hsr sub clientmode off       # treat as host/single-player -> normal
hsr sub clientmode auto      # back to auto (disabled only when NetGame.isClient)
```

Verify: `hsr sub clientmode on` then `hsr sub status` shows `active=off,
coopClientGate=on` (and the new auto-disable fields `userEnabled=on
autoDisabled=on autoReasons=coop-client`) and the leaderboard shows no
subsegment content even while in a level; `hsr sub clientmode off` restores
sampling/detection. A real co-op session behaves the same on the client's
machine automatically.

**User vs auto disable (R8.5.1.5).** `hsr sub status` reports the user's
`Subsegment.Enable` setting (`enable` / `userEnabled`) separately from any
auto-disable source (`autoDisabled` / `autoReasons`). For example
`hsr set subsegment_enable false` gives `userEnabled=off autoDisabled=off`,
while `hsr sub clientmode on` gives `userEnabled=on autoDisabled=on
autoReasons=coop-client` — the two axes are independent, and either one makes
the module inactive (`active=off`).

### 8. Markers (R10)

Enter a level, then:

```text
hsr marker status
hsr marker list
hsr marker add range "Test Box"          # uses player position, 2m box
hsr marker add checkpoint "CP1" 1
hsr marker add grab "My Box"             # requires currently grabbing exactly one object
hsr marker toggle m1
hsr marker pb 12345
hsr marker list
hsr marker save
hsr marker reload
hsr marker clear
```

`hsr marker status` reports the module's enable/availability state: the
user's `Markers.Enable` setting (`enable` / `userEnabled`), any active
auto-disable sources (`autoDisabled` / `autoReasons`, none today), the
combined `active` flag, the co-op PB role (`pbWrite`), and the current feed
size. `hsr set markers_enable false` turns `userEnabled=off` while
`autoDisabled` stays off — the two axes are independent (R8.5.1.5).

The marker overlay/feed should react to these changes when edit mode is enabled
(`hsr set markers_edit_mode true`).

The leaderboard feed must reset **per attempt**: after `hsr pass` completes the
level and the next attempt starts — including when the next level is the same
level again (a repeated campaign level) — `hsr marker feed` should list only the
new attempt's rows. The new attempt's first trigger replaces the previous
attempt's stale rows instead of appending to them.

**Co-op behavior (R10.10).** In a multiplayer session any player can trigger a
marker (both host and client evaluate all players), and marker PB writes are
host-only: a co-op client never persists a PB (`hsr marker list` shows
`pbWrite=disabled (co-op client, host-only)`, and `hsr marker pb` is
rejected). Force the role without a real client session with `hsr marker
clientmode` (session-only; `auto` restores):

```text
hsr marker clientmode status   # role / pbWrite / net / override
hsr marker clientmode on       # treat as co-op client -> PB writes blocked
hsr marker clientmode off      # treat as host/single-player -> PB writes allowed
hsr marker clientmode auto     # back to auto (blocked only when NetGame.isClient)
```

Verify: `hsr marker clientmode on` then `hsr marker list` shows
`pbWrite=disabled...` and `hsr marker pb 12345` is rejected; `hsr marker
clientmode off` restores them. The "any player can trigger" part needs a real
co-op session: with two players in the level, a marker triggers when either
player enters its box / grabs its object, and `hsr marker feed` lists it on
both machines.

### 9. Localization (R7)

```text
hsr lang list
hsr lang set zh-Hans
hsr lang set en
hsr lang reload
```

The settings panel and HUD labels should switch language immediately.

### 10. Leaderboard HUD

```text
hsr leaderboard status
hsr leaderboard show
hsr leaderboard mode Markers
hsr leaderboard mode Subsegment
hsr leaderboard hide
hsr leaderboard cycle
```

**Mode-cycle skips disabled modes (R8.5.1.2).** `hsr leaderboard status` shows
the current `mode` and the `available` modes (user-enabled and not
auto-disabled). With both modules on, `cycle` walks hidden → Subsegment →
Markers → hidden. Disable subsegment (`hsr sub clientmode on`, or
`hsr set subsegment_enable false`) and `cycle` now walks hidden → Markers →
hidden only: from hidden it goes straight to Markers (never Subsegment), and
from Markers it hides. Disable both and `cycle` stays hidden. The same applies
when markers is the disabled side (`hsr set markers_enable false`): the cycle
becomes hidden ↔ Subsegment. A mode that is currently shown but became
unavailable (e.g. the leaderboard is in Subsegment mode when the co-op client
gate turns on) draws nothing, and the next `cycle` press hides it.

### 11. LevelCollections integration (optional)

```text
hsr lc status
hsr lc restart
```

`hsr lc status` reports whether the LC integration is enabled, whether a
collection run is active, and the current collection name. `hsr lc restart`
dispatches the same `lc restart` command used by the retry delegation.

### 12. Config file locations

```text
hsr config path
hsr config files
```

These print the exact paths used by the plugin so you can verify or edit files
on disk.

### 13. Update checker (R13)

The About tab's **Check Update** flow can be exercised end to end from the
console (results are logged to the BepInEx log, which `hsr-cmd.sh` reads):

```text
hsr update status                        # phase / repo base / feed / last checked tag
hsr update check                         # reads github.com/{owner}/{repo}/releases.atom
hsr update status                        # phase should become HasUpdate (or up to date / error)
hsr update apply                         # download + install the release DLL
hsr update status                        # phase should become RestartRequired
```

Without network access you can still exercise both the success and the failure
paths by pointing the checker at a local HTTP server:

```text
hsr update base http://127.0.0.1:PORT/repo   # session-only repo-base override
hsr update check                              # feed URL = <base>/releases.atom
hsr update apply                              # download URL = <base>/releases/download/<tag>/HSRTimer-v<ver>.dll
hsr update base clear                         # restore the real repo base
```

Notes:

- The feed must be GitHub Atom XML (`<feed>` with `<entry>` items; each entry's
  alternate link ends in `/releases/tag/{tag}`, with `<title>` and optional
  `<content type="html">`). The newest **non-prerelease** entry is used.
- For a real apply test, serve a valid `.NET` assembly (e.g. a copy of
  `HSRTimer-v0.0.0.dll`) at the derived download path — the installer rejects
  zero-byte / invalid downloads, so a non-assembly file exercises the
  "invalid plugin DLL" error path; serving no file at all exercises the
  "release asset not found" (404) path.
- After a successful `apply`, verify on disk that `BepInEx/plugins/` contains
  `HSRTimer-v{newVersion}.dll` and no older `HSRTimer-v*.dll` (an undeletable
  one becomes `HSRTimer-v*.dll.dis`, cleaned up at the next launch).
- `hsr update cancel` aborts an in-flight check/download.

## Test checklist

- [ ] `hsr` prints the command summary.
- [ ] `hsr status` shows plausible live values while in a level.
- [ ] `hsr reset` zeroes timers and clears flags.
- [ ] `hsr clock` shows integer ticks and `hsr clock history` records identical `dur=` for repeated identical runs (R1.11).
- [ ] `hsr clock history` shows the `pass` line (the `Game.Fall` pass detection) carrying the end tick, with `zone` marking `Game.EnterPassZone` and `end` closing the segment; repeated identical runs record identical `dur=` (R1.11.8).
- [ ] `hsr retry` reloads the current level (or the configured override).
- [ ] `hsr clock format 59.999` prints `frames=01:00f00` (rounding carry) and `hsr clock format 3661.5` prints `frames=1:01:01f30` plus `normal=1:01:01.500` (hour branch keeps the millisecond field in the classic layout) (R2.6/R2.6.5).
- [ ] `hsr set force_frame_timing true` at the menu flips the game-time HUD rows to `MM:SSfFF` / wake-up `SSfFF` while Real Time rows keep `MM:SS.mmm`, `hsr status` reports `frameTiming=on`, and `hsr locks` reports the lock state (R1.12).
- [ ] While a run is in progress, `hsr set force_frame_timing` is refused and the panel toggle is disabled with the hint; after the run ends (or a reset) it succeeds (R1.12.3).
- [ ] With frame timing on, pausing freezes the game-time rows while Real Time keeps advancing (R1.12.2).
- [ ] A frame-timed `hsr pass` records millisecond subsegment/marker values equal to the frame count at 60 Hz, and the leaderboard shows frame-format diffs (R1.12.4/R2.6.3).
- [ ] `hsr pass` completes the current level; `hsr status` shows the recorded segment, a frozen `prevRt` (the Real Time at that level's end) and (on the final level) `lastRun`, and no subsegment/marker PB file changed.
- [ ] `hsr pass real` teleports the player into the pass zone and the game's own trigger flow completes the level (with `LevelPassed` latched); PBs still not written.
- [ ] `hsr hud off/on` hides/shows the timer HUD.
- [ ] `hsr panel open/close` opens/closes the settings panel.
- [ ] The About tab (first in the navigation) shows name/version/license and the repository button; `hsr about` matches it.
- [ ] `hsr update check` reports up to date / shows a newer release / shows a one-line error (offline), and `hsr update apply` installs the DLL (R13).
- [ ] `hsr tag enable/disable/set` accepts full IDs and short abbreviations (e.g. `vo`, `cp`) and persists canonical IDs.
- [ ] `hsr set use_short_tag_names true|false` switches `hsr tag list` / `hsr status` (`mode=` / `display=`) and HUD tags line / `{category}` between short abbreviations and full canonical IDs.
- [ ] `hsr set language zh-Hans` switches UI language.
- [ ] `hsr layout row list/add/remove/clear` changes the HUD rows (per 1-based position), including adding `PrevRt`, `LastRun` and `WakeUpTime`.
- [ ] `hsr layout column new/remove` appends/deletes columns, and `hsr set show_real_time` / `show_wake_up_time` are no longer accepted (the rows are column positions now).
- [ ] `hsr layout text add/list/set/remove/clear` manages custom texts; the panel's **Interface → Custom Text** sub-page lists each text as a dropdown (content, font size, offsets, colors) with a **Delete** (confirm) and a **New text** button.
- [ ] `hsr preset create/save/apply` round-trips layout + markers.
- [ ] `hsr sub status/entries` works with subsegment data present.
- [ ] `hsr marker add/list/toggle/pb` works while in a level.
- [ ] `hsr flags raise/clear` shows the expected HUD banner / soft-flag line.
- [ ] `hsr lc status` reports correctly with LevelCollections installed or absent.
