# CurseForge 整合包导入

> 日期：2026-11-07
> 结论：整合包导入现在同时支持 Modrinth `.mrpack` 和 CurseForge `.zip`；不需要 NLMCL 自己的服务器。全量测试 543 个，0 失败，9 跳过。

## 支持格式

### Modrinth

```text
modrinth.index.json
```

原有流程不变。

### CurseForge

```text
manifest.json
```

读取：

- `name`
- `version`
- `minecraft.version`
- `minecraft.modLoaders[].id`（`fabric-` / `forge-` / `neoforge-`）
- `files[].projectID` + `files[].fileID`
- `overrides` 目录

## 下载

CurseForge manifest 只有 projectID/fileID，没有直链。

安装时逐个走 mcim：

```text
https://mod.mcimirror.top/curseforge/v1/mods/{projectID}/files/{fileID}
```

取：

- `downloadUrl`
- `fileName`
- `fileLength`
- `hashes.sha1`

然后下载到：

```text
versions/<包名>/mods/<fileName>
```

- 已有且大小/哈希匹配就跳过
- `required: false` 的文件跳过
- 单个文件失败会汇总，重试时已下载文件保留
- 直链为 null（作者禁用分发）会明确报错

## Overrides

读取 manifest 的 `overrides` 字段，默认 `overrides`，整体铺到实例目录。

## UI

「导入整合包」文件选择器改为：

```text
整合包 (*.mrpack;*.zip)
```

## 实测

mcim 单文件接口：

```text
mods/238222/files/9453343
→ fileName=jei-26.3-neoforge-31.17.0.109.jar
→ downloadUrl=https://edge.forgecdn.net/...
```

单元测试：

- 解析 CurseForge manifest
- 构建 CF zip
- 通过 fake mcim 响应解析直链
- 安装到隔离实例
- 校验 mods 文件与 overrides

全量：

```text
NLMCL.Tests  Total: 543, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-07 21:23:44
2,045,440 字节
```

## 边界

- 所有 CurseForge 文件默认落到 `mods/`；资源包/光影若在 manifest 里而不是 overrides，会放错目录（已知限制）。
- 不支持 Quilt。
- 依赖 mcim，第三方镜像不稳定时受影响。
- 未提交、未推送。
