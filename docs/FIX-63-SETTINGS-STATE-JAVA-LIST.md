# 设置状态迁移：Java 列表 / 选择

> 日期：2026-11-07
> 结论：`JavaOptions` / `SelectedJava` / `JavaStatus` / `IsScanningJava` 的持有权迁到 SettingsViewModel；探测与添加命令仍在 MainViewModel。全量测试 526 个，0 失败，9 跳过。

## 迁移内容

### SettingsViewModel

新增自己的状态：

```csharp
public ObservableCollection<JavaOption> JavaOptions { get; }
[ObservableProperty] private JavaOption? _selectedJava;
[ObservableProperty] private string _javaStatus = "尚未探测";
[ObservableProperty] private bool _isScanningJava;
```

选中项变化时：

- 同步 `DefaultJavaPath`
- 刷新 `EffectiveJavaText` / `EffectiveJavaDetailText`
- 同步列表里的 `IsSelected`

`EffectiveJavaText` / `Detail` 现在直接由 SettingsViewModel 自己计算。

### MainViewModel

保留兼容代理：

- `JavaOptions`
- `SelectedJava`
- `JavaStatus`
- `IsScanningJava`

移除 `OnSelectedJavaChanged`；选中逻辑统一由 SettingsViewModel 处理。

Java 探测 / 添加命令仍在 MainViewModel：

- `RefreshJavaAsync`
- `AddJavaAsync`
- `SyncJavaSelection`

它们操作 SettingsViewModel 的集合。

## 生效链

```text
Java 单选项
→ SettingsViewModel.SelectedJava
→ DefaultJavaPath
→ DefaultJavaPathChanged
→ 保存设置
```

## 测试

新增：

- `Settings_view_model_owns_java_list_and_selection`

全量：

```text
NLMCL.Tests  Total: 526, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
Java 运行时
重新探测
添加 Java…
```

## 当前迁移进度

已迁入 SettingsViewModel：

- 下载限速 / 线程 / 镜像
- 主题 / 缩放
- 内存 / JVM / 游戏参数
- 启动页 / 自动快照 / 关闭行为
- 默认 Java 路径
- Java 列表 / 选中项 / 状态

仍在 MainViewModel：

- Java 探测与添加命令（依赖 IJavaLocator / IFilePicker）

## 边界

- 本轮迁移 Java 列表与选择状态。
- 探测逻辑、添加文件逻辑没有重写，仍由 MainViewModel 调用服务。
- 未提交、未推送。
