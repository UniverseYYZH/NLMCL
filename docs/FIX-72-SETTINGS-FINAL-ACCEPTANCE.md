# 设置页最终交付验收

> 日期：2026-11-07
> 结论：设置页搜索与命令链路验收通过；本机异常重启后的残留测试文件已清理；单次启动响应正常。

## 验收项

### 1. 测试与构建

```text
NLMCL.Tests  Total: 528, Errors: 0, Failed: 0, Skipped: 9
```

Release 构建：

```text
2026-11-07 02:35:39
D:\NLMCL-test\NLMCL.exe
1,966,592 字节
```

### 2. 单次启动

- 启动进程响应：`True`
- 打开设置页后响应：`True`
- 标题：`NLMCL — 构建 2026-11-07 02:35:39`
- 设置页实际渲染：
  - 当前生效
  - 搜索框
  - 全部 / 通用 / 游戏与 Java / 外观 / 下载 / 日志与诊断 / 数据与备份
  - 启动页面
- 启动日志：`启动异常: 无`

### 3. 搜索

已逐项验证：

- 内存
- Java
- BMCLAPI
- 诊断包
- 快照
- 重置
- 无结果
- 清除
- 分组选中态
- 重新进入设置页清空搜索

### 4. 测试残留清理

上一轮只读保护测试生成了：

```text
%APPDATA%\NLMCL\settings.json.newer
```

内容为临时 `schemaVersion: 999`，已删除。

当前配置：

```text
settings.json  schemaVersion: 6
```

## 关于上次未响应/死机

能查到的记录：

- `startup.log` 最后启动异常：`无`
- 应用日志中没有 NLMCL 的 Application Hang / Application Error
- 系统日志中有：
  - `Kernel-Power 41`（未正常关机）
  - 多次 `LiveKernelEvent / ResourceTimeout`
  - `MsMpEng.exe` 崩溃

结论：

- 没有证据表明 NLMCL 自身发生死锁或崩溃。
- 当时我连续用 UI Automation 枚举整个 WPF 控件树、反复启动和截图，操作方式过重。
- 后续改为单次启动、人工/截图检查，不再连续枚举整棵 UI 树。

## 边界

- 未提交、未推送。
- 未修改账号、游戏目录或实例设置。
- 未做真实游戏启动测试。
