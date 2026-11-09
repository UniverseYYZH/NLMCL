# 设置页键盘操作

> 日期：2026-11-07
> 结论：设置页支持 `Ctrl+F` 聚焦搜索、`Esc` 清空搜索，并给搜索框加焦点边框提示。全量测试 528 个，0 失败，9 跳过。

## 新增

### Ctrl+F

- 设置页内任意位置按 `Ctrl+F`
- 焦点跳到搜索框
- 自动全选已有搜索词
- 由 MainWindow 统一处理，侧栏有焦点时也生效
- 仅在设置页生效，不抢其他页面快捷键

### Esc

- 搜索框有焦点时按 `Esc`
- 清空搜索词与分组过滤
- 回到「全部」

### 焦点提示

搜索框获得键盘焦点时：

```text
边框 BorderColor → Primary
```

失焦后恢复。

## 实现

### MainWindow

```csharp
private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
{
    if (_viewModel.IsSettingsSection
        && e.Key == Key.F
        && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
    {
        SettingsView.FocusSearch();
        e.Handled = true;
    }
}
```

### SettingsPage

- `FocusSearch()`
- `OnPreviewKeyDown` 处理页内 `Ctrl+F` / `Esc`
- `SearchBorder.SetResourceReference(...)` 切换焦点边框

## 验证

```text
NLMCL.Tests  Total: 528, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
按下 Ctrl+F
→ 搜索框获得焦点
→ 输入 Java
→ 搜索值为 Java

按 Esc
→ 搜索值清空
```

启动日志：`启动异常: 无`

## 测试前环境评估

本轮测试前检查：

```text
可用内存：9.05 GB / 15.73 GB
CPU：28%
D 盘可用：38.6 GB
NLMCL 进程：无
最近 1 小时 Kernel-Power 41：仅 09:58 重启那一次
```

测试方式：

- 单次启动
- 单次设置页交互
- 不再连续枚举整棵 UI 树
- 测试后立即关闭进程

## 边界

- `Ctrl+F` 只在设置页生效。
- `Esc` 只在搜索框有焦点时清空。
- 未提交、未推送。
