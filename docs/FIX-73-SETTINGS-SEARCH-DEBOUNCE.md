# 设置搜索输入防抖

> 日期：2026-11-07
> 结论：搜索输入与过滤应用分离，输入停止 150ms 后才刷新卡片可见性，减少连续输入时的布局抖动。全量测试 528 个，0 失败，9 跳过。

## 背景

卡片级搜索会对 13 个卡片 + 6 个分组重新计算可见性。快速连续输入时，每个字符都触发一次布局，容易造成界面卡顿。

## 变更

### SettingsViewModel

新增：

```csharp
[ObservableProperty] private string _searchInput = string.Empty;
```

- `SearchInput`：搜索框实时输入
- `SettingsSearchText`：真正用于过滤的值

输入变化：

1. 取消上一次防抖任务
2. 等待 150ms
3. 未被取消时写入 `SettingsSearchText`
4. 卡片/分组 Visibility 开始更新

### 搜索框

- TextBox / placeholder 绑定 `SearchInput`
- 清除按钮启用状态绑定 `HasSearchInputText`
- 卡片与分组仍绑定 `SettingsSearchText`

### 分组 / 清除 / 兼容命令

- `SelectSettingsGroup` 同时设置 `SearchInput` 与 `SettingsSearchText`
- `ClearSettingsSearch` 同时清空两者
- `FilterSettings` 兼容命令也同步设置两者

这样分组按钮和无结果提示仍然立即生效，不依赖防抖。

## 验证

```text
NLMCL.Tests  Total: 528, Errors: 0, Failed: 0, Skipped: 9
```

单次启动实测：

```text
输入「内存」
→ 进程响应 True
→ 只显示「新实例默认内存」
→ Java / 默认启动参数隐藏
```

启动日志：

```text
启动异常: 无
```

## 边界

- 防抖只影响输入框，不影响分组按钮和无结果判断。
- 清除按钮立即清空输入与过滤。
- 未提交、未推送。
