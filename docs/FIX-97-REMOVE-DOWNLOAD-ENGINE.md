# 清理未接线的 DownloadEngine

> 日期：2026-11-08
> 结论：删除只有测试引用、生产路径从未使用的下载引擎原型，避免维护两套下载逻辑。全量测试 552 个，0 失败，9 跳过。

## 删除

```text
src/NLMCL.Core/Downloading/DownloadEngine.cs
tests/NLMCL.Tests/DownloadEngineTests.cs
```

Abstractions 里只被它使用的模型也一并删除：

```text
DownloadState
DownloadTask
DownloadProgress
```

保留：

```text
FileDownloadProgress
IByteProgressFileDownloader
```

字节进度实际路径仍在：

```text
HttpFileDownloader
PclDownloadService
MirroredDownloadService
VanillaVersionInstaller
ModpackInstaller
```

## 为什么删

- `git grep` 确认生产代码零引用
- 只有 `DownloadEngineTests` 引用
- 实际安装器已经有并发、字节聚合、重试、回退
- 留着会形成第二套“看起来可用”的下载实现

## 测试

全量：

```text
NLMCL.Tests  Total: 552, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 03:37:01
2,058,752 字节
```

## 边界

- 没有改变用户可见功能。
- 没有改 PCL Vendor。
- 没有提交、没有推送。
