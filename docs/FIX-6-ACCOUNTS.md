# 修复记录 6：账号（微软登录）

> 日期：2026-10-30
> 范围：微软 OAuth 流程的 4xx 处理、DPAPI 失效时的身份降级。
> 结论：编译 0 警告 0 错误；测试 180 → 184，全绿。
> 真机登录验证需要 Azure 应用的 client id（见文末）。
> **2026-11-05 更新：内置公共 client id 后已真机验证通过（设备码 → XBL → XSTS → Minecraft → 头像/名字均正确）。**

## 修了什么

### 1. 设备码轮询把 OAuth 的 400 当成了异常（微软登录必现失败）

**根因**：按 RFC 8628，用户还没在浏览器确认时，token 端点返回的是
**HTTP 400 + `{"error":"authorization_pending"}`**。而 PCL 的 ModNet 对任何非 2xx 都抛
`HttpRequestCodeException`，`await` 先抛，`PollForTokenAsync` 里的
`switch (error) { case "authorization_pending": ... }` 永远执行不到。
测试用的 stub 把 pending 当 200 返回，所以单测全绿、线上必挂。

**改法**：新增 `OAuthDownloadService`（装饰器），只包在 `MicrosoftAuthenticator` 外面：
把 `HttpRequestCodeException.Response` 里的正文当作正常响应返回。
OAuth / Xbox 的错误本来就是用 4xx + 正文表达的，这样：

- `authorization_pending` / `slow_down` / `expired_token` / `authorization_declined` 正常分派
- XSTS 的 `XErr`（没有 Xbox 档案、儿童账号、地区不支持）能翻成中文提示
- `profile` 的 404 能落到"可能未购买游戏"的提示

### 2. DPAPI 解不开的令牌仍被当"正版"载入

**根因**：`DecryptToken` 解不开时返回 null，但 `LoadAsync` 照样构造 Microsoft 账号。
界面显示"正版"，启动时 `accessToken` 回落成占位值 `"0"`，进正版服务器被踢，
全程没有任何提示。

**改法**：

- `LoadAsync`：Microsoft 账号若 **accessToken 为空**（解不开/没存），当作未登录，不载入
  （只有 refreshToken 缺失时不拦：本次仍可玩，只是过期后要重新登录）；
- `EncryptToken` 失败不再静默返回 null，而是抛 `InvalidOperationException`——
  避免把"没有令牌的正版账号"写进文件；UI 会把它显示成「微软登录失败：…」。

## 回归测试（`OAuthFlowTests`）

- `Reads_error_body_from_4xx_responses`：400 的正文能拿到
- `Login_survives_authorization_pending`：第一次轮询 400 pending，第二次成功，整条链路走通
- `Microsoft_account_with_undecryptable_token_is_not_loaded`：`dpapi:` 密文解不开 → 不载入
- `Offline_account_still_loads_without_tokens`：离线账号不受影响

## 真机验证需要什么

微软的 public client 流程要求一个 **Azure 应用（client id）**，不内置是刻意的
（PCL 也是让用户/分支自己配）。注册步骤：

1. <https://portal.azure.com> → Microsoft Entra ID → 应用注册 → 新注册
2. 名称随意（如 `NLMCL`）；受支持的账户类型选 **"个人 Microsoft 账户"**
3. 「身份验证」→ 允许公共客户端流 = **是**（设备码流程必需，不需要 client secret / 重定向 URI）
4. 复制「应用程序(客户端) ID」

然后设置环境变量并重启启动器：

```powershell
setx NLMCL_MS_CLIENT_ID "<你的 client id>"
```

## 已知限制

- 没有内置 client id，首次使用必须配置（可以后续做成设置项 + 引导）
- 令牌过期后的静默续期沿用旧逻辑，失败时保留账号（不会把人踢出去）
## 2026-11-05：内置公共 client id，打通真机验证

### 背景

之前"微软真机验证需 client id"一直挂着没做，因为代码要求：
配置里 / 环境变量里必须有 `NLMCL_MS_CLIENT_ID`，否则点登录直接报
「缺少微软应用 ID」。

### 旧版怎么解决的

翻 `legacy/microsoft_auth.py` 发现作者的做法是**内置一个公共 id**：

```python
# mcauth3 内置的公共 device-code 客户端 ID，专用于公开的设备码登录场景。
PUBLIC_DEVICE_CLIENT_ID = "4a07b708-b86d-4365-a55f-f4f23ecb85ab"
MICROSOFT_CLIENT_ID = os.environ.get("NLCL_MS_CLIENT_ID", PUBLIC_DEVICE_CLIENT_ID)
```

### 采纳（方案 C：内置 + 允许覆盖）

`MicrosoftAuthenticator.DefaultClientId` 内置同一个 id，解析顺序：

```
设置页/登录弹层填的  >  环境变量 NLMCL_MS_CLIENT_ID  >  内置公共 id
```

### 风险（必须记住）

| 风险 | 影响 |
|---|---|
| 该应用被吊销 | 新登录失败，且**已登录账号的 refresh token 也失效**（要重新登录） |
| 共享限流 | 多人同时登录时可能被要求降速 |
| 授权页显示别人的应用名 | 观感不佳 |

**缓解**：随时可以用设置页或环境变量换成团队自己注册的应用。

### 顺带改进的设备码体验

- 「复制」按钮（一键把设备码放进剪贴板）
- 「有效约 N 分钟 · 浏览器输入后这里会自动继续」
- 登录结束清空提示，不留残影

### 验证结果

- 设备码生成 → 浏览器授权 → 自动完成登录 ✅
- 头像与名字正确写入 `%APPDATA%\NLMCL\accounts.json`（DPAPI 加密）✅
- 测试 424 → 427（新增 3 条：内置 id 合法 / 传 id 即已配置 / 不传明确未配置）