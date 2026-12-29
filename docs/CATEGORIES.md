# Tags

> **中文版**: [zh/CATEGORIES.md](zh/CATEGORIES.md)

HSRTimer has **no category presets**. The active rule set is simply the set of
**tags** (R3) you have enabled — toggle them on the **Category** page of the
settings panel (default key `Home`). Each tag is a rule that decides which
in-game behaviors invalidate a run.

Tags **stack**: enable any combination, and all their rules apply simultaneously.

## Built-in tags

| Tag id | Intent | Mechanism |
|--------|--------|-----------|
| `Checkpoint` (R3.3) | Pass every checkpoint, in order | Skip detection (R4.1) + final-checkpoint validation (R4.2); HUD shows the current checkpoint |
| `NoCheckpoint` (R3.4) | Trigger **no** checkpoint | Invalid if `currentCheckpointNumber > 0` |
| `Jumpless` (R3.5) | Never jump | Invalid on `Human.Localplayer.jump` false→true — and enforced: while the tag is on, the jump key is physically disabled at the game's input layer (see [ARCHITECTURE.md](ARCHITECTURE.md)) |
| `Voiceline` (R3.6) | Trigger every voiceline | Invalid if any `NarrativeBlock` is missed or the Easter voiceline is skipped (see [VOICELINE.md](VOICELINE.md)) |
| `Glitchless` | Perform no glitches | SSG (half-body): invalid when a hand keeps a phantom grab (`grabObject != null` with no `grabJoint`) after the game's reverse-wall-climb branch returns early. Prop Fly: invalid when jumping while standing on a movable object the player is also holding. Footsie: invalid when touching the Water (River) pass point inside the Footsie Spot range. All three are **soft flags** like the NoEC `Ec` violation: **every** occurrence in a level is counted (e.g. `SSG x2`) in normal text color on the HUD's shared soft-flag line — not just the first per level — only that flag's own segment flashes red on each new trigger, and it is cleared by one-key retry and a full timer reset, but not by pause-menu restart |
| `NoEC` | Perform no extended climbing  | When the player leaves the ground (`onGround` becomes false), the first grab height of that airborne period is the baseline; if already holding something at takeoff, the higher of the two hands is used. Any new grab more than 0.2 m above that baseline while airborne is EC, debounced to at most one trigger per 0.2 s. The `Ec` violation is a **soft flag**: it is shown with a trigger count (e.g. `EC x3`) in normal text color on the HUD's shared soft-flag line, only its own segment flashes red on each new trigger, and it is cleared by one-key retry and a full timer reset, but not by pause-menu restart |

With no rule tags enabled (plain Any%), the run is constrained only by the
generic validity checks (R5.1: cheats, speed change, drift) — the HUD shows a
red banner when a run is flagged. During a multiplayer session the auto
`Co-op` label (below) is additionally active even when no rule tags are on.

## Display & abbreviations

Every built-in tag has a canonical full ID and a 2-letter display short name
(`TagShortNames`):

- `Checkpoint` → `CP`
- `NoCheckpoint` → `NC`
- `Jumpless` → `JL`
- `Voiceline` → `VO`
- `Glitchless` → `GL`
- `NoEC` → `NE`
- `Co-op` → `CO`
- Untagged fallback → `Any`

Display mode is controlled by `use_short_tag_names` in `settings.ini` (default
`false`), toggled under **Category → Tag display** (**Use short tag names
(e.g. CP, VO)**):

- **HUD tags line, `{category}` template variable, and Markers level page
  `[category]` header** no longer display localized tag names. They always
  render canonical full tag IDs (default, e.g. `Checkpoint, Voiceline`) or
  2-letter short names (when `use_short_tag_names = true`, e.g. `CP, VO`).
- **Category tab checkboxes** still display the localized tag name alongside
  `[ID / Short]` (for example, `检查点  [Checkpoint / CP]` in Chinese) so both
  forms are easy to recognize.
- **Storage keys are unchanged**: `tags.ini`, `pb/records.json`,
  `subsegment/pb/`, `markers/`, `PbStore.ComputeCategoryKey`, and
  `category_key` always use full canonical tag IDs. Abbreviations are
  display-only.
- **Dev console**: `hsr get/set use_short_tag_names` reads/writes the toggle;
  `hsr tag list` prints short names and the current display mode; `hsr tag
  enable|disable|set` accepts either full IDs or short abbreviations
  case-insensitively; `hsr status` shows the active tag mode and formatted
  display.

## Enabling tags

In the settings panel's **Category** page, check the tags you want. Each
checkbox shows the localized tag name together with `[ID / Short]`. Changes
take effect immediately and are persisted to `tags.ini` (see [CONFIG.md](CONFIG.md))
on panel close / game exit. You can also edit `tags.ini` directly:

```ini
[tags]
enabled = Checkpoint, Jumpless
```

## Auto label: Co-op (multiplayer)

`Co-op` (R3.10) is a **label tag**, not a rule. Unlike the rule tags above it:

- has **no judgment logic** — it is never registered as an `ITagRule`, so the
  engine's rule loop ignores it and it can **never raise a validity flag**;
- is **not shown on the Category page** (that page only lists registered
  rules), so it cannot be toggled by hand;
- is **enabled automatically** while a multiplayer session is active
  (`NetGame.isServer` / `NetGame.isClient`, i.e. hosting or joining a co-op
  game) and removed again as soon as you are back in single-player.

While it is on, the label appears wherever the enabled tag set is shown — the
HUD "Tags" line, the `{category}` template variable, and the Markers level page
`[category]` header — rendered as `Co-op` (default) or `CO` (when
`use_short_tag_names = true`). It is part of the category key used for
subsegment/marker PB storage (always as the canonical `Co-op`), so co-op runs
are kept separate from single-player ones. It is never persisted to `tags.ini`.

## Adding custom tags

Third-party plugins can register their own tag rules via the `ITagRule` API;
they appear in the same Category page alongside the built-ins. Custom rules can
optionally implement `IShortNamedTagRule` (`ShortName`) to supply a short
display name; otherwise they fall back to their raw `Id`. See
[EXTENDING.md](EXTENDING.md).
