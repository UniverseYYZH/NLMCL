# 设置结构版本与旧版覆盖保护

> 日期：2026-11-07
> 结论：AppSettings 增加 schemaVersion；旧配置读入时迁移到当前版本；更高版本创建的配置只读、备份，不被当前程序覆盖。全量测试 500 个，0 失败，9 跳过。

## 背景

设置页新增的字段越来越多，而 `settings.json` 之前没有结构版本：

- 旧版 exe 读取新版配置后再保存，会把不认识的新字段丢掉。
- 出问题时无法判断当前配置对应哪一版结构。

## 实现

### AppSettings

新增：

```csharp
public const int CurrentSchemaVersion = 6;
public int SchemaVersion { get; set; } = CurrentSchemaVersion;
public bool IsReadOnly { get; set; }
public string? ReadOnlyReason { get; set; }
```

- `SchemaVersion` 写入 `settings.json`。
- `IsReadOnly` / `ReadOnlyReason` 只在内存中使用，不写入文件。

### JsonAppSettingsStore

读取：

- 没有 `schemaVersion` 的旧配置按 1 处理，读入后标记为当前版本。
- 新字段继续按现有规则读取。
- 如果 `schemaVersion` 高于当前程序：
  - 把原文件复制为 `settings.json.newer`
  - 标记 `IsReadOnly = true`
  - `ReadOnlyReason` 说明原因和备份位置
  - 仍读取已知字段供展示，但不允许写回

保存：

- `IsReadOnly` 或 `SchemaVersion` 高于当前版本时直接跳过写入。
- 写回时写入 `schemaVersion = 6`（FIX-51 限速、FIX-53 启动页、FIX-54 自动快照、FIX-55 关闭行为逐步提升）。
- 原有原子替换（临时文件 + `File.Replace`）保持不变。

### 设置页提示

新增只读警告卡：

- 标题：设置文件只读
- 显示 `ReadOnlyReason`
- 说明当前版本不会写回 `settings.json`

## 测试

新增：

- `Old_settings_gain_current_schema_version`
  - 旧配置读入后 `SchemaVersion` 等于当前版本
  - 主题/线程等旧字段保留
  - 保存后文件包含 `schemaVersion`
- `Newer_settings_are_not_overwritten_and_are_backed_up`
  - `schemaVersion=999` 读入后只读
  - 生成 `.newer` 备份
  - 保存不会把 999 改成当前版本，也不会改主题

全量：

```text
NLMCL.Tests  Total: 500, Errors: 0, Failed: 0, Skipped: 9
```

（本文件记录 FIX-48 当时的测试基线；后续新增测试见 FIX-51、FIX-53。）

## 边界

- 只对“更高 schema”保护；同一 schema 内旧程序仍可能丢弃未知字段，后续新增字段应提升 schema。
- 只读时保存会被静默跳过，界面顶部会显示原因。
- 未提交、未推送。
