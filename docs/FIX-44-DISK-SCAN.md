# 全盘 .minecraft 扫描 + 文件夹选择器

> 日期：2026-11-06
> 结论：本地版本页支持扫描整台电脑的 `.minecraft` 并自动加入目录选择；「添加文件夹」改为打开系统文件夹选择器。全量测试 494 个，0 失败，9 跳过。

## 1. 全盘扫描

新增 `IGameDirectoryScanner` / `GameDirectoryScanner`：

- 遍历所有已就绪的固定盘、可移动盘
- 额外加入用户目录与 `%APPDATA%`
- 最大深度 6，最多访问 40000 个目录
- 跳过系统目录和无关目录：
  - `Windows`
  - `Program Files` / `Program Files (x86)`
  - `ProgramData`
  - `$Recycle.Bin`
  - `System Volume Information`
  - `Temp`
  - `node_modules`
  - `.git` / `node_modules` / `obj` / `bin` 等
- 遇到 `.minecraft` 就加入结果，不再深入它的子目录
- 跳过符号链接/重解析点
- 每一项访问都捕获权限/IO 异常，不会因为某个目录没权限中断全盘扫描

本地版本页新增「扫描全盘」按钮：

- 扫描期间按钮禁用，状态栏显示“正在扫描…”
- 扫描结束后：
  - 所有找到的 `.minecraft` 自动加入目录下拉框
  - 自动保存到 `settings.json`
  - 自动刷新版本列表
  - 状态栏显示发现/新增数量

## 2. 添加文件夹改为选择器

「添加当前」改为「添加文件夹…」：

- 点击后打开系统文件夹选择器
- 选择 `.minecraft` 或它的父目录
  - 如果选中的是父目录且子目录有 `.minecraft`，自动落到子目录
  - 如果选中的目录本身已经有 `versions`，直接使用它
- 加入目录列表，并设为当前活动目录
- 不再把输入框里的当前路径直接塞进列表

## 3. UI

本地版本页目录卡：

```text
[ 路径输入 ] [📁] [⟳ 扫描版本]

[ 已添加目录 ▼ ] [添加文件夹…] [扫描全盘] [移除]
```

## 4. 测试

新增：

- `GameDirectoryScannerTests.Finds_nested_minecraft_directories_and_skips_temp`
  - 找到嵌套 `.minecraft`
  - 不把 `Temp\.minecraft` 收入
- `MultiDirectoryTests.Add_folder_button_uses_folder_picker`
  - 文件夹选择器返回的目录被加入列表并设为当前

全量：

```text
NLMCL.Tests  Total: 494, Errors: 0, Failed: 0, Skipped: 9
```

## 5. 边界

- 全盘扫描是显式按钮操作，不在启动时自动跑，避免每次启动都扫盘
- 深度/目录数有上限，极深的自定义路径可能扫不到，可用「添加文件夹…」手动加入
- 跳过的系统目录不扫
- 扫描只找目录名为 `.minecraft` 的文件夹
- 未提交、未推送
