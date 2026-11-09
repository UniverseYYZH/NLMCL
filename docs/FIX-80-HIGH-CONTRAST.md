# 高对比度主题

> 日期：2026-11-07
> 结论：新增「高对比度」主题（黑底、白字、强边框、黄色主色），可在设置 → 外观中选择。全量测试 537 个，0 失败，9 跳过。

## 新增

### 主题

设置 → 外观 → 主题：

```text
浅色 / 深色 / 高对比度 / 跟随系统
```

### HighContrast.xaml

覆盖 `Design.xaml` 的颜色键：

| 用途 | 颜色 |
|---|---|
| 背景 | `#000000` |
| 卡片 | `#000000` |
| 边框 | `#FFFFFF` |
| 正文 | `#FFFFFF` |
| 次要文字 | `#E0E0E0` |
| 弱化文字 | `#B8B8B8` |
| 主色 | `#FFD400` |
| 主色浅底 | `#332B00` |
| 错误 | `#FF6B6B` |

### 主题切换

`AppearanceService.ApplyTheme`：

- 移除旧的 Dark / HighContrast 字典
- 高对比度加载 `Themes/HighContrast.xaml`
- 深色加载 `Themes/Dark.xaml`
- 浅色 / 跟随系统按原逻辑处理

### 映射

```text
高对比度 → highcontrast
```

保存到 `settings.json` 的 `theme` 字段。

## 验证

全量：

```text
NLMCL.Tests  Total: 537, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

- 临时设置 `theme=highcontrast`
- 启动后黑底、白字、黄色主色
- 设置页正常显示
- 进程响应正常
- 测试后恢复 `theme=light`

当前配置：

```json
"theme": "light"
```

## 边界

- 不改 schema。
- 不改字号 / 缩放逻辑。
- 高对比度只覆盖颜色资源。
- 未提交、未推送。
