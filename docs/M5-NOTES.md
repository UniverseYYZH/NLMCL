# M5 账号：现状与下一步

## 已完成（离线账号）

| 能力 | 位置 |
|---|---|
| 账号模型（名字 / UUID / 类型 / 令牌） | `NLMCL.Abstractions/Accounts.cs` |
| 离线 UUID 推导（`md5("OfflinePlayer:" + 名字)` → UUID v3） | `NLMCL.Core/Accounts/AccountService.cs` |
| 持久化（`%APPDATA%\NLMCL\accounts.json`） | `JsonAccountStore` |
| 启动时携带身份 | `LaunchRequest.PlayerName/PlayerUuid/AccessToken` + `WithAccount()` |
| 界面 | 侧栏账号卡 → 弹层输入名字 → 登录 / 退出 |

**为什么用 md5 而不是自己编一个规则**：Minecraft 服务端对离线玩家就是用
`OfflinePlayer:<名字>` 的 md5 作为 UUID（版本 3）。沿用同一规则，离线账号在
第三方服务端、存档与地图数据里才能被正确识别。

## 未完成（微软正版登录）

需要 OAuth 2.0 设备码流程：

1. `POST https://login.microsoftonline.com/consumers/oauth2/v2.0/devicecode`（拿 user_code）
2. 用户在弹出的浏览器页里输入 code 并登录
3. 轮询 `POST .../token` 拿 access_token
4. `POST https://user.auth.xboxlive.com/user/authenticate` → XBL token
5. `POST https://xsts.auth.xboxlive.com/xsts/authorize` → XSTS token
6. `GET https://api.minecraftservices.com/minecraft/profile` → 真正的 UUID 与名字

### 阻塞点：现在的传输契约只能发 GET

`IDownloadService` 只有 `DownloadFileAsync` 与 `GetStringAsync`，**没有 POST**。
OAuth 的每一步都是带 JSON body 的 POST。

解法（建议）：给 `IDownloadService` 加一个
`Task<string> PostJsonAsync(string url, string jsonBody, CancellationToken ct)`，
在 VB 适配层用 PCL 的 `ModNet` 实现。**不能自己在 C# 里另写一套 HTTP**（§2.1）。

### 另外三件事

- **令牌要加密存**：现在 `accounts.json` 是明文。上正版前至少用 DPAPI（`ProtectedData`）加密 accessToken / refreshToken。
- **令牌会过期**：需要 refresh_token 刷新逻辑与"刷新失败→回到未登录"的降级。
- **可选注入**：PCL 的皮肤系统读的是 `McLoginLoader.Output`，接线时需把账号同步过去。

## 测试

7 条：UUID 规则（确定性 / v3 位 / 名字差异 / 空名拒绝）、JSON 往返、坏文件行为、
登录→持久化→启动参数携带身份→退出 的完整链路。

---

## 微软登录：已实现（后端）

### 传输契约扩展

`IDownloadService` 原来只有 GET，OAuth 每步都是 POST。新增三个成员（VB 侧用 PCL 的
`NetRequestByClient` 实现，**没有另写 HTTP**）：

| 成员 | 用途 |
|---|---|
| `GetStringAsync(url, headers, ct)` | 带 `Authorization: Bearer` 的 GET（取 Minecraft 档案） |
| `PostJsonAsync(url, body, headers, ct)` | XBL / XSTS / login_with_xbox |
| `PostFormAsync(url, fields, ct)` | OAuth 的 devicecode / token（`x-www-form-urlencoded`） |

### 流程

`MicrosoftAuthenticator` 走完整链路（与 PCL `ModLaunch.vb` L881+ 一致）：

`
POST devicecode          → user_code（给用户）
轮询 POST token           → authorization_pending / slow_down / 成功
POST user.auth.xboxlive   → XBL token + uhs
POST xsts.auth.xboxlive   → XSTS token
POST login_with_xbox      → Minecraft access_token
GET  /minecraft/profile   → 真实 UUID 与名字
`

### client_id 不内置

与 PCL 相同（他自己也是读 `PCL_MS_CLIENT_ID`）：**用户需要自己在 Azure 注册公共客户端应用**。
不内置的原因很实际——内置一个公共 client_id 等于让所有人共用同一个应用配额，
且微软随时可以封。

### 错误信息是翻译过的

XSTS 失败只给 `XErr=2148916233` 这种数字，用户完全看不懂。因此做了映射：

| XErr | 人话 |
|---|---|
| 2148916233 | 该账号还没有 Xbox 档案，请先去 xbox.com 创建 |
| 2148916235 | 账号所在地区不支持 Xbox Live |
| 2148916238 | 儿童账号，需要家长同意 |

### 仍未完成

1. **界面**：账号弹层里还只有离线登录，"微软登录"按钮与设备码展示没接
2. **令牌加密**：`accounts.json` 仍是明文
3. **令牌刷新**：refresh_token 未使用，过期后需要重新登录

---

## 微软登录：界面与安全（本轮补齐）

### 界面

账号弹层现在有三个按钮：**离线登录 / 微软登录 / 退出**。

点微软登录后：
1. 后台取设备码，弹层里显示大字号的 `ABCD-1234`
2. 自动打开 `microsoft.com/link`（打不开就给出手动地址，不阻断流程）
3. 轮询到账号后自动保存并切换

### 令牌加密（DPAPI）

`accounts.json` 里的 `accessToken` 现在写成 `dpapi:<base64>`，
用 `ProtectedData.Protect(..., CurrentUser)` 加密。

三条设计决定：

| 决定 | 理由 |
|---|---|
| 加密失败返回 null 而不是抛异常 | 加密不可用不该让登录流程失败；但也**不退化成明文写入**（宁可这次不存令牌） |
| 解密失败当作未登录 | 换 Windows 用户 / 换机器后解密必然失败，此时应该回到未登录而不是崩 |
| 兼容老的明文文件 | 没有 `dpapi:` 前缀就按原样读——否则升级后所有人被动退出 |

### 为什么不是"随便存着反正私人使用"

正版 accessToken 等同于账号的临时密码。同机任何进程都能读 `%APPDATA%` 下的明文文件，
DPAPI 至少把它限定在**当前 Windows 用户**下可解。这是低成本、高收益的一步。

### 仍然缺

- **refresh_token 刷新**：令牌会过期（通常 24 小时），现在过期后需要重新点登录
- **Xbox 档案 / 地区限制的预检**：现在靠 XSTS 返回的 XErr 事后提示

---

## 令牌续期（M5-D）

### 实现

`Account` 增加 `RefreshToken` 与 `CanRefresh`；`IMicrosoftAuthenticator` 增加
`RefreshAsync(refreshToken, ct)`。**微软每次续期都会返回新的 refresh_token**，
因此必须整体替换账号，不能只更新 access_token（旧 refresh_token 可能已作废）。

### 触发时机：启动时静默续期

`MainViewModel.LoadAccountAsync` 读完账号后，若 `CanRefresh` 就续一次：

- 成功：替换内存与磁盘上的账号
- **失败：保留旧账号**，只在状态栏提示"可能需要重新登录"

失败不踢下线是刻意的：refresh 失败不代表 access_token 已失效（可能只是网络问题），
把人强制退出登录比留着旧令牌更糟。

### 存储

`accounts.json` 现在多一个 `refreshToken` 字段，同样走 DPAPI 加密。

---

## 崩溃判定（M4.6）

`CrashDetector` 只回答一个问题：**这次退出是正常关闭还是崩了**。
不做 PCL `ModCrash.vb` 那种堆栈与模组定位。

判定顺序（从确定到猜测）：

| 顺序 | 依据 | 结论 |
|---|---|---|
| 1 | 日志里有 `---- Minecraft Crash Report ----` | 崩溃（生成崩溃报告） |
| 2 | 致命异常特征（UnsupportedClassVersion / OutOfMemory / "A fatal error has been detected" / "Exception in thread main" / "Could not find or load main class"） | 崩溃 + 对应建议 |
| 3 | 退出码非 0 但没有明显日志 | 异常退出（多为被系统杀掉） |
| 4 | 退出码 0 且无特征 | 正常关闭 |

第 3 条是必要的：进程被 OOM killer 或用户强杀时**往往一行日志都没有**，
不能因为"日志干净"就当成正常退出。

控制台会把结论写成 `【崩溃】` 与 `【建议】` 两行插进日志区——
只更新状态栏容易被用户漏看。
