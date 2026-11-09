# 下载与更新细节优化（2026-11-08）

> 日期：2026-11-08
> 结论：CurseForge 指纹改为流式两遍计算，避免大 jar 一次性读入内存；镜像设置文案改为与实际策略一致。全量测试 550 个，0 失败，9 跳过。

## 1. CurseForge 指纹流式化

旧实现：

```text
File.ReadAllBytes
→ new List<byte>
→ 过滤空白
→ MurmurHash2
```

大 jar 会同时占用原始 byte[] 和过滤后的 List，峰值内存约 2 倍文件大小。

新实现：

```text
第一遍：流式统计过滤后的长度
第二遍：流式 MurmurHash2
```

- 64KB 缓冲
- 峰值内存与 jar 大小无关
- 哈希结果与旧算法一致（新增 `Streaming_fingerprint_matches_reference`）
- 仍然过滤 TAB / LF / CR / 空格

## 2. 镜像文案与实际策略一致

实际策略：

```text
元数据 / 库 / Fabric：BMCLAPI
client.jar / assets：官方 CDN
```

设置页原来写“镜像只改 Mojang 域名（版本清单、客户端 jar、资源、库）”，会让人误以为大文件也走镜像。

已改为：

```text
使用国内镜像（BMCLAPI 元数据）
镜像只改 Mojang 元数据与库；客户端 jar、资源对象走官方 CDN。
```

状态文案：

```text
镜像（元数据）+ 官方 CDN
```

## 3. 测试

```text
NLMCL.Tests  Total: 550, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 03:15:54
2,061,312 字节
```

## 4. 仍然值得做（未改）

- `DownloadEngine` 未接线，已在 FIX-97 删除。
- `MainViewModel` 4596 行，后续应按页面职责拆分。
- Mods 更新检查目前串行；Mod 多时首屏等待较长，可做有上限并发/批量指纹。
- 二进制官方 CDN 失败时目前不会自动回退 BMCLAPI；可加 official-first + mirror fallback。
- 没有下载暂停/恢复；SJMCL 式 `.part` + 持久化是中长期项。
