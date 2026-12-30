# 交接文档（Handover）

> 写给接手的人：这份文档说明**项目现在到哪一步、怎么跑、还剩什么、哪些坑别踩**。
> 续接先读：[PROJECT-MEMORY.md](PROJECT-MEMORY.md)

## 当前续接基线

2026-12-30 的代码基线为 `ai/gpt-astra-trial` 分支的 `9932761`（`fix(viewmodels): bind modpack operations to their original instance`）。使用 `scripts\test.ps1` 分别运行 Debug 和 Release 完整套件，每次实测 **900 个，891 通过、0 失败、9 跳过**，退出码均为 0。

跳过的 9 个用例需要真机环境，涉及 Java 探测、真实实例扫描、原生库解压和游戏启动，见 [真机验收说明](FIX-32-ACCEPTANCE-FIXES.md)。本轮未验收真实 WPF 交互，仍需手动检查大型存档快照期间的界面响应、下载进度显示和跨目录切换实例等场景。

### 自 `d9a83b2` 以来的已提交改动

| 提交 | 用户可见变化与数据保护 |
|---|---|
| `387b5e0` | 主界面和世界库更容易找到“删除实例”，保留二次确认。没有已装版本时，宝可梦服可自动准备 1.21.1、Fabric 和 AutoModpack，失败后可重试。下载与安装进度合并高频通知，减少闪烁。 |
| `387b5e0`、`904d209` | Mod 管理页识别 Fabric、Forge、NeoForge 的必需前置。已知映射包括 Fabric API（Fabric）和 Architectury（Fabric、Forge、NeoForge）。按游戏版本和加载器筛选，经确认后补装并递归处理必需依赖。无法确定来源时提示手动查找。 |
| `8ea8cc3`、`b7d7107` | 回滚前安全备份失败时停止恢复。快照按游戏目录和实例文件夹隔离，列表、恢复、保留和清空使用同一归属。旧快照来源未知时只读保留。 |
| `d6b2e27`、`520c8a6` | 重命名和复制先验证版本 JSON，重命名失败时尝试回退，复制完成后才发布。未完成的副本放在扫描范围外，清理中断残留前检查名称、归属标记和独占锁，旧临时目录不再被识别为实例。 |
| `7089466` | 主界面缺少兼容 Java 时可按版本声明自动安装。主界面和控制台都校验安装结果，必要时重扫一次，仍不兼容就停止启动。 |
| `4d57add` | 实例包先解压到临时目录，验证版本 JSON 并更新 ID 后才发布，避免空包、损坏包或取消导入留下半成品实例。 |
| `d66a018`、`3b151bb` | 启动前自动快照和保留清理绑定启动时的实例和开关。进服准备读写建议内存时固定原实例，等待期间切换目录后停止后续启动。 |
| `9273120` | 快照创建、列表、恢复和删除转到后台执行。复制期间可在文件之间取消，恢复开始覆盖后会继续完成，避免因取消留下新旧混合数据。 |
| `9932761` | 整合包更新、回滚、备份和提示按完整实例路径区分同名实例。重命名、复制、实例包及整合包导入完成后按实际路径选择，保留等待期间用户主动切换的新选择。 |

### 历史基线与修复

`87f6757` 记录了 `d9a83b2` 的历史验收结果（816 个，807 通过、0 失败、9 跳过）。从原交接基线 `4438495` 到 `d9a83b2` 的五项数据安全修复如下。

| 提交 | 修复内容 |
|---|---|
| `2ed09d9` | 清理备份时匹配完整实例名和时间戳，避免删除同名前缀实例的归档。 |
| `016ed3e` | 更新交换目录使用 `~` 开头的保留名称。恢复时跳过与合法实例名有歧义的旧格式目录。 |
| `58b3ca2` | 切换游戏目录时立即清除旧目录的实例选择，防止误删新目录下的同名实例。 |
| `539ffed` | 恢复前先在临时目录验证版本 JSON，拒绝空包或缺少版本 JSON 的备份，保留原实例。 |
| `d9a83b2` | 清理旧整合包 Mod 时只删除路径规范化后位于临时实例 `mods/` 下的文件，保护存档和配置。 |

---

## 1. 一句话现状

NLMCL 是 Minecraft Java 版启动器，已从上游的 Python/Flet 版**重写为 C#/WPF**，功能覆盖上游 v1.0.0 清单 10 项
（扫描启动、原版+Fabric+Forge+NeoForge、Java 运行时、账号、联机、快照、主题缩放、皮肤、联机扫描），
并额外做了在线资源、整合包、Mod 管理、崩溃分析、多开等。

### 历史交接记录

- 2026-12-29 交接核对时，HEAD 为 `4438495`，最近涉及 `src/` 或 `tests/` 的提交为 `cae9c44`（2026-11-14）。当次文档核对引用的历史验收数据为 798 个测试，0 个失败，9 个跳过。
- 2026-11-14 的交接记录以 `e6b4287` 为代码基线，另列了 `FIX-35` 至 `FIX-97`。

历史交接记录中的仓库：`https://github.com/ZackWatts1145/NLMCL-CSharp`（当前可见性待核实）

---

## 2. 五分钟跑起来

```powershell
# 构建（需要 .NET SDK 8+，项目目标框架是 net48）
dotnet build NLMCL.sln -c Debug

# 跑测试（必须用 xunit 控制台 runner，VSTest 适配器在 net48 下加载失败）
scripts\test.ps1

# 运行
src\NLMCL.App\bin\Debug\net48\NLMCL.exe
```

> 开发机若是 Windows 沙箱/受限环境：exe 需要**复制到工作区外**再运行（见 `FIX-1-LAUNCH.md` §11）。

### 手工跑测试的等价命令

```powershell
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" `
  tests\NLMCL.Tests\bin\Debug\net48\NLMCL.Tests.dll -nologo -parallel none
```

---

## 3. 架构（改代码前必读）

```
NLMCL.App (WPF 视图 + 组合根)
   └─ NLMCL.App.ViewModels (零 WPF)
        └─ NLMCL.Core (领域与编排)
             └─ NLMCL.Abstractions (稳定契约)
                   ▲
   NLMCL.Core.Pcl (vendor 的 PCL C# 部分)
   NLMCL.Core.Pcl.Vb (vendor 的 PCL VB 部分：下载栈/启动参数/实例模型)
```

三条铁律（`AGENTS.md` §2）：

1. 依赖只能向下；`NLMCL.Core` **不得**引用 `NLMCL.Core.Pcl`，只认接口。
2. 只有 `NLMCL.App/App.xaml.cs` 知道具体实现是谁。
3. `src/NLMCL.Core.Pcl.Vb/Vendor/` 下的文件必须与上游**逐字一致**，适配只写在 `Shim/`。

**Minecraft 领域能力一律复用 PCL**：下载、安装、Java 探测、启动参数、崩溃分析。
已批准的豁免只有两项：版本安装编排、Fabric 安装（理由见 `docs/M3-NOTES.md` §8–§9）。

---

## 4. 最近这批改动

### 原交接基线 `4438495` 之前的源码与测试相关提交（由新到旧）

| 提交 | 内容 |
|---|---|
| `cae9c44` | 记录 CurseForge Mod 清单，兼容旧元数据 |
| `3106895` | 恢复中断的整合包目录交换 |
| `d32ad44` | 限制每个实例的整合包备份数量 |
| `4e55363` | 回滚前确认是否覆盖当前实例 |
| `78b0e43` | 修复保存目录失败时误报成功的问题 |

### 2026-11-13（代码任务 T1–T8）

同批的 T9 是文档与测试基线整理，[任务清单](PLAYER-TASKS-2026-11-13.md) 将其列为已完成，相关提交为 `c768984`。

| 提交 | 内容 |
|---|---|
| `3dea577` | T1 一键安全模式：`.jar` ↔ `.jar.disabled`、journal、崩溃/异常退出后自动恢复 |
| `876aee4` / `9689fd9` | T2 诊断包；同时修复实例代理/软件 OpenGL 设置不落盘 |
| `a8b437d` | T3 下载暂停/继续、`.parts` 保留、队列暂停/失败状态与取消清理 |
| `d5d8f0e` / `936f4ad` | T4 整合包原地更新、保留玩家自加 Mod、备份与回滚 |
| `e339802` / `974fc27` | T5 可配置启动器更新检查；只展示下载页，不静默替换 exe |
| `b6c36c7` / `ff4b178` | T6 深色/高对比度快照、设置分组焦点与逐页 Tab 审计 |
| `7ac8128` | T7 `nlmcl://` 邀请链接与单实例转发；确认前不启动 |
| `1f2ba58` | T8 多开提醒；运行中的同实例锁定内存/窗口/参数编辑 |

### 2026-11-05 ~ 11-06（历史批次）

| 提交 | 内容 |
|---|---|
| `2dd3350` | 崩溃判定识别 `VerifyError` / `NoSuchMethodError` → 提示"模组与游戏版本不匹配" |
| `582bd1d` | 修 Mod 页缺 `BoolToVisibility` 导致的崩溃；重复崩溃弹窗去重 |
| `8ed6296` | Modrinth 资源改用自带 `HttpFileDownloader`（PCL ModNet 拉 CDN 报"小文件下载失败"） |
| `a17ae65` | Mod 前置依赖检查（解析 `fabric.mod.json` 的 `depends`，缺的标红） |
| `0259863` | 下载中途可取消（版本安装 / 加载器 / 资源 / mod） |
| `b960961` | **Mod 目录改为问 PCL 的版本隔离结果**（`McInstance.PathIndie`），与启动一致 |
| `8e12540` | 修"退出登录后无法切换账号" |
| `fa5674f` | 设置页分区重置（外观 / 下载 / 启动 / 全部） |
| `71c73bd` | **Java 管理**：探测列表 + 默认 Java + 启动优先级 |
| `9952a26` | 离线账号不再自动匹配同名正版皮肤，改为手动按钮 |
| `109b8c8` | 退出登录只登出、账号保留在历史列表 |
| 更早 | 多开（同一版本可开多个）、控制台会话栏（按游戏分日志）、设置页抽出、皮肤默认皮肤改为真实 Steve |

### 这批里最重要的两个"教训"

1. **Mod 目录必须问 PCL**：版本隔离规则是 PCL 的（版本目录里有 `mods`/`saves` 就自动隔离），
   启动器自己猜必然出错。入口：`MainViewModel.ResolveGameDirectory` + `IInstancePathResolver`。
2. **改 XAML 必须验证渲染**：本轮两次因为 `{StaticResource Xxx}` 未声明导致整页 `XamlParseException`
   （SettingsPage、ModPage）。改完请跑渲染快照测试或至少冒烟打开该页。

---

## 5. 还剩什么（按优先级）

### P0 — 设置页（团队评审清单）

| 项 | 状态 |
|---|---|
| 游戏目录（当前 / 更换 / 打开） | ✅ |
| 内存默认值 + 预设 | ✅ |
| 下载镜像开关 | ✅ |
| 日志 / 诊断包 | ✅ |
| 默认 JVM 参数 | ✅ |
| Java 管理 | ✅（本轮完成） |
| 分区重置 | ✅（本轮完成） |
| 全局默认游戏参数 | ✅ 本轮完成 |

**P0 已全部完成**（全局默认游戏参数见 `docs/FIX-35-DEFAULT-GAME-ARGS.md`；联机文案/崩溃关闭/账号头像见 `docs/FIX-39-P0-AVATAR-CRASH.md`）。

### P1

| 项 | 状态 |
|---|---|
| 账号令牌安全（DPAPI） | ✅ 早已完成 |
| 下载限速 | ✅ 完成（`docs/FIX-51-DOWNLOAD-SPEED-LIMIT.md`） |
| 缓存清理 | ✅ 本轮完成（`docs/FIX-36-CACHE-CLEANUP.md`） |
| 关闭窗口 / 托盘 | ✅ 完成（`docs/FIX-55-CLOSE-BEHAVIOR.md`） |
| 默认页 | ✅ 完成（`docs/FIX-53-DEFAULT-PAGE.md`） |
| 设置导入导出 | ✅ 本轮完成（`docs/FIX-38-SETTINGS-TRANSFER.md`） |
| MUA 皮肤库（浏览/下载/装配） | ✅ 本轮完成（`docs/FIX-41-MUA-SKIN-LIBRARY.md`） |
| 本地版本扫描 / 多目录管理 | ✅ 本轮完成（`docs/FIX-42-MULTI-DIRECTORY.md`） |
| 版本下载路径选择 | ✅ 本轮完成（`docs/FIX-43-DOWNLOAD-PATH.md`） |
| 全盘 .minecraft 扫描 / 文件夹选择器 | ✅ 本轮完成（`docs/FIX-44-DISK-SCAN.md`） |
| 扫描进度 / 终止 / C 盘优先 / 目录下拉 | ✅ 本轮完成（`docs/FIX-45-SCAN-PROGRESS.md`） |
| 本地版本详情浮层 | ✅ 本轮完成（`docs/FIX-46-VERSION-DETAILS.md`） |
| 设置页信息架构 / 当前生效摘要 | ✅ 本轮完成（`docs/FIX-47-SETTINGS-IA.md`） |
| 设置 schemaVersion / 旧版覆盖保护 | ✅ 本轮完成（`docs/FIX-48-SETTINGS-SCHEMA.md`） |
| 设置页诊断信息（磁盘/Java 来源） | ✅ 本轮完成（`docs/FIX-49-SETTINGS-DIAGNOSTICS.md`） |
| Java 管理：手动添加自定义 Java | ✅ 本轮完成（`docs/FIX-50-JAVA-CUSTOM.md`） |
| 下载限速（PCL 编码映射） | ✅ 本轮完成（`docs/FIX-51-DOWNLOAD-SPEED-LIMIT.md`） |
| 下载重试策略核对与展示 | ✅ 本轮完成（`docs/FIX-52-DOWNLOAD-RETRY.md`） |
| 默认启动页 / 上次页面 | ✅ 本轮完成（`docs/FIX-53-DEFAULT-PAGE.md`） |
| 启动前自动快照 | ✅ 本轮完成（`docs/FIX-54-AUTO-SNAPSHOT.md`） |
| 关闭窗口行为 / 托盘 | ✅ 本轮完成（`docs/FIX-55-CLOSE-BEHAVIOR.md`） |
| 设置页 SettingsViewModel 边界（第一阶段） | ✅ 本轮完成（`docs/FIX-56-SETTINGS-VIEWMODEL.md`） |
| 设置状态迁移：下载限速（试点） | ✅ 本轮完成（`docs/FIX-57-SETTINGS-STATE-PILOT.md`） |
| 设置状态迁移：下载线程 / 镜像 | ✅ 本轮完成（`docs/FIX-58-SETTINGS-STATE-THREADS-MIRROR.md`） |
| 设置状态迁移：主题 / 缩放 | ✅ 本轮完成（`docs/FIX-59-SETTINGS-STATE-THEME-SCALE.md`） |
| 设置状态迁移：内存 / 启动参数 | ✅ 本轮完成（`docs/FIX-60-SETTINGS-STATE-MEMORY-ARGS.md`） |
| 设置状态迁移：启动页 / 自动快照 / 关闭行为 | ✅ 本轮完成（`docs/FIX-61-SETTINGS-STATE-GENERAL.md`） |
| 设置状态迁移：默认 Java 路径 | ✅ 本轮完成（`docs/FIX-62-SETTINGS-STATE-JAVA-PATH.md`） |
| 设置状态迁移：Java 列表 / 选择 | ✅ 本轮完成（`docs/FIX-63-SETTINGS-STATE-JAVA-LIST.md`） |
| 设置命令迁移：Java 探测 / 添加 | ✅ 本轮完成（`docs/FIX-64-SETTINGS-COMMANDS-JAVA.md`） |
| 设置页服务解耦：日志/Cache/Transfer | ✅ 本轮完成（`docs/FIX-65-SETTINGS-SERVICES.md`） |
| 设置命令解耦：ISettingsCommandHost | ✅ 本轮完成（`docs/FIX-66-SETTINGS-COMMANDS-HOST.md`） |
| 设置页完整回归 | ✅ 本轮完成（`docs/FIX-67-SETTINGS-REGRESSION.md`） |
| 设置页搜索与分区筛选 | ✅ 本轮完成（`docs/FIX-68-SETTINGS-SEARCH.md`） |
| 设置页搜索收尾（无结果/清除/高亮） | ✅ 本轮完成（`docs/FIX-69-SETTINGS-SEARCH-POLISH.md`） |
| 设置卡片级搜索 | ✅ 本轮完成（`docs/FIX-70-SETTINGS-CARD-SEARCH.md`） |
| 设置搜索最终回归 | ✅ 本轮完成（`docs/FIX-71-SETTINGS-SEARCH-REGRESSION.md`） |
| 设置页最终交付验收 | ✅ 本轮完成（`docs/FIX-72-SETTINGS-FINAL-ACCEPTANCE.md`） |
| 设置搜索输入防抖 | ✅ 本轮完成（`docs/FIX-73-SETTINGS-SEARCH-DEBOUNCE.md`） |
| 设置页键盘操作 | ✅ 本轮完成（`docs/FIX-74-SETTINGS-KEYBOARD.md`） |
| 设置页窄窗口适配 | ✅ 本轮完成（`docs/FIX-75-SETTINGS-NARROW-LAYOUT.md`） |
| 便携模式 | ✅ 本轮完成（`docs/FIX-76-PORTABLE-MODE.md`） |
| 减少动效 | ✅ 本轮完成（`docs/FIX-77-REDUCE-MOTION.md`） |
| schema 7 回归 | ✅ 本轮完成（`docs/FIX-78-SCHEMA7-REGRESSION.md`） |
| 最终代码审查与交付整理 | ✅ 本轮完成（`docs/FIX-79-FINAL-REVIEW.md`） |
| 高对比度主题 | ✅ 本轮完成（`docs/FIX-80-HIGH-CONTRAST.md`） |
| 高对比度一致性修复 | ✅ 本轮完成（`docs/FIX-81-HIGH-CONTRAST-CONSISTENCY.md`） |
| 字体大小评估 | ✅ 本轮完成（`docs/FIX-82-FONT-SIZE-EVALUATION.md`） |
| 下载字节进度评估 | ✅ 本轮完成（`docs/FIX-83-DOWNLOAD-BYTE-PROGRESS-EVALUATION.md`） |
| 最终交付验收 | ✅ 本轮完成（`docs/FIX-84-FINAL-ACCEPTANCE.md`） |
| CurseForge 接入核查与搜索修复 | ✅ 本轮完成（`docs/FIX-85-CURSEFORGE-AUDIT.md`） |
| 局域网二维码分享 | ✅ 本轮完成（`docs/FIX-86-LAN-QR.md`） |
| 局域网扫描多网卡与诊断 | ✅ 本轮完成（`docs/FIX-87-LAN-MULTI-NIC.md`） |
| CurseForge 整合包导入 | ✅ 本轮完成（`docs/FIX-88-CURSEFORGE-MODPACK.md`） |
| 下载引擎原型（字节进度） | ✅ 本轮完成（`docs/FIX-89-DOWNLOAD-ENGINE-PROTOTYPE.md`） |
| CurseForge 更新检查 | ✅ 本轮完成（`docs/FIX-90-CURSEFORGE-UPDATE.md`） |
| CurseForge 整合包目录修正 | ✅ 本轮完成（`docs/FIX-91-CURSEFORGE-PACK-FOLDERS.md`） |
| 最终回归验收 | ✅ 本轮完成（`docs/FIX-92-FINAL-REGRESSION.md`） |
| 下载/更新细节优化 | ✅ 本轮完成（`docs/FIX-93-DOWNLOAD-UPDATE-POLISH.md`） |
| 二进制官方优先 + 镜像回退 | ✅ 本轮完成（`docs/FIX-94-BINARY-MIRROR-FALLBACK.md`） |
| Mods 更新检查并发化 | ✅ 本轮完成（`docs/FIX-95-MODS-UPDATE-CONCURRENCY.md`） |
| 下载诊断日志轮转 | ✅ 本轮完成（`docs/FIX-96-DOWNLOAD-LOG-ROTATION.md`） |
| 清理未接线 DownloadEngine | ✅ 本轮完成（`docs/FIX-97-REMOVE-DOWNLOAD-ENGINE.md`） |
| 自动快照 | ✅ 完成（`docs/FIX-54-AUTO-SNAPSHOT.md`） |
| 一键安全模式（T1） | ✅ 完成（`docs/PLAYER-TASKS-2026-11-13.md`） |
| 崩溃诊断包（T2） | ✅ 完成；日志页可导出脱敏 zip |
| 下载暂停/继续（T3） | ✅ 完成；`.parts` 保留，重启可恢复 |
| 整合包更新/回滚（T4） | ✅ Modrinth `.mrpack`；更新前自动备份，保留玩家自加 Mod |
| 启动器更新检查（T5） | ✅ 可配置 JSON feed；仅打开下载页，不自动替换 exe |

### P2

已完成：便携模式、实例级代理、多游戏目录、设置搜索、字体/动效、键盘可达与种子无障碍名称、设置分组焦点/逐页 Tab、深色/高对比度快照、启动器更新检查、`nlmcl://` 邀请、多开设置提示。
未完成：启动器自动下载/替换（刻意只提供手动下载）、深色主题剩余硬编码、实例级渲染器、英文 i18n（暂缓）。

### 结构债

- `MainViewModel.cs` 在 `4438495` 中有 7027 行。`PageNavigation` 与 `NingliViewModel` 已抽出，服务器档案与启动编排仍在主 VM。
- `SettingsViewModel.cs` 已管理默认游戏参数、默认 Java 路径等设置状态，迁移记录见上方 FIX-56 至 FIX-66。
- `IAppSettingsService` 已抽出（`docs/FIX-37-SETTINGS-SERVICE.md`），"读—改—写"已收口。
- 缓存清理、设置导入导出已各自拆成独立 ViewModel；实例设置加载/保存已防串台。
- **建议**：暂无必要继续大规模拆 VM；若继续，优先拆 `ServerProfilesViewModel` 与设置属性，而不是重写启动编排。

---

## 6. 已知问题 / 限制（别当成 bug 再修一遍）

| 现象 | 说明 |
|---|---|
| 离线账号皮肤在游戏内不显示 | MC 机制：皮肤来自 profile textures。要游戏内生效需 CSL 模组 / 服务端 SkinsRestorer / authlib |
| 名字撞正版时不再自动显示对方皮肤 | 刻意设计：默认 Steve，手动点「查同名正版皮肤」 |
| `VerifyError` 崩溃 | 模组 jar 编译版本与运行版本不符，启动器无法修，只能报作者 |
| CurseForge 依赖第三方镜像（mcim / cfwidget） | 资源搜索、单文件安装、`.zip` 整合包导入、Mod 更新检查已接入；整合包原地更新仅支持 Modrinth；镜像不稳定时受影响 |
| 微软 client id 是内置公共 id | 可能被吊销 → 所有用户需重新登录。可用设置或 `NLMCL_MS_CLIENT_ID` 覆盖 |
| AutoModpack 的模组不在 mods 目录 | 它下到 `automodpack/modpacks/<包>/mods`，Mod 管理页看不到，属正常 |
| PCL ModNet 拉 Modrinth/ForgeCDN 失败 | 已绕开：这两类都用自带 `HttpFileDownloader` |
| PCL ModNet 拉 Fabric meta / maven 失败 | 已绕开：`FabricLoaderInstaller` 非取消失败时改用自带 `HttpFileDownloader` 直连，仍做 SHA1/大小校验 |
| PCL ModNet 拉 Mojang 版本清单 / 版本 JSON 失败 | 已绕开：`VanillaVersionInstaller` 元数据获取失败时改用自带 `HttpFileDownloader`；文件下载原本已有直连兜底 |
| 从 Low 完整性目录运行 Forge 时写 `config/fml.toml` 被拒 | 构建产物目录被标 Low IL 的环境问题，不是启动器缺陷；复制到普通 Medium 目录运行即可（`icacls NLMCL.exe` 可查） |
| 启动器更新只打开下载页 | T5 刻意不静默替换 exe；自动下载/校验/替换尚未做 |

---

## 7. 发版流程（已跑通过）

```powershell
dotnet publish src\NLMCL.App\NLMCL.App.csproj -c Release -o artifacts\publish
# 压缩发布物，确保 exe 名为 NLMCL.exe
gh release create v1.0.x <assets> --target <完整 40 位 sha> --notes-file notes.md
```

- `--target` **必须用完整 SHA**，短 SHA 会 HTTP 422。
- `gh` 必须在仓库目录内执行。
- 历史交接记录列出已发布版本 v1.0.0 至 v1.0.3，当前最新正式版待核实。

---

## 8. 验证清单（交付前自查）

1. 运行 `scripts\test.ps1`，确认无失败并记录本次测试总数、失败数和跳过数。最近一次完整验收数据见[当前续接基线](#当前续接基线)。
2. 冒烟打开：本地版本 → 启动与日志 → 联机房间 → 设置 → 版本下载 → 导入资源 → Mod 管理 → 皮肤
   （**每个页面都要点开**，XAML 资源错误只在渲染时暴露）
3. 启动一个实例，确认 `DataRoot\logs\last-launch.txt` 里有 `--gameDir` 且路径符合预期（默认 `%APPDATA%\NLMCL`，不可写时回退到 exe 同级 `NLMCL-data`）
4. 改过 XAML 的页面，跑 `RenderSnapshotTests` / 手工截图确认布局

---

## 9. 关键文件索引

| 想知道 | 看 |
|---|---|
| 分层与依赖规则 | `docs/ARCHITECTURE.md`、`AGENTS.md` |
| 启动链路 / 坑 | `docs/FIX-1-LAUNCH.md` |
| 下载栈为何不能抽 | `docs/M3-NOTES.md` §8 |
| 实例隔离与 mods 目录 | `src/NLMCL.Core.Pcl.Vb/Shim/InstancePathResolver.vb` |
| 设置页现状 | `src/NLMCL.App/Views/SettingsPage.xaml`、`docs/SETTINGS-BACKLOG.md` |
| 崩溃判定规则 | `src/NLMCL.Core/Logging/CrashDetector.cs` |
| 资源下载 | `src/NLMCL.App.ViewModels/ResourceViewModel.cs` |
| 下载器实现 | `src/NLMCL.Core/Installing/HttpFileDownloader.cs` |

---

## 10. 接手后建议的第一件事

1. 跑一遍测试 + 冒烟（约 10 分钟），确认基线
2. 读 `AGENTS.md` 的"铁律"与"已批准豁免"，避免重复造轮子
3. 挑一件剩余 P2：**启动器自动更新安装**（下载/校验/替换，需明确回滚）、**实例级渲染器**或**清理深色主题硬编码**；T1–T9 已完成，不再重复做

有疑问时优先看 `docs/` 下的 FIX-* 文档——每个坑都有记录，包括踩坑过程。


