# P0 验收：联机文案、崩溃关闭、账号头像

> 日期：2026-11-06
> 结论：4 项 P0 已完成；全量测试 476 个，0 失败，9 跳过。

## 1. 联机房间页文案

`MultiplayerPage.xaml`：

- `① 我开房` → `① 创建房间`
- `② 我加入` → `② 加入房间`

只改文案，不动端口探测/直连逻辑。

## 2. 崩溃分析可关闭

问题：

- 分析卡片没有关闭入口
- `AnalysisText` 很长时卡片无限变高，把下面的日志区挤没

修改：

- `LaunchConsoleViewModel` 新增 `CloseAnalysisCommand`：关闭时清空 `AnalysisText` 并置 `HasAnalysis=false`
- `LaunchConsolePage.xaml`：
  - 卡片头部右侧新增「关闭」按钮
  - 分析正文放入 `ScrollViewer`，`MaxHeight=180`，超高时卡片内部滚动
  - 日志区仍占 `*` 行，不再被长文本无限挤压

手工验证：启动 19:46:16 的 Release，进入启动与日志 → 崩溃分析（未选实例）→ 卡片出现 → 点关闭 → 卡片消失。

## 3. 头像与皮肤

### 正版账号

- 仍走 `SkinService.GetAsync`：微软 `api.minecraftservices.com/minecraft/profile`，外置走 Yggdrasil profile
- 取到 skin URL 后下载并渲染头部头像
- 接口失败时回退：本地皮肤 → 默认 Steve，不把侧栏头像变成空白

### 离线账号

- 新增本地皮肤记忆：`skins/local-skins.json`，按账号 UUID 记录本地 PNG
- `ImportLocalAsync(Account, ...)` 导入时同时写 manifest
- `GetLocalSkinPathAsync` 优先读 manifest；兼容旧版本没有 manifest 的 `名字-local-*.png`，取最新一张
- 侧栏头像、皮肤页预览都优先用本地皮肤
- 切换账号后再次读取，皮肤不丢

### 账号切换列表

- `SavedAccounts` 从 `Account` 改为 `AccountItemViewModel`（账号 + 头像 + 是否当前）
- 每行显示：头像、名字、类型、上次使用时间、当前标记
- 当前账号的「切换」按钮禁用，避免重复点击
- 修复启动时 `LoadAccountAsync` 没有填充 `SavedAccounts` 的问题：现在加载当前账号后会同步加载全部已保存账号，并异步拉各自头像

参考 PCL/SJMCL 的思路：账号列表以头像作为主要识别点、当前账号有明确标记、切换动作不打开新窗口；没有复制其代码。

## 4. 测试

新增/覆盖：

- `SkinTests.Local_skin_is_remembered_per_offline_account`
  - 导入离线皮肤后能按账号读回
  - 另一个账号不会误用
  - 能渲染头像文件
- `LaunchConsoleCrashTests.CloseAnalysis_hides_card_and_clears_text`
- `MainWindowAccountPopupTests.Account_popup_renders_rows_with_avatars`
  - 两个离线账号
  - 两行都拿到头像
  - 离屏渲染到 `artifacts/ui-account-popup.png`，确认「当前」标记、切换/移除按钮布局

全量：

```text
NLMCL.Tests  Total: 476, Errors: 0, Failed: 0, Skipped: 9
```

## 5. 手工截图

账号弹层渲染结果：

`tests/NLMCL.Tests/bin/Debug/net48/artifacts/ui-account-popup.png`

可看到 Alpha（当前）与 Beta 两行均带头像，当前行有「当前」标记。

## 6. 边界

- 正版头像依赖 Mojang/Minecraft Services 网络；离线启动时用缓存/默认 Steve
- 离线皮肤只在启动器内预览与记录；游戏内是否显示仍取决于服务端/皮肤站机制（README/FIX-14 已说明）
- 本次不改 PCL 后端、不新增第三方依赖
- 未提交、未推送
