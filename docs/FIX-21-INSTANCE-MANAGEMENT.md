# 实例管理：重命名 / 复制 / 删除

> 日期：2026-11-04
> 范围：`versions/<实例>` 的三个基础操作。
> 结论：测试 338 → 342，全绿。

## 为什么必要

之前只能去资源管理器手动改目录名/删除——改目录名还必须同步改 JSON 里的 `id`，
否则 PCL 扫出来的名字和目录不一致，属于"能弄坏环境"的操作。

## 行为

| 操作 | 做了什么 |
|---|---|
| 重命名 | `Directory.Move` + 把 `<旧>.json` 改成 `<新>.json` 并把 `id` 改成新名字 |
| 复制 | 递归复制目录（含 mods/saves/config），再改 JSON 名与 `id`；不动共享的 `libraries`/`assets` |
| 删除 | 递归删除整个实例目录，**带确认框**（默认按钮是"否"） |

## 名字校验

- 非空、不能含 `\ / : * ? " < > |` 等非法字符
- 不能与现有实例重名
- 重命名时允许"名字不变"以外的合法改名（`ignoreFolder` 逻辑）

## 界面

「本地版本」页底部的实例设置行右侧新增：`[重命名] [复制] [删除] [保存]`

- 重命名 / 复制 → 弹输入框（复制默认名 `<原名>-副本`）
- 删除 → 确认框，提示"含存档、模组、配置，无法恢复"

操作成功后自动重扫并选中新实例。

## 已知限制

- 复制是**全量拷贝**：大实例（几十 GB 存档）会很慢，且占双倍空间
- 删除不进回收站（直接 `Directory.Delete`）
- 不改实例内的 `nlmcl` 设置键（设置是按目录名存的，重命名后内存/Java 设置会回到默认）——这是有意为之，避免误继承

## 回归测试

- `VersionManagerTests.Rename_moves_folder_and_updates_id`
- `VersionManagerTests.Copy_creates_independent_instance`
- `VersionManagerTests.Delete_removes_whole_directory`
- `VersionManagerTests.Name_validation_rejects_conflicts_and_bad_chars`
