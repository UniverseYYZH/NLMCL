# 下载诊断日志轮转

> 日期：2026-11-08
> 结论：`%TEMP%\nlmcl-download.log` 超过 2MB 自动轮转，保留 3 个备份；HTTP Trace 也统一走同一写入点。全量测试 554 个，0 失败，9 跳过。

## 实现

`DownloadDiagnostics`：

```text
超过 2MB
→ nlmcl-download.log.1/.2/.3
→ 最旧的 .3 被覆盖
```

`HttpFileDownloader.Trace` 不再自己 `File.AppendAllText`，改为：

```text
DownloadDiagnostics.Write("http " + message)
```

这样安装器日志和 HTTP 失败日志共用同一轮转策略。

## 测试

新增：

```text
Rotates_log_and_keeps_three_backups
```

连续写 4 次 2MB 内容，断言：

```text
.log 存在
.log.1 / .2 / .3 存在
.log.4 不存在
```

全量：

```text
NLMCL.Tests  Total: 554, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 03:32:56
2,063,360 字节
```

## 边界

- 日志仍在 `%TEMP%`，不影响用户数据目录。
- IO 失败静默忽略，不影响下载。
- 未提交、未推送。
