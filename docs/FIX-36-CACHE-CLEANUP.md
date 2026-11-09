# 缓存清理（P1）

> 日期：2026-11-06
> 结论：新增安全的缓存扫描/清理；测试 467 个，0 失败，9 跳过。

## 背景

HANDOVER 的 P1 里有「缓存清理」。直接删 `assets` / `libraries` 会破坏实例，
所以这次只清理**启动器自己的、可重建的临时文件**，并把「不能碰什么」写进服务边界。

同时修复了设置页的一个入口 bug：原来的 `if (IsDownloadSection) if (IsSettingsSection)`
把设置页的 Java 扫描和缓存扫描都嵌在了「下载页」条件下，进入设置页时实际不会自动扫描。
现在两个分支拆开，进入设置页会扫描 Java 与缓存。

## 清理范围

| 类别 | 内容 | 保护 |
|---|---|---|
| 下载分块缓存 | 当前游戏目录下超过 6 小时的 `*.parts` 目录 | 最近 6 小时的不动（可能仍在下载） |
| 诊断临时目录 | `%TEMP%\nlmcl-diag-*` | 只删顶层匹配目录 |
| 临时日志 | `%TEMP%\nlmcl-download.log`、`nlmcl-startup.log` | 只删这两个固定文件 |
| 旧日志 | `%APPDATA%\NLMCL\logs` 下 14 天前的 `*.log` | 最近日志保留 |
| 损坏设置备份 | `settings.json.broken` | 只删该文件 |

**绝不删除**：`assets`、`libraries`、`versions`、`saves`、`mods`、`config`、
`options.txt`、账号文件、实例设置。

## 实现

- `NLMCL.Abstractions/CacheCleanup.cs`
  - `CacheCategory` / `CacheCleanupResult` / `ICacheCleaner`
- `NLMCL.Core/Maintenance/CacheCleaner.cs`
  - 扫描与清理；所有路径都做 `IsUnder` 根目录校验
  - 目录/文件访问异常逐项记录，不因一个失败中断全部
- `NLMCL.App.ViewModels/CacheCleanupViewModel.cs`
  - 独立 ViewModel（不继续堆进 MainViewModel）
  - 勾选类别、重新扫描、清理选中、确认框
  - `FormatBytes` 统一显示 B/KB/MB/GB
- `SettingsPage.xaml`
  - 新增「缓存清理」卡片；每类显示大小与数量
- `App.xaml.cs`
  - 注册 `ICacheCleaner`，由组合根注入

## 回归测试

新增 `CacheCleanerTests`：

1. `Scans_and_cleans_only_selected_safe_categories`
   - 旧 `*.parts` 被统计并删除；最近 `*.parts` 保留
   - 旧日志删除、新日志保留
   - `.broken`、诊断临时目录、临时日志删除
   - `saves/world/level.dat` 不受影响
   - 返回的 `FreedBytes`、`DeletedCount`、`Errors` 正确
2. `Missing_game_directory_is_safe`
   - 游戏目录不存在时不抛异常、不误报下载分块

全量：`Total: 467, Errors: 0, Failed: 0, Skipped: 9`。

## 验证方式

1. 设置页 → 缓存清理 → 自动扫描
2. 勾选「下载分块缓存」等 → 清理选中
3. 确认对话框列出类别和总大小
4. 清理后重新扫描，对应类别消失；存档仍可正常打开
5. 进入设置页时不再需要手动点「重新扫描」（入口已接上）

## 手工验证（2026-11-06）

1. 启动 18:52:55 的 Release exe，进入设置页，缓存卡片自动扫描到「临时日志 2.4 KB / 2 项」。
2. 点「清理选中」→ 确认框 → 是；`%TEMP%\nlmcl-download.log` 与 `nlmcl-startup.log` 被删除，状态显示「已清理 2 项，释放 2.4 KB」。
3. 在 `E:\NLMCL-game\.minecraft\versions\1.21.11\mods\` 放一个 1 MB、8 小时前的 `test-cache.jar.parts`：
   - 重新扫描能识别为「下载分块缓存 1.0 MB」；
   - 清理后目录消失，状态「已清理 1 项，释放 1.0 MB」；
   - 同目录的存档未受影响。

## 后续

下一步建议抽 `IAppSettingsService`，再做「设置导入导出」；
这样新增设置卡时不会继续复制「读—改—写」逻辑。
