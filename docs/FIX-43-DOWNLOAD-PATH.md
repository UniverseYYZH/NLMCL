# 版本下载路径选择

> 日期：2026-11-06
> 结论：版本下载页新增独立保存目录选择；全量测试 492 个，0 失败，9 跳过。

## 目标

P1 第 3 项：下载版本时可自主选择保存目录，不再强制只能装到当前活动目录。

## 实现

### DownloadViewModel

- 新增可选依赖 `IFolderPicker`
- 新增 `PickTargetDirectoryCommand`
- 选择后：
  - 更新 `TargetDirectory`
  - 状态栏显示「版本将保存到 …」
  - 触发 `TargetDirectoryPicked` 事件

### MainViewModel

订阅 `Download.TargetDirectoryPicked`：

- 把选择的目录设为当前活动目录
- 自动加入 `GameDirectories` 多目录列表
- 保存到 `settings.json`

这样下载完成后：

- 版本会出现在本地版本页
- 启动、实例设置、Mod、快照都使用该目录
- 不需要用户再手动「添加当前目录」

### UI

下载页「安装到」卡片：

```text
[ E:\NLMCL-game\.minecraft ] [选择目录] [⟳ 刷新列表]
```

- 路径仍只读展示，避免手填错误
- 选择目录走系统的文件夹选择器

## 测试

新增 `DownloadViewModelTests.Pick_target_directory_updates_and_raises_event`：

- 选择 `D:\Games\minecraft`
- `TargetDirectory` 更新
- `TargetDirectoryPicked` 事件携带同一路径
- 状态栏提示更新

全量：

```text
NLMCL.Tests  Total: 492, Errors: 0, Failed: 0, Skipped: 9
```

## 边界

- 只支持选择已存在的文件夹（系统文件夹选择器）
- 选择后该目录会成为当前活动目录，并加入多目录列表
- 下载完成后仍由原有安装事件触发本地版本刷新
- 未提交、未推送
