# 局域网二维码分享

> 日期：2026-11-07
> 结论：局域网房间行新增「二维码」，可把 `地址:端口` 渲染成二维码并弹层显示。全量测试 540 个，0 失败，9 跳过。

## 新增

### 依赖

`QRCoder 1.4.3`：

- 仅在 `NLMCL.App` 使用
- 中央包版本管理
- Costura 随单文件 exe 打包

### 渲染

`NLMCL.App/Services/QrCodeRenderer.cs`：

```csharp
byte[] png = QrCodeRenderer.CreatePng("192.168.1.23:25565");
```

- QR 纠错级别：Q
- 8 像素模块
- PNG 输出

### 扫码入口

局域网房间行：

```text
[二维码] [复制地址]
```

同时顶部工具栏新增：

```text
[地址二维码]
```

- 扫描到房间时：自动填入第一个房间地址
- 没扫描到房间时：也打开弹层，可手动输入 `IP:端口`
- 输入后点「生成二维码」

点击「二维码」：

- 用房间 `Endpoint` 生成二维码
- 弹层显示二维码与地址
- 关闭时删除临时 PNG

### 弹层

- 遮罩背景
- 卡片主题跟随浅色 / 深色 / 高对比度
- 地址输入框
- 「生成二维码」按钮
- 240×240 图像
- 地址文本
- 关闭按钮

## 测试

新增：

- `QrCodeRendererTests.Lan_endpoint_renders_to_png`
  - 校验 PNG 头
  - 校验输出长度
- `LanQrPageTests.Qr_overlay_shows_and_dismisses`
  - 顶栏「地址二维码」按钮存在
  - 生成后弹层可见、Image 有源
  - 关闭后弹层隐藏、Image 源清空
  - 空地址也能打开输入弹层

全量：

```text
NLMCL.Tests  Total: 540, Errors: 0, Failed: 0, Skipped: 9
```

构建：

```text
2026-11-07 12:01:29
2,039,808 字节
```

## 边界

- 二维码内容是 `地址:端口` 文本，不是 `minecraft://` 深链。
- 扫码后由用户手动复制地址，不会自动拉起游戏。
- 只在检测到房间时显示二维码按钮。
- 未提交、未推送。
