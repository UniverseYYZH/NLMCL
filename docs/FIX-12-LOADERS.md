# 修复记录 12：Forge / NeoForge 安装

> 日期：2026-11-03
> 范围：加载器安装（Fabric 已支持，这轮补 Forge 与 NeoForge）。
> 结论：编译 0 警告 0 错误；测试 240 → 269，全绿。真机安装成功（NeoForge 21.1.265 / Forge 47.4.28）。

## 为什么不能像 Fabric 那样"三个请求搞定"

Fabric 的 profile 本身就是完整版本 JSON，落盘即可。
Forge / NeoForge 是**官方安装器 jar**：它要下载库、解压、跑 processors（二进制补丁），必须真正执行：

```
java -jar <loader>-installer.jar --installClient <目录>
```

侦察结论（1.20.1 + Forge 47.4.27）：154 秒装完，产物 `versions/1.20.1-forge-47.4.27/`。
唯一前置：目标目录里必须有 `launcher_profiles.json`，否则安装器报
"There is no Minecraft launcher profile ... you need to run the launcher first"。

## 关键坑：`--mirror` 不是下载镜像

安装器的 `--mirror <URL>` 只是**切换赞助商镜像广告**，不改下载地址。对照实验：

- 带 `--mirror https://bmclapi2.bangbang93.com/maven` 跑 8 分钟
- 日志 82 次 `Connect timed out`，全部指向 `maven.neoforged.net`
- 证明该参数对国内网络毫无帮助

## 解法：预置库（`LoaderLibrarySeeder`）

安装器会**跳过本地已存在的库文件**。所以装前先把库准备好：

1. 打开安装器 jar，读 `install_profile.json`、`version.json`、`data` 里的 Maven 坐标
2. 按 **BMCLAPI → 阿里云公共仓库 → Maven Central** 顺序下载到 `<mc>/libraries/`
3. 再运行安装器（只剩本地解压 + patch）

实测：预置 78 个文件后，安装器下载尝试 **82 → 0**，**58 秒装完**。

缺失的 9 个文件是处理器产物（`client.jar`、`slim.jar`、`mappings.txt` 等），
本地生成，不在任何仓库里，预置时静默跳过。
`net.jodah:typetools` 只有阿里云 / Central 有，所以镜像要按顺序回退。

## 其他实现细节

- `ForgeCatalog`：`bmclapi/forge/minecraft/{mc}`，版本号按数字段排序（47.10 > 47.9）
- `NeoForgeCatalog`：`bmclapi/neoforge/meta/...`，版本号前两段映射 MC（`21.1.265` → 1.21.1）
- 安装器缓存目录可注入；缓存**校验 PK 魔数**，坏文件自动删掉重下
  （曾经被测试桩写成 2MB 全零文件，导致 47.4.27 安装失败）
- 输出过滤：只显示 `Downloading / Patching / Installing / Injecting / 错误`，
  `skip: false` 这类噪声不再刷状态栏；失败仍带最后 15 行
- Java 版本：1.20.5+ 用 21，更早用 17
- 装完**扫描 versions 目录**找真实产物名（NeoForge 的目录名未必等于预期 id）

## 回归测试

- `ForgeInstallTests.*`（构建排序、profiles、安装器调用、非零退出、坏缓存自愈、Java 版本）
- `NeoForgeTests.*`（版本映射、过滤排序、输出过滤、产物发现、预置路径解析、从 jar 读库清单）

## 已知限制

- 预置库是**串行**下载（78 个文件约 1–2 分钟）；后续可并发
- 安装器本身的进度只能按输出行估算，不是精确百分比
