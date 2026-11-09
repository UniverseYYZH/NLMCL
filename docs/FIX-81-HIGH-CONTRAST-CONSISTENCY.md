# 高对比度一致性修复

> 日期：2026-11-07
> 结论：高对比度不再是纯黑 + 纯白边框；同时修复“本地版本页有主题、其他页面没主题”的根因。全量测试 538 个，0 失败，9 跳过。

## 用户反馈

- 纯黑背景 + 白色边框太刺眼
- 本地版本页和其他页面观感不一致
- 怀疑是否想把所有页面都做成高对比度

## 根因

各个页面（下载、联机、皮肤、设置等）在自己的 `UserControl.Resources` 里分别合并了：

```xml
<ResourceDictionary Source="/NLMCL;component/Themes/Design.xaml" />
```

而 `AppearanceService` 之前只把 Dark / HighContrast 字典追加到 `Window.Resources`。

WPF 资源查找先看页面本地资源，所以：

```text
本地版本页：MainWindow 内联，直接吃 Window 主题
其他页面：页面本地 Design.xaml 先命中，主题覆盖层被遮住
```

这就是页面不一致的原因。

## 修复

### 1. 主题覆盖层下发到页面

`AppearanceService` 现在会：

- 找到带 `Design.xaml` 的页面资源
- 把 Dark / HighContrast 覆盖层追加到该页面自己的 `MergedDictionaries`
- 切换主题时，先移除旧覆盖层，再加新覆盖层

这样所有页面都使用同一套主题，不再只有本地版本页变化。

### 2. 调色板不再纯黑纯白

| 用途 | 旧 | 新 |
|---|---|---|
| 背景 | `#000000` | `#101317` |
| 卡片 | `#000000` | `#181D23` |
| 次级面 | `#111111` | `#20262E` |
| 边框 | `#FFFFFF` | `#AEB8C2` |
| 主文字 | `#FFFFFF` | `#FFFFFF` |
| 主色 | `#FFD400` | `#FFD84D` |

仍是高对比度，但避免纯黑 + 纯白的割裂感。

### 3. 侧栏硬编码颜色

移除：

```text
Logo 背景 #F4FAF6
账号卡背景 #101E16
```

新增主题键：

```text
SidebarLogoBg
SidebarAccountBg
```

浅色 / 深色 / 高对比度分别提供对应颜色。

## 验证

全量：

```text
NLMCL.Tests  Total: 538, Errors: 0, Failed: 0, Skipped: 9
```

高对比度实测：

- 本地版本页：深灰底、灰边框、黄色主色
- 设置页：同一套深灰底与灰边框
- 下载页：同一套主题
- 侧栏 Logo / 账号卡不再固定浅色
- 进程响应正常

测试用便携实例完成，未改动用户现有数据；测试后已清理。

## 当前配置

用户当前仍选择：

```json
"theme": "highcontrast"
```

新 exe 重启后使用新调色板。

## 边界

- 不改 schema。
- 不改布局 / 字号。
- 未提交、未推送。
