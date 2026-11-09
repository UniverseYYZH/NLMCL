# 设置状态迁移：主题 / 缩放

> 日期：2026-11-07
> 结论：`SelectedTheme` / `UiScalePercent` / `UiScaleMaximizedPercent` 的持有权迁到 SettingsViewModel，MainViewModel 保留兼容代理；全量测试 522 个，0 失败，9 跳过。

## 迁移内容

### SettingsViewModel

新增自己的状态：

```csharp
[ObservableProperty] private string _selectedTheme = "浅色";
[ObservableProperty] private double _uiScalePercent = 100;
[ObservableProperty] private double _uiScaleMaximizedPercent = 150;
```

新增：

- `UiScaleText` / `UiScaleMaximizedText` 由自己的状态计算
- `ThemeChanged`
- `ScaleChanged`

### MainViewModel

移除原字段，保留兼容代理：

```csharp
public string SelectedTheme
public double UiScalePercent
public double UiScaleMaximizedPercent
```

### 生效链

主题：

```text
SettingsPage ComboBox
→ SettingsViewModel.SelectedTheme
→ ThemeChanged
→ IAppearance.ApplyTheme
→ 保存设置
```

缩放：

```text
SettingsPage Slider
→ SettingsViewModel.UiScalePercent / UiScaleMaximizedPercent
→ ScaleChanged
→ MainViewModel 判断当前窗口状态
→ 原有 250ms 防抖
→ IAppearance.ApplyScale
→ 保存设置
```

防抖和窗口状态判断仍保留在 MainViewModel，没有改主题实现。

## 测试

新增：

- `Settings_view_model_owns_theme_and_scale_state`

全量：

```text
NLMCL.Tests  Total: 522, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测设置页：

```text
主题
窗口缩放
最大化缩放
当前生效
```

## 当前迁移进度

已迁入 SettingsViewModel：

- 下载限速
- 下载线程
- 下载镜像
- 主题
- 两档缩放

仍在 MainViewModel：

- 内存 / Java / 参数
- 启动页
- 自动快照
- 关闭行为

## 边界

- 只迁移状态与变更通知。
- 外观应用器、防抖、窗口状态逻辑没有重写。
- 未提交、未推送。
