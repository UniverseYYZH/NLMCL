# 验收反馈修复（A 批）：测试诚实化 / 重启等待 / 分块超时

> 日期：2026-11-04
> 测试：384 个，**9 个显式跳过**（此前这 9 个记为"通过"）

## A1. 测试不再"假通过"

问题：`Real*` / `JavaSelectionDiagnostics` / `NativeExtraction` 等用例在没配环境变量时
`if (...) return;`，xUnit 记为**通过**——汇总数字虚高。

修法：新增 `RealFactAttribute`（发现阶段判断 `NLMCL_TEST_MC_DIR`），缺失时设置 `Skip`。

测试输出现在长这样：

```
NLMCL.Tests  Total: 384, Errors: 0, Failed: 0, Skipped: 9
```

那 9 个是"需要真机环境"的集成用例，设置 `NLMCL_TEST_MC_DIR` 后才会真跑。

## A2. 重启游戏改为等待退出

问题：`Console.Stop()` 后固定 `Task.Delay(1500)`；慢机器上旧进程没退干净就重启 → 可能双开。

修法：改为最多等 **10 秒**、每 200ms 检查 `Console.IsRunning`；超时明确提示
「旧进程 10 秒内没有退出，请手动关闭游戏后再点「重启游戏」」。

## A3. 分块下载补两级超时

问题：分块路径只依赖外层 `CancellationToken`，而调用方大多传 `CancellationToken.None`，
**一个卡住的连接会永久挂起**（既不失败也不重试）。

修法：每个 Range 请求建 linked CTS：

| 超时 | 值 | 语义 |
|---|---|---|
| 首字节 | 15 秒 | 15 秒内没有任何数据 → 失败并按块重试 |
| 无进展 | 60 秒 | 有连接但 60 秒无新数据 → 失败（每收到数据重置） |

超时抛 `TimeoutException`，被 `EnsurePartAsync` 记为"分块失败（第 N 次）"并写
`%TEMP%\nlmcl-download.log`。

## 回归

- 全量 384 个用例：0 失败，9 跳过
- 新增 `RealFactAttribute` 不影响真实环境的运行（设了环境变量照常执行）