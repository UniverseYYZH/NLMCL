# 设置状态迁移：下载限速（试点）

> 日期：2026-11-07
> 结论：`SelectedSpeedLimit` 的持有权从 MainViewModel 迁到 SettingsViewModel，MainViewModel 只保留兼容代理；全量测试 520 个，0 失败，9 跳过。

## 目标

Step 3J 的第一小步：先选一个边界清晰、影响面小的设置项，验证「SettingsViewModel 真正持有状态」的迁移路径。

选择下载限速，因为：

- 只影响设置页和下载应用器
- 不参与启动参数、页面切换、账号逻辑
- 有现成映射和测试

## 实现

### SettingsViewModel

新增自己的状态：

```csharp
[ObservableProperty]
private string _selectedSpeedLimit = "不限速";

public event EventHandler? SpeedLimitChanged;

partial void OnSelectedSpeedLimitChanged(string value)
{
    SpeedLimitChanged?.Invoke(this, EventArgs.Empty);
}
```

### MainViewModel

- 移除 `_selectedSpeedLimit` 字段和 `OnSelectedSpeedLimitChanged`
- 保留兼容代理：

```csharp
public string SelectedSpeedLimit
{
    get => Settings?.SelectedSpeedLimit ?? "不限速";
    set { ... Settings.SelectedSpeedLimit = value; }
}
```

- 创建 Settings 后订阅 `SpeedLimitChanged`：

```csharp
Settings.SpeedLimitChanged += (_, __) => OnSettingsSpeedLimitChanged();
```

- 应用限速和保存仍由 MainViewModel 的现有逻辑完成，避免改变下载栈行为。

### 生效链

```text
SettingsPage 下拉
  → SettingsViewModel.SelectedSpeedLimit
  → SpeedLimitChanged
  → MainViewModel.OnSettingsSpeedLimitChanged
  → IDownloadTuning.ApplySpeedLimit
  → SaveAppearanceAsync
```

## 测试

新增：

- `Settings_view_model_owns_speed_limit_state`
  - 设置 `vm.Settings.SelectedSpeedLimit`
  - 兼容代理 `vm.SelectedSpeedLimit` 同步
  - SettingsViewModel 自身仍持有新值

全量：

```text
NLMCL.Tests  Total: 520, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

- 设置页正常显示「当前生效」「下载限速」「关闭窗口行为」

## 边界

- 本轮只迁移下载限速一个状态。
- 下载线程、镜像、主题、缩放、内存、Java、启动页、自动快照、关闭行为仍由 MainViewModel 持有。
- 这是迁移路径验证，不是一次性搬空。
- 未提交、未推送。
