# 便携模式

> 日期：2026-11-07
> 结论：exe 同目录放 `portable.flag` 后，NLMCL 使用 exe\data 作为应用数据目录，不读取也不写入 `%APPDATA%\NLMCL`。全量测试 533 个，0 失败，9 跳过。

## 使用方式

在 `NLMCL.exe` 同目录放一个空文件：

```text
portable.flag
```

启动后：

```text
应用数据：exe\data
默认游戏目录：exe\.minecraft
```

没有该文件时行为完全不变：

```text
应用数据：%APPDATA%\NLMCL
默认游戏目录：%APPDATA%\.minecraft
```

## 实现

### AppPaths

`IAppPaths` 新增：

```csharp
bool IsPortable { get; }
```

`AppPaths` 新增：

```csharp
public const string PortableFlagName = "portable.flag";
public static bool HasPortableFlag(string directory);
public AppPaths(string root, bool portable);
```

路径规则：

| 模式 | DataRoot | 默认 .minecraft |
|---|---|---|
| 普通 | `%APPDATA%\NLMCL` | `%APPDATA%\.minecraft` |
| 便携 | `exe\data` | `exe\.minecraft` |

### 启动

便携模式跳过：

```text
LegacyDataMigration
```

不会从 `%APPDATA%\NLCL` 或 `%APPDATA%\NLMCL` 自动搬运数据。

### 设置页

便携模式时「当前生效」标题旁显示：

```text
便携模式
```

## 修复的 Bug

### 现象

首次实现后，便携模式把数据放到了：

```text
C:\Users\zyh\AppData\Roaming\data
```

### 原因

默认构造仍把 RoamingRoot 设为 `%APPDATA%`，只是 `DataRoot` 变成了 `RoamingRoot\data`。

### 修复

```csharp
DefaultRoot()
{
    return DefaultPortable()
        ? AppContext.BaseDirectory
        : Environment.GetFolderPath(ApplicationData);
}
```

便携模式的 RoamingRoot 现在是 **exe 目录**。

测试后已删除错误产生的 `%APPDATA%\data` 与便携测试目录。

## 验证

全量：

```text
NLMCL.Tests  Total: 533, Errors: 0, Failed: 0, Skipped: 9
```

便携实测：

```text
D:\NLMCL-portable-test\
  NLMCL.exe
  portable.flag
  data\
    instances\
    skins\
    snapshots\
    settings.json
```

- `%APPDATA%\data` 不再出现
- 启动异常：无

## 边界

- 不自动迁移已有配置。
- 不开 flag 时普通模式不变。
- 未提交、未推送。
