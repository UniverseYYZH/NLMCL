# 关闭窗口行为 / 最小化到托盘

> 日期：2026-11-07
> 结论：设置页新增关闭行为（退出 / 最小化到托盘 / 每次询问）；游戏运行时关闭先确认；全量测试 519 个，0 失败，9 跳过。

## 设置项

`AppSettings` 新增：

```csharp
public string CloseBehavior { get; set; } = "exit";
```

- `exit`：退出
- `tray`：最小化到托盘
- `ask`：每次询问
- schemaVersion 提升到 6

## UI

设置页 → 通用 → 关闭窗口行为：

```text
[退出 / 最小化到托盘 / 每次询问]
```

说明：

```text
游戏仍在运行时关闭窗口会先确认；
选择「最小化到托盘」时不会退出游戏。
```

## 关闭逻辑

MainWindow `Closing`：

1. 如果游戏仍在运行：
   - 先弹确认
   - 否 → 取消关闭
2. 按设置执行：
   - 退出 → 正常关闭
   - 最小化到托盘 → 取消关闭、隐藏窗口、显示托盘图标
   - 每次询问：
     - 是：退出
     - 否：最小化到托盘
     - 取消：留在窗口
3. 真正退出时释放托盘图标

## 托盘

使用 `System.Windows.Forms.NotifyIcon`：

- 双击：恢复主窗口
- 右键菜单：
  - 显示主窗口
  - 退出 NLMCL
- 第一次隐藏时才创建托盘图标
- 退出时 `Visible = false` 并释放

## 测试

`AppSettingsTests` 增加 `CloseBehavior` round-trip。

全量：

```text
NLMCL.Tests  Total: 519, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测设置页能看到：

```text
关闭窗口行为
游戏仍在运行时关闭窗口会先确认；选择「最小化到托盘」时不会退出游戏。
```

## 边界

- 游戏运行中关闭启动器不会结束游戏进程。
- 默认行为是退出，不改变旧用户习惯。
- 未提交、未推送。
