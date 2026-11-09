# 下载限速

> 日期：2026-11-07
> 结论：设置页新增下载限速；按 PCL 的 ToolDownloadSpeed 实际编码映射，默认「不限速」写入 42。全量测试 514 个，0 失败，9 跳过。

## PCL 编码核对

`ModNet.vb` 的实际映射：

```text
0–14   → (Setting + 1) * 0.1 MB/s
15–31  → (Setting - 11) * 0.5 MB/s
32–41  → (Setting - 21) * 1 MB/s
42+    → 不限速
```

因此：

| NLMCL 档位 | PCL 编码 | 实际 |
|---|---:|---|
| 不限速 | 42 | 无上限 |
| 1 MB/s | 9 | 1.0 MB/s |
| 2 MB/s | 15 | 2.0 MB/s |
| 5 MB/s | 21 | 5.0 MB/s |
| 10 MB/s | 31 | 10.0 MB/s |

注意：PCL 的 `0` 不是不限速，而是约 0.1 MB/s。NLMCL 不再把 0 直接写进 ToolDownloadSpeed。

## 实现

### 数据

`AppSettings` 新增：

```csharp
public int DownloadSpeedLimitMb { get; set; }
```

- `0` 表示不限速
- schemaVersion 提升到 3
- `settings.json` 读写 `downloadSpeedLimitMb`

### 映射

新增 `DownloadSpeedLimits`：

- `ToPclSetting(int megabytesPerSecond)`
- `ToMegabytesPerSecond(int pclSetting)`

集中处理编码，ViewModels 和 VB 适配器都不各写一套。

### 应用

- `IDownloadTuning` 新增 `ApplySpeedLimit(int megabytesPerSecond)`
- `PclDownloadTuning`：
  - 写入 `ToolDownloadSpeed`
  - 调用 `ModNet.UpdateNetTaskSpeedLimitHigh` 清缓存
- 启动和设置导入时重新应用
- 修改下拉后立即应用并保存

### UI

设置页 → 下载与网络：

```text
下载线程 [6 ▾]
下载限速 [不限速 ▾]
```

选项：

- 不限速
- 1 MB/s
- 2 MB/s
- 5 MB/s
- 10 MB/s

说明：

```text
限速只影响启动器下载；游戏内 AutoModpack 不受影响。修改后立即生效。
```

## 自测

实际启动后：

```text
pcl_settings.json → "ToolDownloadSpeed": 42
设置页摘要 → 镜像（BMCLAPI） · 6 线程 · 不限速
```

测试：

```text
NLMCL.Tests  Total: 514, Errors: 0, Failed: 0, Skipped: 9
```

新增：

- `DownloadSpeedLimitTests`：5 档正向映射 + 反向映射
- `AppSettingsTests`：`downloadSpeedLimitMb` round-trip

## 边界

- 本轮只做限速；下载重试仍沿用现有下载栈，不新增假开关。
- 限速不影响游戏内 AutoModpack。
- 默认「不限速」会写 42，不会误用 PCL 的 0.1 MB/s 档。
- 未提交、未推送。
