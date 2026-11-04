# 服务器档案（P0 第一步：进大厅）

> 日期：2026-11-04
> 结论：测试 366 → 370，全绿。

## 背景

宝可梦服的路由（团队说明）：

```
玩家 → Velocity 代理（mc2:46718 / mc4:18491，两条入口分流）
        ├─ 验证服：检查客户端是否带 AutoModpack / 版本是否匹配
        │     └─ 通过 → 大厅 → 用菜单（DeluxeMenus connect）传到宝可梦子服
        └─ 不通过（纯净客户端）→ 直接进大厅，不会被踢
```

由此得出两个决定：

1. **大厅不需要 mod** —— 先给玩家一条 30 秒能进的路径
2. **必须支持多地址挑优** —— 服主用两个域名分流，启动器选能连、人少的那个

## 本次实现

| 组件 | 内容 |
|---|---|
| `ServerProfile` | id / 名称 / MC 版本 / 加载器 / AutoModpack 版本 / 模式（vanilla·modded）/ 多个地址 / 备注 |
| `ServerProfileStore` | 存 `%APPDATA%\NLMCL\server-profiles.json`；首次写入内置「方块宁理 · 宝可梦服」（1.21.1 + fabric + AutoModpack 4.0.6，地址 mc2/mc4） |
| `ServerProfilePicker` | 对每个地址先 SRV 解析再 SLP 探测，按「在线人数升序 → 延迟升序」挑一个；全挂时返回第一个并带错误 |
| 联机页 | 新增「服务器档案」卡片：名称 / 地址 / 备注 + 「进大厅」按钮 |
| `JoinProfileLobbyCommand` | 挑入口 → 状态栏显示人数 → 用当前选中实例启动并直连 |

## 为什么「进大厅」用当前选中实例

大厅不校验 mod，只要版本在代理支持范围内（1.7.2–1.21.11）就能进。
所以用玩家已经选中的实例最省事，不需要先下载 1.21 + Fabric。

## 已知限制

- 「进模组服」已在 `FIX-29` 实现（自动装 1.21.1 + Fabric + AutoModpack 4.0.6）
- 档案只能在文件里编辑，尚无 UI 编辑器
- 进大厅后要玩宝可梦内容，需要游戏内用菜单传送（DeluxeMenus），启动器只做提示

## 回归测试（4 个）

- `Builtin_profile_seeds_and_persists`
- `Save_and_load_round_trip`
- `Picker_prefers_fewer_players`
- `Picker_falls_back_to_first_when_all_offline`