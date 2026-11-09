# 启动前自动快照

> 日期：2026-11-07
> 结论：设置页新增启动前自动快照（默认关），只保留指定数量的自动快照，不删除手动快照；全量测试 519 个，0 失败，9 跳过。

## 设置项

`AppSettings` 新增：

```csharp
public bool AutoSnapshotBeforeLaunch { get; set; }
public int SnapshotRetention { get; set; } = 5;
```

- schemaVersion 提升到 5
- 默认关闭，避免每次启动复制大存档
- 保留数量：5 / 10 / 20

## UI

设置页 → 数据与备份 → 启动前自动快照：

- 开关：启动游戏前自动备份存档 / config / options.txt
- 保留数量
- 说明：只清理自动创建的快照，不删除手动快照

## 启动流程

`LaunchCoreAsync` 在 Java 确认可用、真正启动前：

1. 如果 `AutoSnapshotBeforeLaunch` 为 false → 跳过
2. 调用现有 `ISnapshotService.CreateAsync`，备注 `[自动] 启动前`
3. 查询快照列表
4. 只筛选当前实例、备注以 `[自动]` 开头的快照
5. 按创建时间倒序，保留 `SnapshotRetention` 份
6. 超出的自动快照调用现有 `DeleteAsync`
7. 快照失败只提示，不阻止启动

没有新增备份实现，全部复用现有快照服务。

## 测试

新增 `AutoSnapshotTests`：

- 自动快照创建
- 只清理自动快照，手动快照保留
- 快照服务失败时不抛异常

`AppSettingsTests` 增加自动快照字段 round-trip。

全量：

```text
NLMCL.Tests  Total: 519, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
启动前自动快照
自动快照保留
只清理自动创建的快照，不删除手动快照。大存档可能让启动稍慢，默认关闭。
```

## 边界

- 默认关闭。
- 仅启动游戏时触发。
- 只清理当前实例的自动快照。
- 手动快照永不自动删除。
- 快照失败不阻止启动。
- 未提交、未推送。
