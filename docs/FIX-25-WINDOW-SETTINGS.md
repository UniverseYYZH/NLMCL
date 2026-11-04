# 实例窗口设置（分辨率 / 全屏）

> 日期：2026-11-04
> 范围：实例启动设置里新增「窗口宽 × 高」与「全屏启动」。
> 结论：测试 353 → 356，全绿。

## 改动

| 位置 | 变化 |
|---|---|
| `InstanceSettings` | 新增 `WindowWidth` / `WindowHeight`（0 = 游戏默认）、`Fullscreen` |
| `JsonInstanceSettingsStore` | 读写 `windowWidth/windowHeight/fullscreen` |
| `LaunchRequest` | 新增 `ExtraGameArguments`（追加到命令行末尾的游戏参数） |
| `PclGameLauncher.BuildCommand` | 透传到 PCL 参数管线的 `Options.ExtraGameArgs` |
| `MainViewModel` | `BuildExtraGameArguments()`：额外参数 + `--fullscreen` + `--width/--height` |
| `MainWindow` | 实例设置卡第二行：`窗口 [宽] × [高] ☐全屏启动` |

## 顺带修的两个问题

1. **「额外参数」之前完全没生效**：VM 读取了 `ExtraArguments` 但启动时从未传给启动器。
   现在和窗口参数一起进 `ExtraGameArguments`。
2. **保存游戏目录会抹掉其它设置**：`SaveGameDirectoryAsync` 原来 `new AppSettings { GameDirectory = ... }`，
   一保存就把 `wizardCompleted`、`microsoftClientId`、主题/缩放全部重置。
   现在先 `LoadAsync` 再改单个字段。（这也是"引导每次重启都弹"的原因之一。）

## 参数形态

```bash
... -cp ... net.minecraft.client.main.Main --username X ... --width 1280 --height 720 --fullscreen
```

- 宽/高为 `0` 或空 → 不传，用游戏默认
- 全屏勾选 → 追加 `--fullscreen`

## 已知限制

- 输入框绑定 `int`，填非数字会红框保留旧值（WPF 绑定校验），不会崩
- 只支持像素宽高，没有「按显示器缩放比例」的预设
- 全屏与窗口大小同时给时，以游戏自身逻辑为准（一般全屏优先）

## 回归测试

- `LaunchWindowArgsTests.Builds_width_height_fullscreen_and_extra_args`
- `LaunchWindowArgsTests.Zero_size_means_game_default`
- `LaunchWindowArgsTests.Settings_store_round_trips_window_fields`
