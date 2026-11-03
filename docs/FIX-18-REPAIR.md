# 版本修复

> 日期：2026-11-04
> 范围：检查并补全实例缺失的客户端 JAR 与库。
> 结论：测试 327 → 330，全绿。

## 为什么做

同学机器上启动 2023 年的老实例，只弹出 `A Java Exception has occurred.`——
因为 `.minecraft` 里缺客户端 JAR。之前只能提示“请重新安装”，现在可以**一键补齐**。

## 检查范围

沿版本 JSON 的 `inheritsFrom` 链逐层收集（最多 8 层）：

| 文件 | 来源 |
|---|---|
| 客户端 JAR | `versions/<jar>/<jar>.jar`，URL 取自该层的 `downloads.client.url` |
| 库 | 每层 `libraries[]` 里 `downloads.artifact.path` + `url` |

**按 Windows 规则过滤**：`rules` 里只声明 linux/macos 的库跳过；没有 rules 的一律要。

**不处理资源对象（assets/objects）**：缺资源只影响声音与语言，不影响进游戏；
而且动辄上万个小文件，放进“修复”会让人以为程序卡死。

## 下载策略

每缺一个文件：

1. 先试 BMCLAPI 镜像（`MojangMirror.TryRewrite` → `bmclapi2.bangbang93.com`）
2. 镜像失败回落官方地址
3. `HttpFileDownloader` 自带 3 次重试、300 秒单文件上限

## 界面

「本地版本」页顶部按钮排：**修复** / 快照 / 启动游戏。

点「修复」：

- 先 `InspectAsync`：缺几个文件立刻告诉你
- 0 个 → `文件完整，无需修复。`
- N 个 → 逐文件下载，状态栏显示 `修复 3/12：lib-1.0.jar`
- 结束 → `缺失 12 个文件，已修复 12 个。`，随后自动重扫版本列表（清掉“未找到客户端 JAR”标记）

## 已知限制

- 不修 `assets`（理由见上）
- 不修 natives 解压结果（每次启动本来就会重新解压）
- 版本 JSON 本身缺失/损坏时无法修 —— 会明确报 `找不到版本 JSON`
- 没有校验哈希（只判断“文件是否存在”）：文件存在但被截断的情况查不出来

## 回归测试

- `VersionRepairerTests.Inspect_reports_missing_client_jar_and_library`
- `VersionRepairerTests.Repair_downloads_missing_files`（下载后二次检查为 0）
- `VersionRepairerTests.Windows_rules_are_respected`
