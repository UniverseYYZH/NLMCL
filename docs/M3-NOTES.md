# M3 调研记录：为什么"直接搬下载器"卡住了

> 结论先行：**M3 不能按"复制 `ModDownload.vb` 就能跑"的方式完成。**
> 不是代码量问题，是 PCL 的 `LoaderBase`（异步任务框架）与窗体、全局设置三者互相咬合。

---

## 1. 更正一条此前写错的测量

AGENTS.md §4 原先写「`ModLoader.vb` / `ModNet.vb` 零 UI 依赖，可直接抽库」。**这条是错的。**

原因：测量时用的符号是 `FormMain`、`Page`、`Window`、`Application.`，而 PCL 的窗体类型叫 **`Frm*`**（`FrmMain`、`FrmSpeedLeft`、`FrmDownload`…）。用错前缀导致漏检。

重新按 `\bFrm[A-Z]\w*` 统计 `Modules/` 全部 25 个文件：

| 文件 | Frm* | Page* | 行数 |
|---|---:|---:|---:|
| `ModMain.vb` | 119 | 43 | 1084 |
| `ModLaunch.vb` | 23 | 22 | 2222 |
| `ModModpack.vb` | 11 | 4 | 867 |
| `LocalResourceLoaders.vb` | 10 | 9 | 346 |
| `ModMusic.vb` | 10 | 0 | 348 |
| `ModLoader.vb` | **9** | 0 | 792 |
| `ModJava.vb` | 9 | 5 | 585 |
| `ModSecret.vb` | 6 | 0 | 204 |
| `ModWatcher.vb` | 5 | 0 | 395 |
| `ModEvent.vb` | 4 | 19 | 447 |
| `ModBase.vb` | 3 | 0 | 1217 |
| `ModCrash.vb` | 1 | 1 | 1123 |

合计 **Frm\* 211 处、Page\* 111 处**。

`ModNet.vb` 确实一处都没有——但它的 `Inherits LoaderBase` 在第 1312 行，而 `LoaderBase` 的定义就在 `ModLoader.vb` 第 7 行。

## 2. 依赖链（实测，不是推测）

```
ModNet.vb（下载，纯净）
   └─ Inherits LoaderBase
        └─ ModLoader.vb:7
             ├─ FrmSpeedLeft   ← 下载速度面板，9 处
             ├─ FrmMain        ← 主窗口
             └─ Settings       ← 全局单例，定义在 ModMain.vb（上帝对象）
                  ├─ ToolDownloadThread
                  ├─ ToolDownloadSpeed
                  └─ SystemDebugSkipCopy
```

**下载框架的进度上报直接绑在窗体上**，这就是"看起来零 UI 依赖、一编译就崩"的根因。

## 3. 已完成的部分（可复用）

| 成果 | 状态 |
|---|---|
| `third_party/MeloongCore`（Apache-2.0） | ✅ 已 vendor，`Shared`(netstandard2.0) + `Wpf`(net48) 均编译通过 |
| 第三方目录构建隔离（`third_party/Directory.Build.*`） | ✅ 关闭中央包管理、LangVersion 降到 12 |
| PCL 的项目级 `Imports` 清单 | ✅ 已提取，见 `src/NLMCL.Core.Pcl.Vb/NLMCL.Core.Pcl.Vb.vbproj` |
| `ModBase` / `ModNet` / `ModLoader` 逐字节复制 | ✅ 已就位（挂起工程中） |
| `ILoadingTrigger` 等 UI 泄漏类型的垫片 | ✅ `Shim/LoadingShim.vb` |
| 缺口精确定位 | ✅ 4 个符号：`FrmMain` `FrmSpeedLeft` `Settings` `GetIdentify` |

## 4. 三条可选路径

### A. 补空壳窗体 + 自建 Settings（最省事，但偏离上游）

- 伪造 `FrmMain` / `FrmSpeedLeft` 两个空类，`Settings` 用 JSON 文件实现
- 不动 PCL 源码，日后仍可 diff
- 风险：`LoaderBase` 对这两个窗体的调用语义（进度、取消、限速）必须猜得准，否则行为静默偏离
- 预估：**1–2 周**（含行为验证）

### B. 给 PCL 的加载/网络层做一次真正的无 UI 化改造

- 把 `LoaderBase` 里的 `FrmSpeedLeft` 调用抽成 `IProgressSink`，把 `Settings` 抽成 `ISettings`
- 干净、可长期维护，是"多人协作"的正确方向
- 代价：**修改 vendor 代码**，从此无法与上游逐字节比对，每次上游更新都要手工合并
- 预估：**3–5 周**（ModLoader 792 + ModNet 1934 + ModBase 1217 的调用点梳理）

### C. 换掉"复用 PCL 下载器"这个前提

- 承认 PCL 的下载栈不可拆，转而只复用**已经 C# 化**的部分（`PCLCS`）
- 下载/安装自己实现（~800 行：清单解析、资源与库、断点、校验、镜像）
- 优点：无 VB、无窗体依赖、可控；缺点：**违反 AGENTS.md §2.1**
- 预估：**2–3 周**

## 5. 建议

先做 **A** 拿到可运行的 M3（下载能跑），同时把 **B** 作为"是否长期跟随上游"的决策项挂起。
不建议 C——它推翻了"禁止重复造轮子"这条铁律，而这条铁律是本项目重构的出发点。

---

## 6. 执行结果（已采纳 A，M3-A 完成）

### 6.1 编译收敛过程

| 轮次 | 错误数 | 补了什么 |
|---|---:|---|
| 1 | 98 | — |
| 2 | 44 | 项目级 `Imports`（22 条）+ `ModLoader.vb`（含 `LoaderBase`） |
| 3 | 16 | vendor `third_party/MeloongCore`（Apache-2.0） |
| 4 | 72 | `LoadingShim`（`ILoadingTrigger`/`MyLoadingState`）——**错误数上升是假象**，前几轮的类型错误掩盖了"未声明" |
| 5 | 40 | `SettingsShim` + `UiStubs`（`FormMain` 改为继承 `Window`）+ `SecretShim` |
| 6 | 26 | `System.Xaml` 引用 + `MyMsgBox`/`Hint`/`Telemetry`/`McFolderList`/`SettingService` |
| 7 | 6 | 签名对齐（`MyMsgBox(Msg, Title)`、`Telemetry(name, ParamArray)`） |
| 8 | **0** | `My.Resources` 垫片 |

### 6.2 产出

- `NLMCL.Core.Pcl.Vb.dll`（153 KB）= PCL 的 `ModBase` + `ModNet` + `ModLoader` + 5 个垫片文件
- `PclDownloadService` 实现 `IDownloadService`（`NetDownloadByClient` / `NetRequestByClient`）
- 3 个测试用**本地 HttpListener** 验证真实下载（不访问外网）

### 6.3 垫片清单（全部在 `Shim/`，Vendor 未改动一行）

| 文件 | 顶替上游什么 |
|---|---|
| `LoadingShim.vb` | `Controls/MyLoading.xaml.vb` 里的 `ILoadingTrigger` / `MyLoadingState` |
| `SettingsShim.vb` | `ModMain` 的 `Settings`（JSON 落盘，6 个键）+ `GetIdentify` |
| `UiStubs.vb` | `FormMain`（继承 `Window`）、`FrmSpeedLeft`、`McFolderList`、`MyMsgBox`、`Hint`、`Telemetry`、`SettingService` |
| `SecretShim.vb` | `ModSecret` 的 `SecretCdnSign` / `SecretHeadersSign` / `RequestTaskTempFolder` |
| `MyResourcesShim.vb` | VB 自动生成的 `My.Resources` |

**已记录的行为偏离**：User-Agent 改为 `NLMCL/{version}`（不再冒充 PCL），Referer 不再指向 PCL 服务器，`Telemetry` 一律丢弃。

### 6.4 M3-B 还缺什么

安装编排需要 `ModDownload.vb`（1389 行）+ `McInstance`（在 `ModMinecraft.vb`，2154 行、9 处窗体引用）。
`McInstance` 依赖 `ModMain` 的缓存与 `Pcl` 目录约定，会是下一轮的主要工作量。

---

## 7. M3-B 实测：`McInstance` 不可分离

### 7.1 试了什么

按 M3-A 同样的套路，把三个文件搬进 `Vendor/` 再编译：

| 文件 | 行数 | 结果 |
|---|---:|---|
| `ModValidate.vb` | 425 | ✅ 独立编译通过，**但它是表单校验**（`ValidateRegex` / `ValidateNullable`），与文件校验无关 → 已移除 |
| `ModDownload.vb` | 1389 | ❌ 依赖 `McInstance` |
| `ModMinecraft.vb` | 2154 | ❌ **138 个错误，且在增长** |

### 7.2 为什么是 138 且会继续涨

`McInstance` 这个类**没有独立文件**，它躺在 `ModMinecraft.vb` 里，而同一个文件还包含整个模块级功能：
版本列表、登录（`McLoginLoader`）、下载页跳转（`PageDownloadResourceDetail`）、资源项目（`ResourceProject`）、
动画开关（`AniControlEnabled`）、配置（`Configs`）、`MyMsgBox(..., IsWarn)` 重载、`My.Resources` 取图标……

换句话说：**想要 `McInstance`，就得把整个 ModMinecraft 搬进来；而 ModMinecraft 就是半个应用。**

### 7.3 一个副产品发现

`FileChecker`（哈希/大小校验）**不在 PCL 的 VB 代码里**，它在 MeloongCore 的 `Shared/Utils/FileUtils.cs`。
也就是说校验能力我们早就有，而且是 C#。

### 7.4 现在的状态（绿）

`Vendor/` 只保留三个真正干净的模块，全部与上游逐字节一致：

```
ModBase.vb   66 KB   Loader 框架 / RunInUi / 线程工具
ModNet.vb    93 KB   HTTP 下载 / 镜像 / 重试 / 429 退避
ModLoader.vb 37 KB   LoaderBase / LoaderTask + 加载器安装
```

构建 **0 警告 0 错误**，测试 **19 个全绿**。

### 7.5 两条可走的路（需要决策）

**B1 · 机械拆分 `McInstance`**
把 `McInstance` 类从 `ModMinecraft.vb` **原样**切到新文件（内容逐字不变，只是分文件），其余仍留在原文件。
- 优点：之后 `ModDownload.vb` 大概率能进，安装流程真正复用 PCL
- 代价：`Vendor/` 不再是"逐字节复制"而是"逐字切分"，需单独记录切分点
- 预估：**1–2 周**（拆分 + 补 `PathMc` / `ReadIni` / `JsonVersion` 等十来处垫片）

**B2 · 写约 250 行 C# 安装编排器**
复用已有的 `ModNet`（下载）、`McVersion`（版本识别）、`FileChecker`（校验），只自己写"从版本 JSON 枚举要下哪些文件"这一层。
- 优点：完全自主、无 VB 侵入、与 M2 天然衔接
- 代价：这段编排在 `ModDownload.DlClientFix` 里其实有，等于**部分重造**（需在 §2.1 下显式豁免）
- 预估：**1–2 周**

两条路代价相当，区别在"要不要继续贴着上游走"。

---

## 8. 执行结果（B1 已采纳）：`McInstance` 切出来了，但 `ModDownload` 仍不到位

### 8.1 切分做成了

`McInstance` 从 `ModMinecraft.vb` 原样切出，**主体 650 行与上游逐字一致**（脚本校验通过），
另附 `McInstanceCardType` 枚举 10 行。文件头部记录原始行号（218–867 / 1348–1357）。

补的垫片：
| 需求 | 处理 |
|---|---|
| `Settings.Get/Set/HasSaved` 的 `Instance:=Me` 参数 | 重构 `SettingsShim`：从 Module 改为**类实例 + 模块字段**（因为要嵌套 `Sources` 枚举），支持实例级键 |
| `Settings.Entries` / `Settings.Sources` | 同上，`SettingEntry` 带 `Source` + `ValueCache` |
| `McFolderSelected` | 可写全局，由适配器在操作前设置 |
| `GetMcFoolName` | 原样返回名字 |
| `New Run(...)` 需要 `System.Windows.Documents` | 加项目级 Imports，不改 vendor 代码 |

至此 `McInstance` 可用，`NLMCL.Core.Pcl.Vb.dll` 从 153 KB 增至约 190 KB。

### 8.2 但 `ModDownload` 是一整簇

加入 `ModDownload.vb` 后，依赖像滚雪球：

```
ModDownload.vb
 ├─ ModMinecraft 的模块级工具函数（McLib* / McAssets* / ShouldIgnoreFileCheck …，约 600 行）
 │    ↕ 循环依赖：这些函数反过来调用 ModDownload 的 DlSource* 系列
 ├─ ResourceVersion.vb（427 行）
 │    └─ ResourceProject.vb（712 行，资源广场）
 │         ├─ WikiEntry（PCLCS 的 C# 类 + WikiEntries.txt）
 │         └─ MyImage / MyResourceItem（WPF 控件）
 └─ McDownloadClientUpdateHint（弹窗更新提示，需 MyMsgBox 五参重载）
```

实测错误数：`ModDownload` 单独 4 → 加 `ResourceVersion` 26 → 加 `ResourceProject` 10（且还在换名字）。
把工具函数单独切成 `ModMinecraft.Helpers.vb` 也不行——它与 `ModDownload` **互相调用**，拆开后两边都缺符号。

**结论：安装编排与资源广场在 PCL 里是同一个编译单元，拆不开。**

### 8.3 当前状态（绿）

```
Vendor/  ModBase.vb · ModNet.vb · ModLoader.vb · ModMinecraft.McInstance.vb
构建     0 警告 0 错误（全量 Rebuild）
测试     19 个全绿
```

`Vendor/README.md` 已记录切分点、重新切分的脚本思路，以及这条未解依赖簇。

### 8.4 下一步只剩两个务实选项

1. **把资源广场一起搬进来**（`ResourceVersion` + `ResourceProject` + `WikiEntry` + `MyImage`/`MyResourceItem` 垫片），
   约再补 3–5 个桩。这样 `ModDownload` 能进，安装与 Mod 下载都复用 PCL。
2. **接受 B2 的混合方案**：安装编排自己写 ~250 行（复用 `ModNet` / `McVersion` / `FileChecker`），
   放弃 `ModDownload`。

第 1 条更符合"贴着上游"，第 2 条更快收敛。两者都不影响已经落地的 M1/M2/M3-A。

---

## 9. 路径 ① 实测：不收敛

用户选择先试 ①。过程与结果：

### 9.1 每补一个类型，就多出一层 UI

| 步骤 | 错误数 | 发生了什么 |
|---|---:|---|
| 加 `ModDownload` + `Helpers` + `ResourceVersion` + `ResourceProject` + `WikiEntry.cs` | 10 | `WikiEntry.cs` 缺 MeloongCore 扩展（`FileUtils`/`Capitalize`/`GetOrDefault`） |
| 接上 MeloongCore、删掉自建 `PclCompat.cs` | 4 | 只剩 `MyImage` / `MyResourceItem` 两个 WPF 控件类型 |
| 补 `MyImage` 桩 | 2 | 只剩 `MyResourceItem` |
| 补 `MyResourceItem` 桩 | **56** | **`ResourceProject.ToResourceItem()` 里的界面代码开始被检查** |

第 4 步新增的缺口包括：`LabVersion`、`LabTitleRaw`、`LabTime`、`LabSource`、`LabDownload`、
`ColumnVersion1/2/3`、`PageChange`、`PageType`、`PageSubType`、`McLoginLoader`、`McUpdateLogShow`、
`PageDownloadInstall`、`PathVersion`……

也就是说：**控件类型一存在，构造它的那段代码就要求整个页面/登录/导航层。** 这不是再补 3–5 个桩的事，
而是要把 `Pages/` 与 `Forms/` 一起搬进来——那就是整个 PCL。

### 9.2 结论

**① 不收敛，放弃。** `ModDownload` 在 PCL 里与 UI 层是**同一个编译单元**，没有可切的分界线：
切到方法级也会立刻退回 UI。

### 9.3 这一轮的净收益（已保留）

| 收益 | 说明 |
|---|---|
| **删掉了自建垫片 `PclCompat.cs`** | `NLMCL.Core.Pcl` 现在引用**真正的 MeloongCore**，`RegexSeek` / `Capitalize` / `GetOrDefault` / `FileUtils` / `Logger` 全部用上游实现。垫片从 6 个减到 5 个，且语义保真度提高 |
| `WikiEntry.cs` | 已 vendor（未使用），证明资源子系统的 **C# 部分**可以独立进来 |
| 确认了边界 | 现在能明确说：PCL 的可复用面止于「传输层 + 加载框架 + 版本识别 + McInstance」，再往上都是 UI |

### 9.4 现在的状态（绿）

```
Vendor(VB)  ModBase · ModNet · ModLoader · ModMinecraft.McInstance
Vendor(C#)  McVersion · McInstallManifest · Constants · MCUtils · WikiEntry
Shim        5 个
构建        0 警告 0 错误
测试        19 个全绿
```

### 9.5 剩下的唯一可行路

**混合方案**：安装编排自己写（约 250 行 C#），复用 `ModNet`（下载/重试/镜像）、
`McVersion`（版本识别）、`McInstance`（版本模型）、`FileChecker`（哈希校验）。
需要在 §2.1 下显式豁免"版本安装编排"这一项，并记录理由（上游不可分离，见本节）。

这与 M2 的 `PclVersionCatalog` 是同一种模式：**PCL 提供零件，我们写装配。**
