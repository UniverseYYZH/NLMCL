# 修复记录 7：外置登录（MUA 联合认证 / authlib-injector）

> 日期：2026-11-02
> 范围：Yggdrasil 外置登录 + authlib-injector 下载与注入。
> 结论：编译 0 警告 0 错误；测试 189 → 198，全绿。

## 背景

MUA「联合认证」是一套建立在皮肤站（Blessing Skin）上的 Yggdrasil 生态：
玩家在 [skin.mualliance.ltd](https://skin.mualliance.ltd/)（或成员校皮肤站）注册，
启动器用「外部登录」登录，启动时由 **authlib-injector** 接管客户端认证与皮肤。

已实测可用的端点：

| 端点 | 用途 |
|---|---|
| `https://skin.mualliance.ltd/api/yggdrasil` | 服务器元数据（MUA 用户中心） |
| `POST {root}/authserver/authenticate` | 账号密码登录 |
| `POST {root}/authserver/refresh` | 令牌续期 |
| `https://authlib-injector.yushi.moe/artifact/latest.json` | injector 最新版 + sha256 |
| `https://skin.mualliance.ltd/api/union` | Union 成员站列表（本期未接入 UI） |

## 实现

### 1. 账号模型

- `AccountType.External`；`Account.AuthServer` 记录 API 根
- `accounts.json` 增加 `authServer` 字段（令牌仍走 DPAPI 加密）
- `Account.CanRefresh` 覆盖外置账号；启动时按类型分派续期
  （以前所有 `CanRefresh` 都走微软续期，外置账号会被送去错误的端点）

### 2. `YggdrasilAuthenticator`

- 登录：`{agent, username, password, requestUser:false}` → `accessToken` + `clientToken` + `selectedProfile`
- 错误用 4xx + `{"error": "...", "errorMessage": "..."}` 表达，依赖 `OAuthDownloadService`
  把正文放回来（否则只会看到异常字符串）
- 常见错误翻成中文：密码错误 / 没有角色
- `clientToken` 存在 `Account.RefreshToken`，续期响应不带 profile 时沿用旧名字与 UUID

### 3. `AuthlibInjectorProvider`

- 读 `latest.json` → 版本 + 下载地址 + sha256
- 落到 `%APPDATA%\NLMCL\authlib-injector\authlib-injector-<ver>.jar`
- 已存在且 sha256 一致就跳过；下载先写 `.part`，校验通过再改名

### 4. 启动注入

- `LaunchRequest.ExtraJvmArguments`
- VB 的 `PclLaunchCommandBuilder.BuildCommand` 新增 `ExtraJvmArgs`：
  临时写入 PCL 的 `VersionAdvanceJvm`（实例级），构建命令后 **立即还原**
- 两个启动入口（主界面 / 控制台页）共用 `ExternalLaunch.BuildJvmArgumentsAsync`，
  保证行为一致
- 参数形如 `-javaagent:"…\authlib-injector-1.2.8.jar"=https://skin.mualliance.ltd/api/yggdrasil`

### 5. 界面

登录弹层新增「外置登录（MUA 联合认证 / 皮肤站）」：
服务器地址（预填 MUA 用户中心，可改其它皮肤站）+ 账号 + 密码 + 外置登录按钮。
密码只在本次请求里使用，成功后立刻清空，不落盘。

## 回归测试（9 条）

- `YggdrasilAuthenticatorTests.Logs_in_and_maps_profile`
- `Wrong_password_gives_a_chinese_message`
- `Account_without_profile_is_reported_clearly`
- `Rejects_invalid_server_address`（3 组数据）
- `Refresh_reuses_profile_when_response_omits_it`
- `Java_agent_argument_quotes_paths_with_spaces`
- `Offline_accounts_never_get_an_agent_argument`

## 已知限制

- 联合站列表（`/api/union`）还没做成下拉，只能手改服务器地址
- injector 走 yushi.moe 直连，国内可能偏慢（未加镜像）
- 进入服务器后是否"正版验证通过"取决于服务器配置，启动器只保证注入与身份参数正确
