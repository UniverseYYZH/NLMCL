# NLMCL

**一个专注于本地管理、组织启动与故障排查的 Minecraft 启动器。**
Windows · C# / WPF · .NET Framework 4.8

NLMCL 把版本安装、实例内容、账号皮肤和服务器准备放在一起，让玩家能清楚知道「我要启动哪个世界、现在会发生什么」。

## 项目来源与贡献

- **主维护者：UniverseYYZH。** 从旧版 Python/Flet 应用到 C#/WPF 版本的设计、开发和长期维护，由 **UniverseYYZH** 主导。
- **重要贡献者：ZackWatts1145。** 为项目做出了扎实的技术贡献，特别是 C#/WPF 架构、PCL 领域能力接入、加载器启动与实例环境、核心兼容和稳定性修复。其完整开发记录和代码仓库保存在 [ZackWatts1145/NLMCL-CSharp](https://github.com/ZackWatts1145/NLMCL-CSharp)。本仓库是在该 C# 实现基础上继续演进的公开版本，感谢 ZackWatts1145 的工作让 NLMCL 拥有今天的工程基础。
- **旧版实现：** [UniverseYYZH/NLMCL-Old](https://github.com/UniverseYYZH/NLMCL-Old) 是早期的 Python + Flet 版本；新版本重新实现了启动器前端与核心编排。

## 主要能力

| 模块 | 能做什么 |
|---|---|
| 世界库与世界详情 | 扫描多个游戏目录，按实例选择启动；展示版本、加载器、最近启动、内容与预检结果 |
| 本地实例管理 | 原版、Fabric、Forge、NeoForge；多个游戏目录；导入 PCL 目录，不搬运原有文件 |
| 下载中心 | 统一管理游戏版本、资源和 Mod、整合包与下载队列；支持暂停、继续和取消 |
| 整合包 | 导入 `.mrpack`；隔离实例；安装必需加载器与 Mod；检查更新、保留玩家自加 Mod 并备份回滚 |
| 账号与皮肤 | 正版、离线及外置登录入口；读取账号皮肤和头像；本地皮肤库与 MUA 皮肤站；内存渲染的 3D 预览 |
| 联机与服务器 | 局域网发现、服务器状态、地址二维码、服务器档案与邀请链接；支持 `nlmcl://` 转发到运行中的启动器 |
| 快照与安全模式 | 实例存档和配置快照；安全模式临时禁用 Mod，并在游戏退出后恢复 |
| 诊断与迁移 | 启动预检、日志、崩溃分析、脱敏诊断包、设置导入导出和受控的启动器更新检查 |

> 各网络能力依赖对应服务和本机配置。部分账号登录与游戏运行需要自己的游戏目录、Java 和个人凭据，不随仓库提供。

## 快速开始

要求 **Windows 10/11** 和 **.NET SDK 8 或更高版本**（项目本身仍为 net48）。首次构建会自动还原 NuGet 依赖。

```powershell
# 构建完整解决方案：建议串行，避免 MSBuild 并行构建偶发不稳定
dotnet build NLMCL.sln -c Debug -m:1

# 运行仓库自带的 xUnit 控制台测试
pwsh -NoProfile -File scripts/test.ps1
```

测试需要先完成构建。若只安装了 Windows PowerShell，也可直接运行 xUnit 控制台：

```powershell
$runner = "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe"
& $runner tests\NLMCL.Tests\bin\Debug\net48\NLMCL.Tests.dll -nologo -parallel none
```

构建完成后，可运行 `src/NLMCL.App/bin/Debug/net48/NLMCL.exe`，或从 Visual Studio 启动。请不要直接从受限的临时目录或沙箱运行安装器或游戏；启动器会尝试回退数据目录，但外部游戏进程仍可能需要普通目录的写入权限。

## 仓库结构

```text
src/
  NLMCL.Abstractions     端口与契约
  NLMCL.Core             领域逻辑编排与安装、账号、皮肤等服务
  NLMCL.App.ViewModels   界面逻辑，可独立单元测试
  NLMCL.App              WPF 视图、主题和组合根
  NLMCL.Core.Pcl         PCL 适配及其原有 C# 组件
  NLMCL.Core.Pcl.Vb      PCL 的 VB 领域组件与无界面适配层
tests/
  NLMCL.Tests            单元测试、XAML 冒烟与离屏渲染快照
docs/                    架构、设计决策和模块记录
legacy/                  旧版 Python + Flet 应用，作为迁移对照
third_party/MeloongCore  第三方组件与各自许可说明
```

主要依赖方向是 `App → ViewModels → Core → Abstractions`；PCL 通过适配器在组合根接入，领域层不依赖具体界面。

## 文档入口

- [工程约定](AGENTS.md)：架构边界、依赖规则与修改注意事项。
- [交接说明](docs/HANDOVER.md)：工程现状、历史变更与后续方向。
- [架构设计](docs/ARCHITECTURE.md)：分层与端口适配器。
- [项目索引](docs/INDEX.md)：各模块设计与修复记录。

## 许可与第三方来源

本仓库包含来自 [PCL (Plain Craft Launcher)](https://github.com/Meloong-Git/PCL) 的组件，原始作者为 **Meloong-Git** 及其社区贡献者；相关代码仍遵循上游的 **《PCL 分发有限许可》**，请查看 [许可原文](https://github.com/Meloong-Git/PCL/blob/main/LICENCE) 后再使用或再分发。仓库内附带的 [MeloongCore](third_party/MeloongCore) 遵循 **Apache-2.0**。其余 NuGet 依赖及许可信息见 [Directory.Packages.props](Directory.Packages.props) 和各项目文件。
