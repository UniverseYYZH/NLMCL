# 迁移映射：Python/Flet → C#/WPF + PCL

> 上游源码：`legacy/`（来自 [UniverseYYZH/NLMCL](https://github.com/UniverseYYZH/NLMCL)，main 分支快照）
> 规模：**37 个业务文件 / 13,448 行**；18 个测试文件 / 1,946 行
> 目的：把每一行 Python 归到一个明确去向，避免迁移时"边看边决定"

---

## 1. 总体结论

13,448 行**不是**都要搬。按去向分三桶：

| 去向 | 文件 | 行数 | 占比 | 说明 |
|---|---:|---:|---:|---|
| **A. 被 PCL 取代（直接删除，不迁移）** | 7 | 1,609 | 12% | 已有更成熟的实现，按 §2.1 禁止重造 |
| **B. 自有业务（迁移为 C#）** | 14 | 2,924 | 22% | PCL 没有的能力，是我们的资产 |
| **C. UI 重写（XAML + ViewModel）** | 16 | 8,915 | 66% | 前端自研，按新设计语言重写 |
| 合计 | 37 | 13,448 | 100% | |

**关键收益：约 1,600 行不需要写，反而换来更强的实现**（多线程下载、传输层重试、文件校验）。

---

## 2. A 桶：被 PCL 取代（删除）

| Python 模块 | 行数 |→ 由谁接替 | 备注 |
|---|---:|---|---|
| `game_launcher.py` | 407 | `ModLaunch.vb`（启动命令构建、参数替换、natives） | PCL 的 natives 处理更完整，且含正版劝导 |
| `version_downloader.py` | 355 | `ModDownload.vb` + `ModNet.vb` | PCL **默认 3 线程并发下载 + 429 退避重试**，比现在单线程更快 |
| `microsoft_auth.py` | 326 | `ModLaunch.vb`（微软登录链路） | 设备码流程 PCL 已实现 |
| `java_runtime.py` | 268 | `ModJava.vb` | Java 探测与运行时安装 |
| `version_scanner.py` | 190 | `PCLCS/McVersion.cs`（**已是 C#**）+ 自有目录遍历 | M2 已完成，见 `PclVersionCatalog` |
| `launcher_core.py` | 48 | 丢弃 | 早期原型，已被正式模块取代 |
| `utils.py` | 15 | 丢弃 | 旧的日志辅助 |

> 注意：`download_throttle.py` **不在**此桶。PCL 只做并发与重试，**没有限速功能**，见 B 桶。

## 3. B 桶：自有业务（迁移为 C#）

这些是 PCL **没有**的能力，也是 NLMCL 与 PCL 的差异点。

| Python 模块 | 行数 | 目标位置 | 里程碑 |
|---|---:|---|---|
| `launch_controller.py` | 437 | `Core/Launching/MultiInstanceController` | M4 |
| `mod_import.py` | 355 | `Core/Importing/*`（jar/mrpack 解析自有；**加载器安装调 PCL** `ModLoader`） | M5 |
| `lan_scan.py` | 316 | `Core/Lan/LanScanner`（UDP 广播 + Server List Ping + 二维码） | M4 |
| `account_manager.py` | 293 | `Core/Accounts/AccountStore` | M5 |
| `version_details.py` | 281 | `Core/Versions/VersionDetailsScanner` | M2 |
| `skin_manager.py` | 270 | `Core/Skins/SkinStore`（Pillow 2D 头像 → `System.Drawing` 或 SkiaSharp） | M5 |
| `launch_settings.py` | 237 | `Core/Settings/LaunchSettings` | M2 |
| `snapshot_manager.py` | 207 | `Core/Snapshots/SnapshotStore` | M5 |
| `multiplayer.py` | 152 | `Core/Lan/LanProtocol` | M4 |
| `log_tags.py` | 92 | `Core/Logging/LogClassifier` | M4 |
| `java_bindings.py` | 85 | `Core/Instances/JavaBindings` | M5 |
| `app_settings.py` | 79 | `Core/Settings/AppSettings` | M2 |
| `instance_registry.py` | 72 | `Core/Instances/InstanceRegistry` | M5 |
| `download_throttle.py` | 48 | `Core/Downloads/SpeedLimiter`（PCL 无限速，需自建；或 M3 时评估是否值得） | M3 |

## 4. C 桶：UI 重写（XAML + ViewModel）

前端自研，但**功能与交互以 legacy 为准**。

| Python 模块 | 行数 | 目标 WPF | 里程碑 |
|---|---:|---|---|
| `main.py` | 1659 | `MainWindow` + `ShellViewModel` + `VersionListView` | M2 |
| `download_ui.py` | 1244 | `DownloadDialog` | M3 |
| `launch_console_ui.py` | 953 | `LaunchConsoleView` | M4 |
| `account_ui.py` | 835 | `AccountDialog` | M5 |
| `version_details_ui.py` | 667 | `VersionDetailsDialog` | M2 |
| `multiplayer_ui.py` | 560 | `MultiplayerView` | M4 |
| `launch_settings_ui.py` | 486 | `LaunchSettingsDialog` | M4 |
| `settings_ui.py` | 486 | `SettingsView` | M5 |
| `lan_scan_ui.py` | 485 | `LanScanView` | M4 |
| `snapshot_ui.py` | 409 | `SnapshotView` | M5 |
| `skin_ui.py` | 338 | `SkinDialog` | M5 |
| `import_ui.py` | 333 | `ImportDialog` | M5 |
| `theme_manager.py` | 193 | `ThemeService`（切换 `ResourceDictionary`，替代"改写模块全局变量"的取巧做法） | M2 |
| `drop_support.py` | 172 | `NLMCL.Platform/Win32FileDrop`（`DragAcceptFiles` + `WM_DROPFILES`） | M3 |
| `ui_theme.py` | 52 | `Themes/Design.xaml`（颜色令牌见附录） | M2 |
| `ui_helpers.py` | 43 | `ValueConverters` / `Formatters` | M2 |

## 5. 建议迁移顺序

按依赖与可见收益排序，每一步都能独立验收：

1. **M2-1 设计令牌**：把 `ui_theme.py` 的调色板搬进 `Themes/Design.xaml`，`ThemeService` 支持主题切换。
2. **M2-2 版本列表**：`PclVersionCatalog` 接 `ModMinecraft` → 版本列表 + 详情（吃掉 A 桶 `version_scanner.py`，迁移 B 桶 `version_details.py`、`launch_settings.py`、`app_settings.py`）。
3. **M3 下载**：`IVersionInstaller` ← `ModDownload`；进度契约已定义（`InstallProgress` 要求 0–100 单调），正好替代 `version_downloader.py` 里那段"文件数进度重映射"的补丁式代码。
4. **M4 启动与联机**：`IGameLauncher` ← `ModLaunch`；`launch_controller` 迁 C#；`log_tags` 迁 C#；局域网两块（PCL 完全没有）。
5. **M5 账号 / 实例 / 快照 / 皮肤 / 导入**：自有业务收尾。

## 6. 测试对照

legacy 有 18 个测试模块，是**行为规范**，迁移时逐条对照转成 xUnit：

```
account_manager  app_settings  core  download_ui  game_launcher  import
java_runtime     lan_scan      launch_controller  launch_settings  log_tags
multiplayer      skin          snapshot           theme
version_details  version_downloader  version_scanner
```

注意：
- `test_game_launcher` / `test_version_scanner` / `test_version_downloader` / `test_java_runtime` 对应的**实现会被 PCL 取代**，这些测试不再需要移植——改为对适配层做"契约测试"（同一个 `IVersionCatalog` 接口，输入固定 `.minecraft` 夹具，断言输出）。
- 其余 14 个测试应当**一比一**转成 C# 测试，它们覆盖的正是 B 桶自有业务。

## 7. 迁移时的坑（来自上游代码实测）

1. **`main.py` 是上帝对象**（1659 行，33 个方法挤在 `VersionBrowser` 里）。目标不是照搬，而是拆成 `ShellViewModel` + 每页一个 VM。上游那个"手动挂载视图 + 递归缩放控件树"的做法在 WPF 里不需要——WPF 自带 DPI 感知与布局系统，`main.py` 里那套手工缩放（约 200 行）**整段删除**。
2. **`theme_manager.py` 靠改写模块全局变量换肤**。WPF 用 `ResourceDictionary` 替换即可，不要复刻这个副作用式设计。
3. **`download_throttle.py` 靠 monkey-patch `urllib3` 限速**。若改用 PCL 的 `ModNet`，这是另一套传输层，需要重新实现限速（PCL 只在 `NetRequestBase` 层做重试）。
4. **`drop_support.py` 用 ctypes 子类化 WndProc**。WPF 有原生 `AllowDrop` + `DragOver`/`Drop` 事件，整段 172 行可删，换成 10 行事件处理。
5. **进度语义**：Python 版把 `minecraft_launcher_lib` 的"文件个数进度"重映射成 0–100。改用 PCL 后进度粒度不同，`InstallProgress` 契约要求单调不减，适配时要在边界处做归一化。

## 附录：设计令牌（来自 `ui_theme.py`，已用于当前 WPF 主题）

| 令牌 | 值 | 用途 |
|---|---|---|
| BG | `#F4F6F1` | 窗口底色（浅纸感） |
| CARD | `#FFFFFF` | 卡片 |
| SURFACE | `#F8FAF7` | 次级面 |
| BORDER | `#E4E9E2` | 描边 |
| TEXT | `#17231B` | 主文字 |
| MUTED | `#68776D` | 次文字 |
| FAINT | `#96A29A` | 弱文字 |
| PRIMARY | `#2F6B4F` | 主色 |
| PRIMARY_SOFT | `#E8F1EA` | 主色底 |
| SIDEBAR_BG | `#173B2B` | 侧栏 |
| SIDEBAR_ACTIVE | `#285A41` | 选中项 |
| SIDEBAR_TEXT | `#F4FAF6` | 侧栏文字 |
| SIDEBAR_MUTED | `#9DB5A6` | 侧栏次文字 |
| AMBER / BG / BORDER | `#966000` / `#FFF6E2` / `#EFDDB5` | 警示（缺 JAR 等） |
| SNAPSHOT / BG | `#A85F00` / `#FFF1DA` | 快照徽章 |
| OLD / BG | `#5D6B61` / `#EFF2EE` | 旧版本徽章 |
| ERROR / BG / BORDER | `#B42318` / `#FEF3F2` / `#F3C7C3` | 错误 |
