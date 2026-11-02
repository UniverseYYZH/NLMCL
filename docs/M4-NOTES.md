# M4 探针报告：`ModLaunch` 的可抽取性

> 结论：**不可直接搬。** 单独编译 `ModLaunch.vb` 需要补 **382 个符号**。
> 但其中有一块是可救的：启动参数构建区只有 128 行，依赖面远小于整个文件。

---

## 1. 文件结构（2221 行）

| 区域 | 行号 | 行数 | 与 M4 的关系 |
|---|---:|---:|---|
| 开始（`McLaunchStart` / `McLaunchLog`） | 3–209 | 207 | 启动入口，但强耦合 UI |
| 内存优化 | 210–231 | 22 | 与启动参数相关 |
| 预检测 | 232–292 | 61 | 含正版劝导弹窗 |
| **主登录模块** | 293–532 | 240 | 与启动无关 |
| **分方式登录模块**（微软/Mojang/Legacy） | 533–1169 | 637 | 与启动无关，占 29% |
| Java 处理 | 1170–1185 | 16 | `McLaunchJavaSelected As Java` |
| **启动参数** | 1186–1313 | 128 | ★ M4 真正要的 |
| 内存管理 | 1314–1658 | 345 | JVM 参数去重、内存规范化 |
| **解压 Natives** | 1659–1740 | 82 | ★ 也可复用 |
| 启动与前后处理 | 1741–2221 | 481 | 起进程、等窗口、Watcher |

**登录相关占了 637 行（29%）**，与"启动游戏"毫无关系，却和启动参数在同一个文件里。

## 2. 实测缺口（382 个错误）

| 缺失符号 | 次数 | 是什么 |
|---|---:|---|
| `McInstanceSelected` | 208 | 当前选中实例的全局变量（在 `ModMain`） |
| `FrmLaunchLeft` | 18 | 启动页左侧栏（实例列表） |
| `ArgumentReplace` | 12 | 参数占位符替换（在 `ModMain`） |
| `IsWarn` | 8 | `MyMsgBox` 的警告样式重载 |
| `McSkinSex` / `PageLoginMs` / `PageLoginAuthSkin` / `PageLoginNideSkin` | 各 4–6 | 皮肤与登录页 |
| `PageInstanceSetup` / `PageStack` / `PanForm` | 各 4–6 | 页面栈与实例设置 |
| `McLibListGet` / `McAssetsGetIndexName` / `McJsonRuleCheck` / `FilterAccessToken` | 各 4–6 | M3-B 时被判定"不可分簇"而未 vendor 的工具函数 |

## 3. 一个必须记录的教训：第一次探针结果无效

第一次把 `ModLaunch.vb` 单独放进去编译，只报 **4 个错误**（`Java` / `Watcher`）。
差点据此判断"M4 很便宜"。

补上这两个类型后，错误数变成 **382**。原因是：**VB 在类型绑定阶段遇到未定义类型会中止后续绑定**，
于是 382 个"未声明"错误被那 4 个类型错误掩盖了。

> 规则：**探针必须先把「未定义类型」清零，再看「未声明成员」，否则数字没有意义。**

这与 M3-A 时"错误数从 16 涨到 72"是同一个现象，但那次是涨，这次是先少后多，更容易误判。

## 4. 可救的部分：启动参数区（128 行）

`McLaunchArgumentsJVM()`（L1221）与 `McLaunchArgumentsGame()`（L1404）**都是 `Private`**，
意味着即使整文件编译进来，外部也调不到；而它们依赖：

```
Settings（已有） · Java（PCLCS 的 Java.cs，可 vendor） · McInstance（已有）
ArgumentReplace（ModMain，可以写 ~30 行等价实现）
McInstanceSelected（一个全局变量，可用我们的适配器传入）
```

比整文件小得多，但要**改两处 `Private` → `Friend`**（或直接复制这两个函数体）。

## 5. 建议

| 方案 | 做法 | 成本 | 代价 |
|---|---|---|---|
| **M4-A** | vendor `ModLaunch.vb` + 补齐 382 个符号（含登录页、页面栈、皮肤、音乐） | 很高（等于搬半个应用） | 不建议 |
| **M4-B** | 只切「启动参数 + natives 解压」两个区块（约 210 行），补 `ArgumentReplace` 等约 10 个垫片，`Private` 改 `Friend` | **中**（1–2 周） | Vendor 里出现第二处"部分切分"，需记录 |
| **M4-C** | 自写启动命令构建（约 200 行），复用 `Java.cs`（探测）、`McInstance`（版本模型）、`ModNet`/`FileChecker` | 中（1–2 周） | 需第二条 §2.1a 豁免 |

**推荐 M4-B**：它与 M3-B1（切 `McInstance`）是同一手法，且保留了 PCL 的参数替换语义
（`${auth_player_name}`、`${version_name}`、`${game_directory}` 等占位符很多且容易写错，这是最值得复用的部分）。

若 M4-B 在切分时又出现"每补一个符号就多一层 UI"，则退回 M4-C。

## 6. 当前状态

探针后已完全回滚，仓库为绿：

```
构建  0 错误 / 0 警告
测试  24 个全绿
Vendor(VB)  ModBase · ModNet · ModLoader · ModMinecraft.McInstance
Shim        6 个
```

---

## 7. 执行结果（M4 已落地）

采纳的方案与实测：

| 步骤 | 结果 |
|---|---|
| 切「启动参数」区块（ModLaunch 1191–1655 + GetNativesFolder） | ✅ 477 行，仅 5 处 Private→Friend |
| 切「库/资源工具」（ModMinecraft 1554–2152 + McLibEntry） | ✅ 673 行，供 classpath 与资源索引使用 |
| 补垫片 | 6 个：LaunchGlobals / DlSource / Page / Watcher / 窗体 / MyMsgBox 扩展 |
| 编译 | 报错 382 → 0 |
| \ModJava.vb\ 探针 | 46 → 0，只补 9 个符号（远好于 ModLaunch） |

新增能力：

- \PclLaunchCommandBuilder\：摆好全局量→调 PCL 参数管线→返回命令行
- \PclGameLauncher : IGameLauncher\：构建命令行 + \Process.Start\
- \PclJavaLocator : IJavaLocator\：调 PCL 的 \JavaUtils.RefreshListAsync\，结果经 \Configs.JavaList\ 取回
- \LogClassifier\（\NLMCL.Core\）：移植 legacy 的 \log_tags.py\，含判定优先级

测试：**44 个全绿**，其中
- 3 条命令行测试（\\\ 无残留、资源索引名、额外参数与直连）
- 2 条 Java 探测集成测试（本机 JDK 25 实测命中；无 Java 时跳过而非伪造通过）
- 15 条日志分类测试（含"Java 优先于模组冲突"这条顺序规则）

### 仍然缺的（M4 收尾）

1. **启动控制台 UI**（多实例列表、日志滚动、停止、导出）
2. **崩溃检测**：\Watcher\ 目前是垫片，恒返回 Running
3. **Java 选择接线**：\PclGameLauncher.JavaExecutable\ 仍是属性，未按版本要求自动挑 Java

### 过程中修掉的两个真问题

1. **\Settings.Get(Of String)\ 返回 Nothing** 而 PCL 语义是空串 → \Server.Any\ 直接炸。垫片的语义偏差，已修。
2. **\SettingService\ 的成员须为 Shared** —— 上游按类型名调用，不是实例调用。

---

## 8. 加载器安装（Fabric）

### 探针结果

\ModDownloadLib.vb\（\Pages\PageDownload\）2072 行 / 16 处窗体引用 / 9 处页面引用。
单独编译报 **40 个错误**，缺 \ResourceVersion\、\DlForgeVersionEntry\、\DlNeoForgeListEntry\、
\DlLiteLoaderListEntry\、\DlOptiFineListEntry\、\DlForgelikeEntry\。

**这 40 个不可信**：都是**未定义类型**，而 VB 在类型绑定阶段会中止后续绑定——
同一现象让 \ModLaunch\ 从 4 个报成 382 个。真实数量只会更多。

### 采用方案：走 Fabric 官方 meta，不搬页面文件

\https://meta.fabricmc.net/v2/versions/loader/<mc>/<loader>/profile/json\
返回的就是一份完整版本 JSON（\id\ / \inheritsFrom\ / \mainClass\ / \libraries\）。

因此安装只有三步：

1. 取 profile JSON
2. 落盘为 \ersions/<id>/<id>.json\
3. 按 Maven 坐标下载 \libraries\

启动时 PCL 的 \McInstance\ 会顺着 \inheritsFrom\ 合并原版的库与资源，无需额外处理。

### 实现

| 类型 | 职责 |
|---|---|
| \FabricLoaderInstaller\ | 上述三步；下载走 \IDownloadService\（PCL \ModNet\），哈希走 \CryptographyUtils\ |
| \CompositeVersionInstaller\ | 按 \InstallRequest.Loader\ 分派：空 → 原版，\abric\ → Fabric，其余抛 \NotSupportedException\ |
| \MavenPath\ | \group:artifact:version[:classifier]\ → 仓库相对路径（含 \+\ 版本号与 classifier） |

### 已知限制

- **Forge / NeoForge 未支持**：需要跑安装器 jar 与 processors，不是"取 JSON 下库"能覆盖的
- **Fabric 库没有 sha1/size**（profile 不提供），因此无法做增量校验，重复安装会重新下载
- 加载器版本目前手填；后续应从 \/v2/versions/loader\ 拉列表做下拉
