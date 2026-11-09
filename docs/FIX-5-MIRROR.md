# 修复记录 5：下载镜像（BMCLAPI）

> 日期：2026-10-30
> 范围：Mojang 域名优先走 BMCLAPI 镜像，失败回退官方。
> 结论：编译 0 警告 0 错误；测试 171 → 180，全绿。
>
> **2026-11-08 后续修正**：真机实测 BMCLAPI 二进制链路 20–30 秒/文件。
> 现在只镜像元数据与库；`launcher.mojang.com` / `piston-data.mojang.com` /
> `resources.download.minecraft.net` 走官方 CDN。小文件 <1MB 走
> `NetDownloadByClient`，大文件走 `LoaderDownload` 取字节进度。
> 详见 `docs/FIX-89-DOWNLOAD-ENGINE-PROTOTYPE.md`。

## 为什么

真机测试时 Java 运行时下载"稍微有点慢"——只走 Mojang 官方源（`piston-meta` / `piston-data`），
国内网络经常被限速。PCL 自己就带 BMCLAPI 镜像。

## 改了什么

### 1. `MojangMirror`（改写规则）

| 官方域名 | 镜像路径 |
|---|---|
| `launchermeta.mojang.com` | `bmclapi2.bangbang93.com/<原路径>` |
| `piston-meta.mojang.com` | `bmclapi2.bangbang93.com/<原路径>` |
| `piston-data.mojang.com` | `bmclapi2.bangbang93.com/<原路径>` |
| `launcher.mojang.com` | `bmclapi2.bangbang93.com/<原路径>` |
| `resources.download.minecraft.net` | `bmclapi2.bangbang93.com/assets/<原路径>` |
| `libraries.minecraft.net` | `bmclapi2.bangbang93.com/maven/<原路径>` |

**只改已知域名**：Fabric meta、第三方仓库等原样保留（镜像不认识这些路径，硬改只会 404）。

### 2. `MirroredDownloadService`（装饰器）

包在 `IDownloadService` 外面：镜像优先，失败自动回退官方；下载失败时先清掉可能残留的半截文件。
`PostJsonAsync` / `PostFormAsync` **不镜像**（登录/令牌必须打微软自己的端点）。

### 3. 组合根接线

```csharp
services.AddSingleton<PclDownloadService>();
services.AddSingleton<IDownloadService>(sp =>
    new MirroredDownloadService(sp.GetRequiredService<PclDownloadService>()));
```

安装器、Java 下载、版本列表都只认 `IDownloadService`，因此**一行安装代码都没改**，
全部自动获得镜像能力。

## 实测（本机直连）

```
mc/game/version_manifest_v2.json         200   1,781 ms   278 KB
v1/products/java-runtime/.../all.json    200     155 ms    12 KB
v1/objects/<hash>/api-ms-win-...dll      200      84 ms
```

## 回归测试

- `MirroredDownloadServiceTests.Rewrites_known_mojang_hosts`（5 种域名）
- `MirroredDownloadServiceTests.Leaves_unknown_hosts_alone`
- `MirroredDownloadServiceTests.Uses_mirror_first`
- `MirroredDownloadServiceTests.Falls_back_to_official_when_mirror_fails`
- `MirroredDownloadServiceTests.Post_requests_are_never_mirrored`

## 已知限制

- 没有"选源"开关（镜像失败会自动回退官方，够用；真要手动切再加设置项）
- 镜像站点自身挂了时，每次会多一次失败重试的延迟（可接受）
