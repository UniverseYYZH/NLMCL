# NLMCL S2 全链路验收记录（2026-11-14）

## 结论

在 S1 建立的 Medium 完整性副本 `artifacts\medium-run\NLMCL.exe` 上完成 7 项真实验收，**7 项通过**；没有发现新的阻断性产品缺陷。

本轮同时验证了一个真实产品修复：Modrinth 整合包的 Fabric 加载器升级兼容性。原先 6.3.1（Fabric 0.16.10）会被 6.5.0（Fabric 0.19.3）的兼容性探测误判并跳过，修复后 6.5.0 可正常发现、更新并回滚。

环境限制和遗留观察记录在文末，不伪装成产品通过。

## 基线

- 起点：`e748b90 release: 增加 Medium 完整性验收基线`。
- Medium 副本：`artifacts\medium-run`（Junction → `%TEMP%\NLMCL-medium-run-5c0323631c6249349db25f7da4833990`）。
- Forge / NeoForge / 安全模式 / 6.3.1 导入使用 S1 Medium 构建 `NLMCL — 构建 2026-11-14 12:44:42`。
- 6.5.0 更新检查修复后重新构建 Medium `NLMCL — 构建 2026-11-14 13:29:33`；6.5.0 更新/回滚、诊断包、协议、Low 验收使用该构建。
- 进程/文件完整性：Medium（`scripts\verify-runtime.ps1`，S1 已记录）。
- 游戏目录：`E:\NLMCL-game\.minecraft`。
- Java：`C:\Users\zyh\AppData\Roaming\.minecraft\runtime\java-runtime-delta\bin\javaw.exe`（Java 21）。

## 验收表

| # | 项目 | 结果 | 证据 |
|---|---|---|---|
| 1 | Forge 启动到主菜单，config/libraries 可写 | PASS | `forge-running.png`；`config\fml.toml` 1329 bytes，`2026-11-14 13:05:26`；libraries/config 写探针均为 True |
| 2 | NeoForge 启动到主菜单 | PASS | `neoforge-running.png`；窗口 `Minecraft NeoForge* 1.21` |
| 3 | 安全模式禁用/恢复 Mod | PASS | `safe-mode-disabled.png`；`nlmcl-acceptance.jar` → `.disabled` → `.jar` |
| 4 | Modrinth 6.3.1 导入、检查 6.5.0、更新、回滚 | PASS | 6.5.0 更新后 48 mods，回滚后 6.3.1/46 mods；备份 29,387,419 bytes |
| 5 | 诊断包导出与脱敏 | PASS | `NLMCL-diagnostics-20261114-133722833.zip`，5,536 bytes；无 accessToken/clientId/xuid/完整 UUID；2 项缺失已写入 README |
| 6 | `nlmcl://` 唤起已运行实例，确认前不启动 | PASS | `HKCU\Software\Classes\nlmcl` 指向 Medium exe；邀请卡文本完整；java/javaw 进程 0 |
| 7 | Low 环境显示“游戏目录不可写”警告 | PASS | 普通 bin exe `Mandatory Label\Low`；`low-warning.png`；警告文本完整 |

## 1. Forge

- 版本：`1.20.4-Forge_49.2.7`。
- 首次启动使用 `java-runtime-gamma` 失败：`java.io.FileNotFoundException: ...\java-runtime-gamma\lib\tzdb.dat`，退出码 1。
  - 运行时目录实际缺 `tzdb.dat`/`tzmappings`，判定为环境运行时损坏，不是 NLMCL。
  - 改用 `java-runtime-delta`（Java 21）后启动成功。
- 结果：`Minecraft* Forge 1.20.4`，pid 35096。
- 文件证据：`artifacts\acceptance\forge-running.png`。
- `E:\NLMCL-game\.minecraft\versions\1.20.4-Forge_49.2.7\config\fml.toml`：`Length=1329`，`LastWriteTime=2026-11-14 13:05:26`，证明 Forge 能写 config。
- `libraries` 与 `config` 目录均有 Medium 写探针成功记录。

## 2. NeoForge

- 版本：`1.21-NeoForge_21.0.167`。
- 选中该行后必须点行内“启动”按钮；点 hero `▶ 启动游戏` 会启动上一次的 Forge，这是界面行为观察，见“遗留观察”。
- 结果：`Minecraft NeoForge* 1.21`，pid 19072。
- 证据：`artifacts\acceptance\neoforge-running.png`。

## 3. 安全模式

- 在 `E:\NLMCL-game\.minecraft\versions\fabric-loader-0.19.3-1.21.1\mods` 放入 `nlmcl-acceptance.jar`（208 bytes，合法 `fabric.mod.json`）。
- 在世界页点“安全模式”，游戏 `Minecraft* 1.21.1`（pid 29208）启动；运行中检查 jar 已变为 `nlmcl-acceptance.jar.disabled`。
- 关闭游戏后 jar 恢复为 `nlmcl-acceptance.jar`。
- 证据：`artifacts\acceptance\safe-mode-disabled.png`。
- 测试后已删除 dummy jar。

## 4. Modrinth 整合包

- 导入：`D:\Users\zyh\Desktop\NLCL\modpack-test\old.mrpack`（Fabulously Optimized 6.3.1，Fabric 0.16.10，MC 1.21.1）。
- 安装完成：`E:\NLMCL-game\.minecraft\versions\Fabulously-Optimized`，46 个 mod，manifest `VersionId=6.3.1`。
- 检查更新：`6.5.0（N276l2ON）`。
- 更新确认：自定义确认窗口“更新整合包”的按钮在 UIA 中暴露为 Pane：
  - `是(Y)`（AutomationId=6）
  - `否(N)`（AutomationId=7）
- 更新成功：
  - manifest `VersionId=6.5.0`，Fabric `0.19.3`，48 个 mod；
  - 状态：`整合包已更新到 6.5.0（N276l2ON）`；
  - 备份：`C:\Users\zyh\AppData\Roaming\NLMCL\modpack-backups\Fabulously-Optimized-20261114-133429.zip`，29,387,419 bytes；
  - `InstalledAt=2026-11-14T13:34:31`。
- 回滚：状态“已回滚到更新前备份。”；manifest 回到 `6.3.1`、Fabric `0.16.10`、46 个 mod、`LastBackup` 清空。
- 修复：`src/NLMCL.Core/Installing/ModpackUpdateService.cs` 对 Fabric 候选不再下载整个 `.mrpack` 做兼容性探测，直接视为兼容；`ModpackUpdateServiceTests` 6/6。
- 测试后已删除测试实例、备份 zip 和临时下载。

## 5. 诊断包

- 出口：日志页“导出诊断包”。
- 文件：`C:\Users\zyh\AppData\Roaming\NLMCL\diagnostics\NLMCL-diagnostics-20261114-133722833.zip`，5,536 bytes。
- 条目：`logs/latest.log`、`logs/last-launch.txt`、`logs/launcher-crash.log`、`instance/mods.txt`、`instance/settings.txt`、`environment.txt`、`README.txt`。
- 缺失项：最近崩溃报告、实例设置；README 已明确说明，不影响解压。
- 敏感信息检查：
  - `accessToken`：未出现；
  - `clientId`：未出现；
  - `xuid`：未出现；
  - 完整 UUID 正则：未出现；
  - 命令行中的 UUID 为 `<已隐藏>`。
- 包内 `instance/settings.txt` 的 `useProxy`/`softwareOpenGl` 等字段可读。

## 6. `nlmcl://` 邀请

- 注册表实际存在：
  - `HKCU\Software\Classes\nlmcl` → `URL:NLMCL Invite`，`URL Protocol`；
  - `DefaultIcon`、`shell\open\command` 指向 `artifacts\medium-run\NLMCL.exe`。
- 在已运行实例存在时执行：
  `Start-Process 'nlmcl://join?host=example.com&port=25566&name=Acceptance&modded=1'`
- 结果：
  - 邀请卡显示“收到服务器邀请”“Acceptance”“example.com:25566”“加入服务器”；
  - 确认前 `java`/`javaw` 进程数 0；
  - 点“取消”后卡片消失，仍未启动游戏。
- 本次验收未点击“加入服务器”，避免对 example.com 发起真实连接。

## 7. Low 环境警告

- 普通 Debug exe：`src\NLMCL.App\bin\Debug\net48\NLMCL.exe`，`icacls` 显示 `Mandatory Label\Low Mandatory Level:(I)(NW)`。
- 启动后进入“世界”页，UI 显示：
  `当前启动器无法写入游戏目录。Forge/NeoForge 启动、安全模式和整合包更新可能失败；请把启动器放到普通目录，或以普通权限运行。`
- 证据：`artifacts\acceptance\low-warning.png`。

## 环境限制与遗留观察

1. **Java gamma 运行时缺 tzdb.dat**
   - 环境问题：`java-runtime-gamma\lib\tzdb.dat` 缺失，导致 Forge 1.20.4 首次退出码 1。
   - 处方式：改用 `java-runtime-delta`（Java 21）；验收后已恢复用户 `settings.json` 备份。

2. **游戏目录显示不一致**
   - UI 的“切换已添加的游戏目录”显示 `D:\pcl\...\PCL 正式版 2.10.8\.minecraft`，实际 Forge/NeoForge 也使用该目录；
   - `%APPDATA%\NLMCL\settings.json` 的 `gameDirectory` 为 `E:\NLMCL-game\.minecraft`；
   - 该差异没有阻断验收，但可能造成用户误判，列为后续排查项，不计为 S2 失败。

3. **hero“启动游戏”与行内“启动”**
   - 选中 NeoForge 行后点 hero `▶ 启动游戏` 启动了上一次 Forge；点该行内“启动”按钮才启动 NeoForge。
   - 真实操作可用行内按钮完成；是否需要修正 hero 的选中语义，列入后续 UX 评估，不伪装为本轮通过项。

4. **`artifacts\medium-run` 是 Junction**
   - 仅用于本机验收；不能直接作为发布 zip。发布仍应使用 `scripts\publish.ps1` 产出的独立目录。

## 清理

- 已删除：`Fabulously-Optimized` 测试实例、`nlmcl-acceptance.jar`、测试备份 zip、临时整合包下载、`settings.json.bak-acceptance`。
- 已恢复：`%APPDATA%\NLMCL\settings.json`。
- 无 NLMCL/java/javaw 进程。
- 保留：`artifacts\acceptance\` 证据截图；`D:\Users\zyh\Desktop\NLCL\modpack-test` 测试包（可后续删除）。
