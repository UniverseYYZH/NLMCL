# 启动卡住的可观测性

> 日期：2026-11-04
> 范围：进程起来了但长时间没有任何输出时的提示。
> 结论：测试 342 → 344，全绿。

## 问题

JVM 参数错误、classpath 为空、显卡初始化卡死时，进程**在跑但一行输出都没有**。
界面上是「运行中」+ 空白日志，用户完全无法判断发生了什么——
今天同学那台机器就卡在这一步，我只能靠"猜"。

## 实现

`LaunchConsoleViewModel.Watchdog.cs`（partial 拆出，不干扰主文件）：

- 每次收到输出 → `MarkOutput()` 重置计时
- 进程启动成功（`Attach`）→ 起一个 15 秒周期的 `Timer`
- 连续 **60 秒**无输出 → 往日志里追加一条警告：

```
【提示】启动后 60 秒没有任何输出。可能卡在 JVM 初始化 / 类路径 / 显卡驱动；
可以先「停止」再检查：Java 版本是否匹配、实例是否缺文件（本地版本 → 修复）。
```

同时状态栏变成「可能卡在启动阶段（60 秒无输出）」。

进程退出时 `HandleExit` 会 `StopWatchdog()`，避免定时器泄漏。

## 为什么是 60 秒

- 冷启动 + 大型整合包：正常也会有 20–40 秒没有新行（加载模组阶段）
- 60 秒足够区分"慢"和"卡死"
- 提示只出一次（`_silenceWarned` 去重），不会刷屏

## 已知限制

- 只在**完全没有输出**时触发；"有输出但停在某一行"不判断（那需要更复杂的进度推断）
- 计时器是 `System.Threading.Timer` + `IUiDispatcher.Post`，ViewModel 仍不依赖 WPF

## 回归测试

- `WatchdogTests.Sixty_seconds_of_silence_produces_a_hint`
- `WatchdogTests.Recent_output_suppresses_the_hint`
