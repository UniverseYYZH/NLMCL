# 修复记录 14：皮肤（预览与保存）

> 日期：2026-11-03
> 范围：账号皮肤读取、预览、保存到本地。
> 结论：测试 283 → 288，全绿。

## 先厘清能力边界

**启动器改不了皮肤。** 皮肤属于账号，由认证服务器（外置登录的皮肤站 / Mojang）下发，
游戏客户端通过 authlib-injector 或正版会话拿到。启动器能做的是：

1. 向账号所属服务器要 profile，解析出皮肤 PNG 直链
2. 预览
3. 保存到本地

所谓"上传皮肤"必须走目标皮肤站自己的 API（需要该站账号的令牌），不在本模块范围内。

## 数据链路

外置登录（MUA 联合认证 / Blessing Skin 等）：

```
GET {apiRoot}/sessionserver/session/minecraft/profile/{uuid去横线}
→ { "name": "...", "properties": [ { "name": "textures", "value": "<base64>" } ] }
→ base64 解开：{ "textures": { "SKIN": { "url": "...", "metadata": { "model": "slim" } } } }
```

微软账号：`GET https://api.minecraftservices.com/minecraft/profile`（Bearer），结构相同。
离线账号：没有服务器下发皮肤，直接返回 null。

## 实现

| 组件 | 职责 |
|---|---|
| `ISkinService` | `GetAsync(account)` / `SaveAsync(skin)` / `SavePreviewAsync(url, path)` |
| `SkinService` | 拼 URL、解析 profile 与 textures、模型（`default` / `slim`） |
| `SkinViewModel` | 账号变化时刷新；下载预览图；保存 |
| `SkinPage` | 预览图（256×256，最近邻放大）、模型文案、刷新/保存按钮、状态栏 |

细节：

- 预览图写到临时目录，每次用**新文件名**（`nlmcl-skin-<ticks>.png`）——WPF 的 `Image` 对同一路径不刷新缓存
- 保存落到 `%APPDATA%\NLMCL\skins\<玩家名>-<时间戳>.png`
- 预览显示的是**纸娃娃立绘**（各部位正面按比例拼起来），不再是裸贴图
- 支持两种格式：64×64 现代（含左肢专用贴图与衣服/袖子/裤腿第二层）与 64×32 旧版（左肢水平镜像）
- 不是 3D 模型：3D 需要 UV 映射、透视与旋转，另算工作量

## 导航

侧栏「工具」组新增「皮肤」页（`ShellSection.Skin`），进入时用当前账号刷新。
主窗口测试里的分组数量随之从 2 → 3。

## 纸娃娃渲染

`SkinPreviewRenderer` 把贴图按身体比例拼成 16×32 单位的立绘（scale 8 → 128×256）：

| 部位 | 目标位置（单位） | 源区域（64×64） |
|---|---|---|
| 头 | 4,0 8×8 | 8,8 + 帽子层 40,8 |
| 身体 | 4,8 8×12 | 20,20 + 第二层 20,36 |
| 右臂 / 左臂 | 0,8 / 12,8 4×12 | 44,20 / 36,52（+第二层） |
| 右腿 / 左腿 | 4,20 / 8,20 4×12 | 4,20 / 20,52（+第二层） |

64×32 旧版：左右肢只有右侧贴图，左侧用**水平镜像**（`RotateNoneFlipX`）。

![纸娃娃预览](ui-skin-preview.png)

## 3D 预览

`SkinRender3D` 是**软件光栅化**（不是 WPF Viewport3D）：

- 6 个盒子（头 8³、身体 8×12×4、手臂、腿）按皮肤 UV 贴图
- 透视投影 + 画家算法 + 每像素 alpha 混合（衣物第二层是半透明的，WPF 3D 排序会穿帮）
- 2× 超采样后双线性缩小，保持像素感又不锯齿
- 支持 64×64（含纤细手臂宽 3）与 64×32（左肢 UV 镜像）

![3D 预览](ui-skin-3d.png)

页面支持**拖动旋转**（`MouseMove` 调 `RotateBy`）以及「左转 / 右转 / 复位」。

**轻微自动旋转**：`SkinPage` 用 `DispatcherTimer` 每 125ms 转 0.8°（约 6°/秒），
拖动时暂停、松手继续；「自动旋转」按钮可关。渲染放到线程池（`Task.Run`），避免卡 UI。

## 侧栏头像

账号卡片里的 "?" 换成**头部正面 + 帽子层**（`SkinAvatarRenderer`，8× 放大，圆形裁剪）。
账号切换时 `MainViewModel.OnAccountChanged` 异步拉取；拿不到就继续显示 "?"。

## 已知限制

- 只做预览/保存，不做上传（需要目标站的账号令牌与 API）
- 不渲染 3D 模型
- 离线账号没有服务器皮肤，可用「打开本地皮肤」导入 PNG（校验魔数，副本存进皮肤目录）

## 本地皮肤

离线账号 / 想检查皮肤文件时用「打开本地皮肤」：

1. 校验 PNG 头（`89 50 4E 47 0D 0A 1A 0A`），防止 jpg 改名混入
2. 复制成 `<玩家名>-local-<时间戳>.png` 存到 `%APPDATA%\\NLMCL\\skins`
3. 用副本路径预览（文件名唯一，绕开 WPF 图片缓存）
- 微软账号路径已实现，但真实调用需要有效 access token（当前微软登录缺 client id，见 FIX-6）

## 回归测试

- `SkinTests.Parses_textures_property` / `Missing_model_defaults_to_classic`
- `SkinTests.Invalid_base64_yields_empty_skin`
- `SkinTests.Parses_profile_with_textures_property` / `Profile_without_textures_has_no_skin`
- `SkinTests.Offline_account_has_no_server_skin`
- `SkinTests.Without_account_the_page_says_so`
