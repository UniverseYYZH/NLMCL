# SRV 记录解析（服务器真实端口）

> 日期：2026-11-04
> 结论：测试 356 → 361，全绿。

## 问题

`mc2.nxist.top` 和 `mc4.nxist.top` **不在 25565 上**：

| 域名 | SRV 指向 | 说明 |
|---|---|---|
| `mc2.nxist.top` | `mc2.nxist.top:46718` | 主用 |
| `mc4.nxist.top` | `mc4.nxist.top:18491` | 备用（同一台服务器） |
| `mua.nxist.top` | 无 SRV | 高校联盟账号认证用，不是游戏服 |

之前探测三个域名 25565 全部失败，据此误判为"服务器关了"——实际是**没查 SRV**。

Minecraft 客户端自己会查 `_minecraft._tcp.<域名>`，所以游戏内填域名能连；但我们的
「诊断 / 端口探测 / 状态显示」是裸 TCP，必须自己解析。

## 实现

`src/NLMCL.Core/Servers/SrvResolver.cs`（`IServerAddressResolver`）：

- 自己构造 DNS 查询报文（QTYPE=SRV=33），UDP 发给系统 DNS，2 秒超时
- 解析应答：跳过问题段、遍历 ANSWER、按优先级升序 + 权重降序排序
- 支持**名字压缩指针**（0xC0 开头），带 128 层防环
- 结果缓存 5 分钟（同一服务器的诊断不重复查）
- **任何失败都回落到"原样返回"**，DNS 挂了也不影响连接
- IP 字面量直接返回，不查
- **用户显式写了端口就不覆盖**（尊重手填）

`.NET Framework` 没有托管 SRV API，所以自己拼报文；不用 `DnsQuery_W` P/Invoke
是因为要手工解 `DNS_RECORD` 链表，比一次 UDP 往返更容易出错。

## 接线

| 位置 | 变化 |
|---|---|
| `IServerAddressResolver`（Abstractions） | 新增端口 + `ServerEndpoint`（Host/Port/FromSrv） |
| `MainViewModel.DiagnoseAsync` | 先解析 SRV，诊断报告多一行「SRV 记录：host:port」，并用解析后的端点做探测 |
| `App.xaml.cs` | 注册 `SrvResolver` 为单例 |

## 回归测试（5 个）

- `Query_encodes_name_and_type_srv`：报文头 / QTYPE=33 / 包尾结构
- `Parses_srv_answer_with_pointer_name`：解析压缩指针名字 + 端口
- `Sorts_by_priority_then_weight`：排序规则
- `Explicit_port_is_respected_without_dns`：手填端口不被覆盖
- `Ip_literal_is_returned_as_is`：IP 不查 SRV

## 已知限制

- 只用系统第一个 IPv4 DNS；多 DNS 的环境不轮询
- 不支持 DoH / DNSSEC 校验
- 只解析 SRV，不解析 A/AAAA（主机名解析仍交给系统）

## 补丁（同日 17:42）：只填域名不该报错

第一次交付后实测发现：在「② 我加入」里只填 `mc2.nxist.top`（不带端口）会被
`LanAddress.TryParse` 拒绝——「联机地址缺少端口，格式应为 host:port」。

这条规则原本是为局域网房间设的（端口随机，必须让用户填），但对**域名服务器**是错的：
域名不写端口就是 25565，真实端口由 SRV 给出。

修正后的判定：

| 输入 | 行为 |
|---|---|
| `10.21.38.133`（纯 IP，无端口） | 报错「缺少端口」——局域网房间必须写端口 |
| `mc2.nxist.top`（域名，无端口） | 接受，端口 = 25565，随后由 SRV 解析成 46718 |
| `host:1234` | 原样使用，**不查 SRV**（手填优先） |

新增测试：`LanAddressTests.Domain_without_port_means_default_25565`（2 组用例）。