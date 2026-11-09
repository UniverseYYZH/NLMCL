# 设置导入导出（P1）

> 日期：2026-11-06
> 结论：新增可移植设置的导入导出；测试 472 个，0 失败，9 跳过。

## 背景

HANDOVER 的 P1 里有「设置导入导出」。

关键不是“把整个 settings.json 复制过去”，而是：

- 不能带游戏目录、账号令牌、默认 Java 路径——这些是另一台电脑上的本机路径/状态
- 不能把 `WizardCompleted` 带过去，否则新机器会跳过首次引导
- 导入要覆盖可移植项，但保留本机路径
- 导入文件要能校验，坏文件不能把设置搞坏

## 导出格式

```json
{
  "schema": "nlmcl-settings",
  "version": 1,
  "exportedAt": "2026-11-06T18:00:00+08:00",
  "settings": {
    "theme": "dark",
    "uiScale": 1.1,
    "uiScaleMaximized": 1.6,
    "downloadThreads": 8,
    "defaultMemoryMb": 6144,
    "useMirror": true,
    "defaultJvmArgs": "-XX:+UseG1GC",
    "defaultGameArgs": "--demo"
  }
}
```

**不导出**：

- `gameDirectory`
- `microsoftClientId`
- `defaultJavaPath`
- `wizardCompleted`
- 账号/令牌（本来也不在 AppSettings）

## 导入行为

- 校验 `schema` 与 `version`
- 只应用文件里存在的字段，其余保留本机值
- 数值做夹取并给出警告：
  - `uiScale` 0.8–1.5
  - `uiScaleMaximized` 1.0–2.0
  - `downloadThreads` 1–16
  - `defaultMemoryMb` 512–65536
- 无效主题 / 类型不匹配会跳过并写警告，不会整体失败
- 通过 `IAppSettingsService.UpdateAsync` 落盘，不另写一套读改写

## UI

设置页新增「设置导入导出」卡片：

- 「导出设置…」：`SaveFileDialog`，默认文件名 `NLMCL-settings-yyyyMMdd-HHmmss.json`
- 「导入设置…」：`OpenFileDialog` + 二次确认
- 卡片下方显示成功/失败/警告

导入成功后触发 `MainViewModel.ApplyImportedSettingsAsync`，重新读取并应用外观、缩放、下载线程、默认内存、参数。

## 实现

- `NLMCL.Abstractions/SettingsTransfer.cs`
  - `ISettingsTransferService` / `SettingsImportResult` / `IFileSavePicker`
- `NLMCL.Core/Settings/SettingsTransferService.cs`
  - 导出、导入、校验、夹取、警告
- `NLMCL.App.ViewModels/SettingsTransferViewModel.cs`
  - 独立的文件对话框/命令/状态（不继续塞进 MainViewModel）
- `NLMCL.App/Services/WinFormsSaveFilePicker.cs`
  - WPF 侧的保存对话框适配
- `MainViewModel`
  - 暴露 `Transfer`；导入后 `ApplySettingsToUi` 统一应用
- `App.xaml.cs`
  - 注册 `ISettingsTransferService`、`IFileSavePicker`

## 回归测试

新增 `SettingsTransferServiceTests`：

1. `Export_excludes_machine_specific_fields_and_import_preserves_them`
   - 导出 JSON 不含 gameDirectory / clientId / defaultJavaPath / wizardCompleted
   - 导入后本机路径、clientId、Java 路径、引导标记保留
   - 主题/缩放/线程/内存/镜像/参数正确覆盖
2. `Import_clamps_invalid_ranges_and_reports_warnings`
   - uiScale 99 → 1.5；最大化 0.1 → 1.0；线程 0 → 1；内存 1 → 512
3. `Import_rejects_non_nlmcl_json`
   - 缺 schema 抛 `InvalidDataException`

全量：`Total: 472, Errors: 0, Failed: 0, Skipped: 9`。

## 手工验证（2026-11-06）

1. 启动 18:52:55 的 Release exe，设置页点「导出设置…」，保存到 `%TEMP%\nlmcl-settings-test.json`。
2. 检查导出 JSON：只有 `schema/version/exportedAt/settings`，`settings` 里没有 `gameDirectory`、`microsoftClientId`、`defaultJavaPath`、`wizardCompleted`。
3. 在界面把 JVM 参数改成 `-Dnlmcl.test=1`，确认 `settings.json` 已落盘。
4. 点「导入设置…」选中刚才的 JSON，确认覆盖；状态显示「已导入 8 项设置」。
5. 再查 `settings.json`：
   - `defaultJvmArgs` 变回 `null`（导出的值）；
   - `gameDirectory` 仍是 `E:\NLMCL-game\.minecraft`；
   - `microsoftClientId` 仍是本机值；
   - `defaultJavaPath` 仍为 `null`（本机原值）。
6. 导入后界面重新应用，未出现崩溃或重复保存。

## 边界

- 不导入游戏目录：跨机器路径不可靠
- 不导入默认 Java 路径：目标机路径可能不存在
- 不导入账号/令牌：账号仍由 `IAccountStore` + DPAPI 管理
- 导入只覆盖设置页里的可移植项，不动实例设置与服务器档案
