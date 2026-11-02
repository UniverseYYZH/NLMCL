# 修复记录 4：Java 运行时自动下载（M4.7）

> 日期：2026-10-30
> 范围：按版本要求自动下载 Mojang 的 Java 运行时；Java 选择策略改为精确匹配。
> 结论：编译 0 警告 0 错误；测试 168 → 171，全绿。

## 为什么做

Minecraft 各版本对 Java 有硬性要求（1.20.1 要 17、1.21 要 21）。
用户机器上通常只装了其中一个（本机原本只有 17 和 25），以前只能报错让用户自己去装 JDK。
`AGENTS.md` 里 M4.7 一直是待办。

## 改了什么

### 1. 新增 `IJavaRuntimeInstaller`（`NLMCL.Abstractions`）

```csharp
Task<JavaRuntime> InstallAsync(string component, IProgress<InstallProgress>? progress, CancellationToken ct);
```

### 2. 实现 `JavaRuntimeInstaller`（`NLMCL.Core`）

- 清单地址沿用 PCL `ModJava.vb` 里的那份：
  `https://piston-meta.mojang.com/v1/products/java-runtime/2ec0cc96.../all.json`
- 流程：全量清单 → `windows-x64` → `组件[0].manifest.url` → 平台清单 → `files`（跳过 `directory` / `link`）
  → 逐个下载到 `%APPDATA%\.minecraft\runtime\<component>\`（与 Mojang 官方启动器一致，PCL 的 JavaUtils 能扫到）
- 每个文件先写 `.nlmcl-tmp`、sha1 校验通过再替换；已存在且哈希一致的文件跳过（可重复调用做增量修复）
- 安装完用 JDK 自带的 `release` 文件识别真实主版本（`JavaVersionProbe`）

**为什么没有直接调 PCL 的 `SelectOrDownloadJava`**：那个函数把「挑 Java → 弹窗 → 下载 → 刷新列表」
揉在一起，且 `TryFixOrHint=False` 时会在下载前直接返回 `Nothing`；强行走 `True` 会进入窗体/消息框流程。
这里只复用它的**数据来源**，下载与落盘走本项目的 `IDownloadService`（底层仍是 PCL `ModNet`）。

### 3. Java 选择改为精确匹配

`JavaRequirements.Pick` 不再接受"比要求新一点"的版本（原来允许 +4），
因为实测 Java 25 跑 1.20.1 / 1.21 都会在 LWJGL 的 JNI 快速路径上 native 崩溃。
现在没有精确匹配就返回 `null`，由上层自动下载对应运行时。

### 4. 接入启动路径

主界面「启动游戏」与控制台「启动」都接入了：没有合适 Java 时先显示
「本机没有合适的 Java，正在下载 java-runtime-delta…」，装完接着启动。

## 回归测试

- `JavaRuntimeInstallerTests.Installs_runtime_under_minecraft_runtime_folder`
- `JavaRuntimeInstallerTests.Second_run_skips_existing_files`
- `JavaRuntimeInstallerTests.Throws_when_component_is_missing_from_manifest`
- `JavaRequirementsTests.Refuses_a_newer_java_instead_of_guessing`

## 已知限制

- 只用 Mojang 官方源（`piston-meta`）。国内网络若被限速/阻断，需要补 BMCLAPI 镜像回退
  （PCL 里已经有这份镜像地址）。
- 进度只有阶段文字，没有字节级进度条（`InstallProgress.BytesPerSecond` 目前恒为 0）。
