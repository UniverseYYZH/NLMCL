# 修复记录 3：环境与数据

> 日期：2026-10-30
> 范围：模块 3（PCL 设置的默认值、应用设置的原子写）。账号、联机仍属后续模块。
> 结论：编译 0 警告 0 错误；测试 167 → 168，全绿。

## 修了什么

### 1. 临时目录被解析成相对路径 `True\`

**现象**：exe 所在目录里出现 `True\Cache\Http\...`（真实存在过一个 279 KB 的 Mojang 缓存文件），
而不是 `%TEMP%\PCL\Cache\Http\`。

**根因**：PCL 的 `ModBase.PathTemp` 逻辑是

```vb
PathUtils.AddSlashSuffix(If(Settings.Get(Of String)("SystemSystemCache") = "",
                            Path.GetTempPath() & "PCL\",
                            Settings.Get(Of String)("SystemSystemCache")))
```

而我们的 shim 把 `SystemSystemCache` 的默认值写成了布尔 `True`；
`Get(Of String)` 会 `Convert.ChangeType(True, String)` → 字面量 `"True"`，于是 `PathTemp = "True\"`。

**影响**：缓存落在 exe 旁边（卸载不清理、多版本互相干扰）；启动器装在 `Program Files`
或从只读目录运行时，`Directory.CreateDirectory("True\Cache\Http")` 会抛 `UnauthorizedAccessException`，
下载/登录/版本列表全部失败；下载前的磁盘空间预检也会因为相对路径而失效。

**改法**：默认值改成字符串空串（与上游语义一致：空 = 用 `%TEMP%\PCL\`）。
回归测试 `PclTempPathTests.Temp_path_falls_back_to_user_temp_folder` 直接断言
`ModBase.PathTemp` 等于 `%TEMP%\PCL\`。

### 1b. 第一次点「刷新列表」报"在 UI 线程执行了网络请求"

**现象**：第一次点刷新失败，第二次就正常，且能看到 900 多个版本。

**根因**：PCL 的跨线程判定是

```vb
Private ReadOnly UiThreadId As Integer = Thread.CurrentThread.ManagedThreadId
Public Function RunInUi() As Boolean
    Return Thread.CurrentThread.ManagedThreadId = UiThreadId
End Function
```

`UiThreadId` 在 **ModBase 类型初始化那一刻**取当前线程 ID。我们的第一次网络请求走
`Task.Run`，于是 `ModBase` 首次被线程池线程触碰，`UiThreadId` 被记成那个线程池线程；
`SendRequest` 紧接着在同一线程上 `RunInUi()` → 相等 → 误判"在 UI 线程发请求"并抛错。
第二次点击换了另一个线程池线程，ID 不相等，于是成功。

**改法**：新增 `Shim/PclBootstrap.vb`，在 `App.OnStartup`（UI 线程、任何网络调用之前）
触碰一次 `PathTemp`，强制 `ModBase` 在 UI 线程完成静态初始化。


### 2. `settings.json` 非原子写 + 坏配置无声丢弃

**现象**：写到一半崩溃/断电，`settings.json` 变成半截 JSON；下次启动解析失败 → 静默回默认值
→ 再扫描一次就把默认游戏目录写回去，用户配置的目录永久丢失，界面上毫无提示。

**改法**：

- 保存改成「写 `settings.json.tmp` → `File.Replace`（没有旧文件时 `File.Move`）」，写盘要么完成、要么保持原样；
- 解析失败时把原文件另存为 `settings.json.broken`，保留排查/手工恢复的可能（仍然回默认值启动，不拦启动）。

## 怎么验证

自动化：

```powershell
& "$env:LOCALAPPDATA\dsh-dotnet\dotnet.exe" build NLMCL.sln -c Debug
& "$env:USERPROFILE\.nuget\packages\xunit.runner.console\2.9.2\tools\net472\xunit.console.exe" `
    tests\NLMCL.Tests\bin\Debug\net48\NLMCL.Tests.dll -parallel none
```
