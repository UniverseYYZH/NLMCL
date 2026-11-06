# 交接文档（Handover）

> 写给接手的人：这份文档说明**项目现在到哪一步、怎么跑、还剩什么、哪些坑别踩**。
> 最后更新：2026-11-06（提交 `2dd3350`）

---

## 1. 一句话现状

NLMCL 是 Minecraft Java 版启动器，已从上游的 Python/Flet 版**重写为 C#/WPF**，功能覆盖上游 v1.0.0 清单 10 项
（扫描启动、原版+Fabric+Forge+NeoForge、Java 运行时、账号、联机、快照、主题缩放、皮肤、联机扫描），
并额外做了在线资源、整合包、Mod 管理、崩溃分析、多开等。**测试 463 个全绿（9 跳过）**。

仓库：`https://github.com/ZackWatts1145/NLMCL-CSharp`（**私有**）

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

## 4. 最近这批改动（2026-11-05 ~ 11-06）

| 提交 | 内容 |
|---|---|
| `2dd3350` | 崩溃判定识别 `VerifyError` / `NoSuchMethodError` → 提示"模组与游戏版本不匹配" |
| `582bd1d` | 修 Mod 页缺 `BoolToVisibility` 导致的崩溃；重复崩溃弹窗去重 |
| `8ed6296` | Modrinth 资源改用自带 `HttpFileDownloader`（PCL ModNet 拉 CDN 报"小文件下载失败"） |
| `a17ae65` | Mod 前置依赖检查（解析 `fabric.mod.json` 的 `depends`，缺的标红） |
| `0259863` | 下载中途可取消（版本安装 / 加载器 / 资源 / mod） |
| `b960661` | **Mod 目录改为问 PCL 的版本隔离结果**（`McInstance.PathIndie`），与启动一致 |
| `8e12526` | 修"退出登录后无法切换账号" |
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
| 全局默认游戏参数 | ❌ 未做 |

**P0 已清空**，只差"全局默认游戏参数"这一项。

### P1

| 项 | 状态 |
|---|---|
| 账号令牌安全（DPAPI） | ✅ 早已完成 |
| 下载限速 | ❌ |
| 缓存清理 | ❌ |
| 关闭窗口 / 托盘 | ❌ |
| 默认页 | ❌ |
| 设置导入导出 | ❌ |
| 自动快照 | ❌ |

### P2

手动检查更新、便携模式、代理、多游戏目录、设置搜索、字体/动效/无障碍 —— **全部未做**。

### 结构债

- `MainViewModel` 约 3200 行，设置相关逻辑仍在里面。
- `IAppSettingsService` 未抽出，"读—改—写"分散在多处（`SaveAppearanceAsync` 等）。
- **建议**：再加 2~3 张设置卡之前，先抽 `SettingsViewModel` + `IAppSettingsService`。

---

## 6. 已知问题 / 限制（别当成 bug 再修一遍）

| 现象 | 说明 |
|---|---|
| 离线账号皮肤在游戏内不显示 | MC 机制：皮肤来自 profile textures。要游戏内生效需 CSL 模组 / 服务端 SkinsRestorer / authlib |
| 名字撞正版时不再自动显示对方皮肤 | 刻意设计：默认 Steve，手动点「查同名正版皮肤」 |
| `VerifyError` 崩溃 | 模组 jar 编译版本与运行版本不符，启动器无法修，只能报作者 |
| CurseForge 依赖第三方镜像（mcim） | 上游不稳定；`downloadUrl` 为 null 的文件会被跳过；无依赖解析 |
| 微软 client id 是内置公共 id | 可能被吊销 → 所有用户需重新登录。可用设置或 `NLMCL_MS_CLIENT_ID` 覆盖 |
| AutoModpack 的模组不在 mods 目录 | 它下到 `automodpack/modpacks/<包>/mods`，Mod 管理页看不到，属正常 |
| PCL ModNet 拉 Modrinth/ForgeCDN 失败 | 已绕开：这两类都用自带 `HttpFileDownloader` |

---

## 7. 发版流程（已跑通过）

```powershell
dotnet publish src\NLMCL.App\NLMCL.App.csproj -c Release -o artifacts\publish
# 压缩发布物，确保 exe 名为 NLMCL.exe
gh release create v1.0.x <assets> --target <完整 40 位 sha> --notes-file notes.md
```

- `--target` **必须用完整 SHA**，短 SHA 会 HTTP 422。
- `gh` 必须在仓库目录内执行。
- 历史版本 v1.0.0 ~ v1.0.3 都已发布；v1.0.3 是最后一个正式版。

---

## 8. 验证清单（交付前自查）

1. `scripts\test.ps1` 全绿（当前 463 / 跳过 9）
2. 冒烟打开：本地版本 → 启动与日志 → 联机房间 → 设置 → 版本下载 → 导入资源 → Mod 管理 → 皮肤
   （**每个页面都要点开**，XAML 资源错误只在渲染时暴露）
3. 启动一个实例，确认 `%APPDATA%\NLMCL\last-launch.txt` 里有 `--gameDir` 且路径符合预期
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
3. 挑一件 P1（推荐**设置导入导出**或**缓存清理**），改动小、收益明确

有疑问时优先看 `docs/` 下的 FIX-* 文档——每个坑都有记录，包括踩坑过程。
