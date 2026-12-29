# TESTS(测试文档)

> **English (source of truth)**: [../TESTS.md](../TESTS.md)

本文说明如何**在游戏内**通过自带的开发者控制台(默认按键 **`~`** 或 **F1**)测试 HSRTimer 的每一个功能。

## 这是什么

HSRTimer 在插件加载时向游戏的 `Shell` 控制台注册了一套 `hsr ...` 命令。你可以查看实时状态、切换设置、修改配置、开关标签(tags)、编辑 HUD 布局、管理预设(presets)、操作分段(subsegment)与标记(markers)、以及模拟有效性标记(validity flags)——全部无需重启游戏或手工编辑文件。

所有 `hsr` 命令都可以安全地在控制台中执行。大多数修改会走与设置面板相同的 `ConfigService.SaveSettings()` 流程,因此会正常持久化到 `settings.ini` / `tags.ini` / `layout.ini`。

## 打开控制台

1. 安装 HSRTimer 后启动《人类一败涂地》。
2. 按 **`~`**(波浪线 / 反引号)或 **F1** 打开游戏自带的开发者控制台。
3. 输入 `hsr` 并回车查看命令列表。
4. 输入 `hsr help <topic>` 查看某个命令的详细帮助。

> 如果控制台没有出现,可能是该游戏版本的按键有变动。插件启动时仍会在 BepInEx 日志中输出 `HSRTimer: dev-console commands registered`。

> **关于大小写:** 游戏控制台会把整行输入转为小写后再执行命令。因此 HSRTimer 会把标识符(标签 id、语言代码、预设名、排行榜模式)按大小写不敏感方式解析并规范化为标准写法。自由文本(例如自定义文本或标记名称)会按控制台传入的内容保存,即通常是小写。

## 命令参考

| 命令 | 说明 |
|---|---|
| `hsr` | 打印完整命令摘要 |
| `hsr help [topic]` | 打印某个主题的帮助 |
| `hsr status` | 输出计时器 / 配置 / HUD / 分段 / 标记 / LC 的实时状态 |
| `hsr clock [status\|history [n]\|clear\|format <seconds>]` | 查看纯 tick 游戏时钟、分段边界,以及某个时长的经典 / 帧格式(R1.11、R2.6) |
| `hsr keys` | 列出所有可设置的 settings/layout 键 |
| `hsr locks` | 列出已登记的设置锁定项及其实时状态(R1.12.3) |
| `hsr get <key>` / `hsr get all` | 读取单个配置值,或全部配置值 |
| `hsr set <key> <value>` | 设置并保存一个配置值(已锁定的设置会被拒绝) |
| `hsr reload` | 从磁盘重新读取所有配置文件与语言文件 |
| `hsr save` | 保存当前内存中的配置 |
| `hsr reset` | 整局重置(等同于重置键) |
| `hsr retry` | 一键重试(等同于重试键,R6) |
| `hsr pass [real]` | 模拟过关流程:默认设置 `Game.passedLevel` 后触发 `Game.Fall`;`real` 清除动量、取消抓取并把玩家传送到判定箱,由游戏自身的触发器完成过关。均不写入 subsegment/marker 的 PB |
| `hsr hud [on\|off\|toggle\|status]` | 控制计时 HUD 的显示 |
| `hsr panel [open\|close\|toggle\|status]` | 控制设置面板 |
| `hsr leaderboard [cycle\|show\|hide\|mode <Subsegment\|Markers>\|status]` | 控制排行榜 HUD |
| `hsr layout [status\|row ...\|column ...\|text ...\|get <key>\|set <key> <value>]` | 查看 / 编辑 HUD 布局(列内为 1 基行位置) |
| `hsr tag [list\|label <status\|on\|off\|auto>\|enable <id\|short>\|disable <id\|short>\|set <id\|short> <on\|off>]` | 开关启用的标签规则(支持完整 ID 或短缩写);查看/强制自动 Co-op 标签 |
| `hsr lang [list\|set <code>\|reload\|current]` | 管理本地化 |
| `hsr preset [list\|current\|create <name>\|apply [name]\|save\|delete <name>]` | 管理预设(R11) |
| `hsr sub [status\|entries\|clear\|clientmode <status\|on\|off\|auto>]` | 查看 / 清空分段模块;查看 / 强制合作客机门控 |
| `hsr marker [list\|feed\|add ...\|remove <id>\|toggle <id>\|clientmode <status\|on\|off\|auto>\|pb <ms>\|pbclear\|clear\|save\|reload]` | 查看 / 编辑标记(R10);查看 / 强制合作 PB 角色 |
| `hsr flags [list\|raise <Reason>\|clear [forgivable\|soft\|all]]` | 查看 / 修改有效性标记(R5) |
| `hsr lc [status\|restart]` | 查看 LevelCollections 集成或触发 `lc restart` |
| `hsr config [path\|files]` | 打印 HSRTimer 配置路径 |
| `hsr about` | 打印插件名称、版本、许可证声明与仓库 URL(R12) |
| `hsr update [status\|check\|apply\|cancel\|base [url]]` | 从 GitHub releases 检测 / 安装插件更新(R13) |

## `hsr get` / `hsr set` 可接受的键

命令使用 `SettingsModel` 与 `LayoutModel` 公共字段的 snake_case 形式。常见示例:

- `auto_reset`、`force_frame_timing`、`restart_clears_forgivable`、`retry_min_dwell`
- `retry_level_override_enabled`、`retry_level_override`
- `show_hud`、`use_short_tag_names`
- `only_record_first_wake_up_time`、`center_loading_saving`、`language`
- `reset_key`、`retry_key`、`menu_key`、`hud_toggle_key`
- `subsegment_enable`、`subsegment_pb_path`、`subsegment_load_path`、
  `subsegment_toggle_key`、`subsegment_multi_project`、`subsegment_debug_logging`
- `markers_enable`、`markers_edit_mode`、`markers_path`、`markers_debug_logging`、
  `markers_overlay_fill_color`、`markers_overlay_label_color`
- 布局: `offset_x`、`offset_y`、`font_size`、`color_a`、`color_b`、
  `leaderboard_font_size`、`leaderboard_offset_x`、`leaderboard_offset_y`、
  `leaderboard_mode`、`leaderboard_markers_time_mode`

布尔值接受 `true/false`、`1/0`、`on/off`、`yes/no`。键位接受 Unity `KeyCode`
名称(例如 `Backspace`、`R`、`Home`、`Tab`)。颜色接受 `RRGGBB` 或 `RRGGBBAA` 十六进制。

## 分功能测试指南

### 1. 计时核心 / 成绩控制

```text
hsr status                 # 查看游戏/应用状态、游戏时间、分段、现实时间
hsr clock                  # 纯 tick 时钟:PlayableTicks、分段起止 tick
hsr clock history          # 最近的分段起止 tick(抖动检查,R1.11)
hsr clock clear            # 清空边界历史
hsr reset                  # 验证计时器归零、标记被清除
hsr retry                  # 验证一键重试会重载关卡
hsr pass                   # 模拟通过当前关卡(过关)
hsr pass real              # 传送到判定箱,让游戏自身完成过关
```

在关卡内,`hsr status` 应显示 `segment=True`、`timing=True` 且 `gameTime` 持续增长。
执行 `hsr reset` 后,`gameTime` 应为 `0`,`inSegment` 应为 `False`(或过渡缓存被保留,关卡不会因此重新计时)。

`hsr pass` 无需走到终点落地区即可驱动真实的过关流程:它先设置
`Game.passedLevel`(等同于 `Game.EnterPassZone`),等待一帧让引擎锁定
`LevelPassed`,再调用 `Game.Fall` —— 内置战役关卡经 `PassLevel` → `StartNextLevel`
推进,Workshop / EditorPick 关卡经 `PauseLeave` 离开。之后 `hsr status` 应显示
本段用时,若为一场成绩的最后一关还应显示 `lastRun`。该命令需要处于分段内且存在
本地玩家,客户端与回放播放期间为无效操作。**subsegment 与 marker 的 PB 不会写入**
(这是测试过关),真实的 PB 文件保持不变。

**上关RT(R1.10.7)。** 过关后,`hsr status` 应显示定格的 `prevRt=`(该关结束时
的现实时间),HUD 的 `Prev Rt` 行(中文 `上关RT`)更新为同一值 —— 这是整局累计的
现实时间,而非该关自身用时。首个关卡完成前为 `--`(未设置)。`hsr reset` 与退出到
菜单会清零它;`hsr retry` 保留。

`hsr pass real` 走真实的触发器链路而不是直接置标志:它把玩家动量清零
(所有身体部件的线速度与角速度)、取消双手抓取,并把本地玩家传送到本关
`LevelPassTrigger`(通关判定箱)的中心。随后由游戏自身流程接管 —— 判定箱触发
`passedLevel`,玩家落入下方的 `FallTrigger` 由 `Game.Fall` 完成过关。PB 抑制与
默认模式一致。若命令报告 `LevelPassed` 未锁定,说明玩家未能进入判定箱
(检查触发器的 collider / tag / 关卡布局)。

**边界确定性(R1.11)。** `hsr clock` 打印原始整数 tick 时钟(`playableTicks`、`segmentStartTicks`、`pendingEndTicks` 等)。`hsr clock history` 列出每次分段起止 tick。两个边界都由权威 hook 锁存,不依赖轮询节奏或 Unity 脚本执行顺序:`load` 是 `Game.AfterLoad` 起点 tick,`pass`(`Game.Fall` 通关检测)携带锁存的终点 tick(含通过帧本身)—— 这是唯一权威的分段结束标准(R1.4.2)。

测量前用 `hsr clock clear` 清空历史。每条 `end` 记录在使用锁存 tick 时带 `src=hook`,`step=` 是轮询消费该边界的全局物理帧;因此分段时间不依赖轮询时机。

`pass` 行是 `Game.Fall` 通关检测的 tick,携带锁存的终点 tick,`pass` **就是**终点 tick。`zone` 行标记 `Game.EnterPassZone`(它通常在 `Game.Fall` 之前就锁存 `LevelPassed`)。

起点侧同理:`load` 是 `Game.AfterLoad` hook 帧(权威分段起点),紧随其后的 `start` 行是轮询消费该闩锁的结果。`start` 的 tick 等于 `load` 的 tick 而 `step=` 更大,即证明起点边界不再取决于轮询何时发现它。

**强制帧计时(R1.12/R2.6)。** `force_frame_timing` 把显示的**游戏时间**行改为每秒 60 帧的帧计数,并禁用暂停墙钟补时。现实时间 / 上关RT 刻意排除在外。

```text
hsr set force_frame_timing true     # 仅允许在菜单中 / 本局结束后设置
hsr get force_frame_timing          # true
hsr status                          # frameTiming=on frameTimingLocked=off
hsr locks                           # ForceFrameTiming locked=on/off + 提示
hsr clock                           # frameTiming=on framesPerSecond=60;playableTicks
hsr clock format 59.999             # 进位:  normal=00:59.999   frames=01:00f00
hsr clock format 3661.5             # 小时:  normal=1:01:01.500 frames=1:01:01f30
hsr clock format 75.5               # 起身:  wakeUpFrames=75f30(不显示分钟/小时)
hsr set force_frame_timing false    # 整局运行中被拒绝
```

- 计时器 HUD 的游戏时间行显示 `MM:SSfFF`(≥ 1 小时为 `H:MM:SSfFF`);帧计时下帧数等于本局的 `playableTicks`。
- `RealTime`、`PrevRt` 与 `{realtime}` 保持墙钟数值与 `MM:SS.mmm` 显示(R2.6.4)。
- 起身时间显示 `SSfFF`,不显示分钟 / 小时。
- 暂停时游戏时间行冻结(不增 tick),现实时间继续前进;恢复后从冻结的 tick 继续。
- 整局运行期间,`hsr set force_frame_timing` 与面板开关都显示同一提示并拒绝修改,直到本局结束、返回菜单 / 大厅或重置本局。
- subsegment / marker 的 PB 文件仍为毫秒(`t_ms` / `total_ms` 不变);记录的毫秒在 60 Hz 下等于帧计数(`round(frames × 1000 / 60)`),排行榜把这些值渲染为 `±MM:SSfFF`。

### 2. 有效性标记(R5)

```text
hsr flags list
hsr flags raise CheatCode            # 不可原谅
hsr flags raise CheckpointSkip       # 可原谅
hsr flags raise Ec                   # 软标记,计数递增
hsr flags raise Ssg                  # 软标记(Glitchless),计数递增
hsr flags raise PropFly              # 软标记(Glitchless),计数递增
hsr flags raise Footsie              # 软标记(Glitchless),计数递增
hsr flags clear forgivable
hsr flags clear soft
hsr flags clear all
```

`hsr status` 的 `flags:` 行应显示硬性原因,软标记显示为 `Ec xN` / `Ssg xN` 等。

### 3. 标签 / 类别(R3)

```text
hsr tag list
hsr tag enable Checkpoint
hsr tag enable vo                  # 支持短缩写(不区分大小写)
hsr tag set cp on
hsr tag set NoEC on
hsr tag disable Jumpless
hsr tag set NoCheckpoint off
hsr get use_short_tag_names
hsr set use_short_tag_names true   # HUD 标签行与 {category} 显示如 CP, VO
hsr set use_short_tag_names false  # 恢复完整 ID,如 Checkpoint, Voiceline
hsr status                         # tags: ... | mode=<short|full> display=<formatted>
```

标签改动会立即持久化到 `tags.ini`(始终保存完整规范标签 ID)。`hsr tag list` 会输出
`mode: <short|full> | display: <formatted>`,并在每个标签旁显示其短缩写(例如
`Checkpoint(CP) [on]`、`Co-op(CO) [off]`)。`hsr tag enable`、`disable` 与 `set`
接受完整标签 ID 或短缩写(不区分大小写;ID 匹配优先于短名称匹配)。`hsr status` 会在
`tags:` 行末尾追加 `| mode=<short|full> display=<formatted>`。

**自动标签 `Co-op`(R3.10)。** `hsr tag list` 会在独立的 `labels (auto):` 行中列出标签型标签及其实时状态 —— 仅在多人会话期间(`hsr status` 中的 `server=` / `client=`)显示 `Co-op(CO) [on]`,单人模式下为 `[off]`。该标签无法像规则标签一样手动开关:

```text
hsr tag set Co-op on      # 会被拒绝:"is an auto label ... cannot be toggled manually"
```

无需真实多人会话即可测试标签显示,可用 `hsr tag label` 强制开关(仅本次会话有效;`auto` 恢复按多人模式自动):

```text
hsr tag label status      # effective / net / override
hsr tag label on          # 强制开启(HUD 标签行与 {category} 显示 "Co-op" 或 "CO")
hsr tag label off
hsr tag label auto        # 恢复自动(仅在多人会话期间开启)
```

验证真实周期:主持或加入合作游戏 → `hsr tag list` 显示 `Co-op(CO) [on]`,且 HUD 的标签行 / `{category}` 模板变量包含 `"Co-op"`(`use_short_tag_names = false`)或 `"CO"`(`use_short_tag_names = true`);离开会话 → 变回 `[off]`。该标签从不持久化:`hsr get all`(tags 段)与 `tags.ini` 中永远不会有 `Co-op`。

### 4. HUD / 布局(R2)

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

HUD 应在下一帧生效,且改动持久化到 `layout.ini`。`layout.ini` 的 `[column.N]` 键是 1 基行位置。`PrevRt` 是 `hsr layout row add` 的合法行类型(上一关的现实时间快照;首关完成前显示 `--:--`),`LastRun` 与 `WakeUpTime` 同样是普通行 —— 所有行类型现在都是普通列行,`show_real_time` / `show_wake_up_time` 不再是设置(`hsr set` 不再列出它们)。`hsr layout row add <column> <type> [position]` 省略位置时追加到末尾;`hsr layout column new` 追加空列,`hsr layout column remove <n>` 删除一列。`hsr layout text set <index> <x|y|text|font_size|color_a|color_b> <value>` 编辑已有自定义文本的单个字段(text 值可含空格)。

设置面板的 **界面** 页与上述编辑器一致:顶部是 **居中加载/保存**,然后 **计时器HUD** 按钮(英文 `Timer HUD`)进入子页面,内含 **HUD 通用设置**(显示计时器面板、偏移、字号、颜色,以及“仅记录第一次起身时间”)、每列一个可折叠的 **第 N 列** 下拉(逐行类型带整数**位置**输入框:`0` = 隐藏,`N > 0` = 第 N 行)、每列一个 **删除** 按钮(需确认),以及底部的 **新建列** 按钮。同一页还有 **排行榜** 按钮(进入共享排行榜 HUD 子页面:内容模式、HUD 字号/偏移、条目颜色、标记时间显示,以及 subsegment 资料开关)与 **自定义文本** 按钮(英文 `Custom Text`,进入子页面:每条自定义文本为一个可折叠下拉,含内容输入框、字号滑杆、横向/纵向偏移、颜色 A/B 与 **删除** 按钮(需确认),底部为 **新建文本** 按钮)。所有子页面顶部都有 **返回** 按钮。

### 5. 设置面板 / 常规设置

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

`hsr panel open` 应弹出与 Home 键相同的 IMGUI 设置面板。
**关于** 标签页是面板导航的第一项;它显示插件名称、版本、MIT 许可证的前两行、一个 **GitHub 仓库** 按钮,以及一个 **检查更新** 按钮(R13);发现新版本时会显示发布标题、其日期 + Highlights 摘要,以及 **打开 Release 页面** / **更新** 按钮。`hsr about` 打印相同的身份 / 许可证 / 仓库文本,因此无需截图即可核对:

```text
hsr panel open
hsr about
```

### 6. 预设(R11)

```text
hsr preset list
hsr preset create test-preset
hsr layout set font_size 30
hsr preset save
hsr preset apply default
hsr preset apply test-preset
hsr preset delete test-preset
```

执行 `apply` 后,HUD 应反映该预设保存的布局 / 标记。

### 7. 分段模块(R8)

```text
hsr sub status
hsr sub entries
hsr sub clear
```

`hsr sub status` 打印启用标志、合作门控状态、路径、多局状态与当前排行榜条目数。
`hsr sub entries` 列出每个已加载参考及其最新结算的差值。

**合作门控(R8.9)。** 作为多人客机时模块整体禁用(`hsr sub status` 显示 `active=off`、`coopClientGate=on`);作为主机时正常运行,且只使用自己(主机)的角色判定。无需真实客机会话,可用 `hsr sub clientmode` 强制门控(仅本次会话有效;`auto` 恢复):

```text
hsr sub clientmode status    # effective / net / override
hsr sub clientmode on        # 模拟为合作客机 -> 禁用 subsegment
hsr sub clientmode off       # 模拟为主机 / 单人 -> 正常
hsr sub clientmode auto      # 恢复自动(仅 NetGame.isClient 时禁用)
```

验证:`hsr sub clientmode on` 后 `hsr sub status` 显示 `active=off, coopClientGate=on`(以及新的自动禁用字段 `userEnabled=on autoDisabled=on autoReasons=coop-client`),关卡内排行榜不再显示任何 subsegment 内容;`hsr sub clientmode off` 恢复采样 / 检测。真实合作会话中,客机端会自动呈现相同行为。

**用户禁用 vs 自动禁用(R8.5.1.5)。** `hsr sub status` 把用户的 `Subsegment.Enable` 设置(`enable` / `userEnabled`)与自动禁用来源(`autoDisabled` / `autoReasons`)分开报告。例如 `hsr set subsegment_enable false` 得到 `userEnabled=off autoDisabled=off`,而 `hsr sub clientmode on` 得到 `userEnabled=on autoDisabled=on autoReasons=coop-client`——两个维度相互独立,任一者都会使模块处于 `active=off`。

### 8. 标记(R10)

进入关卡后:

```text
hsr marker status
hsr marker list
hsr marker add range "Test Box"          # 使用玩家位置,2 米盒子
hsr marker add checkpoint "CP1" 1
hsr marker add grab "My Box"             # 需要当前恰好抓取一个物体
hsr marker toggle m1
hsr marker pb 12345
hsr marker list
hsr marker save
hsr marker reload
hsr marker clear
```

`hsr marker status` 报告模块的启用 / 可用状态:用户的 `Markers.Enable` 设置(`enable` / `userEnabled`)、当前生效的自动禁用来源(`autoDisabled` / `autoReasons`,目前没有)、合并后的 `active`、合作 PB 角色(`pbWrite`)与当前 feed 大小。`hsr set markers_enable false` 使 `userEnabled=off` 而 `autoDisabled` 仍为 off——两个维度相互独立(R8.5.1.5)。

当编辑模式开启(`hsr set markers_edit_mode true`)时,标记覆盖层 / feed 应响应这些改动。

排行榜 feed 必须**按尝试**重置:`hsr pass` 过关后进入下一次尝试——即使下一关仍是同一关(剧情重复关卡)——`hsr marker feed` 应只列出新尝试的行。新尝试的首次触发会**替换**掉上一次尝试的残留行,而不是追加在其后。

**合作行为(R10.10)。** 多人会话中**任意玩家**都可以触发标记(主机与客机端都会遍历全部玩家判定);标记 PB 写入仅主机进行——客机从不持久化 PB(`hsr marker list` 显示 `pbWrite=disabled (co-op client, host-only)`,`hsr marker pb` 会被拒绝)。无需真实客机会话,可用 `hsr marker clientmode` 强制角色(仅本次会话有效;`auto` 恢复):

```text
hsr marker clientmode status   # role / pbWrite / net / override
hsr marker clientmode on       # 模拟为合作客机 -> 禁止写 PB
hsr marker clientmode off      # 模拟为主机 / 单人 -> 允许写 PB
hsr marker clientmode auto     # 恢复自动(仅 NetGame.isClient 时禁止)
```

验证:`hsr marker clientmode on` 后 `hsr marker list` 显示 `pbWrite=disabled...`,`hsr marker pb 12345` 被拒绝;`hsr marker clientmode off` 恢复。**"任意玩家触发"**部分需要真实合作会话:两名玩家在同一关时,任一人进入范围盒 / 抓住目标物体都会触发标记,`hsr marker feed` 在两台机器上都会列出。

### 9. 本地化(R7)

```text
hsr lang list
hsr lang set zh-Hans
hsr lang set en
hsr lang reload
```

设置面板与 HUD 文案应即时切换语言。

### 10. 排行榜 HUD

```text
hsr leaderboard status
hsr leaderboard show
hsr leaderboard mode Markers
hsr leaderboard mode Subsegment
hsr leaderboard hide
hsr leaderboard cycle
```

**循环会跳过被禁用的模式(R8.5.1.2)。** `hsr leaderboard status` 显示当前 `mode` 与 `available` 模式(用户开启且未被自动禁用)。两个模块都开启时,`cycle` 依次走关闭 → 分段对比 → 标记 → 关闭。禁用 subsegment(`hsr sub clientmode on`,或 `hsr set subsegment_enable false`)后,`cycle` 只在关闭 ↔ 标记之间轮换:从关闭直接进入标记(绝不进入分段对比),从标记进入关闭。两者都禁用时 `cycle` 保持关闭。禁用 markers(`hsr set markers_enable false`)同理,循环变为关闭 ↔ 分段对比。当前显示的模式变得不可用时(例如排行榜处于分段对比模式时客机门控生效),该模式不再绘制任何内容,下一次 `cycle` 按键进入关闭。

### 11. LevelCollections 集成(可选)

```text
hsr lc status
hsr lc restart
```

`hsr lc status` 报告 LC 集成是否启用、是否处于集合运行中,以及当前集合名称。
`hsr lc restart` 触发与重试委托相同的 `lc restart` 命令。

### 12. 配置文件位置

```text
hsr config path
hsr config files
```

打印插件使用的确切路径,方便你在磁盘上核对或编辑文件。

### 13. 更新检查(R13)

关于标签页的 **检查更新** 流程可以从控制台端到端测试(结果写入 BepInEx 日志,`hsr-cmd.sh` 可直接读取):

```text
hsr update status                        # 阶段 / 仓库基地址 / feed / 上次检测的版本 tag
hsr update check                         # 读取 github.com/{owner}/{repo}/releases.atom
hsr update status                        # 阶段应变 HasUpdate(或已最新 / 出错)
hsr update apply                         # 下载并安装发布 DLL
hsr update status                        # 阶段应变 RestartRequired
```

无网络时,可把检测指向本地 HTTP 服务器来分别走通成功与失败分支:

```text
hsr update base http://127.0.0.1:PORT/repo   # 仅本次会话的仓库基地址覆盖
hsr update check                              # feed 地址 = <base>/releases.atom
hsr update apply                              # 下载地址 = <base>/releases/download/<tag>/HSRTimer-v<ver>.dll
hsr update base clear                         # 恢复真实仓库基地址
```

说明:

- feed 必须是 GitHub Atom XML(`<feed>` 内含 `<entry>`;每个 entry 的 alternate 链接以 `/releases/tag/{tag}` 结尾,含 `<title>` 与可选的 `<content type="html">`)。取最新**非预发布** entry。
- 真实 apply 测试时,在推导出的下载路径下提供一个有效的 .NET 程序集(例如 `HSRTimer-v0.0.0.dll` 的副本)——安装器会拒绝零字节 / 无效下载,因此非程序集文件可用来走「无效插件 DLL」错误分支;完全不提供文件则可走「发布资产未找到」(404)分支。
- apply 成功后,在磁盘上核对 `BepInEx/plugins/` 中出现 `HSRTimer-v{新版本}.dll` 且不再有旧 `HSRTimer-v*.dll`(无法删除者变为 `HSRTimer-v*.dll.dis`,下次启动清理)。
- `hsr update cancel` 中止进行中的检测 / 下载。

## 测试清单

- [ ] `hsr` 打印命令摘要。
- [ ] 关卡内 `hsr status` 显示合理的实时值。
- [ ] `hsr reset` 将计时器归零并清除标记。
- [ ] `hsr clock` 显示整数 tick,且 `hsr clock history` 对重复的相同操作记录到一致的 `dur=`(R1.11)。
- [ ] `hsr clock history` 显示 `pass` 行(`Game.Fall` 通关检测)携带终点 tick,`zone` 标记 `Game.EnterPassZone`,`end` 关闭分段;重复的相同操作记录到一致的 `dur=`(R1.11.8)。
- [ ] `hsr retry` 重载当前关卡(或配置的重定向目标)。
- [ ] `hsr clock format 59.999` 输出 `frames=01:00f00`(进位),`hsr clock format 3661.5` 输出 `frames=1:01:01f30` 且 `normal=1:01:01.500`(小时分支在经典布局下仍保留毫秒)(R2.6/R2.6.5)。
- [ ] 在菜单中 `hsr set force_frame_timing true` 后,游戏时间 HUD 行变为 `MM:SSfFF`、起身时间变为 `SSfFF`,而现实时间行仍为 `MM:SS.mmm`,`hsr status` 报告 `frameTiming=on`,`hsr locks` 报告锁定状态(R1.12)。
- [ ] 整局运行期间 `hsr set force_frame_timing` 被拒绝,面板开关禁用并显示提示;本局结束(或重置)后可修改(R1.12.3)。
- [ ] 开启帧计时后暂停,游戏时间行冻结而现实时间继续前进(R1.12.2)。
- [ ] 帧计时下 `hsr pass` 记录的 subsegment/marker 毫秒值与 60 Hz 下的帧计数一致,排行榜以帧格式显示差值(R1.12.4/R2.6.3)。
- [ ] `hsr pass` 完成当前关卡;`hsr status` 显示记录的分段、定格的 `prevRt`(该关结束时的现实时间)与(最后一关时)`lastRun`,且 subsegment/marker 的 PB 文件未变化。
- [ ] `hsr pass real` 把玩家传送到判定箱,由游戏自身的触发器链路完成过关(且 `LevelPassed` 已锁定);PB 同样不写入。
- [ ] `hsr hud off/on` 隐藏 / 显示计时 HUD。
- [ ] `hsr panel open/close` 打开 / 关闭设置面板。
- [ ] 关于标签页(导航第一项)显示名称 / 版本 / 许可证与仓库按钮;`hsr about` 与之匹配。
- [ ] `hsr update check` 报告已最新 / 显示更新版本 / 离线时显示一行错误,`hsr update apply` 安装 DLL(R13)。
- [ ] `hsr tag enable/disable/set` 支持完整 ID 与短缩写(如 `vo`、`cp`)并持久化规范 ID。
- [ ] `hsr set use_short_tag_names true|false` 在短缩写与完整规范 ID 之间切换 `hsr tag list` / `hsr status`(`mode=` / `display=`)以及 HUD 标签行 / `{category}`。
- [ ] `hsr set language zh-Hans` 切换界面语言。
- [ ] `hsr layout row list/add/remove/clear` 改变 HUD 行(按 1 基位置),含添加 `PrevRt`、`LastRun` 与 `WakeUpTime`。
- [ ] `hsr layout column new/remove` 追加 / 删除列,`hsr set show_real_time` / `show_wake_up_time` 不再被接受(这些行现在是列位置)。
- [ ] `hsr layout text add/list/set/remove/clear` 管理自定义文本;面板的 **界面 → 自定义文本** 子页面把每条文本列为下拉(内容、字号、偏移、颜色),带 **删除**(需确认)与 **新建文本** 按钮。
- [ ] `hsr preset create/save/apply` 完整往返布局 + 标记。
- [ ] 有分段数据时 `hsr sub status/entries` 正常。
- [ ] 关卡内 `hsr marker add/list/toggle/pb` 正常。
- [ ] `hsr flags raise/clear` 显示预期的 HUD 横幅 / 软标记行。
- [ ] 安装或不安装 LevelCollections 时 `hsr lc status` 均正确报告。
