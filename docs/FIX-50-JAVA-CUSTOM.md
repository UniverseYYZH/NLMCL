# Java 管理补全：手动添加自定义 Java

> 日期：2026-11-07
> 结论：设置页 Java 卡新增「添加 Java…」，支持选择本机 javaw.exe/java.exe、校验、加入列表、设为默认并持久化；全量测试 504 个，0 失败，9 跳过。

## 目标

当前 Java 列表只来自自动探测，用户无法手动指定未探测到的 JDK。补上：

- 手动选择 Java 可执行文件
- 校验文件存在
- 加入 Java 列表
- 立即选中并保存
- 重新探测后仍保留

## 实现

### MainViewModel

新增 `AddJavaAsync` 命令：

1. 使用现有 `IFilePicker` 打开文件选择器：
   - 过滤器：`*.exe`
2. 取消选择时不做任何事
3. 路径规范化并校验 `File.Exists`
4. 如果列表里已有同一路径，直接选中
5. 否则新增：

```text
自定义 Java · javaw.exe
```

6. 选中后：

   - `SelectedJava` 更新
   - `DefaultJavaPath` 更新
   - `SaveAppearanceAsync` 持久化

7. 文件不存在时显示：

```text
Java 文件不存在：...
```

### 重新探测时保留自定义项

`RefreshJavaAsync` 在重建列表后：

- 如果 `DefaultJavaPath` 指向一个存在的文件
- 且不在自动探测结果中
- 则把它作为「自定义 Java · ...」重新加入列表
- 再按配置恢复选中项

### UI

Java 卡操作行：

```text
[重新探测] [添加 Java…]  JavaStatus
```

## 测试

新增 `JavaCustomPathTests`：

- 选择有效 `javaw.exe`：
  - `DefaultJavaPath` 更新
  - Java 列表包含该路径
  - 设置持久化
  - 重新探测后仍保留并选中
- 选择不存在的文件：
  - 状态显示「不存在」
  - 不加入列表

全量：

```text
NLMCL.Tests  Total: 504, Errors: 0, Failed: 0, Skipped: 9
```

## 边界

- 只校验文件存在，不解析 Java 版本；启动时仍由现有 Java 版本探测判断兼容性。
- 选择 `java.exe` 也可以，但正式启动仍建议 `javaw.exe`。
- 不修改自动探测逻辑。
- 未提交、未推送。
