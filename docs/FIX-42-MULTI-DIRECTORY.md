# 本地版本扫描升级：多目录管理

> 日期：2026-11-06
> 结论：支持添加多个 `.minecraft` 目录，扫描全部目录，版本行显示来源；全量测试 491 个，0 失败，9 跳过。

## 目标

P1 第 2 项：本地版本扫描升级——完整 `.minecraft` 扫描、多文件夹添加、多目录管理、导入整合包。

导入整合包原本已有（`.mrpack`），本轮把它接到“当前活动目录”上；新增的是多目录扫描与切换。

## 数据

`AppSettings` 新增：

```csharp
public List<string> GameDirectories { get; set; }
```

- `GameDirectory` 仍是当前活动目录
- `GameDirectories` 是用户添加的目录列表
- `JsonAppSettingsStore` 读写 `gameDirectories`
- 旧版只有 `gameDirectory` 时，启动后自动把它补进列表

## 扫描

`MainViewModel.RefreshAsync`：

1. 确保当前目录在列表里
2. 遍历 `GameDirectories`
3. 每个目录调用 `IVersionCatalog.GetInstalledAsync`
4. 合并版本；`VersionItem` 新增：
   - `GameDirectory`：来源目录
   - `DirectoryLabel`：来源路径
   - `ShowDirectory`：多目录时显示来源行
5. 下载页的已安装标记取所有目录的并集
6. 扫描完保存目录列表

单个目录失败不会中断其它目录；状态栏会显示失败目录。

## 切换目录

- 本地版本页目录卡新增：
  - 已添加目录下拉框
  - 「添加当前」
  - 「移除」
- 选择版本时如果它来自另一个目录：
  - 自动切换 `CurrentGameDirectory`
  - 启动、实例设置、Mod、快照、资源导入都跟随该目录
- 下载、Java、整合包导入等操作仍作用于当前活动目录

## UI

本地版本页：

- 上方路径输入 + 选择文件夹 + 扫描
- 下方目录下拉 + 添加当前 / 移除
- 多目录时版本行额外显示来源路径；单目录不显示，避免干扰

## 测试

新增 `MultiDirectoryTests`：

- 配置两个目录
- 自定义 catalog 每个目录返回一个版本
- 扫描后列表包含两个来源
- 选中第二个目录的版本后 `CurrentGameDirectory` 跟随

全量：

```text
NLMCL.Tests  Total: 491, Errors: 0, Failed: 0, Skipped: 9
```

## 边界

- 多目录列表仍存 `settings.json`，属于本机设置；设置导入导出不会带走目录
- 目录列表至少保留一个
- 当前版本：不做“按目录分组折叠”，只用版本行来源路径区分
- 重复目录名/重复版本名会同时展示，来源路径不同
- 未提交、未推送
