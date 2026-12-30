# 项目记忆（巩固上下文）

> 当前基线与验证命令更新于 2026-12-30，其余记录沿用 2026-11-13 21:30 的版本。
> 用途：交接/续接时先读本页，避免重复试错。详细历史见 `HANDOVER.md` 与 `FIX-*`。

## 1. 当前基线

2026-12-30 的代码基线为 `9932761`。按第 5 节命令运行 Debug 和 Release 完整套件，每次实测 **900 个，891 通过、0 失败、9 跳过**，退出码均为 0。跳过的 9 个用例需要真机环境。

近期功能改动、数据安全修复和待真机验收项见[交接文档的当前续接基线](HANDOVER.md#当前续接基线)。

### 历史构建与验收记录（2026-11-13）

```text
仓库：D:\Users\zyh\Desktop\NLCL\NLMCL
代码 HEAD：e6b4287（资源页目录上下文修复）
构建：2026-11-13 21:22 Release
测试：NLMCL.Tests Total 798 / Failed 0 / Skipped 9
exe：2,300,416 字节（Release net48）
schemaVersion：9
```

当时的 Release 构建产物路径

```text
src\NLMCL.App\bin\Release\net48\NLMCL.exe
```

运行前先确认没有同名 NLMCL 进程占用；Low 完整性目录下 exe 可启动，但 Forge 写入游戏目录会失败。

## 2. 架构铁律

```text
NLMCL.App
  └─ NLMCL.App.ViewModels（零 WPF）
       └─ NLMCL.Core
            └─ NLMCL.Abstractions
NLMCL.Core.Pcl / NLMCL.Core.Pcl.Vb 只在组合根注入
```

- `NLMCL.Core` 永不引用 `NLMCL.Core.Pcl`。
- 只有 `NLMCL.App/App.xaml.cs` 知道具体实现。
- PCL `Vendor/` 文件不与上游产生差异；适配只写 `Shim/` 与顶层适配器。
- 不提交 `pcl_src/`、`third_party/` 改动（MeloongCore 原样）。
- 未经允许不提交、不推送 GitHub。

## 3. 已完成且容易忘的功能

### 局域网

- UDP 组播 `224.0.2.60:4445`
- 扫描器枚举所有 IPv4 网卡逐个加入组播（`FIX-87`）
- 显示“已监听/未监听：网卡名 地址”
- 二维码分享：房间行 + 顶栏「地址二维码」（`FIX-86`，QRCoder）
- 校园网客户端隔离无法靠扫描绕过；跨机走热点/VPN/中转

### CurseForge

- 搜索：mcim `https://mod.mcimirror.top/curseforge/v1`
- 单文件链接安装：cfwidget
- `.zip` 整合包导入：manifest.json → projectID/fileID → mcim 直链（`FIX-88`）
- 搜索必须带 `sortField=2&sortOrder=desc`，否则结果不相关（`FIX-85`）
- 整合包目录按 classId：`mods` / `resourcepacks` / `shaderpacks` / `datapacks`（`FIX-91`）
- 更新检查：`fingerprint → exactMatches → latestFilesIndexes`（`FIX-90`）
- Mods 更新检查 4 路并发，结果回 UI 线程写回（`FIX-95`）

### MainViewModel 现状（重要，勿重复“拆分”）

已经拆出的独立 ViewModel：

```text
SettingsViewModel
DownloadViewModel
ModsViewModel
ResourceViewModel
SkinViewModel
LanScanViewModel
LaunchConsoleViewModel
CacheCleanupViewModel
SettingsTransferViewModel
WizardViewModel
```

`MainViewModel` 仍约 6700 行，但剩下的是：

- 壳层/导航
- 当前实例与多目录
- 启动编排
- 账号/皮肤/服务器/快照/修复的协调
- 跨页面状态

**它不是“还没拆过的上帝类”**，不要把“再拆一次 MainViewModel”当成待办。
只有出现明确、可独立测试的职责时，才做增量抽取（例如启动编排），不动导航/壳层。

### 设置/主题

- schema 9；`reduceMotion`、`portable.flag`、`updateFeedUrl` / `checkLauncherUpdatesOnStartup`
- 高对比度调色板不再纯黑/纯白
- 页面本地 `Design.xaml` 会遮挡 Window 主题；`AppearanceService` 已把覆盖层下发到页面资源
- 设置搜索、Ctrl+F、Esc、窄窗口已做

### 整合包

- Modrinth `.mrpack` 导入 + 原地更新/回滚；备份与 manifest 在实例内 `.nlmcl-modpack.json`
- CurseForge `.zip` 导入；文件按项目 classId 落到正确目录（`FIX-91`）；整合包更新仍只支持 Modrinth
- 更新只删除旧清单里的 mod，玩家自加 Mod 保留
- 不支持 Quilt

## 4. 已知限制

- 校园网客户端隔离：LAN 扫描/直连不可用；中转/热点/VPN 后置
- 字节级下载进度：PCL `LoaderDownload` + 资源/整合包/版本安装均已显示 MB/MB（`FIX-89`）
- 二进制下载：官方 CDN 优先，失败回退 BMCLAPI（`FIX-94`）
- 启动器更新检查：只展示下载页，自动下载/校验/替换未做（刻意不静默替换）
- 整合包更新：Modrinth 可原地更新/回滚；CurseForge 仅导入
- 深色主题仍有个别硬编码；实例级渲染器未做
- MUA/微软皮肤上传：未真机验证
- 代码签名：未做
- 中转/P2P/联机大厅：用户要求放最后，不做
- 不要把 MainViewModel 再当成“未拆分”对象

## 5. 验证命令

在仓库根目录按需任选一条。脚本先构建 `NLMCL.sln`，再用 xUnit 控制台运行同一配置的测试程序集。省略 `-Configuration` 时默认使用 Debug。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1 -Configuration Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1 -Configuration Debug
```

Release 运行 `tests\NLMCL.Tests\bin\Release\net48\NLMCL.Tests.dll`，Debug 运行 `tests\NLMCL.Tests\bin\Debug\net48\NLMCL.Tests.dll`。

测试前检查内存/CPU，单次启动，避免重复 UIAutomation 枚举。

## 6. 续接顺序

非服务器项优先：

1. 启动器自动更新安装（下载/校验/替换/回滚，需明确安全边界）
2. 深色主题硬编码清理、实例级渲染器
3. 关键路径真机回归（Forge/NeoForge、Modrinth 更新/回滚、邀请链接）
4. 不要重复拆 MainViewModel，也不要重做已完成的 T1–T9

服务器项最后：

- 中转 Relay
- P2P 打洞
- 联机大厅
