# 修复记录 2：安装链路

> 日期：2026-10-30
> 范围：模块 2（版本安装：原版 + Fabric）。账号、设置、联机仍属后续模块。
> 结论：编译 0 警告 0 错误；测试 165 → 166，全绿。

## 修了什么

### 1. Fabric 安装不会先装原版（装完必然打不开）

**根因**：Fabric 的 `profile/json` 只有「加载器 + `inheritsFrom`」，不含原版的 client jar、库和资源。
以前直接把这份 JSON 落盘，得到的实例能被扫到、点启动却缺父版本。

**改法**：`FabricLoaderInstaller` 注入 `VanillaVersionInstaller`；落 JSON 前检查
`versions\<inheritsFrom>\<inheritsFrom>.json`，缺失就先完整安装原版，再装加载器。

### 2. Fabric 库的 sha1 / size 读错节点，等于从不校验

**根因**：Fabric meta 的库节点是 `{ name, url, sha1, size }`，**没有 `downloads` 节点**；
原代码读 `downloads.artifact.sha1`，恒为 null → 下载后不校验；`IsUpToDate` 又把
「文件存在」直接当成最新，残缺 jar 永远不会重下。

**改法**：

- 优先读顶层 `sha1` / `size`，再回退 `downloads.artifact.*`；
- 下载先写 `<文件>.nlmcl-tmp`，校验通过后替换；失败/取消会删掉临时文件；
- `IsUpToDate`：有 sha1 比哈希，有大小比大小，两者都没有时至少排除 0 字节文件。

### 3. 版本 JSON 在下载之前就落盘，失败留下"半装版本"

**根因**：`PclVersionCatalog` 以「目录里有 JSON」判断已安装。先写 JSON 再下载，
中途失败/关窗口就会留下一个能点开、点启动起不来的条目。

**改法**：`VanillaVersionInstaller` 与 `FabricLoaderInstaller` 都改成
**所有文件就绪、校验通过之后**才写版本 JSON。

### 4. natives 目录名与启动端不一致 + 旧格式跳过类 jar

- `VersionPlanBuilder` 的 natives 目录从 `versions\<id>\natives` 改成
  `versions\<id>\<id>-natives`，与 PCL 的 `GetNativesFolder()` 一致。
- 旧格式（≤1.18.2）库条目同时带 `downloads.artifact`（类 jar）与 `classifiers`（dll），
  以前命中 natives 就 `continue`，导致 lwjgl 等类 jar 永远不下载、classpath 缺类。
  现在两个都加入下载计划。

### 5. 下载页的版本列表不可选（为测试安装而修）

原来用 `ItemsControl`，点任何一行都没有反应，实际永远安装列表第一项（按发布时间倒序，通常是最新快照）。
改成 `ListBox` + 双向绑定 `SelectedVersion`，并加选中描边；加载后默认选**第一个正式版**。

### 6. inheritsFrom 实例被误报"未找到客户端 JAR"

**现象**：刚装好的 `fabric-loader-0.16.9-1.20.1` 在列表里带一行黄字
「未找到客户端 JAR，可能无法启动」，但它其实可以正常启动。

**根因**：`PclVersionCatalog.HasClientJar` 只查版本自己的目录。Fabric/Forge/整合包的 client jar
在**父版本**目录里，所以这类实例永远被判成缺 jar。

**改法**：先查自己目录，没有再沿 `inheritsFrom` 往上找（最多 5 层，读父版本 JSON 继续上溯）。
回归测试：`PclVersionCatalogTests.Inherits_from_instance_reuses_parents_client_jar`；
原测试 `Resolves_loader_version_through_inheritsFrom` 里那条 `Assert.False(HasClientJar)` 断言的正是这个误报，已改为 `True`。

### 7. 新装的 Fabric 实例没有版本隔离，把全局 mods 全加载进来

**现象**：刚装好的 `fabric-loader-0.16.9-1.20.1` 一启动就报模组不兼容
（`fabric-api 0.92.12 需要 loader ≥0.16.10`）。

**根因**：PCL 的版本隔离默认开关是全局键 `LaunchArgumentIndieV2`
（0 关闭 / 1 仅可装 Mod 的版本 / 2 仅非正式版 / 3 两者 / 其他 全部）。
我们的 shim 没给这个键默认值，`Get(Of Integer)` 返回 0（不隔离）——
于是新实例的 `gameDir` 落在 `.minecraft` 根，把全局 `.minecraft\mods` 一并加载。

**改法**：`SettingsShim` 默认 `LaunchArgumentIndieV2 = 3`（与 PCL 的默认口径一致），
非正式版与可安装 Mod 的版本自动隔离；新装 Fabric 的默认 loader 也从 `0.16.9` 提到 `0.20.1`
（当前最新稳定版）。

### 8. 父版本的库没有合并进 classpath（`NoClassDefFoundError: joptsimple/OptionSpec`）

**现象**：隔离之后启动报缺 `joptsimple.OptionSpec`；检查命令行发现 `-cp` 里只有 9 个 jar
（Fabric 自己的 8 个库 + 原版 jar），父版本 88 个库全没了。

**根因**：`McInstance` 在**构造/加载时**就要读 `<游戏目录>\versions\<inheritsFrom>\` 去合并父版本 JSON，
而它依赖全局 `McFolderSelected`。两个启动器都是在 `New McInstance(...)` **之后**（`BuildCommand` 里）
才设置这个全局量，合并时拿到空字符串 → 找不到父版本 JSON → 只保留子版本自己的库。

**改法**：两个启动器都在 `New McInstance` **之前**设置
`McFolderSelected = Request.MinecraftDirectory`（带反斜杠）。

**验证**：用与界面相同的会话路径启动真实实例，45 秒未退出，
日志出现 `Loading Minecraft 1.20.1 with Fabric Loader 0.16.9` 和
`Backend library: LWJGL version 3.3.1 SNAPSHOT`（说明父版本库已进 classpath）。

## 怎么验证

自动化：

```powershell
& "$env:LOCALAPPDATA\dsh-dotnet\dotnet.exe" build NLMCL.sln -c Debug
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" `
    tests\NLMCL.Tests\bin\Debug\net48\NLMCL.Tests.dll -parallel none
```

新增回归测试：

- `FabricLoaderInstallerTests.Installs_parent_vanilla_first_when_missing`
- `DownloadViewModelTests.Load_orders_versions_by_release_time_and_selects_newest`（改为断言选中正式版）

手工验收见本次交接说明（版本下载 → 安装 1.20.1 + Fabric → 扫描 → 启动）。
