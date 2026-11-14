# 文档索引

> 按“想了解什么”查，不必从头读。

## 刚接手这个项目

| 文档 | 内容 |
|---|---|
| [HANDOVER.md](HANDOVER.md) | **交接文档**：现在到哪一步、怎么跑、还剩什么、哪些坑别踩 |
| [PROJECT-MEMORY.md](PROJECT-MEMORY.md) | **项目记忆**：基线、架构铁律、已完成功能、限制、续接顺序 |
| [PLAYER-TASKS-2026-11-13.md](PLAYER-TASKS-2026-11-13.md) | **玩家视角任务清单**：T1–T9 已完成，含问题、验收与可复用提示词 |

## 想先了解架构

| 文档 | 内容 |
|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | 分层、依赖规则、端口/适配器、MVVM 边界 |
| [MIGRATION-MAP.md](MIGRATION-MAP.md) | v1.0.0 每个功能迁到哪个模块 |

## 想装 / 跑起来

| 文档 | 内容 |
|---|---|
| [../README.md](../README.md) | 构建、测试、运行 |
| [RELEASE-RUNBOOK.md](RELEASE-RUNBOOK.md) | **Medium/Release 验收运行手册**：Low 完整性、写探针、构建命令、常见失败 |
| [ACCEPTANCE-2026-11-14.md](ACCEPTANCE-2026-11-14.md) | **S2 全链路真实验收记录**：Forge/NeoForge、安全模式、整合包更新/回滚、诊断包、协议、Low 警告 |
| [REVIEW-REQUEST-2026-11-14.md](REVIEW-REQUEST-2026-11-14.md) | **独立评审包**：提交范围、789 测试基线、Medium 证据、风险清单、评审提示词 |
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
| [FIX-35-DEFAULT-GAME-ARGS.md](FIX-35-DEFAULT-GAME-ARGS.md) | 全局默认游戏参数；默认 JVM/游戏参数自动保存 |
| [FIX-36-CACHE-CLEANUP.md](FIX-36-CACHE-CLEANUP.md) | 缓存清理：安全扫描/清理下载分块、临时文件与旧日志 |
| [FIX-37-SETTINGS-SERVICE.md](FIX-37-SETTINGS-SERVICE.md) | 设置读写收口：IAppSettingsService 串行化 |
| [FIX-38-SETTINGS-TRANSFER.md](FIX-38-SETTINGS-TRANSFER.md) | 设置导入导出：只导入可移植项，保留本机路径 |
| [FIX-39-P0-AVATAR-CRASH.md](FIX-39-P0-AVATAR-CRASH.md) | P0：联机文案、崩溃关闭、正版/离线头像、账号切换头像 |
| [FIX-40-SKIN-SWITCH.md](FIX-40-SKIN-SWITCH.md) | 切换账号后头像空白 / 皮肤页不刷新 / 正版皮肤拉不到 |
| [FIX-41-MUA-SKIN-LIBRARY.md](FIX-41-MUA-SKIN-LIBRARY.md) | MUA 皮肤库：浏览、下载、外置账号一键装配 |
| [FIX-42-MULTI-DIRECTORY.md](FIX-42-MULTI-DIRECTORY.md) | 本地版本扫描升级：多目录添加、合并扫描、来源切换 |
| [FIX-43-DOWNLOAD-PATH.md](FIX-43-DOWNLOAD-PATH.md) | 版本下载路径选择：独立保存目录 + 多目录同步 |
| [FIX-44-DISK-SCAN.md](FIX-44-DISK-SCAN.md) | 全盘 .minecraft 扫描 + 文件夹选择器 |
| [FIX-45-SCAN-PROGRESS.md](FIX-45-SCAN-PROGRESS.md) | 扫描进度/终止、C 盘优先、目录下拉双行样式 |
| [FIX-46-VERSION-DETAILS.md](FIX-46-VERSION-DETAILS.md) | 本地版本右侧箭头 → 只读详情浮层 |
| [FIX-47-SETTINGS-IA.md](FIX-47-SETTINGS-IA.md) | 设置页重排 + 当前生效摘要 + 合并重复卡片 |
| [FIX-48-SETTINGS-SCHEMA.md](FIX-48-SETTINGS-SCHEMA.md) | schemaVersion + 旧配置迁移 + 高版本只读保护 |
| [FIX-49-SETTINGS-DIAGNOSTICS.md](FIX-49-SETTINGS-DIAGNOSTICS.md) | 设置页磁盘剩余空间 + Java 来源诊断 |
| [FIX-50-JAVA-CUSTOM.md](FIX-50-JAVA-CUSTOM.md) | Java 管理：手动添加自定义 Java |
| [FIX-51-DOWNLOAD-SPEED-LIMIT.md](FIX-51-DOWNLOAD-SPEED-LIMIT.md) | 下载限速 + PCL ToolDownloadSpeed 编码映射 |
| [FIX-52-DOWNLOAD-RETRY.md](FIX-52-DOWNLOAD-RETRY.md) | 下载重试策略核对与只读展示 |
| [FIX-53-DEFAULT-PAGE.md](FIX-53-DEFAULT-PAGE.md) | 默认启动页 + 上次页面记忆 |
| [FIX-54-AUTO-SNAPSHOT.md](FIX-54-AUTO-SNAPSHOT.md) | 启动前自动快照 + 保留策略 |
| [FIX-55-CLOSE-BEHAVIOR.md](FIX-55-CLOSE-BEHAVIOR.md) | 关闭窗口行为 + 最小化到托盘 |
| [FIX-56-SETTINGS-VIEWMODEL.md](FIX-56-SETTINGS-VIEWMODEL.md) | 设置页 SettingsViewModel 边界（第一阶段） |
| [FIX-57-SETTINGS-STATE-PILOT.md](FIX-57-SETTINGS-STATE-PILOT.md) | 设置状态迁移：下载限速试点 |
| [FIX-58-SETTINGS-STATE-THREADS-MIRROR.md](FIX-58-SETTINGS-STATE-THREADS-MIRROR.md) | 设置状态迁移：下载线程 / 镜像 |
| [FIX-59-SETTINGS-STATE-THEME-SCALE.md](FIX-59-SETTINGS-STATE-THEME-SCALE.md) | 设置状态迁移：主题 / 缩放 |
| [FIX-60-SETTINGS-STATE-MEMORY-ARGS.md](FIX-60-SETTINGS-STATE-MEMORY-ARGS.md) | 设置状态迁移：内存 / 启动参数 |
| [FIX-61-SETTINGS-STATE-GENERAL.md](FIX-61-SETTINGS-STATE-GENERAL.md) | 设置状态迁移：启动页 / 自动快照 / 关闭行为 |
| [FIX-62-SETTINGS-STATE-JAVA-PATH.md](FIX-62-SETTINGS-STATE-JAVA-PATH.md) | 设置状态迁移：默认 Java 路径 |
| [FIX-63-SETTINGS-STATE-JAVA-LIST.md](FIX-63-SETTINGS-STATE-JAVA-LIST.md) | 设置状态迁移：Java 列表 / 选择 |
| [FIX-64-SETTINGS-COMMANDS-JAVA.md](FIX-64-SETTINGS-COMMANDS-JAVA.md) | 设置命令迁移：Java 探测 / 添加 |
| [FIX-65-SETTINGS-SERVICES.md](FIX-65-SETTINGS-SERVICES.md) | 设置页服务解耦：日志 / Cache / Transfer |
| [FIX-66-SETTINGS-COMMANDS-HOST.md](FIX-66-SETTINGS-COMMANDS-HOST.md) | 设置命令解耦：ISettingsCommandHost |
| [FIX-67-SETTINGS-REGRESSION.md](FIX-67-SETTINGS-REGRESSION.md) | 设置页完整回归 |
| [FIX-68-SETTINGS-SEARCH.md](FIX-68-SETTINGS-SEARCH.md) | 设置页搜索与分区筛选 |
| [FIX-69-SETTINGS-SEARCH-POLISH.md](FIX-69-SETTINGS-SEARCH-POLISH.md) | 设置页搜索收尾：无结果 / 清除 / 分组高亮 |
| [FIX-70-SETTINGS-CARD-SEARCH.md](FIX-70-SETTINGS-CARD-SEARCH.md) | 设置卡片级搜索 |
| [FIX-71-SETTINGS-SEARCH-REGRESSION.md](FIX-71-SETTINGS-SEARCH-REGRESSION.md) | 设置搜索最终回归 |
| [FIX-72-SETTINGS-FINAL-ACCEPTANCE.md](FIX-72-SETTINGS-FINAL-ACCEPTANCE.md) | 设置页最终交付验收 |
| [FIX-73-SETTINGS-SEARCH-DEBOUNCE.md](FIX-73-SETTINGS-SEARCH-DEBOUNCE.md) | 设置搜索输入防抖 |
| [FIX-74-SETTINGS-KEYBOARD.md](FIX-74-SETTINGS-KEYBOARD.md) | 设置页键盘操作 |
| [FIX-75-SETTINGS-NARROW-LAYOUT.md](FIX-75-SETTINGS-NARROW-LAYOUT.md) | 设置页窄窗口适配 |
| [FIX-76-PORTABLE-MODE.md](FIX-76-PORTABLE-MODE.md) | 便携模式 |
| [FIX-77-REDUCE-MOTION.md](FIX-77-REDUCE-MOTION.md) | 减少动效 |
| [FIX-78-SCHEMA7-REGRESSION.md](FIX-78-SCHEMA7-REGRESSION.md) | schema 7 回归 |
| [FIX-79-FINAL-REVIEW.md](FIX-79-FINAL-REVIEW.md) | 最终代码审查与交付整理 |
| [FIX-80-HIGH-CONTRAST.md](FIX-80-HIGH-CONTRAST.md) | 高对比度主题 |
| [FIX-81-HIGH-CONTRAST-CONSISTENCY.md](FIX-81-HIGH-CONTRAST-CONSISTENCY.md) | 高对比度一致性修复 |
| [FIX-82-FONT-SIZE-EVALUATION.md](FIX-82-FONT-SIZE-EVALUATION.md) | 字体大小评估 |
| [FIX-83-DOWNLOAD-BYTE-PROGRESS-EVALUATION.md](FIX-83-DOWNLOAD-BYTE-PROGRESS-EVALUATION.md) | 下载字节进度评估 |
| [FIX-84-FINAL-ACCEPTANCE.md](FIX-84-FINAL-ACCEPTANCE.md) | 最终交付验收 |
| [FIX-85-CURSEFORGE-AUDIT.md](FIX-85-CURSEFORGE-AUDIT.md) | CurseForge 接入核查与搜索修复 |
| [FIX-86-LAN-QR.md](FIX-86-LAN-QR.md) | 局域网二维码分享 |
| [FIX-87-LAN-MULTI-NIC.md](FIX-87-LAN-MULTI-NIC.md) | 局域网扫描多网卡与诊断 |
| [FIX-88-CURSEFORGE-MODPACK.md](FIX-88-CURSEFORGE-MODPACK.md) | CurseForge 整合包导入 |
| [FIX-89-DOWNLOAD-ENGINE-PROTOTYPE.md](FIX-89-DOWNLOAD-ENGINE-PROTOTYPE.md) | 下载引擎原型（字节进度） |
| [FIX-90-CURSEFORGE-UPDATE.md](FIX-90-CURSEFORGE-UPDATE.md) | CurseForge 更新检查 |
| [FIX-91-CURSEFORGE-PACK-FOLDERS.md](FIX-91-CURSEFORGE-PACK-FOLDERS.md) | CurseForge 整合包目录修正 |
| [FIX-92-FINAL-REGRESSION.md](FIX-92-FINAL-REGRESSION.md) | 最终回归验收 |
| [FIX-93-DOWNLOAD-UPDATE-POLISH.md](FIX-93-DOWNLOAD-UPDATE-POLISH.md) | 下载/更新细节优化 |
| [FIX-94-BINARY-MIRROR-FALLBACK.md](FIX-94-BINARY-MIRROR-FALLBACK.md) | 二进制官方优先 + 镜像回退 |
| [FIX-95-MODS-UPDATE-CONCURRENCY.md](FIX-95-MODS-UPDATE-CONCURRENCY.md) | Mods 更新检查并发化 |
| [FIX-96-DOWNLOAD-LOG-ROTATION.md](FIX-96-DOWNLOAD-LOG-ROTATION.md) | 下载诊断日志轮转 |
| [FIX-97-REMOVE-DOWNLOAD-ENGINE.md](FIX-97-REMOVE-DOWNLOAD-ENGINE.md) | 清理未接线 DownloadEngine |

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

- 测试：793 个（xunit 控制台 runner），全绿
- 已完成：启动/控制台、安装（原版/Fabric/Forge/NeoForge）、Java 运行时、镜像、账号（离线/外置）、联机直连、局域网扫描、快照、在线资源、整合包、皮肤、设置/主题/缩放、单文件发布
- 未完成：字节下载进度接入主路径；其余待办与已知限制见 [HANDOVER.md](HANDOVER.md) 第 5、6 节


