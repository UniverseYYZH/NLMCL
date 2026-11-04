# 私有仓库与 CI 启用

> 日期：2026-11-04
> 结论：仓库已推送到私有 GitHub 仓库，CI 首次跑通（356 测试全绿）。

## 仓库

- 地址：https://github.com/ZackWatts1145/NLMCL-CSharp
- 可见性：**私有**
- 作者：ZackWatts1145（本人）
- 说明中标注了原项目 `UniverseYYZH/NLMCL` 与其作者

## 来源与署名（README 已写明）

| 来源 | 处理 |
|---|---|
| `UniverseYYZH/NLMCL`（Python + Flet，v1.0.0） | 本仓库是其 C#/WPF 重写，经原作者允许；旧实现保留在 `legacy/` |
| PCL（Plain Craft Launcher） | 部分源码以 vendor 形式引入，仅私人使用，不对外分发；附许可链接 |
| MeloongCore | Apache-2.0，按上游 vendor |

## CI 首次运行发现的问题（已修）

第一次 Actions 运行：Build 成功，**Test 失败 4 项**。

```
System.IO.FileNotFoundException:
  Embedded resource "Launch\JavaWrapper.jar" was not found.
  at PCLCS.LaunchUtils.ExtractPatch(...)
  at ModLaunchArguments.McLaunchArgumentsJVM()
```

原因链：

1. PCL 的 `UseJLW`（Java Wrapper）在 `IsGBKEncoding = False` 时启用；
2. 本地中文 Windows 是 GBK → JLW 关闭 → 走不到该分支，所以本地一直全绿；
3. CI 是 UTF-8 环境 → JLW 启用 → 去取嵌入资源 `Launch\JavaWrapper.jar`；
4. 该 jar 属 PCL 仓库的二进制资源，我们**没有 vendor** → 抛异常。

修复：在 `PclGameLauncher.BuildCommand` 中显式 `Settings.Set("LaunchAdvanceDisableJLW", True)`，
并注释说明原因（中文 Windows 本就不启用 JLW）。

第二次运行：**success**（Restore / Build / Test 全部通过）。

## 意义

- 这是**第一次在非开发机上验证**：暴露了"本地 GBK 环境掩盖的问题"
- 之后每次 push 都会自动构建 + 跑 356 个测试
- 仍缺：真机集成测试（安装/启动仍需人工）