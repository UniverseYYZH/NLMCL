# 资源下载哈希校验

> 日期：2026-11-04
> 范围：在线资源（Modrinth）安装后的 SHA1 校验。
> 结论：测试 335 → 338，全绿。

## 为什么必要

Modrinth 的版本 JSON 里本来就带 `hashes.sha1`，但我们之前**没用**。
断网、代理截断、镜像缓存坏文件时，会得到一个"看起来下完、其实是坏的"jar，
表现是模组不加载或随机崩溃，极难排查。

## 改动

| 位置 | 变化 |
|---|---|
| `ResourceFile` | 新增 `Sha1`（可空） |
| `ModrinthCatalog.ParseFiles` | 读取 `files[].hashes.sha1` |
| `ResourceInstaller.InstallAsync` | 下载后校验，**不匹配就重下一次**，两次都不匹配则抛错并清理临时文件 |

校验逻辑（`IsChecksumValid`）：

- 有 SHA1 → 计算文件 SHA1 比对（忽略大小写）
- 没有 SHA1 → 只要求文件非空（兼容其它来源）
- 失败时错误信息包含：文件名、期望值、实际值、大小，以及“可能被截断/镜像缓存了坏文件”的提示

## 为什么不校验"大小"

`size` 也在 JSON 里，但 SHA1 已经覆盖了内容；大小只是提示。校验哈希更严格。

## 已知限制

- 只覆盖在线资源（Modrinth）。整合包导入早已有 SHA1 校验；版本安装有 `FileChecker` 校验
- 下载仍走 ModNet（这一层没有改），校验失败只影响"坏文件是否被接受"，不改变下载速度

## 回归测试

- `ResourceChecksumTests.Matching_hash_is_accepted`
- `ResourceChecksumTests.Wrong_hash_retries_then_fails_with_clear_message`（验证重试 2 次、无残留临时文件）
- `ResourceChecksumTests.Missing_hash_only_requires_non_empty_file`
