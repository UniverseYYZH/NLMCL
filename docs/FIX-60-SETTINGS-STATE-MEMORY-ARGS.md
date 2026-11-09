# 设置状态迁移：内存 / 启动参数

> 日期：2026-11-07
> 结论：`DefaultMemoryMb` / `DefaultJvmArgs` / `DefaultGameArgs` 的持有权迁到 SettingsViewModel，MainViewModel 保留兼容代理；全量测试 523 个，0 失败，9 跳过。

## 迁移内容

### SettingsViewModel

新增自己的状态：

```csharp
[ObservableProperty] private int _defaultMemoryMb = 2048;
[ObservableProperty] private string _defaultJvmArgs = string.Empty;
[ObservableProperty] private string _defaultGameArgs = string.Empty;
```

新增事件：

- `MemoryChanged`
- `LaunchArgsChanged`

### MainViewModel

移除原字段，保留兼容代理：

```csharp
public int DefaultMemoryMb
public string DefaultJvmArgs
public string DefaultGameArgs
```

### 生效链

```text
SettingsPage
  → SettingsViewModel.DefaultMemoryMb / DefaultJvmArgs / DefaultGameArgs
  → MemoryChanged / LaunchArgsChanged
  → MainViewModel 保存设置
  → 启动时仍按原逻辑拼接 JVM / 游戏参数
```

- 内存预设命令仍通过 Window DataContext 调用，行为不变。
- 启动参数拼接逻辑没有重写。
- 默认 Java 仍留在 MainViewModel，下一步单独迁移。

## 测试

新增：

- `Settings_view_model_owns_memory_and_launch_args`

全量：

```text
NLMCL.Tests  Total: 523, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测设置页：

```text
新实例默认内存
默认启动参数
JVM 参数
游戏参数
```

## 当前迁移进度

已迁入 SettingsViewModel：

- 下载限速
- 下载线程
- 下载镜像
- 主题
- 两档缩放
- 默认内存
- 默认 JVM / 游戏参数

仍在 MainViewModel：

- 默认 Java
- 启动页
- 自动快照
- 关闭行为

## 边界

- 只迁移状态与保存通知。
- 参数拼接、Java 探测、启动逻辑没有重写。
- 未提交、未推送。
