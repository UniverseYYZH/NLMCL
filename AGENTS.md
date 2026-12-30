# AGENTS.md

本文件是本项目的工程约定，优先级高于个人偏好。改动架构前先读第 3 节。

---

## 1. 项目

**NLMCL** —— Minecraft Java 版启动器。

- 已从 Python + Flet 重做为 **C# + WPF**，v1.0.0 清单 10 项全部完成，当前测试共 900 个（详见第 6 节）。**交接说明见 `docs/HANDOVER.md`**。
- 目标：复用 PCL 的成熟后端，**前端自研**。
- 旧实现保留在 `legacy/`，是业务逻辑的对照物，迁移完成前不要删除。

## 2. 铁律

### 2.1 禁止重复造轮子

Minecraft 领域的能力**一律复用 PCL 的现成实现**，不自己重写。包括但不限于：

| 能力 | 对应 PCL 实现 |
|---|---|
| HTTP 下载 / 断点续传 / 镜像源 / 重试 | `Modules/Base/ModNet.vb` |
| 版本安装、资源与库下载、进度模型 | `Modules/Minecraft/ModDownload.vb` |
| Fabric / Forge / NeoForge / Quilt 安装 | `Modules/Base/ModLoader.vb` |
| 版本 JSON 解析与继承补全 | `Modules/Minecraft/ModMinecraft.vb` |
| Java 探测、版本判断、运行时安装 | `Modules/Minecraft/ModJava.vb` |
| 启动命令构建、参数替换、natives 解压 | `Modules/Minecraft/ModLaunch.vb` |
| 崩溃分析 | `Modules/Minecraft/ModCrash.vb` |
| 整合包导入 | `Modules/Minecraft/ModModpack.vb` |
| 文件校验 / 安全路径 / 解压 | `Modules/Base/ModValidate.vb` |
| 资源搜索与版本信息 | `Modules/Resource/*.vb` |

新增同类需求时，**先在 PCL 源码里找**；确实没有才自己写，并在 PR 说明原因。

### 2.1a 已批准的豁免清单

以下条目**明确豁免**，可以自行实现，理由与证据见括号内文档：

| 能力 | 为何豁免 | 依据 |
|---|---|---|
| **版本安装编排**（从版本 JSON 枚举文件、下载、校验、落盘、解压 natives） | `ModDownload.vb` 与 `ResourceVersion` / `ResourceProject` / UI 同属一个编译单元，切到方法级也会退回 UI；路径 ① 实测不收敛 | `docs/M3-NOTES.md` §8–§9 |
| **Fabric 安装**（取 meta profile JSON → 落版本 JSON → 下库） | 安装函数在 `Pages\PageDownload\ModDownloadLib.vb`（2072 行 / 16 处窗体引用），且依赖 `ResourceVersion` 与页面上的 `MyListItem`；而 Fabric 的 `profile/json` 本身就是完整版本 JSON，只需三步 | `docs/M4-NOTES.md` §8 |

**Forge / NeoForge 不在此列**：它们要跑安装器 jar 与 processors，属于真正的构建流程，仍需评估是否切 `ModDownloadLib`。

豁免**只覆盖编排层**：底层仍必须复用 PCL 的 `ModNet`（传输）、`McVersion`（识别）、`McInstance`（版本模型）、
`FileChecker`/`CryptographyUtils`（校验）。**不得**另写一套 HTTP、哈希或版本解析。

### 2.2 前端我们自己写

UI 层（主窗口、页面、控件、主题、动效）由本项目自研。可以借鉴 PCL 的 XAML 结构与交互设计，但**不要整页照搬**。

### 2.3 不做 VB.NET → C# 的机械翻译

PCL 是 **VB.NET + WPF + .NET Framework 4.8**，且 `OptionStrict=Off`。机械转换必然产出满屏 `dynamic`/`CType` 硬转。

- **复用 PCL 的代码，就让它留在 VB.NET。**
- 两者共存靠**程序集边界**，不要靠语言转换器。

**但优先找 PCL 的 C# 部分**：作者已把版本识别、Java 探测、启动参数等迁到 `PCLCS`（C# 9 文件 / 835 行）。M2 实测——`McVersion.cs` 可直接原样 vendor，不需要 VB，也不需要转换。
**VB 只在确实没有 C# 实现时才引入**（如 `ModDownload` / `ModLaunch`），届时单独建程序集，不要和 C# 混在同一项目（MSBuild 不支持单项目混语言）。

## 3. 直接使用 PCL 代码

直接使用 PCL 与 PCL 社区版成熟稳定的功能代码，**不需要考虑许可证**——本项目为私人使用，不对外分发。

> 注意：一旦对外发布，此前提不再成立，必须重新评估《PCL 分发有限许可》的约束（命名、主色相、开源、正版劝导等）。

## 4. PCL 源码事实（已实测，勿重复测量）

- 官方仓库：`github.com/Meloong-Git/PCL`（原 `Hex-Dragon/PCL2`）
- 规模：**VB.NET 113 文件 / 43,133 行**；XAML 63 文件 / 6,522 行；C# 9 文件 / 835 行
- 技术栈：`.NET Framework 4.8` + WPF，`OptionExplicit=On`、**`OptionStrict=Off`**、`OptionInfer=On`
- 解决方案含 4 个项目：`Plain Craft Launcher 2`(VB 主程序)、`PCLCS`(C# 小库)、`MeloongCore` / `MeloongCore.Wpf`（**submodule，需单独拉取**）
- `Modules/`：25 文件 / 18,931 行；`Pages/` 与 `Controls/` 为 UI 层
- 448 处 `Handles` 事件绑定

### 抽库友好度（**已更正**，按 `Frm*` 窗体引用实测）

> ⚠️ 早期版本用 `FormMain` / `Page` / `Window` 做符号测量，而 PCL 的窗体类型叫 **`Frm*`**，导致漏检。
> 下表按 `\bFrm[A-Z]\w*` 重新统计（`Modules/` 25 个文件：Frm\* 共 211 处、Page\* 共 111 处）。

| 文件 | Frm* | Page* | 行数 |
|---|---:|---:|---:|
| `ModMain.vb` | 119 | 43 | 1084 |
| `ModLaunch.vb` | 23 | 22 | 2222 |
| `ModModpack.vb` | 11 | 4 | 867 |
| `ModMusic.vb` | 10 | 0 | 348 |
| `ModLoader.vb` | **9** | 0 | 792 |
| `ModJava.vb` | 9 | 5 | 585 |
| `ModBase.vb` | 3 | 0 | 1217 |
| `ModNet.vb` | **0** | **0** | 1934 |

**`ModNet.vb` 自身干净，但它在第 1312 行 `Inherits LoaderBase`，而 `LoaderBase` 定义在 `ModLoader.vb`（9 处窗体引用）。**
`LoaderBase` 直接读写 `FrmSpeedLeft`（下载速度面板）与 `Settings`（全局单例，定义在 `ModMain.vb`）。
→ **下载栈不是一个可独立抽取的单元**，实测与三条可选路径见 `docs/M3-NOTES.md`。

### 已有的解耦缝（重要）

- **UI 线程闸口已抽象**：`ModBase.RunInUi` / `RunInUiWait` / `RunInNewThread`，Modules 内 93 处调用，裸 `Dispatcher` 仅 16 处 → 替换这 3 个函数即可与 WPF 调度器脱钩。
- `ModEvent.vb` 是 **XAML 附加属性事件系统**，属前端，**不是**后端事件总线。
- `ModMain.vb` 是全局状态 + 导航的上帝对象，**接入时不要整块搬进 Core**，按职责拆分。

## 5. 已采纳架构（详见 `docs/ARCHITECTURE.md`）

**分层单体 + 端口/适配器 + MVVM**，程序集之间依赖只能向下：

```
NLMCL.App (WPF 视图 + 组合根)        C# / net48
   └─ NLMCL.App.ViewModels (零 WPF)  C# / net48
        └─ NLMCL.Core (领域与编排)    C# / net48
             └─ NLMCL.Abstractions   C# / netstandard2.0   ← 稳定契约
                   ▲                    ▲
   NLMCL.Core.Pcl (PCL 的 C# 部分)      │  C# / net48      ← vendor McVersion 等
   NLMCL.Core.Pcl.Vb (PCL 的 VB 部分)   │  VB / net48      ← vendor ModNet/Loader + Shim
```

三条不可违反的依赖规则：

1. 依赖只能向下，反向引用一律 review 打回。
2. **`NLMCL.Core` 永不引用 `NLMCL.Core.Pcl`**，只认接口，实现在组合根注入。
3. 只有 `NLMCL.App/App.xaml.cs` 知道具体实现是谁。

技术选型：WPF + CommunityToolkit.Mvvm 8 + Microsoft.Extensions.DependencyInjection 8 + xUnit 2.9；
中央包管理（`Directory.Packages.props`）、`Nullable=enable`、`LangVersion=12`。

## 6. 当前进度

> 2026-12-30 在代码基线 `9932761` 上运行 `scripts\test.ps1`，Debug 和 Release 完整套件实测各 **900 个，891 通过、0 失败、9 跳过**，退出码均为 0。跳过的 9 个集成用例需要真机环境，见 `docs/FIX-32-ACCEPTANCE-FIXES.md`。每次改动后跑一遍。

| 里程碑 | 内容 | 状态 |
|---|---|---|
| M1 | 分层骨架、契约、MVVM、DI、测试、可运行壳 | ✅ |
| M2 | `PclVersionCatalog` 接入真实版本扫描（vendor `McVersion.cs`，零 VB） | ✅ |
| M3-A | 下载栈接入：VB 程序集 + `IDownloadService` ← `ModNet` | ✅ |
| M3-B1 | 按行号原样切出 `McInstance`，`Settings` 支持实例级键 | ✅ |
| M3-B2 | 安装编排 `VanillaVersionInstaller`（§2.1a 豁免） | ✅ |
| M4 / M4.5 / M4.6 | 启动、控制台、崩溃判定 | ✅ |
| **M4.7** | **Java 运行时自动下载**（按版本声明的 component 拉 Mojang JRE） | ✅ `docs/FIX-4-JAVA.md` |
| M5-A~D | 离线账号、微软登录后端、DPAPI、静默续期 | ✅ 微软真机验证需 client id |
| **M5-E** | **外置登录**（MUA 联合认证 / authlib-injector / Yggdrasil） | ✅ `docs/FIX-7-EXTERNAL.md` |
| M6-A | 实例设置（内存 / Java / 额外参数） | ✅ |
| M6-B1 | 联机直连 + 常用服务器快捷入口（方块宁理三线路） | ✅ `docs/MULTIPLAYER.md`、`docs/FIX-16-SERVERS.md` |
| **M6-B2** | 联机扫描 + Server List Ping + 二维码分享 | ✅ `docs/FIX-15-LAN.md`、`docs/FIX-86-LAN-QR.md` |
| **M6-C1** | 实例快照（saves / config / options.txt） | ✅ `docs/FIX-8-SNAPSHOT.md` |
| **M6-C2** | 整合包导入（Modrinth `.mrpack` + CurseForge `.zip`） | ✅ `docs/FIX-13-MODPACK.md`、`docs/FIX-88-CURSEFORGE-MODPACK.md` |
| **M6-C3** | 皮肤（3D 预览 + 拖动旋转 + 侧栏账号头像 + 离线本地 PNG） | ✅ `docs/FIX-14-SKIN.md` |
| **M6-C4** | 主题与缩放 | ✅ 浅色/深色/跟随系统 + 双档缩放 `docs/FIX-9-SETTINGS.md` |
| **M7+** | 下载页：加载器版本列表、已安装标记、并发下载 | ✅ `docs/FIX-10-DOWNLOAD.md` |
| **M8** | **下载镜像**：BMCLAPI（Mojang / Fabric meta / Fabric maven / Forge maven） | ✅ `docs/FIX-5-MIRROR.md` |
| **M9** | **Forge / NeoForge 安装**（官方安装器 + 预置库） | ✅ `docs/FIX-12-LOADERS.md` |
| **M11** | **在线资源**（Modrinth 搜索安装四类资源 + 中文翻译兜底） | ✅ `docs/FIX-11-RESOURCES.md` |
| **M12** | **Mod 管理**（列表 / 启用禁用 / 删除 / Modrinth 更新检查） | ✅ `docs/FIX-17-MODS.md` |
| **M13** | **版本修复**（缺客户端 JAR / 库时从镜像补齐） | ✅ `docs/FIX-18-REPAIR.md` |
| **M14** | **崩溃分析**（崩溃报告/latest.log 特征匹配 + 可疑模组） | ✅ `docs/FIX-19-CRASH.md` |
| **M15** | **实例管理**（重命名 / 复制 / 删除，含 JSON id 同步） | ✅ `docs/FIX-21-INSTANCE-MANAGEMENT.md` |
| **M16** | **启动卡住检测**（60 秒无输出给出提示） | ✅ `docs/FIX-22-STARTUP-WATCHDOG.md` |
| **M17** | **首次使用引导**（目录 → Java → 登录） | ✅ `docs/FIX-23-FIRST-RUN-WIZARD.md` |
| **M18** | **多账号**（本地保存多个账号，一键切换/移除） | ✅ `docs/FIX-24-MULTI-ACCOUNT.md` |
| **M19** | **窗口设置**（分辨率 / 全屏，接入启动参数） | ✅ `docs/FIX-25-WINDOW-SETTINGS.md` |
| **M20** | **私有仓库 + CI**（GitHub Actions 首跑并修复 JLW 缺失） | ✅ `docs/FIX-26-CI.md` |
| **M21** | **SRV 解析**（服务器真实端口，诊断不再误判） | ✅ `docs/FIX-27-SRV.md` |
| **M22** | **服务器档案**（多地址挑优 + 一键进大厅） | ✅ `docs/FIX-28-SERVER-PROFILE.md` |
| **M23** | **进模组服 + 重启游戏**（自动装 MC/加载器/AutoModpack） | ✅ `docs/FIX-29-MODDED-JOIN.md` |
| **M24** | **验收反馈修复**（JLW 分支 / 实例匹配 / SRV 防环） | ✅ 本次提交 |
| M10-A | 单文件发布（Costura.Fody） | ✅ |
| **M10-B** | CI（GitHub Actions） | ✅ 已推私有仓库并跑通（`docs/FIX-26-CI.md`） |
| M10-C | 代码签名 | ❌ 待办 |

> 对照上游 v1.0.0 的功能清单（10 项），**10 项全部完成**：扫描启动、原版+Fabric+Forge+NeoForge、
> Java 运行时、账号（离线/微软/外置）、联机直连、快照、主题与缩放、皮肤、联机扫描
> （外加清单外的在线资源、整合包、局域网二维码分享）。
>
> 已知待办（非清单内）：整合包下载速度、
> 在线资源最终应 vendor PCL 的 `Modules/Resource`（见 `docs/FIX-11-RESOURCES.md`）。


## 7. 工程约定

- **不要提交 `pcl_src/`**——第三方源码，仅作只读参考，已在 `.gitignore`。
- `third_party/MeloongCore` 是 **Apache-2.0** 的公开依赖，按上游原样 vendor，**不要改它的源码**；其构建配置由 `third_party/Directory.Build.*` 与主仓库隔离。
- `src/NLMCL.Core.Pcl.Vb` 是 **VB.NET 程序集**，承载 PCL 的下载栈（`ModBase`/`ModNet`/`ModLoader`/`McInstance`）。**只允许在这里写 VB**。`Vendor/` 下的文件必须与上游保持**内容一致**：未切分的逐字节相同，切分的逐字相同（切分点记录在 `Vendor/README.md`）；所有适配改动只写在 `Shim/` 与顶层适配器里。
- 分析产物统一放 `analysis/`，不要混入源码树。
- 含 PCL 来源代码的文件，文件头必须标注来源。
- 构建：`dotnet build`（SDK 8+，无需 Visual Studio）。测试：`scripts\test.ps1`。
- 测试统一走 xunit 控制台 runner——net48 + SDK 风格项目下 VSTest 适配器会加载失败。
- 新增 UI 页面必须同时补 ViewModel 测试；新增 XAML 必须能通过 `MainWindowSmokeTests` 同级的冒烟测试。

## 8. 已决与待决

已决：
- [x] 直接使用 PCL 代码（私人使用，见第 3 节）
- [x] 语言策略：**优先 vendor PCL 已有的 C#**；仅在没有 C# 实现时才引入 VB，且 VB 单独成程序集
- [x] 前端：WPF + MVVM
- [x] 目标框架：net48（受 PCL WPF 与后续 VB 模块约束）
- [x] 依赖注入：Microsoft.Extensions.DependencyInjection
- [x] UI 视觉快照：已落地（`RenderSnapshotTests` 端到端出图，无需桌面）
- [x] MeloongCore 已按 **Apache-2.0** vendor 进 `third_party/`（不再用垫片顶替其类型）

待决：
- [x] 联机扫描的**二维码分享**（已用 QRCoder 接入）
- [x] CurseForge 整合包导入：资源搜索 / 单文件安装 / `.zip` 整合包导入已接入（mcim + cfwidget）
- [ ] 整合包下载速度（用户暂缓）：候选方案见 `docs/FIX-13-MODPACK.md`
- [x] 字节进度接入：PCL `LoaderDownload` + 资源/整合包已显示 MB/MB（`docs/FIX-89`）
- [x] CurseForge 更新检查：fingerprint + mcim exactMatches（`docs/FIX-90-CURSEFORGE-UPDATE.md`）
- [x] 仓库上传策略：已推送到私有仓库 `ZackWatts1145/NLMCL-CSharp`（见 `docs/FIX-26-CI.md`）
- [ ] `legacy/` 的 Python 逻辑何时归档（迁移已完成对照，暂不删除）


