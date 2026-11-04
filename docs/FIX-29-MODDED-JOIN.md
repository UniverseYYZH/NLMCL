# 进模组服 + 重启游戏

> 日期：2026-11-04
> 结论：测试仍 370 全绿（本次改动主要是接线与 UI，未新增可单测的纯逻辑）。

## 背景

宝可梦服要求 `MC 1.21 + Fabric + AutoModpack`。玩家自己配环境极易出错，
而且 **AutoModpack 首次同步完必须重启客户端**——之前没有重启按钮，只能关掉启动器重开。

## 本次实现

### 1. 「进模组服」按钮

服务器档案卡片上，`RequiresMods = true` 的档案会多一个按钮。

点击后的流程：

```
1. 挑入口（SRV + SLP，人数/延迟择优）
2. IVersionInstaller 安装 <MC 版本> + <加载器>（进度显示在状态栏）
3. 重新扫描版本，找到目录名同时含「加载器」与「MC 版本」的实例
4. 从 Modrinth 取 AutoModpack（项目 k68glP2e，按 MC 版本 + 加载器过滤）
   下载进 versions/<实例>/mods/，SHA1 校验，不一致就删掉并报错
5. 选中该实例 → 用服务器地址启动
```

**刻意不碰 AutoModpack 的同步协议**：客户端 mod 到齐、版本正确，剩下的同步它自己会在登录阶段做。
这样即使它升级换代（v4 → v5 换了整套 `/head` 协议），我们也不需要改代码。

### 2. 「重启游戏」按钮

放在「本地版本」标题栏、「启动游戏」右边：

```
▶ 启动游戏   ⟳ 重启游戏
```

- 正在运行时：先 `Stop()`，等 1.5 秒让进程退出，再用**同样的服务器地址**重新启动
- 没在运行时：直接按上次的服务器地址重开
- 上次的地址记录在 `_lastServerAddress`（每次 `LaunchCoreAsync` 都会写入）

### 3. 需要的依赖（都已注入）

| 依赖 | 用途 |
|---|---|
| `IVersionInstaller` | 装 MC + 加载器 |
| `IResourceCatalog`（Modrinth） | 查 AutoModpack 的适配版本 |
| `IFileDownloader` | 下 jar（流式，不走 ModNet 的小文件路径） |
| `ServerProfilePicker` | 挑入口 |

## 已知限制

- AutoModpack 的 1.5 GB **模组本体仍由它自己在游戏内下载**（启动器只负责客户端 mod 到位）。
  预取需要 v4 的 `modpack.mods.toml` 样本，等服主提供后再做
- 安装失败只会在状态栏报错，没有重试队列
- 「重启」不等游戏完全退出（固定 1.5 秒），极慢的机器上可能需要手动点两次

## 怎么测

1. 联机页 →「服务器档案」→ 点「进模组服」
2. 状态栏依次出现：挑选入口 → 安装进度 → 查询 AutoModpack → 下载 → 启动
3. 首次进服会在游戏内同步约 1.5 GB 模组（AutoModpack 的画面）
4. 同步完成后点「重启游戏」，应重新进服并直接落到大厅/宝可梦服

## 踩坑记录（当日 18:41，已修）

第一次实测报错：

```
进模组服失败：安装 Fabric 必须指定加载器版本。参数名: request
```

原因：`InstallRequest.LoaderVersion` 传了 `null`，以为安装器会自己挑推荐版本——
实际实现是**必须显式给出**。

修法：安装前用 `IFabricLoaderCatalog.GetLoaderVersionsAsync(<MC 版本>)` 取推荐版本，
写回档案（下次不再查）并传给 `InstallRequest`。

状态栏因此多了一句 `查询 Fabric 加载器版本 …`。
若它停在这一步，说明 Fabric meta 不通，与服务器无关。

## 第二个坑（当日 18:50）：AutoModpack 装成了 v5.0.0-rc

实测发现 `versions/fabric-loader-0.20.1-1.21.1/mods/` 里放的是
**automodpack-5.0.0-rc.7.jar**，而服务端跑的是 **4.0.6**。

原因：之前直接取 Modrinth 列表的第一个（= 最新），没有用档案里钉的版本。

后果：v4 与 v5 是两套协议（v4：`modpack.mods.toml` + HTTP；v5：`/head` + `/journal`），
握手对不上 → 进服了但不同步模组。

修法：

1. 新增 `AutoModpackSelector.Pick(files, wanted)`：
   - 优先精确匹配档案版本（4.0.6）
   - 其次同一主版本里最新（4.0.7）
   - 都没有才取列表第一个
2. 装好后清理 `mods/automodpack*.jar` 里其它版本，避免两个 jar 同时加载冲突
3. 新增 3 个单测覆盖上述顺序