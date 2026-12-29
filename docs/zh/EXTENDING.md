# 扩展 HSRTimer

> **English (source of truth)**: [../EXTENDING.md](../EXTENDING.md)

HSRTimer 为其它 BepInEx 插件提供七个扩展点:

- **自定义标签规则**(R3.7)—— 新的有效性逻辑,用户在设置面板中勾选该标签 id 即可启用(持久化到 `tags.ini`)。
- **设置面板标签页** —— 把使用 Unity IMGUI 编写的配置界面注册为 HSRTimer 设置面板中的额外标签页(每个插件最多一个);标签页可选择跟随 HSRTimer 的语言选择(R9.2),并可在 HSRTimer 的 `SettingsSaved` 事件中保存自身配置(R9.3)。
- **设置锁定**(R1.12.3)—— 登记一个"谓词为真时不可修改"的设置;HSRTimer 的面板与 `hsr set` 会通用地拒绝它。
- **统一 PB 存储(`PbStore`)**(R2.1)—— 无条件跟踪单关(IL)与从豪宅(Mansion)开始的连续多关(ML)前缀个人最佳记录。
- **运行与分段生命周期事件**(R2.2)—— `TimerCore.SegmentStarted`、`SegmentEnded`、`RunEnded` 与 `RetryStarted`。
- **抑制注册表**(R2.3)—— 在外部模式(如回放播放)接管时暂停计时推进、边界钩子、PB 评估与游戏内快捷键。
- **HUD 显示覆盖** —— 在不修改实时 `TimerCore.State` 的情况下,由外部快照同步驱动 HSRTimer 的 HUD 行、标签行、无效横幅以及自定义文本的 `{gametime}`/`{realtime}`/`{category}` 模板变量。

下面分别说明。

## 自定义标签规则

标签系统可扩展(R3.7)。任何 BepInEx 插件都可注册一个**自定义标签规则** —— 新的有效性逻辑,用户在设置面板中勾选该标签 id 即可启用(持久化到 `tags.ini`)。内置标签(`Checkpoint`、`NoCheckpoint`、`Jumpless`、`Voiceline`、`Glitchless`、`NoEC`)本身就是以这种方式注册的规则,因此自定义规则与内置规则走完全相同的引擎路径。

### `ITagRule` 接口

```csharp
public interface ITagRule
{
    string Id { get; }                  // 稳定的标签 id,如 "NoFall"
    string DisplayNameKey { get; }      // 本地化键(可选)

    void OnLevelEnter(ValidationContext ctx);  // 关卡开始时一次
    void OnTick(ValidationContext ctx);        // 游戏中每物理帧
    void OnLevelExit(ValidationContext ctx);   // 关卡结束时一次
}
```

`ValidationContext` 携带规则所需的一切:`RunState`、当前 `Game`、当前与上一检查点编号、`ValidityFlags`(在此打无效标记)以及 `LocalizationService`。

引擎仅在**该标签 id 被启用**(在设置面板"类别"页勾选)时才会调用你的规则。

### 最小示例:"禁止坠落"标签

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
        // (示意)本地玩家处于下落态时标记。
        var me = Human.Localplayer;
        if (me != null && (me.state == HumanState.Fall || me.state == HumanState.FreeFall))
            _fell = true;
    }

    public void OnLevelExit(ValidationContext ctx)
    {
        if (_fell)
            ctx.Flags.Raise((InvalidReason)100); // 自定义原因,或复用内置原因
    }
}
```

### 注册规则

在你的插件 `Awake` 中(HSRTimer 已加载之后 —— 声明依赖):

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

重复的 id 会被拒绝(记录日志并忽略),以避免重复判罚。

### 启用该标签

注册后,`NoFall` 会作为复选框出现在设置面板的"类别"页,与内置标签并列。用户只需勾选即可。也可直接在 `tags.ini` 中启用:

```ini
[tags]
enabled = NoFall
```

### 短名称(`IShortNamedTagRule`)与 `TagDisplay`

自定义标签规则可选实现 `IShortNamedTagRule`(`Tags/ITagRule.cs`),它是 `ITagRule` 的向后兼容扩展,用于为紧凑显示区域提供简短缩写(例如 2 字母代号):

```csharp
public interface IShortNamedTagRule : ITagRule
{
    string ShortName { get; }  // 例如 "NF";返回 null 或空字符串时回退到 Id
}
```

若 `ShortName` 返回 `null` 或空字符串,HSRTimer 会回退到 `Id`。显示模式由 `SettingsModel.UseShortTagNames`(默认 `false`,持久化为 `settings.ini` 中的 `use_short_tag_names`)控制,在完整规范 ID 与短缩写之间切换 HUD 标签行、`{category}` 以及 `MarkersPanel` 类别标题。存储键(`tags.ini`、`pb/records.json`、`subsegment/pb/`、`markers/`)始终保留完整规范标签 ID。

- **内置常量(`Tags/TagRuleRegistry.cs` 中的 `TagShortNames`)**:
  - `Checkpoint` = `"CP"`
  - `NoCheckpoint` = `"NC"`
  - `Jumpless` = `"JL"`
  - `Voiceline` = `"VO"`
  - `Glitchless` = `"GL"`
  - `NoEC` = `"NE"`
  - `Coop`(`"Co-op"`) = `"CO"`
  - 无标签回退仍为 `"Any"`。
- **纯标签短名称(`Tags/TagLabels.cs` 中的 `TagLabels.ShortName(string tagId)`)**:
  - 对 `"Co-op"`(不区分大小写)返回 `"CO"`,否则返回 `null`。
- **格式化与解析(`Tags/TagDisplay.cs` 中的 `TagDisplay` 静态辅助类)**:
  - `UseShortNames(ConfigService cfg = null)` —— 返回当前设置是否启用短名称(默认 `false`)。
  - `ShortName(string tagId)` —— 返回已注册或内置的短名称,否则回退到去除首尾空白后的输入。
  - `CanonicalId(string tagId)` —— 返回规范标签 ID,未知输入保留原样(去首尾空白)。
  - `ResolveId(string idOrShort)` —— 按不区分大小写方式解析完整 ID 或短名称(ID 匹配优先于短名称匹配);无匹配时返回 `null`。
  - `FormatTag(string tagId, bool useShort)` / `FormatTag(string tagId, ConfigService cfg = null)` —— 将单个标签格式化为短名称或规范 ID。
  - `FormatTags(IList<string> tagIds, bool useShort, string separator = ", ", string emptyFallback = "")` / `FormatTags(IList<string> tagIds, ConfigService cfg = null, string separator = ", ", string emptyFallback = "")` —— 按分隔符与空值回退格式化标签列表。
  - `FormatCategoryKey(string categoryKey, bool useShort)` / `FormatCategoryKey(string categoryKey, ConfigService cfg = null)` —— 格式化 `+` 分隔的类别键;null、空串或 `"Any"` 返回 `"Any"`。
  - `FormatCategoryKeyShort(string categoryKey)` —— 始终以短名称格式化类别键。

### 自定义无效原因

内置 `InvalidReason` 枚举覆盖标准原因。若需完全自定义原因,可复用内置原因(如 `CheatCode`),或另行建模自己的标记,并通过面板自定义文本机制呈现。(未来版本将提供通用原因注册表;v1 暂请复用内置项。)

## 注册设置面板标签页

任何使用 Unity IMGUI 构建配置界面的 BepInEx 插件,都可以把该界面注册为 HSRTimer 设置面板中的**新标签页**(R9)。每个插件**最多注册一个**标签页 —— 注册表以插件所属的 BepInEx GUID 为键,同一插件重复注册会被拒绝并记录日志。

### `ISettingsPanelTab` 接口

```csharp
public interface ISettingsPanelTab
{
    string Title { get; }   // 设置面板导航中显示的标签页标题
    void Draw();            // 在 HSRTimer 设置面板内部绘制 IMGUI 内容
}
```

### 最小示例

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

### 注册标签页

在你的插件 `Awake` 中(HSRTimer 已加载之后 —— 声明依赖):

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

`Draw` 会在 HSRTimer 的设置窗口和滚动视图内执行,因此可以像在其它 Unity IMGUI 面板中一样使用 `GUILayout.*` / `GUI.*`。标签页标题可以返回随插件自身语言设置实时变化的本地化字符串。同一插件 GUID 的第二次注册会被拒绝并记录日志。若希望由 HSRTimer 的语言选择器驱动标签页,请见下一节。

## 外部标签页本地化

外部标签页可以通过实现 `ILocalizableSettingsPanelTab`(而不是 `ISettingsPanelTab`)接入 HSRTimer 的语言选择(R9.2)。HSRTimer 会在标签页注册时调用一次 `SetLanguage`,之后每次用户在 **常规 → 语言** 中切换语言时再次调用。标签页的 `Title` 与 `Draw` 每帧重新读取,因此无需重启游戏或重新打开面板即可立即切换。

```csharp
using System.Collections.Generic;

namespace HSRTimer
{
    /// <summary>
    /// ISettingsPanelTab 的可选扩展:让标签页跟随 HSRTimer 的语言选择。
    /// </summary>
    public interface ILocalizableSettingsPanelTab : ISettingsPanelTab
    {
        // 该标签页内置的所有 BCP 47 语言代码。必须包含 "en"(英文基准)。
        IEnumerable<string> SupportedLanguages { get; }

        // 注册时、以及 HSRTimer 每次切换语言时调用。
        // 若当前语言受支持则传入当前代码,否则传入 "en"。
        void SetLanguage(string languageCode);
    }
}
```

### 约定

- **必须内置英文。** `SupportedLanguages` 必须包含 `"en"`。若缺失,HSRTimer 会记录警告,并且对标签页不支持的当前语言仍然使用 `"en"` 作为兜底;因此无论标签页还提供哪些语言,英文基准都不可省略。
- **回退由 HSRTimer 自动完成。** HSRTimer 会把当前语言与 `SupportedLanguages` 比对:存在则原样传入;不存在则传入 `"en"`。标签页不会收到自己未声明的语言代码。
- **遵循 HSRTimer 的格式(R7)。** 外部标签页的翻译使用与 HSRTimer 相同的规则:每种语言一个 `<code>.txt` 文件(BCP 47)、`键名:译文` 行、`#` 注释、`__LANG_NAME__`、UTF-8(无 BOM),查找顺序为 **当前语言 → 英文 → 键名本身**。语言文件可放在插件自己的配置目录(例如 `<BepInEx 配置目录>/<你的插件GUID>/lang/`),也可作为 DLL 嵌入资源。
- **所有字符串都走同一个查找函数。** `Title` 与 `Draw` 绘制的每个标签都必须调用同一个取值函数,保证整个标签页同步切换。
- **HSRTimer 的语言列表仍是唯一入口。** 外部标签页不会向 HSRTimer 的语言下拉列表添加条目;它只跟随 HSRTimer 已选中的语言。

`LanguageFile.Parse(path, out displayName)` 与 `LanguageFile.ParseLines(lines, sourceName, out displayName)` 是公开方法,外部插件可以直接复用 HSRTimer 的容错解析器,而不必另写一套。

### 可本地化示例

```csharp
using System.Collections.Generic;
using HSRTimer;
using UnityEngine;

public class MyConfigTab : ILocalizableSettingsPanelTab
{
    // 真实插件应从自己的 lang/*.txt 或嵌入资源加载;English 必须始终存在。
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
        // HSRTimer 通常会传入受支持的代码;这里仍保留兜底,便于直接调用。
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

注册方式不变;`SettingsPanelTabRegistry.Register` 可以接收该接口,因为它继承自 `ISettingsPanelTab`:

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

## 保存标签页自己的配置

外部标签页可能有独立于 HSRTimer `settings.ini`/`tags.ini`/`layout.ini` 的配置文件。若希望与 HSRTimer 在相同时机保存,请订阅 `SettingsPanelTabRegistry.SettingsSaved` 事件(R9.3):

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
        // 注册表是进程级单例;插件卸载时取消订阅。
        SettingsPanelTabRegistry.Instance.SettingsSaved -= SaveMyConfig;
    }

    private void SaveMyConfig()
    {
        // 在此写入插件自己的配置。此时 HSRTimer 刚写完
        // settings.ini / tags.ini / layout.ini。
    }
}
```

约定:

- 事件在 HSRTimer 的 `ConfigService.SaveSettings()` 写完配置后触发,覆盖用设置键关闭面板、退出游戏,以及 HSRTimer 内部的自动保存(例如重置成绩后)。
- 多个处理器依次执行。若某个处理器抛出异常,HSRTimer 会记录该异常并继续保存/通知其它插件;单个插件的错误不会阻断 HSRTimer 自身的持久化。
- 该事件仅用于持久化,不要在处理器里绘制 UI,也不要假设某个标签页当前可见。
- 若插件可能被卸载,请在 `OnDestroy` 中取消订阅,避免残留委托导致对象无法释放。

## 登记一个锁定设置

`SettingsLocks`(R1.12.3)是一个很小的公开注册表,用于"满足条件时不可修改"的设置 —— 例如 HSRTimer 自身的**强制帧计时**,在整局运行期间锁定。登记后,HSRTimer 的两个修改入口都会通用地执行该锁定:

```csharp
SettingsLocks.Register(nameof(SettingsModel.SomeOption), () => TimerCore.IsRunInProgress,
    "MY_SETTINGS_SOME_OPTION_LOCKED");
```

- **键** —— `SettingsModel` 的公开字段名(用 `nameof`);查找不区分大小写。重复登记同一字段会替换原条目,因此重复接线是安全的。
- **谓词** —— 由面板与控制台实时求值。HSRTimer 共享的整局窗口是 `TimerCore.IsRunInProgress`;也可以使用任意谓词。若谓词抛异常,该设置按未锁定处理(HSRTimer 记录一条警告),因此插件缺陷不会拖垮面板或控制台。
- **提示键** —— 你自己语言文件中的本地化键;锁定期间显示在禁用开关下方,并写入控制台拒绝信息。

无需插件再做任何事,即得到:

- HSRTimer 设置面板把已登记的开关画成禁用并显示提示(该路径只用于 HSRTimer 自身的选项;你的标签页可用 `SettingsLocks.IsLocked(fieldName)` 查询并同样禁用自家控件)。
- 谓词为真时,`hsr set <key> <value>` 被拒绝。
- `hsr locks` 会列出所有已登记的锁定项及其实时状态与提示,这也是在游戏内验证登记的最快方式。

## 统一 PB 存储(`PbStore`)

`PbStore.Instance` 无论 Subsegment 模块是否启用,都会无条件为有效的单人成绩跟踪个人最佳记录(PB),并原子写入 `<BepInEx 配置目录>/HSRTimer/pb/records.json`。首次启动且 `records.json` 不存在时,会扫描现有的 `subsegment/pb` `meta.json` 自动初始化历史记录。

- **标签分类划分**:PB 以 `categoryKey`(已启用标签 id 排序后以 `"+"` 拼接,无标签时为 `"Any"`)独立分区,与 `SubsegmentManager` 一致;可调用 `PbStore.ComputeCategoryKey(enabledTags)`。
- **有效性保护**:存在任何硬无效标记(`RunState.Flags.IsInvalid`)或 `RunState.SuppressPbRecording == true` 的成绩绝不会创建或覆盖 PB。
- **单关(IL)PB**:以 `(levelKey, categoryKey)` 为键,使用 `LevelIdentity.CurrentLevelKey(game, folderFallbackForLocalWorkshop: true)`,比较分段毫秒耗时。
- **豪宅连续多关(ML)前缀 PB**:当单人运行从内置关卡 `0`(`Mansion` / `Intro`)开始并连续推进至最多第 `12` 关(`Intro_Reprise`)时启用(排除制作人员名单尾声与 LC 合集运行)。每个连续终点 `1..12` 都会独立记录;标准速通终点通过 `PbStore.StandardCategoryForEndLevel(int)` 映射:
  - `8` -> `"Aztec%"`
  - `9` -> `"Dark%"`
  - `10` -> `"Steam%"`
  - `12` -> `"Any%"`
  - `PbStore.CoveredStandardCategories(int maxEndLevel)` 返回所有终点 `<= maxEndLevel` 的标准分类。
- **查询与清除接口**:`GetIlPbMs`、`GetMlPrefixPbMs`、`GetAllIlRecords`、`GetAllMlRecords`、`ClearIlPb`、`ClearMlPb`、`ClearAll` 与 `Save`。
- **控制台检查**:`hsr pb list [il|ml]`、`hsr pb get il|ml ...` 与 `hsr pb clear all|il|ml ...`。

## 运行与分段生命周期事件

`TimerCore` 暴露四个静态事件,逐个安全调用订阅者(单个订阅者抛异常会被记录日志,不会中断引擎或其它订阅者):

- **`TimerCore.SegmentStarted`**(`Action<SegmentStartInfo>`):可玩分段开始时触发。携带快照后的关卡标识(`LevelKey`、`MachineLevelId`、`LevelType`、`LevelNumber`、`WorkshopId`、`LevelFolder`、`DisplayName`)、`StartTicks`、`StartPause`、`CategoryKey`、`EnabledTags`、`IsMansionRunStart`、`IsEpilogue` 与 `IsLocal`。
- **`TimerCore.SegmentEnded`**(`Action<SegmentEndInfo>`):在 `EndSegment` 中于标签 `OnLevelExit` 校验与 `PbStore` 评估**之后**、`SubsegmentManager.OnLevelEnd` 与 `MarkersManager.OnLevelEnd`**之前**触发。携带完成/重试/有效状态、`InvalidReasons`、`CategoryKey`、`EnabledTags`、关卡标识快照、分段与累计 tick/毫秒耗时及 `PbEvaluationResult`。
- **`TimerCore.RunEnded`**(`Action<RunEndReason>`):在运行结束或重置时触发(`MenuExit`、`AutoReset`、`ManualReset`、`CampaignComplete`、`StandaloneComplete`、`MenuEntryReset`)。
- **`TimerCore.RetryStarted`**(`Action`):在 `RetryAction` 接受一键重开后、卸载关卡前立即触发。

```csharp
TimerCore.SegmentStarted += info => { /* ... */ };
TimerCore.SegmentEnded += info => { /* check info.Pb.IsNewIlPb / IsNewMlPrefixPb */ };
TimerCore.RunEnded += reason => { /* finalize session */ };
TimerCore.RetryStarted += () => { /* discard current attempt */ };
```

若插件可能被卸载,请在 `OnDestroy` 中取消订阅。

## 抑制注册表

回放播放等外部模式可以在不补丁 `TimerCore` 内部逻辑的情况下抑制计时器活动:

```csharp
TimerCore.RegisterSuppression("MyReplayPlugin", () => isPlayingReplay);
// 卸载时:
TimerCore.UnregisterSuppression("MyReplayPlugin");
```

当 `TimerCore.IsSuppressed` 为真(任一已注册谓词返回 true;异常会被记录日志并视作 false)时:

- `TimerCore.FixedUpdate()` 提前返回(不执行状态转移、计时累加、标签规则、子分段或标记逻辑)。
- `TimerCore.Update()` 跳过暂停补时、现实时间累加、作弊检测与游戏内快捷键(`ResetKey`、`RetryKey`、`SubsegmentToggleKey`),但仍允许 `MenuKey` 开关设置面板以及 `HudToggleKey` 切换计时器 HUD 显示。
- 计时边界 Harmony 补丁(`Game.AfterLoad`、`Game.EnterPassZone`、`Game.Fall`)成为空操作。
- 实时叠加层(`LeaderboardHud`、`MarkerOverlay`,以及 `TimerHud` 中的标记编辑模式提示与坐标轴指示器)会被隐藏。

## HUD 显示覆盖

回放播放等外部模式可以在不修改实时 `TimerCore.State` 的情况下同步驱动 `TimerHud`:

```csharp
HudDisplayOverride.Register("MyReplayPlugin", () => currentReplaySnapshot);
// 卸载时:
HudDisplayOverride.Unregister("MyReplayPlugin");
```

`HudDisplaySnapshot` 提供以下字段:

- 计时行:`GameTimeSeconds`、`RealTimeSeconds`(`null` 显示为 `--:--`)、`RealTimeAtLastSegmentSeconds`、`SegmentSeconds`、`TotalAtLastSegmentSeconds`、`LastSegmentSeconds`、`LastRunSeconds`(非空时显示)与 `WakeUpSeconds`。
- `CurrentState`(`GameState`,默认为 `GameState.PlayingLevel`)。
- `EnabledTags`(`string[]`):`null` 回退到实时 `ConfigService.EnabledTags`;空数组隐藏标签行并在 `{category}` 中显示无标签;非空数组显示完整规范标签 ID 或短缩写(由 `SettingsModel.UseShortTagNames` 控制),不再显示本地化标签名。
- `InvalidReasons`(`string[]`):`null` 或空数组不显示无效横幅;非空数组按不区分大小写的 `InvalidReason` 枚举本地化(未知字符串原样显示)并渲染红色 `INVALID_RUN` 横幅。覆盖激活期间绝不显示实时 `TimerCore.State.Flags`。

行为说明:

- 提供器按注册顺序轮询,首个返回非空 `HudDisplaySnapshot` 的提供器生效。
- 传入 `null` 提供器会注销对应 source id;重复注册同一 source id 会替换提供器并重置错误日志节流标记。
- 提供器抛异常时仅记录一次警告,直到其再次成功返回,避免每帧刷屏。
- 自定义文本中的 `{gametime}`、`{realtime}` 与 `{category}` 会基于当前快照解析。
- 覆盖激活期间会跳过标签附加信息、软无效标记、`RetryTargetInvalidHint` 以及标记编辑模式叠加层。
- 当 `TimerCore.IsSuppressed` 为真时,`LeaderboardHud` 与 `MarkerOverlay` 也会保持隐藏。
- `hsr status` 会输出 `suppressed`、`hudOverride` 及当前覆盖快照数值。

完整文件格式见 [LOCALIZATION.md](LOCALIZATION.md),内置标签见 [CATEGORIES.md](CATEGORIES.md),引擎生命周期见 [ARCHITECTURE.md](ARCHITECTURE.md)。
