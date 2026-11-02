# 修复记录 8：实例快照

> 日期：2026-11-02
> 范围：备份 / 回滚实例的 <c>saves</c>、<c>config</c>、<c>options.txt</c>。
> 结论：编译 0 警告 0 错误；测试 198 → 205，全绿。

## 它解决什么

折腾 mod / 光影 / 配置时把存档或设置搞坏了，能整体退回去。不是灾难恢复，
所以**不备份** mods、资源包、库、游戏本体——一次通常只有几十 MB，很快。

## 与 v1.0.0 的差异（修掉的 bug）

老实现 `legacy/snapshot_manager.py` 只在 `.minecraft` 根目录找三项，
而 PCL 的**版本隔离**实例把存档放在 `versions\<实例>\`——于是在隔离实例上一备份就报
"没有可备份的内容"。

新实现（`SnapshotService.ResolveDataDirectory`）两个位置都看，**隔离目录优先**。

## 存储布局

```
%APPDATA%\NLMCL\snapshots\
    20261102-231500-1.20.1\
        saves\            ← 存档
        config\           ← 模组配置
        options.txt       ← 游戏设置
        snapshot.json     ← 元数据（版本、备注、时间、大小、文件数、items）
```

## 行为

- **创建**：三项里存在哪些就备份哪些；一个都没有则明确报错，不留半截快照
- **回滚**：先自动创建 `回滚前自动备份（…）` 保护快照，再删掉目标路径并拷回
  （只覆盖当时备份过的项，不动其它文件）
- **列表**：按时间倒序；界面只显示**当前选中实例**的快照，避免回滚串版本
- **删除**：整个快照目录移除

## 界面

「本地版本」页标题栏新增「快照」按钮 → 窗口内居中面板：
备注输入 + 新建快照 + 列表（标题/时间/大小/文件数）+ 每项的「恢复」「删除」。

## 回归测试

- `SnapshotServiceTests.Backs_up_isolated_instance_data`
- `Falls_back_to_minecraft_root_for_non_isolated_versions`
- `Throws_when_there_is_nothing_to_back_up`
- `Restore_replaces_content_and_keeps_a_safety_snapshot`
- `List_is_newest_first_and_delete_removes_it`
- `SnapshotViewModelTests.Opening_without_a_selected_version_explains_what_to_do`
- `Creating_a_snapshot_refreshes_the_list`

## 已知限制

- 不备份 mods（体积大）；将来可做成勾选项
- 回滚会**整目录替换** saves/config：快照之后新建的世界也会被删掉（这是"回到那个时间点"的语义）
- 没有自动快照策略（比如"每次启动前自动存一份"），只有手动 + 回滚前保护
