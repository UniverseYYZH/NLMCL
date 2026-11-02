# 修复记录 11：在线资源下载（Modrinth）

> 日期：2026-11-03
> 范围：模组 / 资源包 / 光影 / 数据包 的在线搜索与一键安装。
> 结论：编译 0 警告 0 错误；测试 215 → 224，全绿。

## 范围与取舍

- **只接 Modrinth**：CurseForge 的 API 需要 key，PCL 内嵌的是它自己的（凭据不是代码，不能挪用），
  且第三方反代（MCIM）实测 10 秒/次，不稳定。CurseForge 留口子，等用户自备 key 再接。
- 实测：`api.modrinth.com` 直连 200 / 约 1 秒；CDN 下载 0.93MB 文件 1.3 秒。
- 四类资源都支持：模组、资源包、光影、数据包。

## 实现

### 1. 端口（`Abstractions/Resources.cs`）

- `ResourceKind`：Mod / ResourcePack / ShaderPack / DataPack
- `ResourceQuery`：关键字、类型、游戏版本、加载器、分页
- `IResourceCatalog`：`SearchAsync` / `GetFilesAsync`
- `IResourceInstaller`：`InstallAsync(file, kind, mcDir, versionFolder, ct)`

### 2. Modrinth 适配（`Core/Resources/ModrinthCatalog.cs`）

- `GET /v2/search?query=&facets=[[project_type:mod],[versions:1.20.1],[categories:fabric]]`
- `GET /v2/project/{id}/version?game_versions=["1.20.1"]&loaders=["fabric"]`
- 资源包/光影/数据包不按加载器筛（它们没有加载器维度）
- 请求带 `User-Agent: NLMCL/1.0`

### 3. 安装落点（`Core/Resources/ResourceInstaller.cs`）

与快照同一套判断：**版本隔离目录优先**（`versions\<实例>\`），否则 `.minecraft` 根。

| 类型 | 子目录 |
|---|---|
| 模组 | `mods` |
| 资源包 | `resourcepacks` |
| 光影 | `shaderpacks` |
| 数据包 | `datapacks` |

先写 `.nlmcl-tmp`、成功后再改名，失败不留半截文件。

### 4. 界面

「导入资源」页（原来点开是空白）：搜索框 + 类型 + 加载器（仅模组显示）+ 游戏版本 + 结果列表 + 每行「安装」。
进入页面时按当前选中的实例自动填游戏版本——从目录名 `1.20.1-Fabric 0.20.1` 里提 `1.20.1`。

## 与 AGENTS §2.1 的关系（重要，未完成）

AGENTS 要求「资源搜索一律复用 PCL 的 `Modules/Resource`」。本轮**先自研了最小 Modrinth 客户端**，
原因是 PCL 的 `ResourceSearcher` 依赖它自己的 `Requester` 框架与多个 Shim 类型，
为了先跑通功能没有立刻 vendor。

实测 PCL 该模块的耦合（5 文件 1967 行）：

| 文件 | 行数 | Frm* | MyListItem | 结论 |
|---|---:|---:|---:|---|
| `ResourceSearcher.vb` | 435 | 0 | 0 | 可直接 vendor |
| `ResourceProject.vb` | 627 | 0 | 0 | 基本干净 |
| `ResourceVersion.vb` | 362 | 0 | 5 | 需 shim |
| `LocalResourceFile.vb` | 230 | 0 | 0 | 1 处 PageInstanceLeft |
| `LocalResourceLoaders.vb` | 313 | 10 | 0 | 绑死窗体，建议不 vendor |

→ **TODO：把 `ModrinthCatalog` 换成 vendor 版 `ResourceSearcher` + `Shim`**，
届时 `ModrinthCatalog` 只保留端口适配。这一条要进 `AGENTS.md` 的待办。

## 回归测试

- `ModrinthResourceTests.Parses_search_hits`
- `Search_url_carries_type_version_and_loader_facets`
- `Resource_packs_do_not_filter_by_loader`
- `Parses_versions_and_prefers_primary_file`
- `Installer_prefers_isolated_instance_directory`
- `Subdirectory_matches_kind`（4 组）

## 已知限制

- 列表没有图标（占位 emoji），下一步接 `icon_url`
- 没有模组依赖解析（Modrinth 的 `dependencies` 字段）
- 没有整合包 `.mrpack` 导入（下一步）
- 没有分页/无限滚动（一次 20 条）
