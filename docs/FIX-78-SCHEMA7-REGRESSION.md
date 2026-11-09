# schema 7 回归

> 日期：2026-11-07
> 结论：schema 6 → 7 升级、reduceMotion 默认值、便携模式 + schema 7、只读保护均通过回归。全量测试 536 个，0 失败，9 跳过。

## 回归项

### schema 6 → 7

输入：

```json
{"schemaVersion":6,"theme":"dark"}
```

读取后：

```text
SchemaVersion = 7
Theme = dark
ReduceMotion = false
```

保存后：

```text
schemaVersion: 7
reduceMotion: false
```

### 便携模式 + schema 7

- DataRoot = `exe\data`
- settings.json 位于 data 下
- reduceMotion / theme 可正常读写
- 不产生 `%APPDATA%\data`

### 高版本只读

已有测试继续通过：

```text
schemaVersion: 999
→ IsReadOnly = true
→ .newer 备份
→ 不覆盖原文件
```

### 实际启动

- 进程响应正常
- 设置页「减少动效」可见
- 当前配置保持：

```text
schemaVersion: 7
reduceMotion: false
```

- 启动异常：无

## 测试

```text
NLMCL.Tests  Total: 536, Errors: 0, Failed: 0, Skipped: 9
```

新增：

- `Schema_six_settings_gain_reduce_motion_default_false`
- `Portable_settings_round_trip_under_schema_seven`

## 测试前环境

```text
可用内存：8.48 GB / 15.73 GB
CPU：20%
测试方式：单次启动
```

## 边界

- 旧配置会自动升级到 schema 7。
- 没有迁移用户游戏目录、账号或实例设置。
- 未提交、未推送。
