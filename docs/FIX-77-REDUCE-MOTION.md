# 减少动效

> 日期：2026-11-07
> 结论：新增「减少动效」设置；开启后状态提示条跳过滑入/淡出动画，直接显示/隐藏。设置 schema 升到 7。全量测试 534 个，0 失败，9 跳过。

## 变更

### 设置

新增：

```text
减少动效（跳过提示条滑入/淡出）
```

位置：设置 → 外观。

默认 `false`，旧配置自动补默认值。

### 持久化

- `AppSettings.ReduceMotion`
- `schemaVersion` 6 → 7
- `settings.json` 写入 `reduceMotion`
- 旧 schema 读取后自动升级

### 界面

`MainWindow.ShowStatusToast`：

- 普通模式：保留 180ms 滑入 + 160ms 淡入，3.2 秒后 220ms 淡出
- 减少动效：直接显示，3.2 秒后直接隐藏
- 隐藏前清除动画，避免残留透明度

### 重置

「重置外观」与「全部重置」都会把减少动效恢复为 `false`。

## 验证

全量：

```text
NLMCL.Tests  Total: 534, Errors: 0, Failed: 0, Skipped: 9
```

设置持久化实测：

```text
toggle 开启
→ settings.json reduceMotion: true

toggle 关闭
→ settings.json reduceMotion: false
```

当前配置已恢复为 `reduceMotion: false`。

启动日志：`启动异常: 无`

## 测试前环境

```text
可用内存：8.15 GB / 15.73 GB
CPU：26%
测试方式：单次启动、单次设置交互
```

## 边界

- 只影响状态提示条动画。
- 不改变主题、缩放、窗口行为。
- 未提交、未推送。
