# 修复记录 1：启动与控制台

> 日期：2026-10-30
> 范围：模块 1（启动链路）。安装器、下载页、账号、设置属于后续模块，本次**未动**。
> 结论：编译 0 警告 0 错误；测试 143 → 165，全绿。
> **验收**：用户用工作区外副本（`D:\NLMCL-test\NLMCL.exe`）实机启动纯净 1.20.1，成功进入主菜单。

## 修了什么

### 1. 控制台页第一行日志就崩掉整个启动器

**根因**：`PclGameSession` 的 `Output` / `Exited` 事件来自 `Process.OutputDataReceived`，
运行在线程池线程；`LaunchConsoleViewModel.OnOutput` 直接 `Lines.Add(...)`，
而 `Lines` 已通过 `ItemsSource="{Binding Lines}"` 绑到 WPF 的 `ListCollectionView`。
跨线程改 `SourceCollection` 会抛 `NotSupportedException`，异常在后台线程上无人捕获，
.NET Framework 直接终止进程。`App` 里也没有任何全局异常处理。

**改法**：

- 新增端口 `NLMCL.Abstractions.IUiDispatcher`（`IsOnUiThread` / `Post`），
  实现 `NLMCL.App.Services.WpfUiDispatcher` 用 `Dispatcher.BeginInvoke` 投递。
- `LaunchConsoleViewModel` 注入该端口，`OnOutput` / `OnExited` 只在 UI 线程上改 `Lines`；
  单行渲染失败就地吞掉（不让一行日志带走进程）。
- 参考 [AGENTS.md](../AGENTS.md) 的"ViewModel 零 WPF 依赖"：封送责任放在端口，VM 本身仍不引用 WPF。

### 2. 启动期与后台异常静默退出

- `App.OnStartup` 注册 `DispatcherUnhandledException`（拦下并提示）、
  `AppDomain.UnhandledException`（记日志 + 提示）、`TaskScheduler.UnobservedTaskException`（只记日志）。
- 启动流程包 `try/catch`：`%APPDATA%` 不可写这类错误现在会弹框说明，而不是闪退。
- 新增 `NLMCL.App.Services.CrashReporter`，日志写到 `%APPDATA%\NLMCL\logs\crash-<时间>.log`。

### 3. 实例内存设置从未进入命令行

**根因**：`LaunchRequest.MaximumMemoryMb` 只在 `PclGameLauncher` 里拼进 `last-launch.txt` 的日志；
真正的 `-Xmx` 由 PCL 参数管线从 `PageInstanceSetup.GetRam()` 取，而那是个垫片，
读的键 `LaunchArgumentRam` 全仓库没人写 → 恒 `2048`。

**改法**：`PclLaunchCommandBuilder.BuildCommand` 增加 `RamMb` 参数，
在调用管线前置 `PageInstanceSetup.RamMbOverride`；两个启动器都把 `Request.MaximumMemoryMb` 传进去。
不动 vendor，只改垫片（`Shim/` 是约定的适配位置）。

### 4. 手填 Java 路径时版本号丢失

**根因**：设置里手填 `javaw.exe` 时没有探测环节，`LaunchRequest.JavaVersion` 留空 →
PCL 按默认 Java 17 生成 JVM 参数，给真正的 Java 8 加 `-XX:+UseZGC`，JVM 拒绝启动且窗口一闪而过。

**改法**：新增 `NLMCL.Core.Installing.JavaVersionProbe`，从 JDK 自带的 `release` 文件读
`JAVA_VERSION`（`1.8.0_411` → 8、`17.0.9` → 17），`MainViewModel` 在显式路径分支调用它。

### 5. 控制台启动参数与主界面不一致

`LaunchConsoleViewModel` 原来用 `MainViewModel.PickJava`（无脑取最高版本），
现在与主界面共用 `JavaRequirements.ReadRequiredMajor` + `Pick`，并把 `JavaVersion` 一并传给管线。

### 6. JVM 秒退后界面永远停在"运行中"

`IGameSession` 增加 `ExitCode`（已观测到的退出码）；`PclGameSession` 在构造时就把终态记下来。
VM 订阅事件后补查一次，避免"进程早退了但没人听见，启动按钮从此点不动"。

### 7. 启动前没有解压 natives（`lwjgl.dll` 找不到）

**现象**：游戏进程能起来，Fabric 报

```
A mod crashed on startup!
Caused by: java.lang.UnsatisfiedLinkError: Failed to locate library: lwjgl.dll
    at org.lwjgl.system.Library.loadSystem
```

**根因**：M4 只从 `ModLaunch.vb` 切了「启动参数」（1191–1655），漏了同一文件里
`#Region "解压 Natives"`（1659–1722）——PCL 在构建参数前会把**旧格式**（≤1.18.2，
库节点带 `natives.windows` + `downloads.classifiers`）的 dll 解压到 `<版本>-natives\`。
我们用 PCL 安装的实例里那个目录**是空的**，于是 `${natives_directory}` 指向空目录，
LWJGL 加载不到 `lwjgl.dll`。

**第二种格式**：1.19+ 的版本 JSON 已经没有 `natives` 字段，natives 是**独立库**
（`org.lwjgl:lwjgl:3.3.1:natives-windows`）。PCL 的 `McLaunchNatives` 不认这种
（`IsNatives` 恒为 False），它靠 LWJGL 运行时自己解压；这条路一旦走不通就是同一个报错。

**改法**：

- 新增 `Vendor/ModLaunch.Natives.vb`：从上游 1659–1722 **原样切分**，唯一改动是
  `Private Sub McLaunchNatives` → `Friend`（同程序集调用），函数体一行未改；
  已在 `Vendor/README.md` 登记为第二处可见性调整。
- `PclLaunchCommandBuilder.PrepareNatives`：
  1. 摆好 `McInstanceSelected` / `McFolderSelected`；
  2. **只有存在旧格式 Natives 条目时**才调用 PCL 的 `McLaunchNatives`
     （它结束时会清理"多余文件"，新格式实例里那些是 LWJGL 解压的，不能动）；
  3. 新增 `ExtractModernNatives`：把 `:natives-windows` 独立库里的 dll **平铺**解压到
     同一目录（平铺是因为 dll 之间的依赖按同目录查找）。
- 两个启动器在 `instance.Check()` 之后、构建命令行之前调用。
- 解压失败只记日志、不阻止启动（让游戏自己报错，避免启动器替用户判断）。
- `FixNativesLibraryPath` 随后会把 `-Djava.library.path` 指向这些含 dll 的目录。

回归测试：

- `NativeExtractionTests.Extracts_native_dlls_next_to_the_version`（旧格式）
- `NativeExtractionTests.Extracts_modern_format_natives_flat`（新格式）
- `NativeExtractionTests.Diagnose_real_instance_natives`（真实实例诊断，需环境变量）

### 8. Java 选择没有上界：1.20.1 被塞了 Java 25，JVM 在 native 层崩溃

**现象**：控制台里一切正常，游戏跑到 OpenGL 初始化后突然退出；有时连崩溃报告都写不出来
（`java.io.FileNotFoundException: ... (拒绝访问。)`），看起来像权限问题，其实是 **JVM 自己挂了**。

**根因**：`java-runtime-epsilon` 是 **Java 25**，而版本 JSON 明确要求
`javaVersion.component = java-runtime-gamma`（Java 17）。`JavaRequirements.Pick` 原来的回退是
"不低于要求的最小者"，于是静默选了 25。LWJGL 3.3.1 在 Java 25 上会走已被移除的 JNI 快速路径：

```
# EXCEPTION_ACCESS_VIOLATION (0xc0000005)
# JRE version: OpenJDK 25.0.1
# Problematic frame: v ~BufferBlob::jni_fast_GetLongField
```

日志里早就有预告：`[LWJGL] [ThreadLocalUtil] Unsupported JNI version detected, this may result in a crash.`

**改法**：

- `JavaRequirements.Pick`：精确匹配优先；没有精确匹配时只在 `required .. required+4`
  内回退（17 → 21 实测可用），再新则返回 `null`，由 UI 提示安装对应 Java。
- 新增 `JavaRequirements.Describe`，提示里带上"本机只有 Java 25（不兼容）"，
  用户一眼能看出该装什么。
- 主界面与控制台共用这套规则与提示。

回归测试：

- `JavaRequirementsTests.Refuses_a_much_newer_java`（17 要求 + 只有 25 → 拒绝）
- `JavaRequirementsTests.Allows_a_slightly_newer_java`（17 要求 + 21 → 允许）

### 9. 控制台日志与启动记录

- 控制台日志逐行落盘：`%APPDATA%\NLMCL\logs\console-<时间>.log`（界面只保留 2000 行）。
- 带控制台的启动也写 `%APPDATA%\NLMCL\last-launch.txt`，内容含 Java 路径、Java 版本、
  工作目录、完整命令行、退出码——之前只有主界面启动才写，控制台出问题没法复盘。

### 10. 工作目录用了 `.minecraft` 根，而不是版本目录

**现象**：游戏跑到主菜单前，抛 `EXCEPTION_ACCESS_VIOLATION (0xc0000005)`，
崩溃栈在 `com.elfmcys.yesstevemodel.YesSteveModel.onInitializeClient()`；
日志落在 `.minecraft\logs` 而不是 `versions\<id>\logs`。

**根因**：`ProcessStartInfo.WorkingDirectory` 用的是 `Request.MinecraftDirectory`
（`.minecraft` 根），而 PCL 用的是**版本目录**（`PathIndie`）。
同一个实例、同一条命令行、同样的 mod，只把工作目录改成版本目录，游戏就正常进主菜单；
用 `.minecraft` 根时 ysm 2.6.5 必崩。某些 mod 会按相对路径解析资源/原生库，工作目录错了就炸在 native 层。
附带影响：游戏的 `logs/latest.log` 会跑到 `.minecraft\logs`，排障时找不到。

**改法**：`PclGameLauncher` 与 `PclGameSessionLauncher` 的
`WorkingDirectory` 都改成版本目录（`versionFolder`），与 PCL 一致。

**验证**：会话路径（与界面完全相同）启动真实实例，45 秒未退出、无新 `hs_err`，
`versions\1.20.1-Fabric 0.19.5\logs\latest.log` 正常更新。

### 11. 排查中发现的"假故障"：工作区路径会禁止进程写外部目录

**现象**：exe 明明是新构建（标题栏显示构建时间），但 `%APPDATA%\NLMCL` 下**什么新文件都没有**
（没有 `last-launch.txt`、没有 `logs\console-*.log`），游戏侧也报崩溃报告 `拒绝访问`。

**实测结论**（与本项目代码无关）：

| 位置 | 写 `%APPDATA%` / `%TEMP%` |
|---|---|
| `C:\Users\zack\Documents\deepseek-harness\default-workspace\...\NLMCL.exe` | ❌ `UnauthorizedAccessException` |
| 同一文件复制到 `D:\...` | ✅ 正常 |

用 `csc` 编的 5 行探针程序复现：**放在该工作区目录下的任何 exe 都被限制为只能写工作区**。
因此：

- 在 `default-workspace` 里直接跑 `bin\Debug\net48\NLMCL.exe` 会表现为"存不了配置、写不了日志"，
  并让子进程（游戏）写游戏目录也失败——看起来像启动器 bug，其实是运行位置的限制。
- **调试/交付时把 exe 复制到工作区之外再运行**（例如 `D:\NLMCL-test\`），
  或在发布脚本里把 `artifacts\` 输出到工作区外。

排查用的探针仍然保留：启动时写 `%TEMP%\nlmcl-startup.log`、`%APPDATA%\NLMCL\startup.log`、
exe 同目录 `startup.log` 三份，其中至少一份能落地，并记录每个目标的成功/失败原因。

## 怎么验证

见根目录下本次交接说明；自动化部分：

```powershell
& "$env:LOCALAPPDATA\dsh-dotnet\dotnet.exe" build NLMCL.sln -c Debug
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" `
    tests\NLMCL.Tests\bin\Debug\net48\NLMCL.Tests.dll -parallel none
```

新增回归测试：

- `LaunchConsoleViewModelTests.Output_from_background_thread_is_marshaled_to_the_ui_thread`
- `LaunchConsoleViewModelTests.Console_picks_the_java_the_version_asks_for`
- `LaunchConsoleViewModelTests.Exit_that_happened_before_subscription_is_still_reported`
- `LaunchCommandBuilderTests.Applies_requested_memory_to_xmx`
- `JavaVersionProbeTests.*`

### 12. 两个启动入口统一为会话模式

**现象**：从「本地版本」点「启动游戏」，游戏能跑，但「启动与日志」里**一行日志都没有**，
也没法用那里的「停止」。两个入口各自独立。

**根因**：主界面走 `IGameLauncher`（发射后不管，不捕获 stdout），控制台页走
`IGameSessionLauncher`（捕获输出）。`Console` 只认后者创建的会话。

**改法**：

- `LaunchConsoleViewModel.Attach(IGameSession)`：接管一个已在运行的会话
  （订阅输出/退出、置运行态、补查已退出终态），`StartAsync` 也复用它；
- `MainViewModel` 注入 `IGameSessionLauncher`（可选参数，单测可为 null）：
  有它就走会话式启动，成功后把会话交给 `Console`，状态栏提示「日志见「启动与日志」」；
  游戏已在运行时拒绝重复启动。
- 没有 session launcher 时（老测试/降级）仍走 `IGameLauncher`。

回归测试：`MainViewModelLaunchTests.Main_launch_hands_the_session_to_the_console`。
