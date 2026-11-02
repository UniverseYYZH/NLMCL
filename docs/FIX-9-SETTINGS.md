# 修复记录 9：设置页 + 深色主题 + 界面缩放

> 日期：2026-11-02
> 范围：全局设置页（外观），主题切换与界面缩放，持久化。
> 结论：编译 0 警告 0 错误；测试 206 → 208，全绿。

## 为什么

之前设置散落在「本地版本」页的实例卡片里，只有内存 / Java / 额外参数，
而且侧栏的「设置」项点了没有页面（有导航项、没有视图）。

## 做了什么

### 1. 设置页

侧栏「设置」→ 新的设置页（`IsSettingsSection` + 独立 Grid）：
- **主题**：浅色 / 深色
- **界面缩放**：90% / 100% / 110% / 120%

改完立即生效，同时写入 `%APPDATA%\NLMCL\settings.json`。

### 2. 深色主题

- 新增 `Themes/Dark.xaml`，只覆盖 `Design.xaml` 里的颜色键
- 把界面里的颜色引用从 `StaticResource` 全部换成 `DynamicResource`（166 处）
  —— 否则运行期换字典不会重绘
- `AppearanceService.ApplyTheme` 把 Dark.xaml 追加到窗口资源字典末尾；
  再切回浅色时移除

### 3. 界面缩放

`AppearanceService.ApplyScale` 给窗口内容的根元素加 `LayoutTransform`。
窗口尺寸不变，界面整体按比例缩放（0.9–1.2 实用范围，代码里夹在 0.7–1.5）。

### 4. 持久化

`AppSettings` 新增 `Theme` / `UiScale`（以及为下一步预留的 `DownloadThreads` / `DefaultMemoryMb`）。
启动时读回 → 应用；修改时保存。

## 回归测试

- `AppearanceSettingsTests.Applies_saved_theme_and_scale_on_initialize`
- `AppearanceSettingsTests.Changing_theme_applies_it_and_persists`


## 追加：滑块缩放 + 跟随系统（同日）

- **缩放改为滑块**：80%–150%，步长 5，右侧实时显示百分比；拖动即时生效并保存
- **主题新增「跟随系统」**：读 `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`（0=深色），
  并监听 `SystemEvents.UserPreferenceChanged`——用户在 Windows 设置里切浅色/深色时启动器自动跟随，无需重启
- Slider 也做了主题化模板（细轨道 + 圆点），避免深色下露出系统浅色控件
- **拖动抖动修复**：缩放会改变控件尺寸，若每次 ValueChanged 都重排，滑块自身跟着缩放、鼠标下位置变化，形成来回弹。改为 250ms 防抖——拖动中只更新数字，停手后才真正缩放并保存

## 追加：按窗口状态分档缩放（同日）

- 设置页拆成两个滑块：**窗口缩放**（80–150，默认 100%）与**最大化缩放**（100–200，默认 150%）
- `IAppearance` 增加 `IsMaximized` 与 `WindowStateChanged`；`AppearanceService` 监听 `Window.StateChanged`
- 最大化/还原时自动套用对应档位；拖滑块只影响**当前状态**那一档，另一档不受影响
- 依然带 250ms 防抖，避免拖动抖动
## 已知限制

- 「下载线程 / 新实例默认内存」两个设置**字段已留、界面暂未放**：
  前者要写进 PCL 的设置（`ToolDownloadThread`），后者要接实例默认值，
  都是下一轮的事——不做"存了但不生效"的假开关。
- 深色下 Windows 原生控件（ComboBox 下拉清单）可能仍是系统浅色外观。
- 缩放是把整体放大，窗口不跟着变大，缩到 120% 时列表区可滚动。
