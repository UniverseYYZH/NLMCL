# Mods 更新检查并发化

> 日期：2026-11-08
> 结论：更新检查改为 4 路有上限并发；检查器只返回结果，ModEntry 由 UI 线程统一写回。全量测试 553 个，0 失败，9 跳过。

## 问题

旧流程：

```text
foreach mod
  → Modrinth
  → CurseForge
```

串行，Mod 多时首屏等待很长。

直接并发又有风险：

```text
检查器在后台线程改 ModEntry
→ WPF 绑定收到跨线程 PropertyChanged
```

## 实现

### 1. 检查器返回结果，不直接改 ModEntry

新增：

```text
ModUpdateInfo
  LatestVersion
  ProjectUrl
```

接口改为：

```csharp
Task<ModUpdateInfo?> CheckAsync(...)
```

`ModrinthUpdateChecker` / `CurseForgeUpdateChecker` 只返回结果。

### 2. 有上限并发

`ModsViewModel.CheckUpdatesAsync`：

```text
快照 Mods
→ Task.Run 4 路并发
→ SemaphoreSlim(4)
→ 每个 mod 独立失败
→ Task.WhenAll
→ 回到 UI 线程写回 ProjectUrl / LatestVersion
```

### 3. UI 线程写回

结果统一在 `await Task.WhenAll(...).ConfigureAwait(true)` 之后处理：

```csharp
mod.ProjectUrl = update.ProjectUrl;
mod.LatestVersion = update.LatestVersion;
```

避免后台线程触发 WPF 绑定通知。

## 测试

新增：

```text
Update_check_runs_concurrently_and_applies_results
```

Fake checker 统计并发峰值，断言：

```text
MaxConcurrency >= 2
LatestVersion = 2.0
StatusText = 发现 2 个模组有新版本。
```

全量：

```text
NLMCL.Tests  Total: 553, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 03:29:18
2,062,848 字节
```

## 边界

- 并发上限 4，避免一次打太多请求。
- 单个 mod 失败不会影响其他 mod。
- 检查结果不自动下载/替换文件。
- 未提交、未推送。
