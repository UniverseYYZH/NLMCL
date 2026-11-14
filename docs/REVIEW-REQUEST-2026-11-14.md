# NLMCL 独立评审包（2026-11-14）

> 评审对象：`D:\Users\zyh\Desktop\NLCL\NLMCL`
> 基线：`7974753`（runtime：提示游戏目录不可写）
> 当前 HEAD：`6c9810d`
> 本文只整理事实与验证入口，不替评审人下通过/不通过结论。

## 1. 本轮目标与范围

本轮覆盖四条工作线：

1. **S1 — Medium/Release 运行基线**
   - 解决“仓库产物是 Low 完整性，Forge/安全模式/整合包在验收时被环境权限挡住”的问题。
   - 新增 Medium 构建/校验脚本与运行手册。
2. **S2 — Medium 全链路真实验收**
   - Forge / NeoForge 主菜单与 config/libraries 写权限。
   - 安全模式启用/恢复。
   - Modrinth 整合包 6.3.1 → 6.5.0 → 回滚。
   - 诊断包导出与脱敏。
   - `nlmcl://` 协议唤起。
   - Low 环境警告。
3. **PCL 目录迁移**
   - 设置页增加“从 PCL 迁移”，自动探测/手动选择 PCL `.minecraft`，只加入并切换目录，不复制/删除。
4. **CurseForge 整合包更新检查**
   - 导入时用文件指纹解析 project/file ID；设置页/世界页只提示新版，不自动安装。
   - 旧导入包缺 ID 时降级为“暂不支持”。

### 交付范围说明

给定区间 `7974753..6c9810d` 内**没有**名为 S3/S4 的独立提交。区间实际包含：

- S1
- S2
- PCL 目录迁移（用户插入任务）
- CurseForge 更新检查（用户插入任务）

如果评审要求严格的 S1–S4 四段交付，请把“S3/S4 独立提交不存在”作为范围缺口记录，而不是从本清单推断它们已完成。

## 2. 提交列表（`7974753..HEAD`）

| 提交 | 类型 | 内容 |
|---|---|---|
| `e748b90` | release | 增加 Medium 完整性验收基线：`build-medium.ps1`、`verify-runtime.ps1`、`RELEASE-RUNBOOK.md`，修 `test.ps1` 的 PowerShell 5.1 编码/SDK 查找 |
| `1aa8456` | test/acceptance | 完成 S2 Medium 全链路验收；`docs/ACCEPTANCE-2026-11-14.md` 与证据截图 |
| `557f1e6` | feat | 设置页增加“从 PCL 迁移游戏目录入口”；自动探测、只切换不复制 |
| `6c9810d` | feat | CurseForge 整合包更新检查：manifest 扩展、指纹解析、详细检查状态、UI 只提示不安装 |

`7974753` 本身是起点，未计入交付提交。

## 3. 测试与构建基线

### 功能测试

- 命令：`powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1`
- 结果（在本 HEAD 复跑）：

```text
NLMCL.Tests  Total: 789, Errors: 0, Failed: 0, Skipped: 9, Time: 82.299s
```

- 跳过 9 项均为需要 `NLMCL_TEST_MC_DIR` 的真机集成用例（真实版本扫描、真实启动、natives 解压等）。
- 文档计数与实际一致：
  - `AGENTS.md`：789
  - `docs/HANDOVER.md`：789
  - `docs/INDEX.md`：789
  - `docs/PROJECT-MEMORY.md`：789
  - `docs/RELEASE-RUNBOOK.md`：已同步为 789

### Release

- 命令：`dotnet build NLMCL.sln -c Release`
- 结果：**0 errors，41 warnings**（nullable/xUnit 分析警告，不阻断构建）。
- 构建产物：`src\NLMCL.App\bin\Release\net48\NLMCL.exe`

### 仓库状态

- `git status --short`：空（工作区 clean）。
- 远端 `origin/main`：`6c9810d2f88012754587f12887e7a8cafb670355`，与本地 HEAD 一致。

## 4. Medium 验收证据

### 运行副本

- `artifacts\medium-run` 是 **Junction**，指向：

```text
%TEMP%\NLMCL-medium-run-5c0323631c6249349db25f7da4833990
```

- 实际文件为 Medium 完整性；`NLMCL.exe`、写探针、smoke 均通过。
- **Junction 只用于本机验收，不能直接作为发布 zip**；发布应使用 `scripts\publish.ps1`。

### 验收记录

- 主记录：`docs/ACCEPTANCE-2026-11-14.md`
- 运行手册：`docs/RELEASE-RUNBOOK.md`

### 证据文件

| 证据 | 路径 |
|---|---|
| Forge 主菜单 | `artifacts\acceptance\forge-running.png` |
| NeoForge 主菜单 | `artifacts\acceptance\neoforge-running.png` |
| 安全模式禁用 Mod | `artifacts\acceptance\safe-mode-disabled.png` |
| Low 环境警告 | `artifacts\acceptance\low-warning.png` |

### 验收中实际确认的关键事实

- Forge 1.20.4：`config\fml.toml` 写入成功（1329 bytes，`2026-11-14 13:05:26`）。
- NeoForge 1.21：窗口 `Minecraft NeoForge* 1.21`。
- 安全模式：运行中 `nlmcl-acceptance.jar` → `.disabled`，退出后恢复 `.jar`。
- Modrinth：6.5.0 / Fabric 0.19.3 / 48 mods；回滚后 6.3.1 / Fabric 0.16.10 / 46 mods。
- 诊断包：`NLMCL-diagnostics-20261114-133722833.zip`（5,536 bytes），未出现 accessToken/clientId/xuid/完整 UUID；缺失项已在 README 说明。
- `nlmcl://`：确认前 java/javaw 进程数为 0。
- Low：普通 bin 产物带 `Mandatory Label\Low`，世界页显示不可写警告。

## 5. 已知限制与 BLOCKED 项

### 范围缺口

- **S3/S4 独立交付不存在**：区间内没有对应提交或验收记录。若评审要求四段交付，这是 BLOCKED，不应视为已完成。

### 环境限制

- `java-runtime-gamma` 缺 `tzdb.dat`，Forge 1.20.4 首次启动退出码 1；验收改用 Java 21 `java-runtime-delta`，不是产品修复。
- 仓库 `bin` 产物默认 Low 完整性；Low 下 Forge 写 config、安全模式改 Mod、整合包写入都会 AccessDenied。产品只负责提示，不负责绕过。
- Medium 副本通过 `%TEMP%` staging + Junction 实现；`artifacts\medium-run` 不可直接打包发布。
- 没有代码签名；Windows SmartScreen/发布信任问题未处理。

### 未解决/需评审确认

- **UI 当前目录与 settings 不一致**：S2 时 UI 显示 `D:\pcl\...\.minecraft`，`%APPDATA%\NLMCL\settings.json` 写 `E:\NLMCL-game\.minecraft`；未定位根因。可能影响用户对“当前实例”的判断。
- **hero“启动游戏”启动上一次实例**：S2 记录选中 NeoForge 后点 hero 仍启动 Forge；行内“启动”正常。是 UX/选中语义问题，未修。
- **CurseForge 更新只检查、不安装**：本轮设计如此；CF 自动更新仍是待办。
- **旧 CF 导入包缺 project/file ID**：没有原包路径可重新指纹，当前显示“暂不支持”；需要重新导入或后续补录元数据。
- **CF 指纹解析未做完整导入端到端验证**：真实 API 已验证指纹 → project/file ID；UI 验证使用了带 CF 元数据的测试实例，不是完整 CF `.zip` 导入链路。
- **mcim 依赖**：CF 更新检查依赖 `mod.mcimirror.top`；镜像不可用时降级为“暂不支持”，可能隐藏真实新版。
- **Full 测试有 41 个编译警告**：nullable、xUnit 分析、重复 using 等；不是失败，但属于技术债。
- **9 个真机测试跳过**：本轮验收主要靠 Medium 手工链路，不等于这 9 项已自动覆盖。

## 6. 评审重点（按风险排序）

1. **CurseForge 更新检查的正确性与边界**
   - 指纹解析是否只影响 CF 导入，不影响 Modrinth/Forge/原版导入。
   - project/file ID 缺失、API 失败、旧 manifest、fileDate 相同时的降级是否符合预期。
   - “只提示不安装”是否在所有入口一致，是否可能误显示“安装更新”。

2. **PCL 目录迁移的数据安全**
   - 是否严格只加入/切换，不复制、不删除。
   - 重复目录、无效目录、只读目录、父目录选择、手动选择 `.minecraft` 的边界。
   - 与 `RefreshAsync`/`SelectedVersion` 的交互是否会把当前目录改回旧目录。

3. **S2 验收证据的可复现性**
   - Medium 副本、Junction、Java 21、E 盘权限是否在评审机可复现。
   - `docs/ACCEPTANCE-2026-11-14.md` 的 PASS 是否有足够证据，而不是只依赖 UI 文案。
   - 两个 UI 观察项（目录不一致、hero 启动旧实例）是否应阻塞交付。

4. **导入/更新链路的原子性与失败恢复**
   - CF 指纹解析失败是否真的不阻断导入。
   - CurseForge/Modrinth 更新失败、SHA1 不匹配、备份/回滚、玩家自加 Mod 保留。
   - 失败后是否可能留下半安装目录或错误 manifest。

5. **测试与发布基线**
   - `789/0/9` 是否覆盖新增 CF 分支、PCL 迁移、Medium 脚本。
   - 41 个警告中是否有应在上线前处理的 nullable/可空路径。
   - Release 产物是否可发布；Junction 是否被误用为发布目录。

6. **文档与范围一致性**
   - `REVIEW-REQUEST`、`ACCEPTANCE`、`HANDOVER`、`RELEASE-RUNBOOK` 的计数/HEAD/范围是否一致。
   - S3/S4 缺口是否必须在评审结论中单列。

## 7. 给评审人的提示词

```text
你是 NLMCL 的独立评审人。仓库：D:\Users\zyh\Desktop\NLCL\NLMCL。
基线：7974753；当前 HEAD：6c9810d。
请只依据仓库中的代码、测试、提交记录和 docs/REVIEW-REQUEST-2026-11-14.md 复核，不要相信交付方的“通过”结论。

任务：
1. 先核对 7974753..6c9810d 的提交范围；确认 S1/S2/PCL 迁移/CurseForge 更新检查是否与文档一致，S3/S4 是否存在。
2. 复跑 full tests 与 Release，核对 789/0/9、0 errors、41 warnings 是否属实。
3. 重点审查：
   - CurseForge 指纹解析、project/file ID、只提示不安装、旧 manifest/API 失败降级；
   - PCL 目录迁移是否只加入/切换、不复制/不删除，重复/无效/不可写目录边界；
   - Modrinth/CurseForge 更新失败、SHA1、备份/回滚、半安装目录；
   - Medium 验收证据是否可复现，Junction 是否可能被误发布；
   - UI 目录不一致、hero 启动上一次实例是否应阻塞。
4. 对每个发现给出：严重级别（P0/P1/P2）、证据路径/文件行、复现步骤、影响、建议修复。
5. 明确区分：产品缺陷、测试缺口、环境限制、文档问题。无法验证的项标 BLOCKED，不要猜。
6. 最后输出：通过/有条件通过/不通过的建议，以及必须修复项和可延后项。不要修改代码，只输出评审报告。
```

## 8. 结论边界

本文不判断本轮是否通过，也不隐藏失败项。评审人应自行决定：

- S3/S4 缺失是否构成交付范围不完整；
- S2 的两个 UI 观察项是否阻塞；
- CF 更新检查“只检查不安装”是否满足本轮验收；
- Medium 证据是否足以替代自动化 E2E。
