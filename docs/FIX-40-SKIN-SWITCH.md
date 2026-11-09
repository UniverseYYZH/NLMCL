# 修复：切换账号后头像空白 / 皮肤页不刷新 / 正版皮肤拉不到

> 日期：2026-11-06
> 结论：三个问题已修复；全量测试 482 个，0 失败，9 跳过。

## 现象

1. 在账号弹层切换账号后，左上角头像变成空白（不是默认 Steve）。
2. 已打开「皮肤」页时切换账号，页面内容仍是上一个账号，不实时更新。
3. 正版账号进入皮肤页偶尔拉不到官方皮肤，只显示默认/失败。

## 根因

### 1. 皮肤页没有订阅账号变化

`MainViewModel.OnAccountChanged` 只更新了侧栏文字和头像，
没有调用 `SkinViewModel.SetAccount`。皮肤页只有在「重新点侧栏进入皮肤页」时
才会 `SetAccount`，所以打开页面后切换账号不会刷新。

### 2. `SkinViewModel` 的 `IsBusy` 把新请求挡掉了

旧逻辑：

```csharp
if (IsBusy) return;
```

切换账号时上一个请求还在跑，新账号的 `SetAccount` 触发 `RefreshAsync`
直接返回；旧请求完成后又把旧账号的状态写回，页面就停在旧内容。

### 3. 头像请求存在竞态

`LoadAvatarAsync` 没有代次/取消控制：

- 切到 B 后 A 的请求才返回
- A 的结果覆盖 B 的头像
- A 请求失败时把 `AvatarPath` 设为 null，侧栏变空白

### 4. 渲染任务也会丢弃新账号

`SkinViewModel.RenderAsync` 用 `_rendering` 直接丢弃新请求：
旧账号正在渲染时，新账号的渲染被跳过，预览图不更新。

### 5. 微软 profile 换了返回格式

实际请求 `api.minecraftservices.com/minecraft/profile` 后确认：

```json
{
  "name": "UniverseYYZH",
  "skins": [
    { "state": "ACTIVE", "url": "http://textures.minecraft.net/texture/...", "variant": "CLASSIC" }
  ]
}
```

旧解析器只找 `properties[name=textures]`，找不到就当成「没有皮肤」，
所以正版账号一直显示默认 Steve。这是「重新登录也没用」的真正原因。

## 修复

### MainViewModel

- `OnAccountChanged` 增加 `_skin?.SetAccount(value)`，账号变化立即刷新皮肤页
- `LoadAvatarAsync` 增加 `_avatarGeneration`：
  - 每次请求递增
  - 返回时只有当前代次才能写 `AvatarPath`
  - 旧请求失败也不会把新头像清空
- 账号卡改为 `MouseLeftButtonUp` 冒泡处理：点头像/名字也能打开账号弹层，不再只响应边框空白处
- 皮肤页标签不再把模型当成皮肤名：
  - 有服务端皮肤：`自定义皮肤 · 经典` / `自定义皮肤 · 纤细`
  - 没有皮肤：`默认皮肤（经典 Steve）`
  - 本地导入：`本地皮肤`

### SkinViewModel

- `SetAccount` 始终触发刷新
- `RefreshAsync` 增加 `_refreshGeneration`：
  - 每次刷新递增
  - 所有 `await` 返回后检查代次，旧请求不再写入文本/`_current`/`PreviewPath`
  - `finally` 只有当前代次能关闭 `IsBusy`
- `RenderAsync` 增加 `_renderPending` 队列：
  - 渲染中收到新皮肤时标记 pending
  - 旧渲染结束后继续渲染最新 `_skinPng`
  - 旧渲染结果不会覆盖新预览
- 账号切换/未登录时正确清空预览并关闭 busy

### SkinService

- `ParseProfile` 同时支持：
  - 旧格式 `properties[name=textures]`
  - 新格式顶层 `skins[]`，优先 `state=ACTIVE`，读取 `url` 与 `variant`（CLASSIC/SLIM）
- `GetAvatarAsync` 在官方皮肤图片损坏/渲染失败时，再用默认 Steve 渲染一次
- `GetAvatarAsync` 使用唯一文件名（账号 key + 随机后缀），避免侧栏/账号列表/皮肤页并发写同一个 PNG 时互相覆盖，也避开 WPF 的图片 URI 缓存
- 避免网络返回异常内容或并发写文件导致头像直接变空白

## 回归测试

新增：

- `SkinTests.Skin_refresh_ignores_stale_account_result`
  - Alpha 请求延迟 250ms，Beta 延迟 10ms
  - 先切 Alpha 再切 Beta
  - 最终必须显示 Beta（`src-Beta`），旧结果不能覆盖
- `AccountTests.Switching_account_updates_skin_page_immediately`
  - 切换 Alpha/Beta 后 `SkinViewModel.AccountText` 立即跟随
- `AccountTests.Avatar_load_race_keeps_last_account`
  - 头像请求 Alpha 延迟 250ms、Beta 10ms
  - 先切 Alpha 再切 Beta，最终必须停在 `Beta.png`
- `SkinTests.Parses_profile_with_top_level_skins_array`
  - 新格式 `skins[]`、`state=ACTIVE`、`variant=SLIM`
- `SkinTests.Offline_avatar_falls_back_to_default_skin`
  - 离线账号没有本地皮肤时仍能生成默认头像，不返回 null
- `SkinTests.Custom_skin_label_is_not_classic_steve`
  - 有皮肤 URL 时必须显示「自定义皮肤 · 经典」，不能再显示「经典（Steve）」

全量：

```text
NLMCL.Tests  Total: 482, Errors: 0, Failed: 0, Skipped: 9
```

## 手工验证建议

1. 打开账号弹层，在 Alpha / Beta 之间快速切换
   - 侧栏头像应始终能显示，不能空白
   - 最终头像是最后选中的账号
2. 停留在「皮肤」页，切换账号
   - 账号名、预览、来源/状态应立即更新
   - 不应停在上一账号的皮肤
3. 登录正版账号，进入皮肤页
   - 应显示官方皮肤；网络失败时应显示默认 Steve，而不是空白
4. 离线账号导入本地皮肤后切换回来
   - 仍显示该账号的本地皮肤

## 手工验证

- 临时把 `accounts.json` 的 current 切到正版账号，启动 20:43:40 的 Release：
  - 侧栏头像能正常显示（该账号皮肤头部）。
  - 进入「皮肤」页显示 3D 皮肤，状态为「皮肤来源：Minecraft Services」，不再是默认 Steve。
- 验证完已把 current 恢复为离线账号。

## 边界

- 正版皮肤仍依赖 Mojang/Minecraft Services 网络；失败时回退默认 Steve
- 离线本地皮肤只在启动器内记忆/预览，游戏内是否生效仍取决于服务端机制
- 没有改 PCL 后端，没有新增依赖
