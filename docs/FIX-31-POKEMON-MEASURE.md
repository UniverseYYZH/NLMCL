# 宝可梦服实测数据（2026-11-04 晚）

> 结论：**AutoModpack 同步 1 GB 只需 13 分钟**，此前的"8 小时"估算是错的。

## 实测

| 项 | 值 |
|---|---|
| 客户端实例 | `fabric-loader-0.20.1-1.21.1` |
| AutoModpack | 4.0.6（服务端同版本，v5 会被拒绝） |
| 同步内容 | 1027.6 MB / 178 个文件 / 100 个 jar |
| 耗时 | **797 秒（13.3 分钟）** |
| 平均速度 | **1.32 MB/s ≈ 10.5 Mbps** |
| 下载源 | `edge.forgecdn.net` 与 `cdn.modrinth.com` 双源并发（AutoModpackDownload-1..4+） |

游戏日志原文：

```
[20:16:57] Downloading [前置]geckolib-fabric-1.21.1-4.8.3.jar - [https://edge.forgecdn.net/..., https://cdn.modrinth.com/...]
[20:30:13] Finished refreshed downloading files in 797300ms
```

## 为什么之前的估算错了

我用 curl 测的是**单个连接**：约 50 KB/s。
但 AutoModpack 是**多文件并发 + 两个源**，聚合到 1.3 MB/s。

限速是按单连接/单文件算的，整体并发能力并没有被限制。教训：**测吞吐要用真实工作负载，不能用单流外推**。

## 进服流程（实测通过）

1. 启动器「进模组服」→ 自动装 MC 1.21.1 + Fabric + AutoModpack 4.0.6
2. 进服 → AutoModpack 弹**证书校验**（Skip 需输入 `I accept the risk`）
3. 弹**未验证 JAR 警告**（12 个宁理自制 mod）→ 勾选并 Load
4. 下载 ~1 GB（13 分钟，有进度界面）
5. 提示重启 → 重启后进大厅 → 用菜单传送到宝可梦子服

## 卡顿原因与修复

根因：实例内存是全局默认 **2048 MB**，而整合包有 100 个 jar、1 GB。

修复（`docs/FIX-31`）：

1. 已把该实例改为 **6144 MB**（`versions/<实例>/nlmcl-settings.json`）
2. `ServerProfile` 新增 `MemoryMb`（0 = 自动），宝可梦服档案默认 **6144**
3. 「进模组服」在装完后会把建议内存写进实例设置

## 仍需注意

- 服务端跑在家庭宽带上行，人多时延迟会抖
- 100 mod 的整合包对 CPU 也有压力，视距建议 8~10