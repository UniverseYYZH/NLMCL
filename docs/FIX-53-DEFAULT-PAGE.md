# 默认启动页 / 上次页面

> 日期：2026-11-07
> 结论：设置页新增「启动页面」，支持每次启动停在指定页或恢复上次页面；全量测试 517 个，0 失败，9 跳过。

## 设置项

`AppSettings` 新增：

```csharp
public string DefaultPage { get; set; } = "versions";
public string LastPage { get; set; } = "versions";
```

- `DefaultPage`：`versions` / `multiplayer` / `download` / `last`
- `LastPage`：最后一次导航页面，供 `last` 使用
- schemaVersion 提升到 4

## UI

设置页 → 通用 → 启动页面：

```text
[上次页面 / 本地版本 / 联机房间 / 版本下载]
```

说明：

```text
作用域：全局 · 生效：下次启动
「上次页面」会记住本地版本 / 联机房间 / 版本下载这三次导航的最后一页。
```

## 启动行为

`InitializeAsync` 在读取设置后：

1. 取 `DefaultPage`
2. 如果是 `last`，取 `LastPage`
3. 映射到 `ShellSection`
4. 选中对应侧栏项

兜底：未知值 → 本地版本。

## 上次页面记录

`SelectSection` 末尾：

- 只在设置加载完成后记录
- 仅记录本地版本 / 联机房间 / 版本下载
- 通过 `IAppSettingsService.UpdateAsync` 只更新 `LastPage`
- 写失败不影响页面切换

## 测试

新增 `StartupPageTests`：

- `DefaultPage=download` 时启动进入下载页
- `DefaultPage=last` + `LastPage=multiplayer` 时启动进入联机页

`AppSettingsTests` 增加：

- `DefaultPage` / `LastPage` round-trip

全量：

```text
NLMCL.Tests  Total: 517, Errors: 0, Failed: 0, Skipped: 9
```

UI 实测：

```text
启动页面
「上次页面」会记住本地版本 / 联机房间 / 版本下载这三次导航的最后一页。
```

## 边界

- 只支持三个主要页面 + 上次页面。
- 设置页 / 皮肤 / 模组等页面不作为启动页选项。
- 未提交、未推送。
