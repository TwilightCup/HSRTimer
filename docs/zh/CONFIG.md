# 配置

> **English (source of truth)**: [../CONFIG.md](../CONFIG.md)

所有配置位于 `<BepInEx 配置目录>/HSRTimer/`(典型 Linux Steam 安装下为
`~/.local/share/Steam/steamapps/common/Human Fall Flat/BepInEx/config/HSRTimer/`)。
文件为人类可读的分节 `key = value` 文本,`#` 行为注释。

每个文件都**逐行容错解析**:格式错误的行会被跳过,并在日志中给出文件名与行号的警告。插件绝不会因一行错误而无法启动(规格 N6)。缺失的键回退到默认值。

## settings.ini

```ini
[settings]
auto_reset = true
force_frame_timing = false
restart_clears_forgivable = false
retry_min_dwell = 0.5
retry_level_override_enabled = false
retry_level_override =
show_hud = true
only_record_first_wake_up_time = false
center_loading_saving = false
use_short_tag_names = false
language = en
reset_key = Backspace
retry_key = R
menu_key = Home
hud_toggle_key = PageUp
```

| 键 | 取值 | 默认 | 说明 |
|----|------|------|------|
| `auto_reset` | true/false | true | R1.7.2 —— 退出到菜单 / 大厅时清零实时计时器与上一段快照,并保留上一局总时间 |
| `force_frame_timing` | true/false | false | R1.12 —— 把所有**游戏时间**值显示为整数物理帧计数(`MM:SSfFF`、`H:MM:SSfFF`、起身时间 `SSfFF`、差值 `±MM:SSfFF`,见 [HUD.md](HUD.md)),并禁用暂停墙钟补时,使游戏时间仅随物理帧前进、暂停期间冻结。**现实时间与上关RT不受影响**:它们继续按墙钟累计并保持毫秒格式 `MM:SS.mmm`。subsegment / marker 的持久化时间仍为毫秒(R1.12.4)。整局运行中锁定:面板开关禁用并显示提示,`hsr set force_frame_timing` 被拒绝,直到本局结束(通关、返回菜单 / 大厅或重置)。开关位于 **常规 → 计时** 顶部。 |
| `restart_clears_forgivable` | true/false | false | R5.4.3 —— 在关卡内**暂停菜单**点击"重新开始"时清除可原谅的有效性标记(计时器继续计时,不重置)。一键重试则无条件清除(固定行为);整局重置会清除全部标记。 |
| `retry_min_dwell` | 秒(≥0) | 0.5 | R6 重试时在空场景强制停留的最短时间,从按下重试键开始计。若关卡重载快于该值,则在空场景内等待到该时间后再重载;`0` 表示不强制停留。 |
| `retry_level_override_enabled` | true/false | false | R6.5 —— 使用固定的重试关卡,而不是当前关卡 / 从菜单进入的战役起点关。关闭时保持现有的一键重试行为。 |
| `retry_level_override` | 字符串(关卡英文名或创意工坊数字 id) | (空) | R6.5 —— 一键重试目标。官方关卡按英文名不区分大小写匹配;创意工坊关卡填已加载的 Steam Workshop 数字 id。无效值会在按下重试键时用计时器面板的红色无效样式提示,且不执行重试。开启且当前没有活动关卡时(例如主菜单),按重试键会**直接进入**该指定关卡。 |
| `show_hud` | true/false | true | R2.5.1 |
| `only_record_first_wake_up_time` | true/false | false | R2.5.5 —— 恢复原来的起身时间机制:只记录本关开始后的第一次起身,后续重生、加载存档点或重新开始关卡不重置。设置面板(**界面 → 计时器HUD**)中始终显示 |
| `center_loading_saving` | true/false | false | 将游戏自带的右上角"加载/保存"进度提示移动到画面顶部居中(位于界面页顶部) |
| `use_short_tag_names` | true/false | false | 控制 HSRTimer 的 HUD 标签行、`{category}` 模板变量与 `MarkersPanel` 类别标题显示完整规范标签 ID(`false`,如 `Checkpoint, Voiceline`)还是 2 字母缩写(`true`,如 `CP, VO`)。HUD 标签行 / `{category}` 不再显示本地化标签名。存储键(`tags.ini`、`pb/records.json`、`subsegment/pb/`、`markers/`)始终保留完整规范标签 ID。 |
| `language` | BCP-47 代码 | en | 对应一个 `lang/<code>.txt` |
| `reset_key` | KeyCode | Backspace | 重置成绩键 |
| `retry_key` | KeyCode | R | 重试关卡键 |
| `menu_key` | KeyCode | Home | 打开/关闭设置面板键 |
| `hud_toggle_key` | KeyCode | PageUp | R2.5.1 —— 切换计时器 HUD 显示(`show_hud`) |

> **暂停 / 菜单行为为固定行为**:暂停期间始终计时,菜单 / 大厅期间始终不计时。不存在 `count_in_pause` 或 `count_in_menu` 设置。唯一例外是 `force_frame_timing`(R1.12):开启后暂停时间完全不计入(游戏时间只随物理帧前进,暂停期间冻结)。

> **作弊 / 变速 / 漂移检测(R5.1)始终开启,阈值为硬编码,刻意不可配置** —— `settings.ini` 中没有 `drift_tolerance` 或任何其他反作弊选项。

> **提示:** 与其手改 `settings.ini`,不如在游戏内按 **设置面板键**(默认 `Home`)。所有选项都可在面板内编辑,改动实时生效,并在关闭面板 / 退出游戏时写盘。

键位为 Unity `KeyCode` 枚举名,如 `Backspace`、`Home`、`R`、`Keypad0`、`Alpha1`、`LeftControl`。鼠标侧键(`Mouse3`–`Mouse6`)也可用作按键;鼠标左 / 右键刻意不能在设置面板中绑定。

## tags.ini

HSRTimer **没有类别预设**。当前的规则集就是用户启用的标签集合(在设置面板的"类别"页中勾选)。

```ini
[tags]
enabled = Checkpoint, Jumpless
```

- `enabled` —— 逗号分隔的标签 id。内置 id:`Checkpoint`、`NoCheckpoint`、`Jumpless`、`Voiceline`、`Glitchless`、`NoEC`。第三方插件的自定义标签用其自身的 id(见 [EXTENDING.md](EXTENDING.md))。留空即为纯任意%(仅受通用有效性约束)。
- 自动的 `Co-op` 标签(R3.10)由引擎在运行时管理,**永远不会写入** `tags.ini`,因此无法在此处启用;它在多人会话期间自动开启(见 [CATEGORIES.md](CATEGORIES.md))。
- 内置 2 字母缩写(`TagShortNames`,在 `use_short_tag_names = true` 时用于显示):`Checkpoint`(`CP`)、`NoCheckpoint`(`NC`)、`Jumpless`(`JL`)、`Voiceline`(`VO`)、`Glitchless`(`GL`)、`NoEC`(`NE`)、`Co-op`(`CO`)。无标签时的回退值仍为 `Any`。`tags.ini` 始终保存完整规范标签 ID,不会写入缩写。

见 [CATEGORIES.md](CATEGORIES.md)。

## layout.ini

```ini
[text]
offset_x = 16
offset_y = 16
font_size = 18
color_a = FF5272FF
color_b = FF9A72FF

[column.1]
1 = GameTime
2 = CurrentSegment
3 = LastSegment

[column.2]
1 = RealTime
2 = PrevRt

[column.3]
1 = LastRun
2 = WakeUpTime

[leaderboard]
font_size = 16
offset_x = 16
offset_y = 0
color_faster = 59FF66FF
color_slower = FF5959FF
color_tie = FFFFFFFF
mode = Subsegment
markers_time_mode = Relative

[custom.0]
x = 400
y = 50
text = {date} {time}
font_size = 16
color_a = FFFFFFFF
color_b = CCCCCCCF

[custom.1]
x = 400
y = 80
text = Collection: {collection}
```

- `[text]` —— 主文本块直接绘制在屏幕上(无窗口、不可拖动)。`offset_x`/`offset_y` 为距屏幕左上角的像素偏移;`font_size` 为字号;`color_a`/`color_b` 为默认双色渐变(十六进制,见 [HUD.md](HUD.md))。
- `[column.<n>]` —— 一列的若干行;每个键是该行在列内的 **1 基位置**(自上而下绘制;位置不可重复,永远不会写入 `0`)。列按编号从左到右绘制(`[column.1]` 最左);空列不显示。默认文件(首次安装时写入一次)含 `[column.1]`(`GameTime` / `CurrentSegment` / `TotalAtLastSegment` / `LastSegment`)、`[column.2]`(`RealTime` / `PrevRt`,`PrevRt` 位于 `RealTime` 正下方)与 `[column.3]`(`LastRun` / `WakeUpTime`)。行类型:`GameTime`、`RealTime`、`PrevRt`、`CurrentSegment`、`TotalAtLastSegment`、`LastSegment`、`LastRun`、`WakeUpTime`、`CurrentState`。**所有行类型 —— 包括 `RealTime`、`LastRun` 与 `WakeUpTime` —— 都是普通行**:显示在你放置它们的列中,因此旧的 `show_real_time` / `show_wake_up_time` 设置已移除。旧 `[rows]` 配置仍可加载(在内存中映射到 `[column.1]`),并在下次保存时改写为 `[column.N]` 格式;启动时不再做任何迁移或自动修改。
- `[leaderboard]` —— 共享排行榜 HUD（分段对比 / 标记模式）。`font_size`、`offset_x`、`offset_y`、`color_faster`、`color_slower`、`color_tie`、`mode`、`markers_time_mode` 控制其外观与显示模式。`offset_y` 相对屏幕垂直中心的固定顶部锚点；内容向下延伸。
- `[custom.<n>]` —— 位于 `(x, y)` 的任意屏上文本,各自带渐变与字号(`font_size`,默认 `16`)。模板变量:`{date}`、`{time}`、`{version}`、`{collection}`、`{category}`、`{gametime}`、`{realtime}`。

整个计时器的显示/隐藏由 `settings.ini` 中的 `show_hud`(及切换面板键)控制,不在 `layout.ini` 中。

## settings.ini — [Subsegment]

自 R8 起，`[Subsegment]` 节会与普通 `[settings]` 节一同写入 `settings.ini`（也可手动添加）。它同样由容错读取/写入器管理。

```ini
[Subsegment]
Enable = true
PBPath = subsegment/pb
LoadPath = subsegment/load
ToggleKey = Tab
MultiProject = Any%
PlaneRadius = 50.0
MinMove = 0.5
SampleInterval = 1.0
QuietSettleSeconds = 0.5
PlaneDebounceSeconds = 0.2
RespawnJumpMeters = 100.0
MaxSamplesPerLevel = 480
MaxLeaderboardEntries = 8
DebugLogging = false
DisabledLeaderboardSources =
```

| 键 | 默认 | 说明 |
|----|------|------|
| `Enable` | true | 总开关；关闭后不记录、不加载、不显示。 |
| `PBPath` | `subsegment/pb` | 相对路径基于 `<config>/HSRTimer/` 解析；绝对路径也可用。写入 PB 时自动创建目录。 |
| `LoadPath` | `subsegment/load` | 玩家手动放置的采样目录。插件加载时会自动创建该目录，以便直接放入参考采样。 |
| `ToggleKey` | `Tab` | 共享排行榜循环切换键：关闭 → 可用内容模式 → 关闭。模块被禁用（用户设置或自动禁用机制，如客机门控）时对应模式自动跳过，例如 subsegment 关闭后仅在关闭 ↔ 标记之间轮换。 |
| `MultiProject` | `Any%` | 多关实时对比的初始子项目（`Aztec%`/`Dark%`/`Steam%`/`Any%`）。当前局内可沿包含关系自动升级（`Aztec%`→`Dark%`→`Steam%`→`Any%`），不写回配置；若所选项目完全没有数据，则回退到有数据的最小项目（仅当前局内）。PB 写入仍按实际最后完成关卡判定。 |
| `PlaneRadius` | `50.0` | 虚拟检测平面半径（米）。在加载参考采样、构建平面时应用，因此同样作用于既有 PB / 手动加载采样（其文件不再携带逐采样半径）。 |
| `MinMove` | `0.5` | 最小采样位移；低于该值的位移置零，且不建平面。 |
| `SampleInterval` | `1.0` | 游戏时间采样间隔（秒）。 |
| `QuietSettleSeconds` | `0.5` | 穿越候选的静默结算窗（秒）。 |
| `PlaneDebounceSeconds` | `0.2` | 同一平面的穿越防抖窗口（秒）。 |
| `RespawnJumpMeters` | `100.0` | 轨迹连续性阈值；超过视为失败折返，不做陈旧回路抑制。 |
| `MaxSamplesPerLevel` | `480` | 单关内累计采样条数上限。当下一条采样将超过上限时，本关立即停止采样并清空当前内存中的采样缓冲，该关不计入 PB。 |
| `MaxLeaderboardEntries` | `8` | 排行榜最多显示项数。 |
| `DebugLogging` | false | 详细 subsegment 日志（采样/加载/平面/结算/PB 写入）。 |
| `DisabledLeaderboardSources` | *(空)* | 从排行榜隐藏的资料 display id（逗号分隔；`PB` 表示 PB 项，其余为 `LoadPath` 下各顶层文件夹名）。空表示全部显示。 |

共享排行榜 HUD 的外观与显示模式（`font_size`、`offset_x`、`offset_y`、颜色、`mode`、`markers_time_mode`）位于 `layout.ini` 的 `[leaderboard]`，不在这里。`settings.ini` 中旧的 `Hud*`、`LeaderboardMode`、`LeaderboardTimeMode` 键会在下次写入时自动迁移到 `layout.ini` 并从 `settings.ini` 删除。

## settings.ini — [Markers]

自 R10 起，标记数据与标记模块由 `settings.ini` 中的 `[Markers]` 节配置（同一容错读写器）：

```ini
[Markers]
Enable = true
EditMode = false
Path = markers
DebugLogging = false
OverlayFillColor = 3F7FFF66
OverlayLabelColor = FFFFFFFF
```

| 键 | 默认 | 说明 |
|----|------|------|
| `Enable` | true | 总开关；关闭后不触发、不写 PB、不显示标记排行榜与可视化。 |
| `EditMode` | false | 标记编辑模式：开启游戏内可视化（R10.6）、计时器 HUD 底部的醒目提示及其下方的 XYZ 轴向指示器，并解锁面板编辑控件。持久化，重启后保留。 |
| `Path` | `markers` | 标记定义与 PB 文件目录（`<config>/HSRTimer/markers`）。相对路径基于 `<config>/HSRTimer/` 解析；绝对路径也可用。 |
| `DebugLogging` | false | 详细标记日志（关卡 key、标记数、触发、物体解析、PB 写入）。 |
| `OverlayFillColor` | `3F7FFF66` | 范围立方体与抓取物体高亮的填充色（含透明度）。 |
| `OverlayLabelColor` | `FFFFFFFF` | 编辑模式叠加层中标记名称文字的颜色。 |

排行榜的时间显示设置（`markers_time_mode`）属于共享排行榜 HUD 配置，位于 `layout.ini` 的 `[leaderboard]`，不在这里。

标记数据文件位于 `<config>/HSRTimer/markers/{关卡}/{类别}.json`（关卡 key 与 subsegment IL 目录同规则：BuiltIn/EditorPick 用英文本地化关卡名，工坊用数字 id，本地工坊无 id 时用关卡文件夹名；类别键规则见 R8.2.4）。**没有加载/导入目录——标记只保存你自己的 PB。**

## settings.ini — [Presets]

自 R11 起，当前选中的预设作为普通配置项保存在 `settings.ini`：

```ini
[Presets]
Current = default
```

| 键 | 默认 | 说明 |
|----|------|------|
| `Current` | `default` | 当前选中的预设名。随其它配置一起保存 / 加载。 |

## presets/

自 R11 起，布局 + 标记预设位于 `<config>/HSRTimer/presets/`：

```
presets/
  default/
    layout.ini
    markers/
  <name>/
    layout.ini
    markers/
```

一个预设是 `layout.ini` 与整个 `markers/` 目录（标记定义 **和** PB 记录）的快照。首次加载或从旧版本升级时，插件会用当前配置创建 `default` 预设并选中它；`default` 不可删除。预设管理入口在设置面板的 **常规** 标签页（见 [PANEL.md](PANEL.md)）。

## lang/*.txt

见 [LOCALIZATION.md](LOCALIZATION.md)。
