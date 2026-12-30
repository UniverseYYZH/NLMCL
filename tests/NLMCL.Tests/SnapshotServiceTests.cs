using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NLMCL.Abstractions;
using NLMCL.Core;
using NLMCL.Core.Snapshots;
using Xunit;

namespace NLMCL.Tests
{
    /// <summary>
    /// 实例快照：备份、回滚、保护快照、隔离目录识别。
    /// </summary>
    public class SnapshotServiceTests
    {
        private static string NewRoot() =>
            Path.Combine(Path.GetTempPath(), "nlmcl-snap-" + Guid.NewGuid().ToString("N"));

        private static AppPaths PathsOf(string root) => new AppPaths(root);

        private static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text, Encoding.UTF8);
        }

        /// <summary>造一个"隔离实例"：存档在 versions\&lt;folder&gt;\ 下。</summary>
        private static void CreateIsolatedInstance(string root, string folder)
        {
            string dir = Path.Combine(root, ".minecraft", "versions", folder);
            Write(Path.Combine(dir, "saves", "world", "level.dat"), "level-1");
            Write(Path.Combine(dir, "options.txt"), "fov:70");
            Write(Path.Combine(dir, "config", "mod.toml"), "a=1");
        }

        [Fact]
        public async Task Backs_up_isolated_instance_data()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "1.20.1");
                AppPaths paths = PathsOf(root);
                SnapshotService service = new SnapshotService(paths);

                SnapshotInfo info = await service.CreateAsync(
                    Path.Combine(root, ".minecraft"), "1.20.1", "装 mod 前", CancellationToken.None);

                Assert.Contains("saves", info.Items);
                Assert.Contains("config", info.Items);
                Assert.Contains("options.txt", info.Items);
                Assert.True(info.FileCount >= 3, "应至少备份 3 个文件，实际 " + info.FileCount + "，items=" + string.Join(",", info.Items));
                Assert.True(info.SizeBytes > 0);

                string snapshotDir = Path.Combine(paths.SnapshotDirectory, info.Id);
                Assert.True(File.Exists(Path.Combine(snapshotDir, "saves", "world", "level.dat")));
                Assert.True(File.Exists(Path.Combine(snapshotDir, "options.txt")));
                Assert.True(File.Exists(Path.Combine(snapshotDir, SnapshotService.MetadataFileName)));
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public async Task Falls_back_to_minecraft_root_for_non_isolated_versions()
        {
            string root = NewRoot();
            try
            {
                // 非隔离：存档直接在 .minecraft 根
                Write(Path.Combine(root, ".minecraft", "saves", "w", "level.dat"), "x");
                Directory.CreateDirectory(Path.Combine(root, ".minecraft", "versions", "1.20.1"));

                SnapshotService service = new SnapshotService(PathsOf(root));
                SnapshotInfo info = await service.CreateAsync(
                    Path.Combine(root, ".minecraft"), "1.20.1", "", CancellationToken.None);

                Assert.Contains("saves", info.Items);
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public async Task Throws_when_there_is_nothing_to_back_up()
        {
            string root = NewRoot();
            try
            {
                Directory.CreateDirectory(Path.Combine(root, ".minecraft", "versions", "1.20.1"));
                SnapshotService service = new SnapshotService(PathsOf(root));

                InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    service.CreateAsync(Path.Combine(root, ".minecraft"), "1.20.1", "", CancellationToken.None));

                Assert.Contains("没有可备份的内容", error.Message);
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public async Task Restore_replaces_content_and_keeps_a_safety_snapshot()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "1.20.1");
                SnapshotService service = new SnapshotService(PathsOf(root));
                string mc = Path.Combine(root, ".minecraft");

                SnapshotInfo good = await service.CreateAsync(mc, "1.20.1", "好状态", CancellationToken.None);

                // 把存档改坏
                Write(Path.Combine(mc, "versions", "1.20.1", "saves", "world", "level.dat"), "broken");

                await service.RestoreAsync(good, mc, CancellationToken.None);

                string restored = File.ReadAllText(
                    Path.Combine(mc, "versions", "1.20.1", "saves", "world", "level.dat"));
                Assert.Equal("level-1", restored);

                IReadOnlyList<SnapshotInfo> all = await service.ListAsync(CancellationToken.None);
                Assert.Contains(all, item => item.Note.Contains("回滚前自动备份"));
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public async Task Restore_refuses_when_safety_backup_fails_and_preserves_current_data()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "1.20.1");
                AppPaths paths = PathsOf(root);
                SnapshotService service = new SnapshotService(paths);
                string mc = Path.Combine(root, ".minecraft");
                string instance = Path.Combine(mc, "versions", "1.20.1");
                SnapshotInfo snapshot = await service.CreateAsync(mc, "1.20.1", "旧状态", CancellationToken.None);

                Write(Path.Combine(instance, "saves", "world", "level.dat"), "current world");
                Write(Path.Combine(instance, "config", "mod.toml"), "current config");
                string options = Path.Combine(instance, "options.txt");
                Write(options, "current options");
                Directory.CreateDirectory(Path.Combine(instance, "saves", "empty-world"));
                var originalFiles = Directory.GetFiles(instance, "*", SearchOption.AllDirectories)
                    .ToDictionary(path => path, File.ReadAllBytes);
                string[] originalDirectories = Directory.GetDirectories(instance, "*", SearchOption.AllDirectories)
                    .OrderBy(path => path).ToArray();
                string[] snapshots = Directory.GetDirectories(paths.SnapshotDirectory).OrderBy(path => path).ToArray();

                Exception? error;
                // 允许删除以复现旧实现的数据覆盖，但禁止备份读取这个最后复制的文件。
                using (new FileStream(options, FileMode.Open, FileAccess.Read, FileShare.Delete))
                {
                    error = await Record.ExceptionAsync(() => service.RestoreAsync(snapshot, mc, CancellationToken.None));
                }

                Assert.Multiple(
                    () => Assert.IsType<IOException>(error),
                    () => Assert.Equal(originalDirectories,
                        Directory.GetDirectories(instance, "*", SearchOption.AllDirectories).OrderBy(path => path).ToArray()),
                    () => Assert.Equal(originalFiles.Keys.OrderBy(path => path),
                        Directory.GetFiles(instance, "*", SearchOption.AllDirectories).OrderBy(path => path)),
                    () =>
                    {
                        foreach (var file in originalFiles)
                            Assert.Equal(file.Value, File.ReadAllBytes(file.Key));
                    },
                    () => Assert.Equal(snapshots, Directory.GetDirectories(paths.SnapshotDirectory).OrderBy(path => path).ToArray()));
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public async Task Restore_without_current_content_does_not_require_a_safety_backup()
        {
            string root = NewRoot();
            try
            {
                AppPaths paths = PathsOf(root);
                SnapshotService service = new SnapshotService(paths);
                string mc = Path.Combine(root, ".minecraft");
                Directory.CreateDirectory(Path.Combine(mc, "versions", "1.20.1"));
                Write(Path.Combine(mc, "saves", "world", "level.dat"), "saved world");
                Write(Path.Combine(mc, "config", "mod.toml"), "saved config");
                Write(Path.Combine(mc, "options.txt"), "saved options");
                var originalFiles = Directory.GetFiles(mc, "*", SearchOption.AllDirectories)
                    .ToDictionary(path => path, File.ReadAllBytes);
                SnapshotInfo snapshot = await service.CreateAsync(mc, "1.20.1", "非隔离实例", CancellationToken.None);
                Directory.Delete(Path.Combine(mc, "saves"), true);
                Directory.Delete(Path.Combine(mc, "config"), true);
                File.Delete(Path.Combine(mc, "options.txt"));

                await service.RestoreAsync(snapshot, mc, CancellationToken.None);

                foreach (var file in originalFiles)
                    Assert.Equal(file.Value, File.ReadAllBytes(file.Key));
                Assert.Single(Directory.GetDirectories(paths.SnapshotDirectory));
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public async Task Restore_refuses_to_fall_back_when_the_instance_is_gone()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "1.20.1");
                SnapshotService service = new SnapshotService(PathsOf(root));
                string mc = Path.Combine(root, ".minecraft");

                SnapshotInfo snapshot = await service.CreateAsync(
                    mc, "1.20.1", "实例还在时", CancellationToken.None);

                Directory.Delete(Path.Combine(mc, "versions", "1.20.1"), true);

                InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    service.RestoreAsync(snapshot, mc, CancellationToken.None));

                Assert.Contains("实例目录不存在", error.Message);
                Assert.False(Directory.Exists(Path.Combine(mc, "saves")));
            }
            finally
            {
                TryDelete(root);
            }
        }

        [Fact]
        public async Task List_is_newest_first_and_delete_removes_it()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "1.20.1");
                SnapshotService service = new SnapshotService(PathsOf(root));
                string mc = Path.Combine(root, ".minecraft");

                SnapshotInfo first = await service.CreateAsync(mc, "1.20.1", "一号", CancellationToken.None);
                await Task.Delay(1100); // 快照 id 精确到秒
                SnapshotInfo second = await service.CreateAsync(mc, "1.20.1", "二号", CancellationToken.None);

                IReadOnlyList<SnapshotInfo> list = await service.ListAsync(CancellationToken.None);
                Assert.Equal(2, list.Count);
                Assert.Equal(second.Id, list[0].Id);
                Assert.Equal(first.Id, list[1].Id);

                await service.DeleteAsync(first.Id, CancellationToken.None);
                list = await service.ListAsync(CancellationToken.None);
                Assert.Single(list);
                Assert.Equal(second.Id, list[0].Id);
            }
            finally
            {
                TryDelete(root);
            }
        }

        private sealed class SingleThreadContext : SynchronizationContext
        {
            public readonly BlockingCollection<Action> Queue = new();
            public override void Post(SendOrPostCallback callback, object? state)
                => Queue.Add(() => callback(state));
        }

        [Fact]
        public async Task Create_returns_to_the_ui_while_copy_is_paused()
        {
            string root = NewRoot();
            using var release = new ManualResetEventSlim();
            var ui = new SingleThreadContext();
            try
            {
                CreateIsolatedInstance(root, "Pack");
                var service = new SnapshotService(PathsOf(root));
                int uiThread = Thread.CurrentThread.ManagedThreadId;
                int copied = 0;
                bool responsive = false;
                Task<SnapshotInfo>? creation = null;
                service.FileCopied = _ =>
                {
                    if (Interlocked.Increment(ref copied) != 1) return;
                    ui.Post(_ => responsive = creation != null && !creation.IsCompleted && copied == 1, null);
                    // 同步旧实现不能等自己放行，否则测试会死锁。
                    if (Thread.CurrentThread.ManagedThreadId != uiThread)
                        release.Wait();
                };

                var previous = SynchronizationContext.Current;
                SynchronizationContext.SetSynchronizationContext(ui);
                try
                {
                    creation = service.CreateAsync(Path.Combine(root, ".minecraft"), "Pack", "", CancellationToken.None);
                    Assert.True(ui.Queue.TryTake(out var work, TimeSpan.FromSeconds(30)), "复制回调未投递工作");
                    work!();
                }
                finally
                {
                    release.Set();
                    SynchronizationContext.SetSynchronizationContext(previous);
                }
                Assert.Equal(3, (await creation).FileCount);
                Assert.True(responsive, "复制暂停期间，调用线程应已返回并能处理投递的工作。");
            }
            finally
            {
                ui.Queue.Dispose();
                TryDelete(root);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Cancelling_first_copy_preserves_instance_and_published_snapshot(bool restoring)
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "Pack");
                var paths = PathsOf(root);
                var service = new SnapshotService(paths);
                string mc = Path.Combine(root, ".minecraft");
                var good = await service.CreateAsync(mc, "Pack", "原快照", CancellationToken.None);
                Write(Path.Combine(mc, "versions", "Pack", "saves", "world", "level.dat"), "new world");
                var before = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
                    .ToDictionary(path => path, File.ReadAllBytes);
                using var cancel = new CancellationTokenSource();
                int copied = 0;
                service.FileCopied = _ => { copied++; cancel.Cancel(); };

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => restoring
                    ? service.RestoreAsync(good, mc, cancel.Token)
                    : service.CreateAsync(mc, "Pack", "取消", cancel.Token));

                Assert.Equal(1, copied);
                Assert.Equal(good.Id, Assert.Single(await service.ListAsync(CancellationToken.None)).Id);
                Assert.Single(Directory.GetDirectories(paths.SnapshotDirectory));
                Assert.Equal(before.Keys.OrderBy(p => p), Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(p => p));
                foreach (var file in before)
                    Assert.Equal(file.Value, File.ReadAllBytes(file.Key));
            }
            finally { TryDelete(root); }
        }

        [Fact]
        public async Task Precancelled_create_does_not_create_snapshot_root()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "Pack");
                var paths = PathsOf(root);
                var service = new SnapshotService(paths);
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                    service.CreateAsync(Path.Combine(root, ".minecraft"), "Pack", "", new CancellationToken(true)));
                Assert.False(Directory.Exists(paths.SnapshotDirectory));
                Assert.Empty(await service.ListAsync(CancellationToken.None));
            }
            finally { TryDelete(root); }
        }

        [Fact]
        public async Task Precancelled_list_and_delete_leave_snapshot_intact()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "Pack");
                var service = new SnapshotService(PathsOf(root));
                var good = await service.CreateAsync(Path.Combine(root, ".minecraft"), "Pack", "", CancellationToken.None);
                var cancelled = new CancellationToken(true);
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.DeleteAsync(good.Id, cancelled));
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ListAsync(cancelled));
                Assert.Equal(good.Id, Assert.Single(await service.ListAsync(CancellationToken.None)).Id);
            }
            finally { TryDelete(root); }
        }

        [Fact]
        public async Task List_excludes_pending_copy_and_failed_deletion()
        {
            string root = NewRoot();
            using var release = new ManualResetEventSlim();
            try
            {
                CreateIsolatedInstance(root, "Pack");
                var paths = PathsOf(root);
                var service = new SnapshotService(paths);
                var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                service.FileCopied = _ =>
                {
                    if (entered.TrySetResult(true)) release.Wait();
                };
                var creation = service.CreateAsync(Path.Combine(root, ".minecraft"), "Pack", "", CancellationToken.None);
                IReadOnlyList<SnapshotInfo> pending;
                try
                {
                    await Task.WhenAny(entered.Task, creation);
                    pending = await service.ListAsync(CancellationToken.None);
                }
                finally { release.Set(); }
                var snapshot = await creation;
                Assert.Empty(pending);
                Assert.Equal(snapshot.Id, Assert.Single(await service.ListAsync(CancellationToken.None)).Id);
                string target = Path.Combine(paths.SnapshotDirectory, snapshot.Id);
                using (File.OpenRead(Path.Combine(target, "options.txt")))
                {
                    await Assert.ThrowsAnyAsync<IOException>(() => service.DeleteAsync(snapshot.Id, CancellationToken.None));
                    Assert.False(File.Exists(Path.Combine(target, SnapshotService.MetadataFileName)));
                    Assert.Empty(await service.ListAsync(CancellationToken.None));
                }
            }
            finally { TryDelete(root); }
        }

        [Fact]
        public async Task Restore_finishes_all_items_if_cancelled_after_overwrite_starts()
        {
            string root = NewRoot();
            try
            {
                CreateIsolatedInstance(root, "Pack");
                var service = new SnapshotService(PathsOf(root));
                string mc = Path.Combine(root, ".minecraft");
                var good = await service.CreateAsync(mc, "Pack", "", CancellationToken.None);
                var files = Directory.GetFiles(mc, "*", SearchOption.AllDirectories).ToDictionary(p => p, File.ReadAllBytes);
                foreach (string file in files.Keys) Write(file, "current");
                using var cancel = new CancellationTokenSource();
                service.FileCopied = target => { if (files.ContainsKey(target)) cancel.Cancel(); };
                await service.RestoreAsync(good, mc, cancel.Token);
                Assert.True(cancel.IsCancellationRequested);
                foreach (var file in files) Assert.Equal(file.Value, File.ReadAllBytes(file.Key));
                Assert.Equal(2, (await service.ListAsync(CancellationToken.None)).Count);
            }
            finally { TryDelete(root); }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
