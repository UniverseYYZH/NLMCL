# 设置状态迁移：默认 Java 路径

> 日期：2026-11-07
> 结论：`DefaultJavaPath` 的持有权迁到 SettingsViewModel，MainViewModel 保留兼容代理；Java 探测列表与命令仍在 MainViewModel。全量测试 525 个，0 失败，9 跳过。

## 迁移内容

### SettingsViewModel

新增：

```csharp
[ObservableProperty]
private string? _defaultJavaPath;

public event EventHandler? DefaultJavaPathChanged;
```

### MainViewModel

移除原字段，保留兼容代理：

```csharp
public string? DefaultJavaPath
{
    get => Settings?.DefaultJavaPath;
    set { ... Settings.DefaultJavaPath = value; }
}
```

### 生效链

```text
Java 单选项
→ SelectedJava（仍在 MainViewModel）
→ DefaultJavaPath（SettingsViewModel）
→ DefaultJavaPathChanged
→ 刷新 EffectiveJavaText / Detail
→ 保存设置
```

- 启动时 Java 选择逻辑不变
- 自定义 Java 添加 / 重新探测逻辑不变
- `JavaOptions` 列表仍由 MainViewModel 维护

## 测试

新增：

- `Settings_view_model_owns_default_java_path`

全量：

```text
NLMCL.Tests  Total: 525, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测设置页：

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

仍在 MainViewModel：

- Java 探测列表 `JavaOptions`
- `SelectedJava`
- Java 探测/添加命令

## 边界

- 本轮只迁移 Java 路径状态。
- Java 探测列表、探测命令、启动时 Java 选择仍留在 MainViewModel。
- 未提交、未推送。
