# CurseForge 更新检查

> 日期：2026-11-08
> 结论：Mods 页更新检查现在同时覆盖 Modrinth 与 CurseForge，不需要 NLMCL 自己的服务器。全量测试 549 个，0 失败，9 跳过。

## 实现

### 1. CurseForge 指纹

`CurseForgeFingerprint`：

- 读取 jar
- 过滤 `TAB / LF / CR / 空格`
- MurmurHash2（seed 1）

这一步只用于查 CurseForge 项目，不改 PCL Vendor。

### 2. exactMatches

POST：

```text
https://mod.mcimirror.top/curseforge/v1/fingerprints
{ "fingerprints": [123456] }
```

解析：

```text
data.exactMatches[].id
data.exactMatches[].file.id
```

### 3. 最新文件

GET：

```text
/mods/{projectId}
```

读取：

```text
data.latestFilesIndexes
```

按当前：

- 游戏版本
- 加载器（forge=1 / fabric=4 / quilt=5 / neoforge=6）

挑选最新文件。

如果最新 `fileId` 与当前文件相同，不标记更新。

### 4. 组合检查

```text
先 Modrinth
→ 查不到再 CurseForge
→ 两边都没有就保持无更新
```

注册在组合根：

```text
CompositeModUpdateChecker
```

## 测试

新增：

- 指纹忽略空白字符
- 用 fake `IDownloadService` 返回 exactMatches + latestFilesIndexes
- 断言 `LatestVersion` / `ProjectUrl` / `HasUpdate`

全量：

```text
NLMCL.Tests  Total: 549, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 02:58:26
2,059,776 字节
```

## 边界

- 更新检查只标记“有新版本”，不自动下载/替换。
- 版本号来自 CurseForge 文件名；本地 `entry.Version` 可能不是同一格式，UI 可能显示得比较粗。
- 依赖 mcim；镜像故障时静默跳过。
- 不修改 PCL Vendor。
- 未提交、未推送。
