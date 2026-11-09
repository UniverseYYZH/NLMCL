# 下载字节进度评估

> 日期：2026-11-07
> 结论：当前不接入字节级下载进度；现有安装阶段/文件级进度保留。强行接 `LoaderDownload` 会重新引入 PCL UI 耦合，风险高于收益。

## 现状

`IDownloadService`：

```csharp
Task DownloadFileAsync(string url, string localPath, CancellationToken ct);
```

没有进度回调。

`PclDownloadService` 使用：

```text
ModNet.NetDownloadByClient
```

该入口无进度上报。

## PCL 中可用的东西

`ModNet` 另有：

```text
NetDownloadByLoader
LoaderDownload.Progress
LoaderBase.WaitForExit(..., p As ProgressProvider)
```

`LoaderDownload` 能按已下载字节/文件大小计算 0–1 进度。

## 为什么暂不接

`LoaderDownload` 继承 `LoaderBase`，而 `LoaderBase` 仍然直接引用：

```text
FrmMain.BtnExtraDownload
FrmSpeedLeft
RunInUi / RunInUiWait
```

这些是 PCL 前端耦合点。

如果直接调用：

- 可能要求 UI 线程
- 可能触发 PCL 任务栏/速度面板刷新
- 在没有 `FrmMain` 的 NLMCL 环境里可能空引用或异常
- 会破坏“Core 不依赖 PCL UI”的边界

因此不能为了进度条把 PCL 的 Loader 框架整块拉进来。

## 推荐后续方案

如果以后要做，建议：

1. 在 `NLMCL.Core.Pcl.Vb` 增加一个**隔离的** `PclProgressDownloadAdapter`
2. 只实例化 `LoaderDownload`
3. 用 `ProgressProvider` + `ProgressObserver` 上报
4. 先做空 `FrmMain` 环境测试
5. 通过后再考虑扩展到安装器
6. 不满足条件就保持现状

## 当前进度

保留：

```text
安装阶段进度
文件数量进度
状态文字
```

不伪造字节进度。

## 验证

未改代码；全量测试维持：

```text
NLMCL.Tests  Total: 538, Errors: 0, Failed: 0, Skipped: 9
```

## 边界

- 未提交、未推送。
