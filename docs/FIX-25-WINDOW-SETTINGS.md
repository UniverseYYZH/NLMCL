# 实例窗口设置（分辨率 / 全屏）——修正版

> 日期：2026-11-04
> 结论：第一版"把 `--width/--height/--fullscreen` 追加到命令行"**无效**，已改为写 PCL 的窗口设置。

## 第一版为什么无效

PCL 的参数管线（`Vendor/ModLaunch.Arguments.vb`）本来就会自己加宽高与全屏：

```vb
' 第 240 行：旧版参数追加占位符
BasicString += " --height ${resolution_height} --width ${resolution_width}"
' 第 307 行：全屏
If Settings.Get(Of Integer)("LaunchArgumentWindowType") = 0 Then Args.Add("--fullscreen")
```

- 宽高来自 `LaunchArgumentWindowType` / `LaunchArgumentWindowWidth/Height`（**PCL 设置**，不是我们的）
- `LaunchArgumentWindowType` 为 0 时加 `--fullscreen`；**未设置时 `Get(Integer)` 返回 0 → 默认就是全屏**
- 我们在命令行尾部再追加一份 `--width 1280`，就出现了两个 `--width`——
  厂商代码第 466 行注释明确写着"包含多个相同 `--width` 参数，两个都会直接失效"

所以实测结果仍是 `--width 854 --height 480 --fullscreen`（默认值）。

## 修正后的做法

`PclGameLauncher.BuildCommand` 新增 `WindowWidth / WindowHeight / Fullscreen` 参数，
启动前**临时写入 PCL 设置**，构建完立刻还原。

> 第二次踩坑：第一版用 `Settings.Set(..., Instance:=Instance)` 写**实例级**，
> 但管线读取 `Settings.Get(Of Integer)("LaunchArgumentWindowType")` **不带 Instance**（全局）。
> 两个作用域分开存，写了等于没写。现在统一改成全局读写再还原。

| 我们的设置 | 写入 |
|---|---|
| 勾选全屏 | `LaunchArgumentWindowType = 0` |
| 填了宽高 | `LaunchArgumentWindowType = 3` + `LaunchArgumentWindowWidth/Height` |
| 都没填 | `LaunchArgumentWindowType = 1`（窗口模式，避免落到 0=全屏） |

`ExtraGameArguments` 现在只承载用户自己写的「额外参数」，不再塞窗口参数。

## 验证方式

启动一次后看 `%APPDATA%\NLMCL\last-launch.txt`：

```
... --width 1280 --height 720        ← 只有一份，值为所设
... --fullscreen                     ← 仅当勾选全屏
```

## 已知限制

- 游戏内 `options.txt` 里如果记录过 `fullscreen:true`，重置为窗口需要游戏自身处理；
  我们通过参数覆盖，若仍异常可手动把该实例 `options.txt` 的 `fullscreen` 改成 `false`
- 尺寸下限 100（沿用 PCL 逻辑）

## 回归测试

- `LaunchWindowArgsTests.Builds_width_height_fullscreen_and_extra_args`（现在断言窗口参数**不**走命令行）
- `LaunchWindowArgsTests.Zero_size_means_game_default`
- `LaunchWindowArgsTests.Settings_store_round_trips_window_fields`
