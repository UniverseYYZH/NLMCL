# 全局默认游戏参数 + 默认参数自动保存

> 日期：2026-11-06
> 结论：补齐 HANDOVER 第 5 节 P0 的最后一项；测试 465 个，0 失败，9 跳过。

## 背景

HANDOVER 的 P0 清单只剩「全局默认游戏参数」未做。

同时发现一个相邻问题：设置页的「默认 JVM 参数」虽然能改，但 `MainViewModel` 没有
`OnDefaultJvmArgsChanged`，只改这一项时不会触发 `SaveAppearanceAsync`，重新打开启动器会丢。
这次一起修掉，避免新加的游戏参数重复同样的坑。

## 实现

### 1. 设置模型

`AppSettings` 新增：

```csharp
public string? DefaultGameArgs { get; set; }
```

`JsonAppSettingsStore` 读写 `defaultGameArgs`，旧 settings.json 没有该键时按 `null` 处理，向后兼容。

### 2. 启动参数合并

`MainViewModel.BuildExtraGameArguments()` 改为：

```text
全局 DefaultGameArgs → 实例 ExtraArguments → 窗口/全屏仍走 PCL 设置
```

只影响游戏本体参数，不会误把 `-Xmx` 之类塞进 JVM 参数；JVM 参数仍由
`DefaultJvmArgs` + 实例额外参数负责。

### 3. 设置页

原「默认 JVM 参数」卡片改为「默认启动参数」，分成两个输入框：

- JVM 参数：`DefaultJvmArgs`
- 游戏参数：`DefaultGameArgs`

每个输入框都有 placeholder；说明里写明「全局 → 实例」的拼接顺序，以及不要用游戏参数填 `-Xmx`。

### 4. 落盘与重置

- 新增 `OnDefaultJvmArgsChanged` / `OnDefaultGameArgsChanged`，修改后自动保存。
- 「重置启动」「全部重置」都会清空这两个字段。
- 确认文案同步更新，避免重置时漏项。

## 回归测试

新增/调整：

- `LaunchWindowArgsTests.Builds_global_game_args_before_instance_args`
  - 断言全局参数在实例参数之前，且空格正确切分。
- `AppearanceSettingsTests.Changing_default_game_and_jvm_args_persists`
  - 只改这两个文本框，确认会写进设置存储（覆盖之前的 autosave 缺口）。
- `AppSettingsTests.Round_trips_game_directory`
  - 增加 `defaultGameArgs` 的存储往返。
- `SettingsResetTests.Resetting_launch_restores_memory_java_and_args`
  - 重置后两个参数都为空。
- `SettingsResetTests.Resetting_all_persists_defaults_to_settings_file`
  - 全部重置后 `DefaultGameArgs` 为空。

## 验证

```text
NLMCL.Tests  Total: 465, Errors: 0, Failed: 0, Skipped: 9
```

构建：`dotnet build NLMCL.sln -c Debug -m:1`，0 错误。

## 边界

- 不做参数去重：如果全局和实例写了同一个参数，两处都会传给游戏；这是显式行为，避免静默吞参数。
- 不把窗口尺寸/全屏挪进游戏参数：仍由实例窗口设置 + PCL 参数管线处理。
- 默认游戏参数是全局设置，不是实例设置；已有实例也生效，符合「默认值」语义。
