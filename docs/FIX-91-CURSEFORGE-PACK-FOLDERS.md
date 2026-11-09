# CurseForge 整合包文件目录修正

> 日期：2026-11-08
> 结论：CurseForge 整合包里的资源包、光影、数据包不再统一塞进 `mods/`，按项目 classId 落到正确目录。全量测试 549 个，0 失败，9 跳过。

## 问题

CurseForge manifest 的 `files[]` 只有：

```text
projectID / fileID
```

没有目标路径。

之前一律写到：

```text
versions/<包名>/mods/
```

资源包、光影、数据包会被放错。

## 修复

### classId 映射

查项目信息：

```text
GET /mods/{projectID}
```

读取：

```text
data.classId
```

映射：

| classId | 目录 |
|---|---|
| 6 | `mods` |
| 12 | `resourcepacks` |
| 6552 | `shaderpacks` |
| 6945 | `datapacks` |
| 其他 | `mods` |

### 缓存

同一整合包里同一个 projectID 只查一次：

```text
ConcurrentDictionary<long, string>
```

### 回退

项目信息查询失败时：

```text
默认 mods
```

不阻塞整个整合包安装。

## 测试

`ModpackInstallerTests` 的 CurseForge fake 现在返回：

```text
classId = 12
```

断言文件落在：

```text
versions/<包名>/resourcepacks/cf.jar
```

而不是：

```text
versions/<包名>/mods/cf.jar
```

全量：

```text
NLMCL.Tests  Total: 549, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-08 03:01:21
2,060,288 字节
```

## 边界

- 依赖 mcim 项目信息；失败时回退 mods。
- 只处理 CurseForge 整合包；Modrinth `.mrpack` 本身有 path。
- 不修改 PCL Vendor。
- 未提交、未推送。
