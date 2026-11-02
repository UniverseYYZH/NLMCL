# NLMCL 代码阅读指南

> 状态：已采纳
> 日期：2026-10-31
> 适用：想「看得懂、审得动」这个仓库的人（含完全依赖 AI 写代码、自己只做验收的场景）
> 前置：能跑通 `scripts\build.ps1` 与 `scripts\test.ps1`

---

## 0. 为什么读，读多少

AI 生成代码的典型故障不是「编译不过」，而是**「看起来对」**：依赖方向反了、异常被吞了、UI 线程被阻塞了、`Vendor/` 被顺手改了。这些都能通过编译和大部分测试。

所以要建立的是**「这不对」的直觉**，不是背 API。

| 口径 | 行数 | 说明 |
|---|---:|---|
| 全仓源码（含 vendor，不含测试） | 16,671 | 7 个程序集 |
| 其中 PCL vendor | 7,345 | VB 6,455 + C# 890 |
| **我们写的代码** | **9,326** | 含 916 行 Shim |
| 测试 | 6,140 | 当规格文档读 |
| **本指南要求精读** | **≈ 4,600** | 约占全仓 1/4 |

结论：**不需要读完全部**。读完这 4,600 行，你应该拿到三样东西：

1. 一张能默画的**依赖图**；
2. 三条**主动线的调用栈**（扫描 / 安装 / 启动）；
3. 一眼判断「这次 diff 越界了没有」的**判断力**。

> 行数口径：物理行（含空行），与编辑器行号一致。复核命令见文末附录。

---

## 1. 四条纪律

1. **从契约往下读，不从 UI 往上读。** 契约稳定，UI 会变。先读 `NLMCL.Abstractions`，能省掉一半返工。
2. **一次只追一条请求。** 扫描、安装、启动，三条线分开读；混着读必然迷失在 `MainViewModel`。
3. **测试当文档，先看 Arrange。** 断言告诉你「正确行为是什么」，Arrange 告诉你「怎么造出这个场景」。
4. **vendor 只读边界。** `Vendor/ModNet.vb`（1,933 行）不需要读；`PclDownloadService.vb`（145 行）才是你要读的。

---

## 2. 地图：读什么，不读什么

| 程序集 | 文件 | 行数 | 定位 | 读法 |
|---|---:|---:|---|---|
| `NLMCL.Abstractions` | 12 | 706 | 端口与 DTO | **全部精读** |
| `NLMCL.Core` | 20 | 3,286 | 领域与编排 | 精读安装/设置，账号选读 |
| `NLMCL.Core.Pcl` | 9 | 1,131 | C# 防腐层 + vendor | 精读 241 行，vendor 按需 |
| `NLMCL.App.ViewModels` | 4 | 1,671 | 展示逻辑（零 WPF） | 精读 Download/Console，Main 按需 |
| `NLMCL.App` | 17 | 1,713 | WPF + 组合根 | 精读 `App.xaml.cs` 149 行，XAML 只看绑定 |
| `NLMCL.Core.Pcl.Vb` | 23 | 8,164 | VB 适配 + vendor | **只读 4 个适配器（793 行）** |
| `NLMCL.Tests` | 37 | 6,140 | 行为规格 | 按索引查 |

`NLMCL.Core.Pcl.Vb` 的 8,164 行拆开看：vendor 6,455，Shim 916，**真正的适配器只有 793 行**。这就是 vendor 的收益——你只需要读那 793 行。

---

## 3. 八个阅读单元

总时长约 **13 小时**（U0–U7 共 12.5 小时 + 自检 0.5 小时；U8 可选另加 2 小时）。
建议按 U0→U7 顺序，每天 2 小时，一周读完。

### U0 · 依赖图（30 分钟）

打开 7 个项目文件（6 个 `.csproj` + 1 个 `.vbproj`），只看 `ProjectReference`。

| 项目 | 依赖 |
|---|---|
| `NLMCL.Abstractions` | 无 |
| `NLMCL.Core` | Abstractions、MeloongCore.Shared |
| `NLMCL.Core.Pcl` | Abstractions、MeloongCore.Shared |
| `NLMCL.Core.Pcl.Vb` | Abstractions、Core.Pcl、MeloongCore.Shared、MeloongCore.Wpf |
| `NLMCL.App.ViewModels` | Abstractions、Core |
| `NLMCL.App` | 以上全部（组合根） |
| `NLMCL.Tests` | 以上全部 |

**检查点**（不看代码回答）：
- 为什么 `NLMCL.Abstractions` 用 `netstandard2.0`，其他用 `net48`？
- `NLMCL.Core` 引用 `NLMCL.Core.Pcl` 会怎样？为什么这是「好事」？
- `NLMCL.Core` 为什么可以依赖 `third_party/MeloongCore`，却不可以依赖 `NLMCL.Core.Pcl`？
- 如果明天要把 PCL 换成 `CmlLib.Core`，要改哪几个项目？哪一层一行都不用动？

### U1 · 契约层 706 行（2 小时）

按「先核心后外围」的顺序读：

| 文件 | 行数 | 看什么 |
|---|---:|---|
| `Contracts.cs` | 198 | 核心端口与 DTO：版本、安装、启动 |
| `Accounts.cs` | 122 | 账号模型、账号存储、微软认证端口 |
| `Javas.cs` | 89 | Java 运行时模型、探测与安装端口 |
| `Sessions.cs` | 56 | 游戏进程输出、启动会话端口 |
| `VersionLists.cs` | 53 | 版本清单 DTO 与提供者端口 |
| `InstanceSettings.cs` | 50 | 实例级配置 |
| `Downloads.cs` | 38 | 下载端口 |
| `AppSettings.cs` | 30 | 全局配置 |
| `IUiDispatcher.cs` | 26 | UI 线程封送端口 |
| `Networking.cs` | 21 | 本机网络信息端口 |
| `FolderPicker.cs` | 12 | 目录选择端口 |
| `Clipboard.cs` | 11 | 剪贴板端口 |

读法：**只读接口方法签名 + XML 注释 + DTO 字段**，不要读实现（这里也没有实现）。

**检查点**：
- `IDownloadService` 有哪几个方法？为什么它要抽象成端口，而不是直接调用 PCL？
- `IGameLauncher` 与 `IGameSessionLauncher` 的区别是什么？分别给谁用？
- `MinecraftVersion`（这里）与 `McVersion`（PCL）是什么关系？为什么要两个？
- `IUiDispatcher` 存在的原因是什么？没有它会怎样？

**动手**：先别翻答案，打开 `App.xaml.cs` 的 `ConfigureServices`，把每个接口和它的实现连起来。

### U2 · 组合根 149 行（1 小时）

读 `NLMCL.App/App.xaml.cs` 全文。这是整个项目信息密度最高的文件。

**检查点**：
- `PclBootstrap.InitializeOnUiThread()` 为什么必须在任何网络调用之前、且在当前线程执行？（提示：`UiThreadId` 记错会怎样）
- 三个未处理异常处理器各管什么？为什么只有 `DispatcherUnhandledException` 能 `Handled = true`？
- 「换后端只改这一个文件」具体指哪几行？
- `MirroredDownloadService` 为什么包在 `PclDownloadService` 外面，而不是在安装器里做镜像？

### U3 · 扫描链路（1.5 小时）

| 文件 | 行数 | 读法 |
|---|---:|---|
| `NLMCL.Core.Pcl/PclVersionCatalog.cs` | 241 | **精读**，全仓唯一的防腐层 |
| `NLMCL.Core.Pcl/Vendor/McVersion.cs` | 295 | 只读构造函数与公开属性 |
| `NLMCL.App.ViewModels/MainViewModel.cs`（`RefreshAsync`，第 876 行起） | ≈90 | 选读 |
| `NLMCL.Tests/PclVersionCatalogTests.cs` | 189 | 读完再看 |
| `NLMCL.Tests/RealMinecraftDirectoryTests.cs` | 97 | 读完再看 |

**检查点**：
- 从「用户点刷新」到「列表出现」的完整调用栈有哪 5 层？
- `inheritsFrom` 链为什么要限制深度 8？
- 单个版本 JSON 损坏时为什么静默跳过而不是报错？这和 PCL 的容错策略一致吗？
- 目录枚举为什么要包 `Task.Run`？

**动手**：往 `versions/` 里放一个坏 JSON，确认列表照常显示；再删掉 `versions/` 目录，确认不崩。

### U4 · 安装链路（2.5 小时）

| 文件 | 行数 | 读法 |
|---|---:|---|
| `Core/Installing/InstallModels.cs` | 62 | 精读 |
| `Core/Installing/VersionPlanBuilder.cs` | 239 | 精读（`internal`，内部实现） |
| `Core/Installing/VanillaVersionInstaller.cs` | 293 | 精读，主流程 |
| `Core/Installing/CompositeVersionInstaller.cs` | 47 | 精读，看分派逻辑 |
| `Core/Installing/FabricLoaderInstaller.cs` | 288 | 精读 |
| `Core/Installing/MirroredDownloadService.cs` | 125 | 精读 |
| `Core/Installing/MojangMirror.cs` | 57 | 精读，域名改写规则 |
| `Core/Installing/MojangVersionListProvider.cs` | 91 | 精读 |

**检查点**：
- 用 8 步说出「点安装」到「文件落盘」：谁枚举文件、谁决定顺序、谁校验哈希、谁解压 natives？
- 镜像回退在哪一层实现？为什么安装器完全不知道镜像的存在？
- AGENTS.md §2.1a 豁免的边界在哪：**什么可以自写，什么必须复用**？
- `VersionPlanBuilder` 为什么是 `internal`？

**动手**：断网跑一次安装，记录重试次数与错误文案；再恢复网络，确认能续传。

### U5 · 启动链路（2.5 小时）

| 文件 | 行数 | 读法 |
|---|---:|---|
| `Abstractions/Contracts.cs` 中 `LaunchRequest` / `IGameLauncher` | 75 | 精读 |
| `Core.Pcl.Vb/PclGameLauncher.vb` | 397 | 只读两个类的 `Execute` 与命令构建 |
| `Core.Pcl.Vb/PclGameSession.vb` | 201 | 精读，进程输出捕获 |
| `Core/Logging/LogClassifier.cs` | 127 | 精读 |
| `Core/Logging/CrashDetector.cs` | 143 | 精读 |
| `App.ViewModels/LaunchConsoleViewModel.cs` | 352 | 精读 |

**检查点**：
- `LaunchRequest` 的每个字段，最后落到命令行（或环境变量）的哪一处？
- 为什么命令构建留在 VB，而日志分类在 C#？（回答用 §2.3 的语言策略，而不是「习惯」）
- 崩溃判定用了几类信号？为什么退出码单独不够？
- 进程输出是怎么跨线程送到 UI 的？用了哪个端口？

**动手**：把 Java 路径改成一个不存在的 exe，启动一次，观察崩溃报告如何产生、日志如何着色。

### U6 · 设置与路径（1 小时）

| 文件 | 行数 | 读法 |
|---|---:|---|
| `Abstractions/AppSettings.cs` + `Core/Settings/JsonAppSettingsStore.cs` | 30 + 102 | 精读 |
| `Abstractions/InstanceSettings.cs` + `Core/Settings/JsonInstanceSettingsStore.cs` | 50 + 103 | 精读 |
| `Core/AppPaths.cs` | 54 | 精读 |

**检查点**：
- 全局配置与实例配置分别存在哪？谁覆盖谁？
- `EnsureDirectories` 在哪被调用？它失败时应用会怎样？
- 路径拼接哪里可能被「路径穿越」利用？现有代码防住了吗？

### U7 · UI 层（1.5 小时）

| 文件 | 行数 | 读法 |
|---|---:|---|
| `App/App.xaml` | 12 | 精读 |
| `App/MainWindow.xaml` | 497 | **只看 `ItemsSource` / `Command` 绑定** |
| `App.ViewModels/Items.cs` | 135 | 精读，导航模型 |
| `App/Converters.cs` | 36 | 精读 |
| `Tests/MainWindowSmokeTests.cs` | 57 | 精读 |
| `Tests/RenderSnapshotTests.cs` | 301 | 精读，看截图怎么来的 |

**检查点**：
- 新增一个页面要改几处？（提示：枚举、切换、XAML、测试）
- 为什么 ViewModel 不能引用 WPF？违反了会在什么时候暴露？
- 冒烟测试能测出什么、**测不出**什么？

### U8 · 账号（可选，2 小时）

| 文件 | 行数 | 读法 |
|---|---:|---|
| `Abstractions/Accounts.cs` | 122 | 已读 |
| `Core/Accounts/AccountService.cs` | 225 | 精读，离线账号与存储 |
| `Core/Accounts/MicrosoftAuthenticator.cs` | 415 | 精读，设备码流程 |
| `Core/Accounts/OAuthDownloadService.cs` | 85 | 精读，为什么要包一层 |

**检查点**：设备码流程有几步？令牌加密在哪一层？`refresh_token` 失败为什么保留旧账号？

---

## 4. 把测试当文档：索引

| 想了解 | 读这个 |
|---|---|
| 启动参数怎么拼 | `LaunchCommandBuilderTests.cs` (184) |
| 真实实例的端到端行为 | `RealLaunchEndToEndTests.cs` (144)、`RealInstanceLaunchCommandTests.cs` (132) |
| 下载 / 安装流程 | `VanillaVersionInstallerTests.cs` (245)、`FabricLoaderInstallerTests.cs` (317) |
| natives 解压 | `NativeExtractionTests.cs` (302) |
| 账号 / 令牌 / 刷新 | `AccountTests.cs` (197)、`OAuthFlowTests.cs` (181)、`MicrosoftAuthenticatorTests.cs` (217) |
| 崩溃判定与并发刷新 | `CrashAndRefreshTests.cs` (272) |
| ViewModel 行为 | `MainViewModelTests.cs` (179)、`VersionRowClickTests.cs` (152) |
| UI 绑定 / 命令守卫 | `RelayCommandGuardTests.cs` (122) |
| XAML 能不能加载 | `MainWindowSmokeTests.cs` (57) |
| 界面长什么样 | `RenderSnapshotTests.cs` (301) → 产出 `docs/ui-*.png` |

读测试的顺序永远是：**Arrange（造了什么）→ Act（调了什么）→ Assert（断言了什么）**。断言就是需求。

---

## 5. 自检：四道验收题

读完 U0–U7 后，不看代码回答：

1. **依赖题**：有人在 `NLMCL.Core` 里加了 `using NLMCL.Core.Pcl;`，编译会失败吗？为什么？如果没失败，说明哪里出了问题？
2. **链路题**：版本列表是空的。说出从 UI 到磁盘的 3 个可能断点，以及各自的排查方法。
3. **契约题**：要加「快照」功能，先改哪个文件？为什么不能先写实现？
4. **验收题**：把「启动要正常」改写成一条能被测试自动判定的验收标准。

四题全过，你就有资格把审批策略设成 `never`；有 2 题以上卡住，先把对应单元重读一遍。

---

## 6. 盯 AI 改动：七个高危点

AI 的改动会「看起来对」。审 diff 时优先搜这七类：

| # | 高危模式 | 为什么危险 | 怎么查（在 `NLMCL/` 下执行） |
|---|---|---|---|
| 1 | `NLMCL.Core` 里出现 `using NLMCL.Core.Pcl` | 破坏依赖规则 2 | `Get-ChildItem src\NLMCL.Core -Recurse -Filter *.cs \| Select-String 'Core\.Pcl'` |
| 2 | ViewModel 里出现 `System.Windows` | 展示层从此不可单测 | `Get-ChildItem src\NLMCL.App.ViewModels -Filter *.cs \| Select-String 'System\.Windows'` |
| 3 | `catch { }` 或 `catch (Exception) { }` 后继续 | 掩盖失败，故障后移 | `Get-ChildItem src -Recurse -Filter *.cs \| Select-String -Pattern 'catch\s*(\(Exception\))?\s*\{\s*\}'` |
| 4 | `async void`（事件处理器除外） | 异常无法被捕获 | `Get-ChildItem src -Recurse -Filter *.cs \| Select-String 'async void'` |
| 5 | 改动 `Vendor/` 下的文件 | 违反「逐字节一致」 | `git status --short \| Select-String 'Vendor/'` |
| 6 | 新增 UI 页面但没加测试 | 违反工程约定 §7 | 看 diff 里有没有 `*Tests.cs` |
| 7 | `.Result` / `.Wait()` / `Thread.Sleep` 在 UI 路径 | 死锁或卡界面 | `Get-ChildItem src -Recurse -Filter *.cs \| Select-String -CaseSensitive '\.Result\b\|\.Wait\(\|Thread\.Sleep'` |

> 2026-10-31 基线：上述搜索在本仓库的结果**全为 0**。出现非 0，就值得停下来看一眼。

第 5 条最容易被忽略：vendor 文件一旦被「顺手优化」，切分点就对不上了，下次升级 PCL 无法比对。

---

## 7. 进度清单

| 单元 | 内容 | 时长 | 完成 |
|---|---|---:|---|
| U0 | 依赖图 | 0.5h | ☐ |
| U1 | 契约层 706 行 | 2h | ☐ |
| U2 | 组合根 149 行 | 1h | ☐ |
| U3 | 扫描链路 | 1.5h | ☐ |
| U4 | 安装链路 | 2.5h | ☐ |
| U5 | 启动链路 | 2.5h | ☐ |
| U6 | 设置与路径 | 1h | ☐ |
| U7 | UI 层 | 1.5h | ☐ |
| U8 | 账号（可选） | 2h | ☐ |
| — | 自检四题 | 0.5h | ☐ |

---

## 附录：统计口径复核

```powershell
# 每个程序集的文件数与物理行数
Get-ChildItem NLMCL\src -Directory | ForEach-Object {
    $files = Get-ChildItem $_.FullName -Recurse -Include *.cs,*.xaml,*.vb -File |
        Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' }
    $lines = 0
    foreach ($f in $files) {
        $t = [System.IO.File]::ReadAllText($f.FullName)
        $lines += ($t -split "`n").Count - $(if ($t.EndsWith("`n")) { 1 } else { 0 })
    }
    [pscustomobject]@{ Project = $_.Name; Files = $files.Count; Lines = $lines }
} | Sort-Object Lines | Format-Table -AutoSize
```

> vendor 行数 = `Vendor/` 目录下所有文件之和（VB 6,455 + C# 890 = 7,345）；
> 我们写的代码 = 16,671 − 7,345 = 9,326。
