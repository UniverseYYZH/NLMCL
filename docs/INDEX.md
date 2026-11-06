# 文档索引

> 按“想了解什么”查，不必从头读。

## 刚接手这个项目

| 文档 | 内容 |
|---|---|
| [HANDOVER.md](HANDOVER.md) | **交接文档**：现在到哪一步、怎么跑、还剩什么、哪些坑别踩 |

## 想先了解架构

| 文档 | 内容 |
|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | 分层、依赖规则、端口/适配器、MVVM 边界 |
| [MIGRATION-MAP.md](MIGRATION-MAP.md) | v1.0.0 每个功能迁到哪个模块 |

## 想装 / 跑起来

| 文档 | 内容 |
|---|---|
| [../README.md](../README.md) | 构建、测试、运行 |
| [FIX-1-LAUNCH.md](FIX-1-LAUNCH.md) | 启动链路；**§11 运行位置限制（必须复制到工作区外）** |
| [PACKAGING.md](PACKAGING.md) | 单文件发布（Costura） |

## 想排查问题（按模块的修复记录）

| 文档 | 解决过什么 |
|---|---|
| [FIX-1-LAUNCH.md](FIX-1-LAUNCH.md) | 跨线程 UI 崩溃、全局异常、`-Xmx` 不生效、natives 缺失、工作目录、日志共享 |
| [FIX-2-INSTALL.md](FIX-2-INSTALL.md) | Fabric 前置原版、哈希校验、JSON 后置写入、版本隔离、父库合并 |
| [FIX-3-ENVIRONMENT.md](FIX-3-ENVIRONMENT.md) | 缓存目录、settings 原子写、UI 线程初始化时机 |
| [FIX-4-JAVA.md](FIX-4-JAVA.md) | Java 运行时自动下载 |
| [FIX-5-MIRROR.md](FIX-5-MIRROR.md) | BMCLAPI 下载镜像 |
| [FIX-6-ACCOUNTS.md](FIX-6-ACCOUNTS.md) | OAuth 4xx 正文、DPAPI 失效、微软登录缺 client id |
| [FIX-7-EXTERNAL.md](FIX-7-EXTERNAL.md) | 外置登录（MUA 联合认证 / authlib-injector） |
| [FIX-8-SNAPSHOT.md](FIX-8-SNAPSHOT.md) | 实例快照：备份、回滚、隔离目录识别 |
| [FIX-9-SETTINGS.md](FIX-9-SETTINGS.md) | 设置页、深色主题、缩放（含拖动抖动与窗口状态分档） |
| [FIX-10-DOWNLOAD.md](FIX-10-DOWNLOAD.md) | 下载页：加载器版本列表、已安装标记、并发、Fabric maven 镜像 |
| [FIX-11-RESOURCES.md](FIX-11-RESOURCES.md) | 在线资源搜索（Modrinth）、中文翻译兜底、已安装标记 |
| [FIX-12-LOADERS.md](FIX-12-LOADERS.md) | Forge/NeoForge：安装器流程、`--mirror` 的坑、预置库 |
| [FIX-13-MODPACK.md](FIX-13-MODPACK.md) | 整合包 `.mrpack`：加载器选择、实例 JSON、下载器替换 |
| [FIX-14-SKIN.md](FIX-14-SKIN.md) | 皮肤：认证服务器 profile 解析、textures 解码、预览与保存 |
| [FIX-15-LAN.md](FIX-15-LAN.md) | 局域网扫描：组播广播解析、SLP、房间列表 |
| [FIX-16-SERVERS.md](FIX-16-SERVERS.md) | 常用服务器快捷入口（方块宁理三线路） |
| [FIX-17-MODS.md](FIX-17-MODS.md) | Mod 管理：启用/禁用、删除、Modrinth 更新检查 |
| [FIX-18-REPAIR.md](FIX-18-REPAIR.md) | 版本修复：缺客户端 JAR/库时从镜像补齐 |
| [FIX-19-CRASH.md](FIX-19-CRASH.md) | 崩溃分析：特征匹配、可疑模组、可操作建议 |
| [FIX-20-CHECKSUM.md](FIX-20-CHECKSUM.md) | 在线资源安装的 SHA1 校验（失败重试一次） |
| [FIX-21-INSTANCE-MANAGEMENT.md](FIX-21-INSTANCE-MANAGEMENT.md) | 实例重命名 / 复制 / 删除 |
| [FIX-22-STARTUP-WATCHDOG.md](FIX-22-STARTUP-WATCHDOG.md) | 启动 60 秒无输出时的提示 |
| [FIX-23-FIRST-RUN-WIZARD.md](FIX-23-FIRST-RUN-WIZARD.md) | 首次使用引导：目录 / Java / 登录 |
| [FIX-24-MULTI-ACCOUNT.md](FIX-24-MULTI-ACCOUNT.md) | 多账号：保存/切换/移除，兼容旧单账号文件 |
| [FIX-25-WINDOW-SETTINGS.md](FIX-25-WINDOW-SETTINGS.md) | 实例窗口设置：分辨率、全屏，接入启动参数 |
| [FIX-26-CI.md](FIX-26-CI.md) | 私有仓库推送与 CI 首跑（JLW 缺失修复） |
| [ROADMAP-ONLINE.md](ROADMAP-ONLINE.md) | 团队补充需求：服务器 mod 同步 / 联机中转 / 大厅 |
| [FIX-27-SRV.md](FIX-27-SRV.md) | SRV 记录解析：服务器真实端口 |
| [FIX-28-SERVER-PROFILE.md](FIX-28-SERVER-PROFILE.md) | 服务器档案：多地址挑优 + 一键进大厅 |
| [FIX-29-MODDED-JOIN.md](FIX-29-MODDED-JOIN.md) | 进模组服（自动装 MC/Fabric/AutoModpack）+ 重启游戏 |
| [FIX-31-POKEMON-MEASURE.md](FIX-31-POKEMON-MEASURE.md) | 宝可梦服实测数据与卡顿修复 |

## 模块设计笔记

| 文档 | 内容 |
|---|---|
| [M3-NOTES.md](M3-NOTES.md) | 下载栈抽取的三条路径与实测结论 |
| [M4-NOTES.md](M4-NOTES.md) | Fabric 安装为何可以豁免“复用 ModDownloadLib” |
| [INSTANCE-SETTINGS.md](INSTANCE-SETTINGS.md) | 实例设置（内存/Java/额外参数） |
| [MULTIPLAYER.md](MULTIPLAYER.md) | 联机直连 |
| [LAUNCH-NOTES.md](LAUNCH-NOTES.md) | 启动参数与 PCL 管线的对接细节 |

## 学习 / 上手

| 文档 | 内容 |
|---|---|
| [READING-GUIDE.md](READING-GUIDE.md) | 代码阅读顺序（U0–U8，约 12 小时）与“盯 AI 改动的 7 个高危点” |
| [STAGE0-7DAYS.md](STAGE0-7DAYS.md) | 零编程基础的 7 天任务表 |

## 当前状态速览

- 测试：384 个（xunit 控制台 runner），全绿
- 已完成：启动/控制台、安装（原版/Fabric/Forge/NeoForge）、Java 运行时、镜像、账号（离线/外置）、联机直连、局域网扫描、快照、在线资源、整合包、皮肤、设置/主题/缩放、单文件发布
- 未完成：二维码分享、CurseForge、字节级下载进度、CI 推送
