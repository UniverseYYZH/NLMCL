# CurseForge 接入核查与搜索修复

> 日期：2026-11-07
> 结论：CurseForge **资源和单文件安装已经实现**，交接文档里的“未做”已过时；核查时发现搜索排序参数缺失导致结果不相关，已修复。全量测试 538 个，0 失败，9 跳过。

## 已实现的部分

### 搜索

- `CurseForgeCatalog`
- 走 mcim 公共只读镜像：
  `https://mod.mcimirror.top/curseforge/v1`
- 不需要 API key
- 支持模组 / 资源包 / 光影 / 数据包

### 单文件安装

- `CurseForgeInstaller`
- 走 cfwidget：
  `https://api.cfwidget.com/minecraft/...`
- 从项目链接提取 slug
- 按「游戏版本 + 加载器」挑文件
- 用 ForgeCDN 分片规则拼下载地址
- 下载到当前实例的 mods / resourcepacks / shaderpacks / datapacks

### UI

- 导入资源页有「Modrinth / CurseForge」来源下拉
- 有 CurseForge 项目链接安装行
- `ResourceViewModel` 在选 CurseForge 时切换到对应 Catalog

### 依赖注入

`App.xaml.cs` 已注册：

```csharp
services.AddSingleton<ICurseForgeInstaller, CurseForgeInstaller>();
services.AddSingleton<CurseForgeCatalog>();
```

## 核查发现的问题

### mcim 搜索缺少排序参数时结果不相关

直接请求：

```text
.../mods/search?gameId=432&classId=6&searchFilter=jei&pageSize=5
```

返回的是：

```text
Recipegraph / NewToolsCraft / cosecharia ...
```

加上 CurseForge 的 popularity 排序后：

```text
...&sortField=2&sortOrder=desc
```

才返回：

```text
jei / just-enough-resources-jer / just-enough-professions-jep
```

### 修复

`CurseForgeCatalog.SearchAsync` 增加：

```text
&sortField=2&sortOrder=desc
```

并补测试断言 URL 包含 `sortField=2`。

## 在线接口核查

```text
mcim search: HTTP 200，返回数据
cfwidget: HTTP 200，JEI 文件 4070 条
```

所以不是“没做”，而是文档滞后 + 搜索排序缺失。

## 尚未完成

- CurseForge **整合包**导入：当前链接安装把文件放入 mods，不是 `.zip` 整合包安装流程
- CurseForge 更新检查：当前 Modrinth 更新检查不覆盖 CurseForge 独占模组
- 第三方镜像稳定性依赖（mcim / cfwidget）
- 无依赖解析

## 验证

```text
NLMCL.Tests  Total: 538, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-07 11:24:35
1,972,736 字节
```

## 边界

- 不改 PCL Vendor。
- 不引入 CurseForge 官方 API key。
- 未提交、未推送。
