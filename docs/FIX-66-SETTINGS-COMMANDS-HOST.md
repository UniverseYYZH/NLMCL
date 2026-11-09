# 设置命令解耦：ISettingsCommandHost

> 日期：2026-11-07
> 结论：目录、日志、诊断、重置命令由 SettingsViewModel 持有，通过 ISettingsCommandHost 调用宿主行为；全量测试 527 个，0 失败，9 跳过。

## 背景

Step 3R 后 SettingsViewModel 已注入日志路径/Cache/Transfer，但仍直接转发 MainViewModel 的命令。
Step 3S 把命令入口收到 SettingsViewModel，用接口隔离具体宿主。

## 新增接口

```csharp
public interface ISettingsCommandHost
{
    Task PickGameDirectoryAsync();
    void OpenGameDirectory();
    void OpenLogsFolder();
    void CreateDiagnosticBundle();
    Task ResetAppearanceDefaultsAsync();
    Task ResetDownloadDefaultsAsync();
    Task ResetLaunchDefaultsAsync();
    Task ResetAllDefaultsAsync();
}
```

MainViewModel 实现该接口。

## SettingsViewModel

新增：

```csharp
ISettingsCommandHost? commands
```

设置页命令改为 SettingsViewModel 自己生成：

- `PickGameDirectoryCommand`
- `OpenGameDirectoryCommand`
- `OpenLogsFolderCommand`
- `CreateDiagnosticBundleCommand`
- `ResetAppearanceDefaultsCommand`
- `ResetDownloadDefaultsCommand`
- `ResetLaunchDefaultsCommand`
- `ResetAllDefaultsCommand`

命令内部调用 `_commands` 对应方法。

## 效果

- 设置页绑定不变
- 目录选择、日志、诊断、重置逻辑仍在 MainViewModel
- SettingsViewModel 不再直接依赖 MainViewModel 的命令属性
- MainViewModel 仍实现宿主行为，负责跨页面协调

## 测试

- 现有设置页渲染测试、重置测试通过
- 全量：

```text
NLMCL.Tests  Total: 527, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测设置页：

```text
打开日志目录
生成诊断包
重置外观
全部重置
```

## 边界

- 命令入口已迁移，具体行为仍由 MainViewModel 执行。
- 目录选择后的版本扫描、状态更新仍由主 VM 协调。
- 未提交、未推送。
