# 修复记录 10：下载页三件事（加载器版本 / 已安装标记 / 下载线程）

> 日期：2026-11-02
> 范围：下载页的可用性与设置接线。
> 结论：编译 0 警告 0 错误；测试 208 → 211，全绿。

## 1. 加载器版本不再写死

以前 `LoaderVersion` 默认硬编码 `"0.20.1"`——Fabric 换版本或游戏版本较新时直接装不上。

现在：

- 新增端口 `IFabricLoaderCatalog`，实现 `FabricLoaderVersionCatalog`
- 数据源：`https://meta.fabricmc.net/v2/versions/loader/{游戏版本}`
- 下载页选择 Fabric 后自动拉取该游戏版本可用的加载器版本，默认选第一个（meta 的推荐顺序）
- 界面从文本框改为下拉（`LoaderVersions` / `LoaderVersion`）

## 2. 已安装标记

- `VanillaVersion` 实现 `INotifyPropertyChanged`，新增 `IsInstalled`
- 主窗口每次扫描完本地版本后调用 `DownloadViewModel.MarkInstalled(...)`
- 下载页版本列表里已安装的项显示「已安装」标签

## 3. 下载线程接线

- 新增端口 `IDownloadTuning`，VB 侧 `PclDownloadTuning` 写 PCL 设置项 `ToolDownloadThread`
- 设置页新增「下载」卡片：2 / 4 / 6 / 8 / 16 线程
- 改完即写入 `%APPDATA%\NLMCL\pcl_settings.json`，启动时也会按保存值应用一次


## 追加：下载页改版（搜索 / 分栏 / 安装弹层）

按 PCL 的习惯重做了交互：

- **搜索框**：按版本号即时过滤（不区分大小写，例如 `1.21`、`24w`）
- **类型筛选**：全部 / 正式版 / 快照 三个按钮，选中项高亮；快照与正式版不再混在一起
- **安装弹层**：列表改为「点整行 → 弹出安装窗口」，在窗口里选加载器（原版/Fabric）与加载器版本，
  进度条与状态也在弹层里；安装成功后自动关闭并刷新「已安装」标记
- 列表绑定改为 `FilteredVersions`；页面顶部的加载器卡片已移除（挪进弹层）

## 追加：Fabric 安装卡死的根因与修复（同日）

现象：装 `1.21.2` + Fabric，进度停在 `下载游戏资源 x/3985` 或报
`通过网络请求直接下载小文件失败 (...intermediary-1.21.2.jar.nlmcl-tmp)`。

三步定位：

1. **串行下载**：3985 个资源逐个下，一个文件一次 TLS 往返 → 改为有限并发（1–16，跟设置里的下载线程走）
2. **挂死连接**：并发后仍会停住 → 单文件改「停滞检测」：每 2 秒看临时文件大小，
   连续 30 秒不增长才判定死连接（固定 45 秒超时会误杀慢速但仍在传的文件）
3. **真正的根因**：Fabric 的库来自 `maven.fabricmc.net`，国内直连超时。
   PCL 自己会把它改写成 `bmclapi2.bangbang93.com/maven`（`ModMinecraft.vb:1871`），我们漏了这条规则。

关键细节：bmclapi 的 `/maven` 对 Fabric 库**只认 `PCL2/...` 的 User-Agent**
（默认 UA 返回 403，`PCL2/2.13.1.1` 返回 200、693KB/643ms）。
ModNet 发的正好是 PCL2 的 UA，所以这条改写是通的。

现在的镜像规则：

| 原地址 | 镜像 |
|---|---|
| `meta.fabricmc.net/...` | `bmclapi2.bangbang93.com/fabric-meta/...` |
| `maven.fabricmc.net/...` | `bmclapi2.bangbang93.com/maven/...` |

实测：修复后 `1.21.2 + Fabric 0.20.1` 安装成功。
## 仍未做：字节级进度

`InstallProgress` 只有 Stage + Percent（按阶段/文件数估算）与恒为 0 的 `BytesPerSecond`。
要做到「已下载 12.3 MB / 45 MB · 2.1 MB/s」，必须给 `IDownloadService` 增加进度回调
（PCL 的 `ModNet` 内部有 `NetState`，但适配层目前只暴露最终文件），属于下一步的端口扩展。

## 回归测试

- `DownloadPageExtrasTests.Parses_loader_versions_from_fabric_meta`（去重 + 保序）
- `DownloadPageExtrasTests.Download_page_loads_loader_versions_for_fabric`
- `DownloadPageExtrasTests.Mark_installed_flags_matching_versions`

## 备注

构建时若遇到 `ResolvePackageFileConflicts` 的 `MSB4018 NullReferenceException`（并行构建偶发），
用 `dotnet build -m:1` 单节点构建即可绕过。
