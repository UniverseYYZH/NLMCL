# 最终回归验收（2026-11-08）

> 日期：2026-11-08
> 结论：版本安装完整通过，字节进度、镜像策略、CurseForge 更新与整合包目录均已完成回归。全量测试 549 个，0 失败，9 跳过。

## 基线

```text
测试：NLMCL.Tests Total 549 / Failed 0 / Skipped 9
构建：2026-11-08 03:01:21
文件：2,060,288 字节
schemaVersion：7
```

最新 exe：

```text
D:\Users\zyh\Desktop\NLMCL测试版\NLMCL.exe
D:\NLMCL-test\NLMCL.exe
```

## 完整版本安装

测试目录：

```text
D:\NLMCL-test-target7\.minecraft
```

安装 `1.0`：

```text
已安装 1.0
1.0.jar        2,362,837 字节
1.0.json       8,186 字节
1.0-natives
```

耗时 < 45 秒。

再次安装：

```text
立即显示已安装
已下载文件跳过
```

## 字节进度

安装中实际显示：

```text
1.6 MB / 3.9 MB
2.5 MB / 3.9 MB
3.7 MB / 3.9 MB
12.6 MB / 47.2 MB
19.6 MB / 47.2 MB
```

## 镜像策略

- 只镜像 metadata / libraries / fabric
- client.jar、assets 走官方 CDN
- 小文件 <1MB 走 `NetDownloadByClient`
- 大文件走 PCL `LoaderDownload` 取字节进度
- 30 秒无进度超时回退

原因：BMCLAPI 二进制链路实测 20–30 秒/文件，官方 CDN 毫秒到几秒。

## 其他回归

### CurseForge

- 搜索排序 `sortField=2`
- `.zip` 整合包导入
- classId 目录：mods / resourcepacks / shaderpacks / datapacks
- 更新检查：fingerprint + exactMatches + latestFilesIndexes

实测：

```text
Mods 页放入 JEI 1.21.1-fabric-19.64.0.455.jar
→ 检查更新
→ 发现 1 个模组有新版本
```

CF 整合包真实下载探针：

```text
project 990406 / file 6105679
→ 下载到 versions/<包名>/resourcepacks/
→ 文件大小 > 10KB
```

探针测试为临时网络测试，验证后已移除，避免 CI 依赖外网。

### UI

单次启动：

```text
title=NLMCL — 构建 2026-11-08 03:01:21
responding=True
设置页「外观与运行」可见
搜索设置输入框可见
```

### 残留

- 无 NLMCL 进程
- 测试目录已删除
- `%APPDATA%\NLMCL\settings.json.newer` 不存在

## 已知限制

- 校园网客户端隔离，局域网扫描/直连不可用；需中转/热点/VPN
- 整合包下载速度（用户暂缓）
- 代码签名未做
- 服务器中转 / P2P / 联机大厅未做
- 未提交、未推送
