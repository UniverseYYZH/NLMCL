# 全盘扫描进度 / 终止 / C 盘优先 / 目录下拉样式

> 日期：2026-11-06
> 结论：全盘扫描支持实时进度与随时停止；优先定位用户标准 `.minecraft` 后跳过 C 盘其余部分；目录下拉改为双行样式。全量测试 496 个，0 失败，9 跳过。

## 1. 扫描进度

新增 `GameDirectoryScanProgress`：

- 当前阶段
- 当前目录
- 已检查目录数
- 已发现 `.minecraft` 数
- 新发现的目录路径

`IGameDirectoryScanner` 新增带 `IProgress<...>` 的重载；本地版本页在扫描时显示：

- 不确定进度条
- `扫描 D:\... · 已检查 N 个目录 · 找到 M 个`
- 当前目录路径

扫描完成后进度行自动隐藏，状态栏显示最终数量和新增数量。

## 2. C 盘优先定位

扫描顺序改为：

1. 直接检查：

```text
%APPDATA%\.minecraft
```

2. 如果存在，立即加入结果
3. 不再扫描 C 盘其余部分
4. 继续扫描其它固定盘/可移动盘

如果标准位置不存在，才退回扫描当前用户目录，仍不扫整个 C 盘。

## 3. 随时终止

- `MainViewModel` 持有扫描专用 `CancellationTokenSource`
- 进度区域新增「停止扫描」
- 点击后立即取消
- 已经发现的目录仍会保留、保存并刷新列表
- 状态栏显示「已停止：已发现 N 个…」

## 4. 目录下拉样式

目录下拉改为双行 ItemTemplate：

```text
父目录\.minecraft
完整路径
```

- 第一行是短名，方便辨认
- 第二行是完整路径，避免同名目录混淆
- 仍保持「选择目录 → 设为当前活动目录」的原有逻辑

## 5. 测试

新增：

- `GameDirectoryScannerTests.Reports_progress_and_found_directory`
  - 扫描根目录时收到进度
  - 发现 `.minecraft` 时报告 `FoundDirectory`
- `GameDirectoryScannerTests.Cancellation_stops_scan`
  - 预取消 token 时抛出 `OperationCanceledException`

全量：

```text
NLMCL.Tests  Total: 496, Errors: 0, Failed: 0, Skipped: 9
```

实际启动验证：

```text
全盘扫描完成：发现 4 个 .minecraft，新增 0 个目录
```

（当前目录已在列表中，所以新增为 0。）

## 6. 边界

- 扫描仍是显式按钮操作，不会启动时自动跑
- C 盘只优先查标准路径；没有命中时才退回用户目录
- 其它磁盘仍受深度/目录数上限保护
- 终止后已发现的目录会保留
- 未提交、未推送
