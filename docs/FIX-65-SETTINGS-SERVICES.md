# 设置页服务解耦：日志路径 / Cache / Transfer

> 日期：2026-11-07
> 结论：SettingsViewModel 不再依赖 MainViewModel 获取日志目录、Cache、Transfer；改为构造注入。全量测试 527 个，0 失败，9 跳过。

## 解耦内容

### SettingsViewModel

新增构造依赖：

```csharp
IAppPaths? paths
CacheCleanupViewModel? cache
SettingsTransferViewModel? transfer
```

对应属性：

```csharp
public string LogDirectory => _paths != null
    ? Path.Combine(_paths.DataRoot, "logs")
    : _host.LogDirectory;

public CacheCleanupViewModel Cache => _cache ?? _host.Cache;
public SettingsTransferViewModel Transfer => _transfer ?? _host.Transfer;
```

同时改为自己计算：

- `DownloadSourceText`
- `DownloadRetryText`

### MainViewModel

创建 SettingsViewModel 时传入：

```csharp
new SettingsViewModel(this, _javaLocator, _filePicker, _paths, Cache, Transfer)
```

保留 host 作为兼容兜底，但设置页的日志/Cache/Transfer 已直接使用注入对象。

## 测试

新增：

- `Settings_view_model_uses_injected_services`
  - LogDirectory 来自 IAppPaths
  - Cache 与 Main 的 Cache 同一实例
  - Transfer 与 Main 的 Transfer 同一实例
  - DownloadSourceText 由自身 UseMirror 计算

全量：

```text
NLMCL.Tests  Total: 527, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
当前生效
缓存清理
设置导入导出
日志与诊断
```

## 边界

- 本轮只解耦只读路径与两个子 ViewModel。
- 目录选择、重置、诊断等命令仍通过 MainViewModel 兼容入口。
- 未提交、未推送。
