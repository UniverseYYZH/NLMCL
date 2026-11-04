# 联机页收敛：一个主按钮 + 就绪检查（档 A）

> 日期：2026-11-04
> 理由：新玩家要在 6 个入口里猜、又不知道缺什么、还会被游戏内两个红框吓退。

## 改动

### 1. 入口从 6 个收敛到 1 个

之前：租用「服务器档案」卡片里并排 `[进大厅] [进模组服]`，下面还有「常用服务器」3 条、
`① 我开房`、`② 我加入`。

现在：服务器档案卡片变成**一个大主按钮**：

```
方块宁理 · 宝可梦服
mc2.nxist.top / mc4.nxist.top
✓ 账号：ZW_Official（外置）
✓ 客户端：1.21.1 + Fabric 已就绪
✓ 模组：AutoModpack 4.0.6 已就位
✓ 内存：6144 MB
⚠ 整合包：未同步（首次约 1 GB）

[ ▶  进入宝可梦服（自动准备） ]     ← 占满宽度
[ 只进大厅（不需要模组，任意版本可进） ]  ← 小字链接
```

「进大厅」降级为次要链接；「进模组服」并入主按钮。

### 2. 就绪检查（新增）

`ServerJoinCheck` + `MainViewModel.RefreshJoinChecks()`，检查 5 项：

| 项 | 判定 |
|---|---|
| 账号 | `Account != null` |
| 客户端 | 按档案找实例（`ProfileInstanceMatcher`） |
| 模组 | 实例 `mods/automodpack*.jar` 存在 |
| 内存 | 实例设置 ≥ 4096 MB |
| 整合包 | `automodpack/modpacks` 体积 > 100 MB |

缺什么一眼可见，不用点进去才发现。

### 3. 首次进服预告

卡片底部固定一段说明：

> 首次进服会出现两个红色确认框，属正常：
> ① Certificate Verification → Skip → 输入 I accept the risk
> ② MODPACK INSTALL（服主自制 mod）→ 勾选 → Load these unverified JARs
> 之后会下载约 1 GB 整合包（10–60 分钟），完成提示重启时用「重启游戏」

### 4. 术语

界面上不再出现"进模组服"这种内部叫法，统一说"进入宝可梦服"。

## 效果

新玩家：打开 → 看卡片（缺什么一目了然）→ 点一个按钮 → 按提示点两次确认 → 玩。

从 12 步降到约 5 步。

## 回归

- 384 个用例全绿（9 跳过）
- `RenderMultiplayerSnapshotTests` 现在会注入档案并渲染这张卡片，图片见
  `tests/NLMCL.Tests/bin/Debug/net48/artifacts/ui-multiplayer.png`