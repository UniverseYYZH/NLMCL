# 设置状态迁移：启动页 / 自动快照 / 关闭行为

> 日期：2026-11-07
> 结论：`SelectedDefaultPage` / `AutoSnapshotBeforeLaunch` / `SnapshotRetention` / `SelectedCloseBehavior` 的持有权迁到 SettingsViewModel，MainViewModel 保留兼容代理；全量测试 524 个，0 失败，9 跳过。

## 迁移内容

### SettingsViewModel

新增自己的状态：

```csharp
[ObservableProperty] private string _selectedDefaultPage = "本地版本";
[ObservableProperty] private bool _autoSnapshotBeforeLaunch;
[ObservableProperty] private int _snapshotRetention = 5;
[ObservableProperty] private string _selectedCloseBehavior = "退出";
```

新增统一事件：

```csharp
public event EventHandler? GeneralChanged;
```

四项任一变化都触发 `GeneralChanged`。

### MainViewModel

移除原字段，保留兼容代理：

- `SelectedDefaultPage`
- `AutoSnapshotBeforeLaunch`
- `SnapshotRetention`
- `SelectedCloseBehavior`

### 生效链

```text
SettingsPage
→ SettingsViewModel 的四个状态
→ GeneralChanged
→ MainViewModel 保存设置
```

- 启动页选择逻辑不变
- 自动快照逻辑不变
- 关闭行为/托盘逻辑不变

## 测试

新增：

- `Settings_view_model_owns_general_page_snapshot_and_close_state`

全量：

```text
NLMCL.Tests  Total: 524, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
启动页面
关闭窗口行为
启动前自动快照
```

## 当前迁移进度

已迁入 SettingsViewModel：

- 下载限速 / 线程 / 镜像
- 主题 / 缩放
- 内存 / JVM / 游戏参数
- 启动页 / 自动快照 / 关闭行为

仍在 MainViewModel：

- 默认 Java 路径
- Java 探测列表与命令

## 边界

- 只迁移状态与保存通知。
- 启动页切换、自动快照、关闭/托盘逻辑没有重写。
- 未提交、未推送。
