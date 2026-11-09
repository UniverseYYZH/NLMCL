# IAppSettingsService：设置读改写收口

> 日期：2026-11-06
> 结论：设置读写统一走串行化服务；测试 469 个，0 失败，9 跳过。

## 背景

HANDOVER 第 5 节把 `IAppSettingsService` 未抽出列为结构债：

- `MainViewModel` 里多处直接 `LoadAsync` → 改字段 → `SaveAsync`
- 设置页连续改主题/缩放/线程/参数时，后一次保存可能覆盖前一次结果
- 再加设置卡只会复制同一套逻辑

这次先把「读—改—写」收口，不继续扩大问题。

## 实现

### 接口

`NLMCL.Abstractions/AppSettings.cs` 新增：

```csharp
public interface IAppSettingsService
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken);
    Task UpdateAsync(Action<AppSettings> mutate, CancellationToken cancellationToken);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}
```

### 实现

`NLMCL.Core/Settings/AppSettingsService.cs`：

- 内部 `SemaphoreSlim(1,1)` 串行化所有 Load/Update/Save
- `UpdateAsync` 在同一临界区内完成「Load → mutate → Save」
- 回调抛异常时 `finally` 释放锁，不会把后续设置保存永久卡死

### 接线

- `MainViewModel` 改为依赖 `IAppSettingsService`
  - `SaveAppearanceAsync` 先在 UI 线程取好值，再 `UpdateAsync`，避免回调里跨线程读 VM
  - 微软 client id、游戏目录保存也改走 `UpdateAsync`
  - 启动初始化仍走 `LoadAsync`
- `App.xaml.cs` 注册 `IAppSettingsService`，组合根注入
- 单测环境未注入服务时，`MainViewModel` 自动用 `JsonAppSettingsStore` 包一个

## 回归测试

新增 `AppSettingsServiceTests`：

1. `Concurrent_updates_are_serialized`
   - 20 个并发 `UpdateAsync` 各 +1 MB，最终必须从 2048 变成 2068
   - 没有锁时会丢更新
2. `Update_releases_lock_after_exception`
   - 回调抛异常后，下一次 `UpdateAsync` 仍能正常保存

全量：

```text
NLMCL.Tests  Total: 469, Errors: 0, Failed: 0, Skipped: 9
```

## 边界

- 这次只抽「设置读写服务」，没有拆 `SettingsViewModel`；`MainViewModel` 仍然偏大。
- 下一步做「设置导入导出」时，直接复用 `IAppSettingsService.UpdateAsync`，不再写新的读改写。
- 设置服务不处理账号令牌；令牌仍由 `IAccountStore` + DPAPI 管理。
