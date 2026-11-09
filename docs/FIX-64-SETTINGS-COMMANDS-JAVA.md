# 设置命令迁移：Java 探测 / 添加

> 日期：2026-11-07
> 结论：`RefreshJavaAsync` / `AddJavaAsync` 迁到 SettingsViewModel；MainViewModel 保留兼容入口；全量测试 526 个，0 失败，9 跳过。

## 迁移内容

### SettingsViewModel

新增依赖：

```csharp
IJavaLocator? javaLocator
IFilePicker? filePicker
```

新增命令：

- `RefreshJavaAsync`
  - 调用 IJavaLocator
  - 重建自动项 + 探测项 + 自定义项
  - 恢复 DefaultJavaPath 选中
  - 更新 JavaStatus / IsScanningJava
- `AddJavaAsync`
  - 调用 IFilePicker
  - 校验文件存在
  - 加入列表并选中
  - 触发 SaveRequested

新增事件：

```csharp
public event EventHandler? SaveRequested;
```

### MainViewModel

- 构造 SettingsViewModel 时传入 `_javaLocator` / `_filePicker`
- 订阅 `SaveRequested` 执行保存
- 保留兼容方法入口：

```csharp
public Task AddJavaAsync() => Settings.AddJavaAsync();
public Task RefreshJavaAsync() => Settings.RefreshJavaAsync();
```

- `EnsureJavaScannedAsync` 仍通过这些入口调用
- 原有测试无需改调用点

## 生效链

```text
设置页「重新探测」
→ SettingsViewModel.RefreshJavaAsync
→ IJavaLocator
→ JavaOptions / SelectedJava / JavaStatus
```

```text
设置页「添加 Java…」
→ SettingsViewModel.AddJavaAsync
→ IFilePicker
→ JavaOptions / SelectedJava
→ SaveRequested
```

## 测试

- 现有 `JavaManagementTests`、`JavaCustomPathTests` 通过
- 全量：

```text
NLMCL.Tests  Total: 526, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

- 设置页进入正常
- 点击「重新探测」命令已从 SettingsViewModel 执行

## 边界

- 探测/添加逻辑从 MainViewModel 搬到 SettingsViewModel，但服务实现未改。
- MainViewModel 保留兼容入口，避免旧调用断裂。
- 未提交、未推送。
