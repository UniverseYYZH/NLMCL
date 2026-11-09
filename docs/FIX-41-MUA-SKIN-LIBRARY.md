# MUA 皮肤库：在线浏览、下载与一键装配

> 日期：2026-11-06
> 结论：皮肤页接入 MUA / Blessing Skin 公开皮肤库；全量测试 490 个，0 失败，9 跳过。

## 目标

P1 第 1 项：皮肤页面接入 MUA 皮肤站，支持在线下载皮肤、一键装配。

不引入新依赖，不复制皮肤站页面；只接公开的 Blessing Skin API。

## 站点与接口

MUA 用户中心 `https://skin.mualliance.ltd` 使用 Blessing Skin Server：

| 用途 | 接口 |
|---|---|
| 皮肤库分页 | `GET /skinlib/list?page=N` |
| 皮肤原图 | `GET /raw/{tid}` |
| 皮肤头像 | `GET /avatar/{tid}` |
| 装配到角色 | 外置：`PUT {site}/api/user/profile/{uuid}/skin` |
| 装配到角色 | 微软：`PUT api.minecraftservices.com/minecraft/profile/skins` |

装配协议来自 authlib-injector 材质上传提案：

- `Authorization: Bearer {accessToken}`
- `multipart/form-data`
  - `model`：空字符串（经典）或 `slim`（纤细）
  - `file`：PNG，`Content-Type: image/png`

外置账号的 `AuthServer`（如 `https://skin.mualliance.ltd/api/yggdrasil`）会被还原为站点根地址；
其它 Blessing Skin 皮肤站也按同样规则工作。

## 实现

### Core

- `NLMCL.Abstractions/MuaSkins.cs`
  - `MuaSkin` / `MuaSkinPage` / `IMuaSkinLibrary` / `IProfileTextureUploader`
- `NLMCL.Core/Resources/MuaSkinLibraryService.cs`
  - 解析列表 JSON、生成原图/头像 URL、分页
  - `ResolveSiteRoot` 从 AuthServer 推导站点根
- `NLMCL.Core/Resources/ProfileTextureUploader.cs`
  - 同时支持外置/MUA 与微软账号装配；离线账号只预览
  - 失败时返回 HTTP 状态和服务器正文，方便定位

### ViewModel

`SkinViewModel` 新增：

- `LibrarySkins`：当前页皮肤
- `LibraryPage` / `LibraryLastPage`
- `LoadLibraryCommand` / `RefreshLibraryCommand`
- `PrevLibraryPageCommand` / `NextLibraryPageCommand`
- `ApplyLibrarySkinCommand`

行为：

- 进入皮肤页，皮肤刷新完成后再拉皮肤库，避免和 PCL 传输并发抢网络
- 下载后先更新 3D 预览
- 每行提供「3D预览」和「装配」两个动作
- 3D预览只下载到主预览区，不修改账号
- 外置/MUA 或微软账号显示可用的「装配」按钮，确认后上传
- 离线账号只能预览，装配禁用
- 失败时在皮肤库状态栏显示原因，不弹异常

### UI

`SkinPage.xaml` 右侧新增「MUA 皮肤库」卡片：

- 缩略图、皮肤名、作者、模型、点赞数
- 上一页/下一页、页码、刷新
- 「3D预览」/「装配」按钮（离线账号装配禁用）

实际启动验证：

- 皮肤库显示 2619 个公开皮肤，第 1/131 页
- 缩略图正常加载
- 正版账号 3D 皮肤正常显示，来源为 `Minecraft Services`

## 测试

新增：

- `MuaSkinLibraryTests`（6 个）
  - 列表 JSON 解析、分页、URL 拼接
  - `/raw/{tid}` 下载
  - AuthServer → 站点根推导
- `SkinLibraryViewModelTests`
  - 列表加载
  - 下载到本地预览
  - 3D 预览不写入账号
  - 非外置/离线账号提示「已下载，不能直接装配」

全量：

```text
NLMCL.Tests  Total: 490, Errors: 0, Failed: 0, Skipped: 9
```

## 边界

- 一键装配支持外置/MUA 和微软账号；离线账号只能预览
- 微软装配走 Mojang 官方 skin 接口；本次没有用真实账号执行上传，避免实际改皮肤
- 列表只做公开皮肤分页；搜索、点赞、上传暂未接入
- 皮肤站的 Web API 仍标记为试验性，若上游改路径，需要更新 `MuaSkinLibraryService`
- 装配会真实修改该外置角色的皮肤，因此有二次确认
- 没有提交、没有推送
