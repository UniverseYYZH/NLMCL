# Release / Medium 运行手册

> 适用：NLMCL C#/WPF，net48。
> 目的：解决“构建产物是 Low 完整性，启动器写不了游戏目录，Forge / 安全模式 / 整合包导入报 AccessDenied”的环境问题。
> 这不是代码签名或发布流程文档；它只保证**验收用运行副本**处于可写游戏目录的 Medium 完整性。

---

## 1. 先看结论

- `bin\Release\net48`、`bin\Debug\net48` 里的 exe **可能是 Low 完整性**，取决于它由哪个进程创建/复制。
- **`Copy-Item` 会保留源文件的 Low 标签**；用字节复制到新的 Medium 目录才会得到 Medium 文件。
- 本仓库根目录本身可能是 Low（例如由自动化沙箱创建），此时 `artifacts\medium-run` 也会继承 Low，字节复制仍然不够。
- `scripts\build-medium.ps1` 已处理这两种情况：
  1. 父目录是 Medium：直接逐字节复制到 `artifacts\medium-run`；
  2. 父目录是 Low：在 `%TEMP%` 建 Medium 暂存目录，并在 `artifacts\medium-run` 建**目录联接（junction）**指向它。
- 运行验收时统一用：

```powershell
artifacts\medium-run\NLMCL.exe
```

不要直接双击 `src\NLMCL.App\bin\...\NLMCL.exe` 做 Forge/安全模式/整合包验收。

---

## 2. 一条命令构建验收副本

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-medium.ps1 `
  -GameDirectory "E:\NLMCL-game\.minecraft"
```

脚本会：

1. `dotnet build NLMCL.sln -c Release`；
2. 把 `src\NLMCL.App\bin\Release\net48` 逐字节复制到 `artifacts\medium-run`（排除 `NLMCL-data`、`*.log`、`startup.log`）；
3. 检查 `NLMCL.exe` 的完整性；
4. 对游戏目录做一次写探针；
5. 启动一次 smoke，等待窗口标题出现后关闭。

预期输出：

```text
Process integrity : Medium
File integrity    : Medium  (...\artifacts\medium-run\NLMCL.exe)
Write probe       : OK  (E:\NLMCL-game\.minecraft)
Smoke OK          : pid ..., title 'NLMCL — 构建 ...'
Medium run folder ready.
```

### 2.1 仓库在 Low 环境时

如果看到：

```text
Parent is Low; staging at C:\Users\...\AppData\Local\Temp\NLMCL-medium-run-... and linking artifacts\medium-run.
```

这是预期行为，不是失败。`artifacts\medium-run` 此时是 junction：

```powershell
Get-Item artifacts\medium-run | Format-List LinkType,Target
# LinkType : Junction
# Target   : C:\Users\...\Temp\NLMCL-medium-run-...
```

文件实际在 `%TEMP%`，通过 `artifacts\medium-run` 访问；`NLMCL.exe` 仍是 Medium。不要用会递归进 junction 的复制/清理工具处理这个目录；重跑脚本会自动移除旧 junction。

### 2.2 为什么 `icacls` 有时不显示 Mandatory Label

Windows 对**默认 Medium** 文件通常不打印 `Mandatory Label` 行；只有显式 Low/High 才打印。因此：

- 有 `Mandatory Label\Low Mandatory Level` → Low；
- 没有该行 → 默认 Medium；
- 有 `Mandatory Label\High...` → High。

`scripts\verify-runtime.ps1` 按这个规则解析。不要因为“没看到 Medium 字样”就判定失败。

---

## 3. 完整测试

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
```

该脚本强制使用 xunit 控制台 runner（VSTest 适配器在 net48 下会失败），Win10/11 自带 Windows PowerShell 5.1 可直接运行。通过标准是 `Total: 780, Failed: 0, Skipped: 9`。

## 4. 单独检查完整性 / 写权限

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\verify-runtime.ps1 `
  -FilePath artifacts\medium-run\NLMCL.exe `
  -GameDirectory "E:\NLMCL-game\.minecraft" `
  -RequireMedium
```

输出：

```text
Process integrity : Medium
File integrity    : Medium  (...)
Write probe       : OK  (...)
```

退出码：

| 退出码 | 含义 |
|---|---|
| 0 | 所有请求的检查通过 |
| 1 | 进程或文件不是 Medium |
| 2 | 游戏目录写入探针失败 |
| 3 | 路径不存在/参数错误 |

想允许 Low 只做诊断（不用于验收）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\verify-runtime.ps1 `
  -FilePath src\NLMCL.App\bin\Release\net48\NLMCL.exe `
  -AllowNonMedium
```

---

## 5. Low / Medium 到底影响什么

| 操作 | Low 运行副本 | Medium 运行副本 |
|---|---|---|
| 启动原版/Fabric（只读游戏目录） | 通常可行 | 可行 |
| Forge 首次启动写 `config/fml.toml` | **AccessDenied，exit 1** | 可行 |
| 安全模式把 `.jar` 改成 `.jar.disabled` | **AccessDenied** | 可行 |
| 整合包导入/更新写 `versions`、`libraries` | **AccessDenied / 路径不存在** | 可行 |
| 应用自己的 `%APPDATA%\NLMCL` 数据 | 取决于进程令牌；可能失败 | 可行 |

**不要用“改产品代码绕过 Low”解决验收问题。** Low 是运行环境属性；产品只负责在不可写时给出警告（`EnvironmentWarning`）。

---

## 6. 常见失败

### 6.1 `icacls ... /setintegritylevel Medium` 报 Access denied

Medium 进程没有 `SeRelabelPrivilege`，不能把已有 Low 文件“抬”成 Medium。正确做法是**重新创建**文件：

- 新建 Medium 目录；
- 用 `[IO.File]::ReadAllBytes/WriteAllBytes` 写新文件；
- 或使用脚本的 `%TEMP%` + junction 回退。

不要在这个错误上反复重试或申请管理员权限。

### 6.2 `Copy-Item` 后仍然是 Low

`Copy-Item` 保留安全描述符/标签。改用脚本，或手动逐字节复制到 Medium 父目录。

### 6.3 smoke 失败：`NLMCL is already running`

先关闭已运行的 NLMCL。单实例互斥会让第二个进程直接退出，smoke 看不到窗口。

### 6.4 写探针成功，但 Forge 仍失败

写探针只验证当前进程对目录的写权限；Forge 还可能被以下问题阻塞：

- 游戏目录选错（多目录 settings 未切换）；
- 实例目录/游戏目录隔离规则；
- 安全软件拦截 `javaw`；
- 低磁盘空间。

先看 `NLMCL-data\logs\last-launch.txt`，再看日志页。

### 6.5 `artifacts\medium-run` 是 junction，打包工具报错

验收脚本只要求本机路径可用。若要做对外发布包，用 `scripts\publish.ps1` 生成单文件 exe，不要把 junction 目录打进 zip。

---

## 7. S1 验收清单

- [x] `scripts\build-medium.ps1` 成功构建 Release。
- [x] 生成 `artifacts\medium-run`（Low 仓库下为 Medium junction）。
- [x] `NLMCL.exe` 报告 Medium。
- [x] `E:\NLMCL-game\.minecraft` 写探针通过。
- [x] smoke 窗口标题可读。
- [x] full tests 780 / 0 failed / 9 skipped。
- [x] Release 0 errors。
- [ ] 真实 Forge / 安全模式 / 整合包导入 —— 由 S2 验收，本手册不代替。

实测记录（2026-11-14）：

```text
Build: Release, 0 errors
Process integrity: Medium
File integrity: Medium
Write probe: OK (E:\NLMCL-game\.minecraft)
Smoke: NLMCL — 构建 2026-11-14 12:40:26
```
