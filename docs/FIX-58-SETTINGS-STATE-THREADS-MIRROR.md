# 设置状态迁移：下载线程 / 镜像

> 日期：2026-11-07
> 结论：`SelectedThreads` / `UseMirror` 的持有权迁到 SettingsViewModel，MainViewModel 保留兼容代理；全量测试 521 个，0 失败，9 跳过。

## 迁移内容

### SettingsViewModel

新增自己的状态：

```csharp
[ObservableProperty] private string _selectedThreads = "6";
[ObservableProperty] private bool _useMirror = true;
```

对应事件：

- `ThreadsChanged`
- `MirrorChanged`

### MainViewModel

移除 `_selectedThreads` / `_useMirror` 字段，保留兼容代理：

```csharp
public string SelectedThreads
{
    get => Settings?.SelectedThreads ?? "6";
    set { ... Settings.SelectedThreads = value; }
}

public bool UseMirror
{
    get => Settings?.UseMirror ?? true;
    set { ... Settings.UseMirror = value; }
}
```

### 生效链

线程：

```text
SettingsPage 下拉
  → SettingsViewModel.SelectedThreads
  → ThreadsChanged
  → MainViewModel 应用 ApplyThreadCount + Download.Parallelism
  → 保存设置
```

镜像：

```text
SettingsPage 复选框
  → SettingsViewModel.UseMirror
  → MirrorChanged
  → MainViewModel 应用 IMirrorSwitch
  → 刷新摘要 DownloadSourceText
  → 保存设置
```

## 测试

新增 `Settings_view_model_owns_threads_and_mirror_state`：

- 设置 `Settings.SelectedThreads`
- 设置 `Settings.UseMirror`
- MainViewModel 兼容代理同步
- SettingsViewModel 自身保留状态

全量：

```text
NLMCL.Tests  Total: 521, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测设置页：

```text
当前生效
下载线程
下载限速
使用国内镜像（BMCLAPI）
```

## 边界

- 迁移的是状态持有权与变更通知。
- 下载线程/镜像的原有应用逻辑没有重写。
- 主题、缩放、内存、Java、启动页、自动快照、关闭行为仍在 MainViewModel。
- 未提交、未推送。
