# 让游戏真正跑起来：这轮修掉的东西

按"把已有功能全部接通、能打开游戏"这个目标，实测中发现并修掉了 6 个真实缺陷。
每一条都不是猜的，都是**跑真实安装**时暴露出来的。

## 1. 启动路径在线程池上碰 WPF（会让启动直接失败）

PCL 的垫片 PclUiStubs 里 FrmMain 继承自 Window，而 Window 要求 **STA** 线程。
我们的启动流程在 Task.Run（MTA）里跑，一碰就抛
"调用线程必须为 STA / PclUiStubs 类型初始值设定项引发异常"。

修法：StaRunner 开一个短命 STA 线程包住"构建启动参数"这段，并带 30 秒超时
（PCL 有些代码会等 Dispatcher 消息泵，没有泵的线程会永远卡住——宁可报超时）。

## 2. Java 主目录没推导（报"路径不正确"）

PclLaunchCommandBuilder 需要的是 Java **主目录**，而 IGameLauncher 拿到的是
javaw.exe 的完整路径。补 DeriveJavaHome()：从 ...\bin\javaw.exe 推回 ...\。

## 3. Java 列表里的"幽灵条目"

PCL 的 Java 列表里残留了 %APPDATA%\.minecraft\runtime\java-runtime-epsilon\...，
文件其实不存在。而且它记录的主目录本身已经是 ...\bin\，我们再拼 in\javaw.exe
就得到 in\bin\javaw.exe。

修法：
- JavaRuntime.ExecutablePath 改为探测 in\javaw.exe / in\java.exe / javaw.exe / java.exe，取第一个存在的
- JavaRequirements.Pick 过滤掉可执行文件不存在的条目

## 4. ${clientid} / ${auth_xuid} 从未被替换

PCL 的替换表里**没有**这两个（全仓库搜不到 xuid），而 1.19+ 的原版参数里有。
PCL 自己启动时会把字面量塞给游戏（能跑但不干净），我们补上替换：
clientid 用配置值或 "0"，auth_xuid 用 "0"（离线账号没有 xuid）。

## 5. 游戏目录不保存

用户把游戏装在 D 盘，每次启动都要重选。补 IAppSettingsStore（settings.json），
启动时读回、扫描成功后保存。

## 6. LoadAccountAsync 从未被调用

账号存了但从来不会恢复。补 InitializeAsync()：读设置 → 读账号 → 扫描，
MainWindow.Loaded 改调它。

## 实测结果

`
OpenGL Renderer: NVIDIA GeForce RTX 5060 Laptop GPU
Sound engine started
Overlay is removed!          ← 主菜单已显示
`

进程存活、日志正常推进。Realms 的 401 是离线账号的预期行为（accessToken = "0"），无害。

## 过程中的一次误判

有一次跑完看到 Crash Assistant 报"崩溃"，以为是真崩。查日志发现时间点正好是
**我的自动测试杀进程**的时刻——Crash Assistant 只是对"上次非正常退出"的反应。
教训：看崩溃报告先对时间戳，别把"被杀"当成"崩溃"。

## 可选的真实环境测试

以下测试默认跳过，设置环境变量后才会真跑：

| 变量 | 作用 |
|---|---|
| NLMCL_TEST_MC_DIR | 真实 .minecraft 路径 |
| NLMCL_TEST_VERSION | 版本目录名 |

覆盖：真实目录扫描、版本 Java 要求解析、真实启动命令行构建、端到端启动到进程存活。
