# 常用服务器快捷入口

> 日期：2026-11-03
> 范围：联机房间页顶部的「常用服务器」卡片，一键启动并直连。
> 结论：测试 310 → 319，全绿。

## 功能

- 内置三条「方块宁理」线路：线路一 `mc2.nxist.top`、线路二 `mc4.nxist.top`、学生专线 `mua.nxist.top`
  （未写端口 → 默认 25565）
- 点一下：用**当前选中的本地实例**启动，并带 `--server/--port` 直连
- **不探测端口**：公网服务器常挡住探测（TCP 探测失败≠服务器不可用），交给游戏自己给出连接结果
- 列表持久化在 `%APPDATA%\NLMCL\servers.json`，首次启动自动写入内置预设；用户可直接编辑该文件增删

## 实现

| 组件 | 职责 |
|---|---|
| `ServerBookmark` | `host[:port]` 解析、默认端口、显示文本 |
| `IServerBookmarkStore` / `ServerBookmarkStore` | JSON 读写（临时文件 + 覆盖，避免半截文件） |
| `MainViewModel.Servers` | 启动时加载；`QuickJoinCommand` 填地址并调用既有启动链路 |
| `MultiplayerPage` | 「常用服务器」卡片 + WrapPanel 按钮 |

## 自定义服务器

卡片底部有「名称 + 地址 + 添加」一行：

- 地址支持 `host` 与 `host:port`（省略端口按 25565）
- 名称可留空，默认用地址
- 重复地址会被拒绝
- 每个条目右侧有 `×` 可移除
- 增删都会立即写回 `servers.json`

## 服务器版本

方块宁理支持 **1.7.10 ~ 1.21+**，用哪个版本由你选中的实例决定；版本不匹配时服务器会在登录阶段提示。

实测（2026-11-03 家宽）：

- `mua.nxist.top`（学生专线）→ 111.186.58.123，25565 可达
- `mc4.nxist.top` → 120.26.7.59，探测未通（可能限流，游戏内连接不受影响）
- `mc2.nxist.top` → 连接失败（同样建议游戏内直接试）

## 回归测试

- `Endpoint_fills_default_port`
- `Parses_host_and_port` / `Rejects_bad_addresses`
- `First_load_seeds_built_in_servers`
- `Saves_and_reloads_custom_servers`
