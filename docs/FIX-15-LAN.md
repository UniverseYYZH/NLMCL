# 修复记录 15：局域网扫描（M6-B2）

> 日期：2026-11-03
> 范围：监听 Minecraft 局域网广播 + Server List Ping + 房间列表。
> 结论：测试 290 → 304，全绿。二维码已在后续 `FIX-86` 接入；多网卡监听在 `FIX-87` 修复。

## 发现机制

游戏里"对局域网开放"后，客户端每秒向 **`224.0.2.60:4445`** 发 UDP 广播：

```
[MOTD]房名[/MOTD][AD]25565[/AD]
```

启动器加入该组播组收包，10 秒内按 `地址:端口` 去重。

坑：

- 端口 4445 可能被其它启动器（PCL 自己）占用 → `Bind` 失败时返回空列表，不抛异常给界面
- 有些网络（校园网、部分虚拟网卡）禁用组播 → `JoinMulticastGroup` 失败只记一次，继续听单播广播
- 跨网段/开了 AP 隔离的 Wi-Fi 收不到

## 状态查询（SLP）

对每个房间走现代协议（1.7+）：

```
握手 0x00: protocol=767, host, port(ushort), nextState=1
请求 0x00
响应: 长度前缀 + packetId + JSON
```

JSON 里取 `version.name`、`players.online/max`、`description`、`favicon`。
`description` 可能是字符串、`{text}` 或 `{text, extra:[...]}`，统一扁平化成一行文本。

查询失败**不丢房间**：保留条目并标「未响应状态查询」（房间可能已关，或版本太老）。

## 界面

侧栏「工作区」→ 局域网扫描：

- 「开始扫描」：10 秒监听（按钮在扫描中禁用，另有「停止」）
- 列表：房名、`在线/上限 · 版本 · 延迟`、`地址:端口`、每人一个「复制地址」
- 复制后可直接粘到「联机房间 → 直连」里进入

## 二维码

二维码已在 `FIX-86` 接入（QRCoder）。房间行有「二维码」按钮，弹层显示地址二维码。
当前没有引入依赖的计划，先留待办；复制地址已能覆盖主要使用场景。

## 已知限制

- 协议号固定 767（1.21）：老服务端一般也接受，个别严格实现的会拒
- 只发现"对局域网开放"的房间，不扫描公网服务器
- 不做后台常驻扫描（每次手动点）

## 回归测试

- `LanScanTests.Parses_lan_broadcast`（正常/中文/缺端口/越界/空）
- `LanScanTests.Flattens_description_forms`
- `LanScanTests.VarInt_round_trips`（0 / 127 / 128 / 25565 / 2097151）
- `LanScanTests.Pings_a_local_server`（真起一个 TcpListener 回环，验证握手 + 状态解析）
- `LanScanTests.ViewModel_lists_rooms_and_copies_address`
