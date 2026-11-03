# Mod 管理

> 日期：2026-11-03
> 范围：实例 mods 目录的列表 / 启用禁用 / 删除 / 更新检查。
> 结论：测试 322 → 327，全绿。

## 为什么先做这个

对比 PCL，差距最大的日常功能就是「装完模组就看不见了」：
要停用一个 Mod 得自己去翻 `versions/<实例>/mods` 改后缀。这一步补上之后，
在线资源（Modrinth）+ Mod 管理才形成闭环。

## 功能

| 操作 | 实现 |
|---|---|
| 列出模组 | 读 `mods` 目录里的 `.jar` 与 `.jar.disabled` |
| 启用 / 禁用 | **改后缀**（`.jar` ↔ `.jar.disabled`），不移动文件，随时可恢复 |
| 删除 | 直接删文件（当前无二次确认，见“下一步”） |
| 检查更新 | 文件 SHA1 → Modrinth `/version_file/{sha1}` → 项目最新版本号对比 |

元数据从 jar 里读，读不到就退回文件名：

- `fabric.mod.json` → `name` / `version`（loader=fabric）
- `META-INF/mods.toml` → `displayName` / `version`（loader=forge）
- `mcmod.info` → `name` / `version`（loader=forge，1.12 及更早）

## 实例目录怎么定

- 隔离实例：`versions/<实例名>/mods`
- 非隔离：`.minecraft/mods`

`MainViewModel.RefreshModsInstance()` 负责判断并推给页面；加载器由实例目录名推断
（`fabric` / `forge` / `neoforge`），只用于更新检查的过滤条件。

## 界面

侧栏「工具」→ **Mod 管理**：

```
Mod 管理
Fabulously-Optimized-3            [刷新] [检查更新]

Sodium 0.5.13 · fabric · 0.9 MB · 已启用      [启用/禁用] [删除]
Lithium 0.11.2 · fabric · 0.4 MB · 已禁用      [启用/禁用] [删除]
```

有更新时该行下方显示「有新版本 0.6.0」。

## 已知限制

- 更新检查只覆盖 Modrinth；CurseForge 独占或自编译的模组查不到（静默跳过）
- 删除没有二次确认（下一步接 `IDialogService`）
- 不做依赖检测与冲突分析（PCL 的强项，属于后续工作）
- 排序只有“启用优先 + 名称”；无搜索框

## 回归测试

- `ModsTests.Reads_fabric_metadata` / `Reads_forge_toml_metadata`
- `ModsTests.Disabled_files_are_listed_and_can_be_toggled`（改后缀两个方向）
- `ModsTests.Delete_removes_file`
- `ModsTests.View_model_lists_and_toggles`
