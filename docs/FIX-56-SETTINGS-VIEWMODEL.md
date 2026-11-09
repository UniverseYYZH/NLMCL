# 设置页 SettingsViewModel 边界拆分（第一阶段）

> 日期：2026-11-07
> 结论：设置页从主窗口 DataContext 中独立出自己的 SettingsViewModel；当前状态仍由 MainViewModel 持有，后续再把状态与命令迁入。全量测试 519 个，0 失败，9 跳过。

## 为什么分阶段

`MainViewModel` 仍然很大，但设置绑定散布在主题、下载、Java、快照、关闭行为等多个领域，
一次搬空会同时动到保存、应用器和大量测试。先做**视图边界**：

- 设置页不再直接绑定 MainViewModel
- MainViewModel 暴露 `Settings`
- SettingsViewModel 先做投影/转发
- 行为保持不变

这样后续可以逐项把状态与命令搬进 SettingsViewModel，而不是大爆炸式重构。

## 实现

### SettingsViewModel

新增 `SettingsViewModel`：

- 持有 MainViewModel
- 订阅主 ViewModel 的 PropertyChanged，并向设置页转发
- 投影设置页需要的只读值：
  - 当前生效摘要
  - 目录/磁盘/日志
  - Java 状态
  - 下载源/重试说明
- 双向代理设置值：
  - 主题 / 缩放
  - 下载线程 / 限速
  - 内存 / 参数
  - 启动页 / 自动快照 / 关闭行为
- 转发命令：
  - 目录选择/打开
  - Java 探测/添加
  - 内存预设
  - 日志/诊断
  - 分区重置

`Cache` / `Transfer` 先直接转发已有子 ViewModel。

### MainViewModel

新增：

```csharp
public SettingsViewModel Settings { get; }
```

构造末尾创建：`Settings = new SettingsViewModel(this);`

### SettingsPage

DataContext 改为：

```xml
DataContext="{Binding Settings, RelativeSource={RelativeSource AncestorType=Window}}"
```

`UseMemoryPresetCommand` 仍通过 Window 的 DataContext（MainViewModel）执行，行为不变。

## 自测

- 全量：

```text
NLMCL.Tests  Total: 519, Errors: 0, Failed: 0, Skipped: 9
```

- 实际启动进入设置页，UI Automation 检查：
  - 当前生效 ×1
  - 关闭窗口行为 ×1
  - 下载限速 ×1
  - 启动前自动快照 ×1

## 边界

- 这是**第一阶段**：设置页已有独立 ViewModel 边界，但状态仍由 MainViewModel 持有。
- 未迁移保存/应用器到独立服务。
- 未改任何设置行为。
- 未提交、未推送。
