# 修复记录 13：整合包导入（.mrpack）

> 日期：2026-11-03
> 范围：Modrinth 整合包导入：解析索引 → 装加载器 → 建隔离实例 → 落 mods/overrides。
> 结论：编译 0 警告 0 错误；测试 269 → 281，全绿。真机导入 Fabulously Optimized 并启动成功。

## 流程

1. 读 zip 里的 `modrinth.index.json`
2. 按 `dependencies` 选加载器：`fabric-loader` / `forge` / `neoforge` / 原版（Quilt 明确不支持）
3. 先装对应加载器（复用 Fabric / Forge / NeoForge 安装链路）
4. 新建隔离实例 `versions/<包名>/`，JSON 用**加载器版本的完整副本**（改 id，inheritsFrom 回到原版）
5. 下载 `files[]`（跳过 `env.client = unsupported`）
6. 展开 `overrides/`，路径穿越有防护

## 踩到的四个坑

### 1. 极简 JSON 导致启动失败

第一版只写：

```json
{ "id": "Fabulously-Optimized-3", "inheritsFrom": "fabric-loader-0.14.22-1.20.1" }
```

PCL 合并版本时拿不到 `libraries` / `mainClass`，一启动就失败。
改为**复制加载器版本的完整 JSON**、只改 `id`，`inheritsFrom` 保留为原版。

### 2. ModNet 把带 `%2B` 的 URL 弄坏

同一 URL：`HttpWebRequest` → 200；走 ModNet → 400
（Modrinth CDN 的文件名常带 `+`，被编码成 `%2B`，ModNet 二次编码成 `%252B`）。

### 3. ModNet 是"整包进内存再落盘"

`FileUtils.Write(path, SendRequest(url))`——目标文件在完成前不存在。
所以**不能**用"文件大小是否增长"判断停滞（会把所有大文件误杀）。

### 4. 重试时重算 sha1

清单里有 `fileSize` 时先比大小即可，不必把几十 MB 的文件重新哈希一遍。

## 现在的下载实现

- `IFileDownloader` + `HttpFileDownloader`：HttpClient 流式落盘、300s 超时、3 次重试
- 并发 **12**
- 已有文件：先比 `fileSize`，没有大小再比 sha1
- 失败只汇总（列出前 5 个文件名+原因），已下载文件保留，重试会跳过

## 未解决 / 下一步

- **下载速度仍偏慢**（用户暂缓）：候选方案——CDN 分片并发、把 mod 源改到国内反代、按文件大小动态调并发
- 只支持 Modrinth（`.mrpack`）；CurseForge 的 `.zip` 整合包未支持
- 不处理包内 `client-overrides/`（Modrinth 规范里可选）
- 无依赖补全：包内文件按清单照搬，不解析模组依赖

## 回归测试

- `ModpackInstallerTests.Parses_fabric_pack`
- `Detects_loader_from_dependencies`（原版/Fabric/Forge/NeoForge）
- `Rejects_pack_without_minecraft_version` / `Rejects_quilt_for_now`
- `Safe_combine_allows_paths_inside_root` / `Safe_combine_blocks_path_traversal`
- `Installs_pack_into_isolated_instance`（含 overrides、跳过 server-only 文件）
- `Clones_loader_json_so_pcl_can_merge_it`
