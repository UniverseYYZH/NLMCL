# 首次使用引导

> 日期：2026-11-04
> 范围：新机器第一次打开启动器的三步引导。
> 结论：测试 344 → 348，全绿。

## 为什么必要

同学那台机器的全部麻烦都来自"不知道第一次要做什么"：

- 不知道要选 `.minecraft`（默认路径可能不存在）
- 不知道机器上没有 Java，直到点启动才看到一句技术错误
- 不知道怎么登录（离线/外置/微软）

## 三步

| 步骤 | 内容 | 校验 |
|---|---|---|
| ① 游戏目录 | 文本框 + 「浏览…」，默认 `%APPDATA%\.minecraft` | 不存在则**尝试创建**；无权限 → 红字提示，不能下一步 |
| ② Java 检测 | 列出探测到的 Java（版本 + 路径），可「重新检测」 | 没有 Java 也能继续（启动时会自动下载） |
| ③ 登录 | 填名字 = 离线账号；可跳过 | 不填也能完成 |

## 落盘

完成或跳过都会写 `settings.json`：

```json
{ "gameDirectory": "...", "wizardCompleted": true }
```

- **跳过也算完成**：否则每次启动都弹，很烦
- 想重看：把 `settings.json` 里的 `wizardCompleted` 改成 `false`（或删掉这一行）
- 引导自身抛异常时只记 `startup.log`，**不拦住启动**

## 实现

| 组件 | 职责 |
|---|---|
| `WizardViewModel` | 步骤状态机（0/1/2）、目录校验、Java 探测、完成/跳过落盘 |
| `WizardWindow` | 620×470 无边框缩放窗口，三步面板用 Visibility 切换 |
| `AppSettings.WizardCompleted` | 是否已引导（默认 false） |
| `App.OnStartup` | 构建服务后、显示主窗口前 `ShowDialog()` |

## 已知限制

- 引导里只做离线账号；外置/微软登录仍在主界面侧栏（避免把复杂表单塞进引导）
- 没有"从 PCL 导入设置"的迁移引导（`LegacyDataMigration` 只处理旧 NLCL 目录）
- 中途关窗口 = 未完成，下次仍会弹（这是有意的）

## 回归测试

- `WizardTests.Next_creates_missing_directory_and_advances`
- `WizardTests.Empty_directory_is_rejected`
- `WizardTests.Finish_saves_directory_account_and_flag`
- `WizardTests.Skip_marks_completed_without_account`
