# 设置页搜索收尾：无结果 / 清除 / 分组高亮

> 日期：2026-11-07
> 结论：搜索增加无结果提示、清除按钮、分组按钮选中态；全量测试 528 个，0 失败，9 跳过。

## 新增内容

### 无结果提示

搜索词不匹配任何分组时显示：

```text
没有匹配的设置
```

### 清除搜索

搜索框下方新增「清除搜索」按钮：

- 有搜索词时可点击
- 清除后回到「全部」分组
- 清空搜索词

### 分组按钮选中态

分组按钮从 `Button` 改为 `ToggleButton`：

- 全部 / 通用 / 游戏与 Java / 外观 / 下载 / 日志与诊断 / 数据与备份
- 当前分组 `IsChecked=True`
- 选中态使用 `PrimarySoft` 背景 + `Primary` 边框
- 命令：`SelectSettingsGroupCommand`

### SettingsViewModel 新增

- `HasSettingsSearchText`
- `HasNoSettingsSearchResults`
- `IsAllGroupActive`
- `IsGeneralGroupActive`
- `IsGameGroupActive`
- `IsAppearanceGroupActive`
- `IsDownloadGroupActive`
- `IsLogsGroupActive`
- `IsDataGroupActive`
- `SelectSettingsGroupCommand`
- `ClearSettingsSearchCommand`

## 验证

全量：

```text
NLMCL.Tests  Total: 528, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
搜索 zzz-no-match
→ 「没有匹配的设置」显示

点击「清除搜索」
→ 无结果提示消失
→ 分组恢复
```

## 已知限制

- 搜索过滤以分组为单位，不逐卡片隐藏。
- 分组选中态由 ViewModel 的 7 个 bool 属性驱动。
- 未提交、未推送。
