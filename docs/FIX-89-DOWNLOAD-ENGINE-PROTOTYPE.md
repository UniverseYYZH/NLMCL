# 下载引擎原型（字节进度）

> 日期：2026-11-08
> 结论：参考 OpenLauncher / SJMCL 的流式思路，新增独立下载引擎原型与字节进度端口；资源下载、整合包导入、版本安装都已显示 MB/MB。版本安装仍走 PCL。全量测试 547 个，0 失败，9 跳过。
>
> **后续（FIX-97）**：`DownloadEngine` 原型只有测试引用，已删除；实际字节进度路径在
> `HttpFileDownloader` / `PclDownloadService` / `MirroredDownloadService` / 安装器中。

## 参考

- OpenLauncher：`ResponseHeadersRead` + 64KB 流式读写 + `doneBytes` 聚合
- SJMCL：独立 `sjmcl-downloader`，任务/分组、received/total、速度 EMA、ETA、事件节流

**只学结构，不复制 GPL 源码。**

## 新增

### 数据模型

`src/NLMCL.Abstractions/Downloads.cs`：

```text
FileDownloadProgress(received, total)
IByteProgressFileDownloader
DownloadState
DownloadTask
DownloadProgress（组快照）
```

### 引擎

`src/NLMCL.Core/Downloading/DownloadEngine.cs`：

- 一组文件并发下载
- 每个文件 received/total
- 组级聚合 received/total
- 200ms 节流
- 速度 EMA（3 秒尺度）
- ETA
- 已有文件按大小跳过
- SHA1 校验
- 失败文件保留错误并汇总

### 真实字节接口

`HttpFileDownloader` 实现 `IByteProgressFileDownloader`：

```csharp
Task DownloadAsync(url, target, IProgress<FileDownloadProgress>, ct)
```

底层仍走已有的流式/分块下载，只是把 `received/total` 暴露出来。

## 已接入 UI

资源下载页（导入资源 → 安装）新增：

```text
12.3 MB / 45.6 MB · 2.1 MB/s · 剩余 00:15
```

整合包导入（Modrinth / CurseForge）也通过 `InstallProgress.BytesReceived/Total` 显示：

```text
35.2 MB / 120.4 MB
```

- 资源下载按 `ResourceFile.Size` + 比例计算
- 整合包按 `fileSize` / CurseForge `fileLength` 聚合
- 进度条下方单独显示
- 完成/取消/失败时清空

整合包中 CurseForge 的总大小在解析文件信息时逐步累加，早期可能先显示“已下载 X MB”。

## 版本安装：改用 PCL 自己算字节

不需要换掉 PCL。

PCL 的 `NetFile` 本来就有：

```text
DownloadDone
FileSize
```

`LoaderDownload` 会启动多线程下载，并持续更新这些字段。

所以给 `PclDownloadService` 增加了：

```vb
Implements IByteProgressFileDownloader
```

实现方式：

```text
new LoaderDownload(...)
loader.Start()
每 100ms 读 NetFile.DownloadDone / FileSize
上报 FileDownloadProgress
```

版本安装器检测到下载服务支持字节接口后，自动走这条路：

```text
IDownloadService is IByteProgressFileDownloader
→ DownloadAsync(url, temp, progress, ct)
```

否则退回原来的 `ResilientDownload`。

这仍然是 PCL 的下载栈：

- 多镜像
- 分块
- 重试
- 校验

只是把 PCL 已有的 `DownloadDone` 暴露出来。

版本安装页现在也显示：

```text
35.2 MB / 120.4 MB
```

## 实际 UI 测试

用便携实例安装 `1.0`：

```text
2.0 MB / 47.2 MB
→ 19.6 MB / 47.2 MB
```

但镜像开启时，二进制和资源对象每个要 20–30 秒，安装极慢。

诊断日志显示：

```text
client.jar 19s
小型 asset 20–31s
```

关闭镜像后：

```text
1.0 安装完成，< 45 秒
versions\1.0\1.0.jar
versions\1.0\1.0.json
versions\1.0\1.0-natives
```

## 镜像策略修正

只镜像元数据：

```text
launchermeta.mojang.com
piston-meta.mojang.com
libraries.minecraft.net
fabric meta / maven
```

不镜像二进制：

```text
launcher.mojang.com
piston-data.mojang.com
resources.download.minecraft.net
```

原因：当前网络下 BMCLAPI 二进制链路 20–30 秒/文件，官方 CDN 毫秒到几秒。

小文件（<1MB）走 `NetDownloadByClient` 快速直下；大文件才走 PCL `LoaderDownload` 取字节进度。

## 镜像装饰器

`IDownloadService` 在 App 里实际是 `MirroredDownloadService`，它原来没有实现字节接口，导致 `VanillaVersionInstaller` 看不到 PCL 的进度。

已补：

```text
MirroredDownloadService : IByteProgressFileDownloader
镜像成功 → 转发字节进度
镜像失败 → 清残留 → 官方源重试
```

## PCL UI 占位初始化

`LoaderBase.State` 会经 WPF Dispatcher 触发状态事件；`PclUiStubs` 的 `FormMain` 必须在 STA 的 UI 线程首次初始化。

`PclBootstrap.InitializeOnUiThread()` 已主动触碰一次 `PclUiStubs.FrmMain`，避免后台 LoaderDownload 第一次触碰时抛“调用线程必须为 STA”。

## 暂不做的

- 未替换 PCL 下载栈
- 未做 SQLite 持久化 / 暂停恢复
- 未做版本安装的实验开关（现在默认就走 PCL 字节进度）

这是故意的：先把字节进度模型和下载器验证稳定，再决定是否接主路径。

## 测试

新增：

- `DownloadEngineTests`：并发聚合、最终 received/total、失败保留
- `HttpByteProgressTests`：本地 HttpListener，验证 received/total 与最终文件

全量：

```text
NLMCL.Tests  Total: 547, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 02:52:24
2,057,216 字节
```

## 自测发现并修正

- 误覆盖了 `Downloads.cs` 原有的 `IDownloadService` / `IFileDownloader`，导致 Core 全局编译失败；已恢复接口并保留新模型。
- `DownloadTask` 的 setter 原为 `internal`，Core 无法赋值；改为 `set`。
- PCL `LoaderBase.State` 会调用 WPF Dispatcher；测试进程没有 `Application.Current` 时会空引用。已把 PCL 字节测试放到 STA + Application 线程中；实际 WPF 应用有 Application，不受影响。
- `MirroredDownloadService` 没实现字节接口，导致版本安装看不到 PCL 进度；已补转发和测试。
- `PclUiStubs.FormMain` 在后台线程首次初始化会抛 STA 异常；已在 `PclBootstrap` 的 UI 线程初始化里主动触碰。
- PCL Loader 偶发“文件已完成但 Loader 未收束”：适配器现在以 `NetFile.State` 为准，并加 30 秒无进度超时；版本安装收到 TimeoutException 后退回 `ResilientDownload`。
- 实测发现 PCL `LoaderDownload` 对大量几 KB 资源有额外开销：小文件（<1MB）改回 `NetDownloadByClient` 快速直下，大文件才用 Loader 字节进度。
- 新增 `%TEMP%\nlmcl-download.log` 诊断：记录 pcl/small/fb、耗时、大小、超时/失败。
- 镜像二进制链路太慢：`MojangMirror` 只镜像元数据，client.jar / assets 走官方 CDN；完整 1.0 安装 < 45 秒。
- 上述错误由全量编译和 547 个测试兜住。

## 边界

- 原型未使用 PCL Loader，避免 UI 耦合。
- 真实接入前仍需决定：PCL 主路径 / 流式路径 / 实验开关。
- 未提交、未推送。
