# 崩溃分析

> 日期：2026-11-04
> 范围：读崩溃报告 / latest.log，匹配常见错误并给出可操作建议。
> 结论：测试 330 → 335，全绿。

## 输入优先级

1. 实例的 `versions/<实例>/crash-reports/crash-*.txt`（取最新一份）
2. 实例的 `versions/<实例>/logs/latest.log`
3. 全局 `.minecraft/crash-reports`、`.minecraft/logs/latest.log`

只读文件末尾 512 KB（日志动辄几十 MB，全读没有意义）。

## 识别的特征（14 条规则）

| 特征 | 结论 | 建议 |
|---|---|---|
| `Missing or unsupported mandatory dependencies` | 缺少前置模组 | 按 Mod ID 补前置 |
| `requires ... which is missing` | 缺少前置 | 同上 |
| `Incompatible mod set` | 模组不兼容 | 保留一套 |
| `Duplicate mods found` | 模组重复 | 删旧版本 |
| `UnsupportedClassVersionError` | Java 太低 | 换 Java 21/17 |
| `OutOfMemoryError` | 内存不足 | 调大分配 |
| `Pixel format not accelerated` / `GLFW error` | 显卡/驱动 | 更新驱动、确认独显 |
| `Mixin apply failed` | Mixin 冲突 | 禁用最近装的模组 |
| `zip END header not found` / `Invalid or corrupt jarfile` | jar 损坏 | 用「版本修复」或重下 |
| `NoSuchMethodError` / `NoClassDefFoundError` | 模组版本不匹配 | 换对应版本 |
| `Could not find or load main class` | 主类缺失 | 用「版本修复」 |
| `ExceptionInInitializerError` | 模组初始化失败 | 看 Caused by 的包名 |
| `Unsupported major.minor version` | Java 不匹配 | 换 Java |
| `AccessDeniedException` | 权限问题 | 换普通目录 |

## 可疑模组提取

三种来源，去重后最多 8 个：

1. `Mod ID: 'xxx'`（缺依赖时 Fabric/Forge 都会打）
2. `Mod 'xxx' requires`（依赖链报错）
3. **mods 目录里的文件名主干出现在日志中**（例如日志提到 `sodium`，而 `sodium-0.5.13.jar` 在目录里）

第 3 条是启发式：会误报（日志里出现常见词时），所以只作为“可疑”提示，不下结论。

## 界面

「启动与日志」页标题栏新增 **崩溃分析** 按钮；结果卡片出现在日志区上方：

```
来源：...\crash-reports\crash-2026-11-04_12.00.00-client.txt
疑似：内存不足

● 内存不足
  证据：java.lang.OutOfMemoryError: Java heap space
  建议：到「本地版本 → 内存」调大分配（4–8 GB），或减少模组数量。

可疑模组：sodium-0.5.13.jar、create-0.5.1.jar
```

## 已知限制

- 不做真正的“模组冲突定位”（需要依赖图与类加载分析）
- 第 3 条启发式可能误报
- 只读末尾 512 KB：极长日志开头的错误会漏
- 不解析 `hs_err_pid*.log`（JVM 崩溃转储）

## 回归测试

- `CrashAnalyzerTests.Detects_missing_dependency_and_suspect`
- `Detects_out_of_memory` / `Detects_corrupt_jar`
- `Reports_when_no_log_exists`
- `Prefers_crash_report_over_latest_log`
