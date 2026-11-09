# 最终交付验收

> 日期：2026-11-07
> 结论：高对比度修复、schema 7、便携模式、减少动效、设置搜索与命令行验收通过；全量测试 538 个，0 失败，9 跳过。

## 验收项

### 全量测试

```text
NLMCL.Tests  Total: 538, Errors: 0, Failed: 0, Skipped: 9
```

### 单次启动

```text
进程响应：True
标题：NLMCL — 构建 2026-11-07 10:58:47
打开设置页后响应：True
设置页标题「外观与运行」可见
启动异常：无
```

### 设置与配置

```text
schemaVersion：7
theme：highcontrast
reduceMotion：false
便携模式：未启用
```

### 高对比度

用户确认可接受。

- 背景 `#101317`
- 卡片 `#181D23`
- 边框 `#AEB8C2`
- 主色 `#FFD84D`
- 本地版本 / 设置 / 下载三页主题一致
- 侧栏 Logo / 账号卡跟随主题

### 测试残留

确认不存在：

```text
%APPDATA%\NLMCL\settings.json.newer
%APPDATA%\data
D:\NLMCL-portable-test
D:\NLMCL-hc-test
```

### 进程

验收后已正常关闭，无残留 NLMCL 进程。

## 测试前环境

```text
可用内存：9.08 GB / 15.73 GB
CPU：5%
运行时间：78 分钟
测试方式：单次启动、单次设置页交互
```

## 当前 exe

- `D:\NLMCL-test\NLMCL.exe`
- `D:\Users\zyh\Desktop\NLMCL测试版\NLMCL.exe`

```text
2026-11-07 10:58:47
1,973,760 字节
```

## 已知限制

- MUA 外置上传、微软皮肤上传未真机验证
- 二维码分享已接入（`FIX-86`）
- CurseForge 资源搜索/单文件安装/整合包导入已接入
- 下载字节级进度未接入
- 独立字体大小档位未做，使用 UiScale
- 未提交、未推送
