# 本地版本详情浮层

> 日期：2026-11-07
> 结论：本地版本行右侧 › 改为按钮，点击打开只读版本详情；全量测试 498 个，0 失败，9 跳过。

## 目标

本次任务第 1 项：本地版本右侧箭头点击可查看该版本各项数据。

## 行为

- 点击版本行仍然只做“选中版本”，不改变原有启动逻辑。
- 点击右侧 ›：
  - 选中该版本
  - 打开版本详情浮层
  - 不启动游戏，不修改版本文件

## 展示内容

基础：

- 版本名称
- 文件夹
- 基础 MC 版本
- 加载器
- 类型
- 发布时间
- 来源 `.minecraft` 目录

读取自版本 JSON / 目录：

- 版本 JSON 路径（缺失时标注）
- 客户端 JAR 路径、是否存在、大小
- 版本 ID
- 主类
- 继承自
- 资源索引
- Java 要求
- 库数量
- 模组数量（`versions/<版本>/mods` 下的 jar / jar.disabled）
- 读取失败时的警告

当前实例：

- 实例内存
- 实例 Java（空显示“自动选择”）
- 额外参数（空显示“无”）

## 实现

- 新增 `IVersionDetailsService` / `VersionDetailsData`（Abstractions）。
- 新增 `VersionDetailsService`（Core）：
  - 读取版本 JSON、客户端 JAR、mods 目录。
  - 只读；异常转成详情里的警告。
- `MainViewModel` 新增：
  - `VersionDetailsLines`
  - `IsVersionDetailsOpen`
  - `VersionDetailsTitle` / `VersionDetailsSubtitle`
  - `ShowVersionDetailsCommand`
  - `CloseVersionDetailsCommand`
- 版本行右侧 › 改为 `Button`，绑定 `ShowVersionDetailsCommand`。
- 新增版本详情浮层：
  - 遮罩点击空白关闭
  - 右上角 ✕ 关闭
  - 内容可滚动
  - 标注“只读信息；不会修改版本文件或启动游戏。”

## 测试

新增 `VersionDetailsTests`：

- 读取版本 JSON、JAR、Java 要求、库数量、mods 数量。
- 打开详情填充字段，关闭后状态复位。

UI 实测：

```text
点击 fabric-loader-0.20.1-1.21.11 右侧 ›
→ 出现“版本详情 · fabric-loader-0.20.1-1.21.11”
→ “只读信息；不会修改版本文件或启动游戏。”
→ 版本名称 / 客户端 JAR / 主类 / 实例内存等字段
```

全量：

```text
NLMCL.Tests  Total: 498, Errors: 0, Failed: 0, Skipped: 9
```

## 边界

- 详情只读，不提供安装/修复/删除操作。
- 实例内存/Java/额外参数取自当前选中实例；打开详情会先选中该版本。
- 版本 JSON 缺失或损坏时，元数据仍显示，详情里给出警告。
- 未提交、未推送。
