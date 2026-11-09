# 二进制官方优先 + 镜像回退

> 日期：2026-11-08
> 结论：client.jar / assets 先走官方 CDN，失败/超时后清残留并回退 BMCLAPI。全量测试 551 个，0 失败，9 跳过。

## 背景

`FIX-89` 实测 BMCLAPI 二进制 20–30 秒/文件，因此把二进制改成官方 CDN。

但这样留下一个风险：

```text
官方 CDN 不可用
→ 没有镜像兜底
```

## 实现

`MojangMirror` 新增：

```text
TryRewriteForFallback(url)
IsBinaryHost(url)
```

覆盖：

```text
launcher.mojang.com
piston-data.mojang.com
resources.download.minecraft.net
```

`MirroredDownloadService` 策略：

```text
元数据 / 库 / Fabric
→ 镜像优先，官方兜底

二进制
→ 官方优先，失败后清残留
→ BMCLAPI 兜底
```

字节进度路径同样处理：

```text
大文件 client.jar
→ 官方 CDN 取进度
→ 失败回退 BMCLAPI
```

取消操作不触发回退，避免用户点取消后还继续下载。

## 测试

新增：

```text
Binary_download_tries_official_first_then_mirror
Binary_byte_download_falls_back_to_mirror
```

全量：

```text
NLMCL.Tests  Total: 552, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 03:24:27
2,061,824 字节
```

## 边界

- 官方 CDN 成功时行为与之前一致，不会多一次镜像请求。
- 官方超时/异常才回退；`OperationCanceledException` 直接抛出。
- 回退前删除半截文件，避免 PCL 误判已下载。
- 未提交、未推送。
