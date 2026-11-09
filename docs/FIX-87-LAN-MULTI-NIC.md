# 局域网扫描：多网卡监听与诊断

> 日期：2026-11-07
> 结论：扫描器不再只赌一个默认网卡，改为枚举所有活动 IPv4 网卡逐个加入组播；无结果时显示监听详情。全量测试 541 个，0 失败，9 跳过。

## 原因

原实现：

```text
一个 UdpClient
JoinMulticastGroup(224.0.2.60)
不指定网卡
```

问题：

- Windows 只选一个默认接口，Radmin / 以太网 / WLAN 多网卡时可能选错
- 绑定 4445 失败或加入组播失败时静默返回空
- 界面只显示“没有发现房间”，无法判断是网卡问题、端口问题还是校园网隔离

实测本机：

```text
Radmin VPN 26.183.83.149 metric 1
以太网 2   10.21.38.122  metric 35
```

Radmin 优先级更高，默认接口很容易落到 Radmin，而 Minecraft 广播可能走以太网。

## 修复

### 多网卡

`LanScanner` 现在：

1. 枚举所有 `OperationalStatus.Up` 的 IPv4 网卡
2. 排除回环
3. 对每个地址执行 `AddMembership`，加入 `224.0.2.60`
4. 打开 `MulticastLoopback`
5. 记录每块网卡的加入成功/失败

### 诊断

新增：

- `LanScanReport`
- `LanInterfaceStatus`
- `ILanScannerDiagnostics`

`LanScanViewModel` 显示：

```text
已监听：Radmin VPN 26.183.83.149
已监听：以太网 2 10.21.38.122
```

失败时：

```text
未监听：WLAN 169.254.x.x（错误信息）
```

### 无结果提示

```text
没有发现房间。请确认对方已开放局域网；
校园网可能隔离客户端，可尝试手机热点、虚拟局域网或手动地址。
```

## 实测

本机启动新版扫描：

```text
已监听：Radmin VPN 26.183.83.149
已监听：以太网 2 10.21.38.122
```

用本地 UDP 组播注入一条：

```text
[MOTD]LanDiagTest[/MOTD][AD]25565[/AD]
```

扫描结果出现：

```text
LanDiagTest
26.183.83.149:25565
```

说明多网卡监听链路已通。

## 边界

- 多网卡修复只解决“网卡选错/静默失败”。
- **不能绕过校园网客户端隔离**：同网段互相 ping/TCP 都不通时，LAN 扫描仍无结果。
- 校园网跨机请走中转 / 热点 / 虚拟局域网。
- 不要求用户安装 Radmin；有哪块可用网卡就监听哪块。

## 验证

```text
NLMCL.Tests  Total: 541, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-07 21:16:22
2,042,880 字节
```

## 边界

- 未提交、未推送。
