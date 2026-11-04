# 多账号切换

> 日期：2026-11-04
> 范围：本地保存多个账号 + 一键切换 / 移除。
> 结论：测试 348 → 353，全绿。

## 为什么必要

之前 `accounts.json` 只存**一个**账号：想换号就得重新登录一次（离线号要重新输名字、
外置号要重新走一遍服务器认证）。多账号是启动器的基本能力。

## 存储格式

新格式（`%APPDATA%\NLMCL\accounts.json`）：

```json
{
  "current": "<uuid>",
  "accounts": [
    { "name": "...", "uuid": "...", "type": "Offline|External|Microsoft",
      "accessToken": "dpapi:...", "refreshToken": "dpapi:...", "authServer": "..." }
  ]
}
```

- **兼容老格式**：顶层直接是 `name/uuid/type` 的旧文件照常读入；下次保存自动写成新格式
- 令牌仍用 **DPAPI（当前用户）** 加密；换用户/换机后解不开的账号会被跳过（不当作已登录）
- 写入用「临时文件 + 覆盖」，避免半截 JSON

## 界面

侧栏账号卡 → 弹层顶部新增「已保存账号」列表：

```
Steve           离线    [切换] [×]
Alex            外置    [切换] [×]
```

- 点「切换」：不重新登录，直接把该账号设为当前（侧栏、头像、启动身份一起变）
- 点「×」：确认后移除本地登录信息（**不动账号本身**）；删的是当前账号会自动切到剩下的第一个
- 当前账号永远排在第一位

## 实现

| 位置 | 变化 |
|---|---|
| `IAccountStore` | 新增 `LoadAllAsync` / `SwitchAsync` / `RemoveAsync`（`LoadAsync` 语义不变：当前账号） |
| `JsonAccountStore` | 单账号 → 列表 + `current`，自动迁移；损坏文件按"未登录"处理而不是抛异常 |
| `MainViewModel` | `SavedAccounts` 集合；登录后/初始化后刷新；`SwitchAccountCommand` / `RemoveAccountCommand` |
| `MainWindow` | 账号弹层顶部的账号列表 |

## 已知限制

- 令牌过期仍需重新登录（切换不会刷新令牌）
- 没有「重命名账号」概念（账号名由服务端决定）
- 微软/外置账号的令牌各自独立，切换不会连带刷新

## 回归测试

- `MultiAccountTests.Legacy_single_account_is_readable`（老文件兼容）
- `Saving_second_account_keeps_both_and_switches_current`
- `Switching_account_changes_current_without_relogin`
- `Removing_current_account_falls_back_to_remaining`
- `External_account_without_token_is_dropped`
