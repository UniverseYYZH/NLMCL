# 下载重试策略展示

> 日期：2026-11-07
> 结论：核对现有下载栈后，重试次数是固定策略（最多 3 次 + 流式备用下载），没有安全可配置入口；设置页改为明确展示当前策略，不新增假开关。全量测试 515 个，0 失败，9 跳过。

## 核对结果

现有下载链：

1. `ResilientDownload`
   - 每个文件最多尝试 3 次
   - 每次超时 300 秒
   - 仍失败时用 `IFileDownloader` 流式备用下载兜底
2. `HttpFileDownloader`
   - 分块下载，每块独立重试
   - 首字节 15 秒 / 无进展 60 秒
3. PCL `ModNet`
   - 内部还有自己的网络重试与 429 退避

这些值目前是代码里的固定策略，不是 PCL 的一个可配置 Setting 项。如果直接加一个“重试次数”下拉但不接通，
就会变成假开关。因此本轮不新增可编辑设置。

## 实现

新增 `DownloadRetryPolicy`（Abstractions）：

```csharp
Attempts = 3
FileTimeoutSeconds = 300
Describe()
```

`ResilientDownload` 的默认参数改为引用同一组常量，避免文档和代码漂移。

设置页下载与网络新增只读说明：

```text
ModNet 每文件失败后最多重试 3 次；仍失败时用流式备用下载兜底，
单文件超时 300 秒。
```

并明确：

```text
当前重试策略固定，不提供“看起来可调、实际不生效”的开关。
```

## 测试

新增 `DownloadRetryPolicy` 断言：

- 重试次数为 3
- 单文件超时为 300 秒
- 说明文字包含「3 次」

全量：

```text
NLMCL.Tests  Total: 515, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
ModNet 每文件失败后最多重试 3 次；仍失败时用流式备用下载兜底，单文件超时 300 秒。
当前重试策略固定，不提供“看起来可调、实际不生效”的开关。
```

## 边界

- 本轮不新增可编辑重试次数。
- 不改变现有下载重试行为。
- 如果后续要可配置，需要同时改 `ResilientDownload`、`HttpFileDownloader` 和 PCL 下载栈，不能只改设置页。
- 未提交、未推送。
