# 设置页搜索与分区筛选

> 日期：2026-11-07
> 结论：设置页增加搜索框与分区快捷筛选；同时修复设置页 DataContext 未生效导致命令空绑定的问题。全量测试 528 个，0 失败，9 跳过。

## 新增能力

### 搜索框

设置页顶部新增搜索框，按关键词过滤设置分组。

### 分区筛选

快捷按钮：

- 全部
- 通用
- 游戏与 Java
- 外观
- 下载
- 日志与诊断
- 数据与备份

点击后直接设置搜索关键词，过滤到对应分组。

### 实现

- `SettingsViewModel.SettingsSearchText`
- `SettingsViewModel.FilterSettingsCommand`
- `SettingsSearchVisibilityConverter`
- 每个分组用 `Tag` 保存关键词
- 分组 `Visibility` 通过 `MultiBinding` 绑定 `Tag` + `SettingsSearchText`

## 修复的 Bug

### 现象

设置页搜索、命令点击无反应；搜索框即使有文本，分组也不过滤。

### 原因

`SettingsPage` 原来通过：

```xml
DataContext="{Binding Settings, RelativeSource={RelativeSource AncestorType=Window}}"
```

在 `MainWindow.InitializeComponent()` 阶段，Window 的 DataContext 还没赋值，导致 SettingsPage 的 DataContext 为空；后续命令与搜索属性都绑定不到。

### 修复

- `MainWindow.xaml` 给 SettingsPage 命名 `SettingsView`
- `MainWindow` 构造中显式设置：

```csharp
SettingsView.DataContext = _viewModel.Settings;
```

- 增加渲染测试断言：

```csharp
Assert.Same(vm.Settings, settingsView.DataContext);
```

## 验证

全量：

```text
NLMCL.Tests  Total: 528, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

- 搜索 `Java`：游戏与 Java 可见，其余分组隐藏
- 点击「全部」：所有分组恢复
- 点击「下载」：只显示下载与网络
- 搜索框占位文本正常

## 边界

- 搜索只过滤分组，不改变设置值。
- 分组筛选不写入设置文件。
- 未提交、未推送。
