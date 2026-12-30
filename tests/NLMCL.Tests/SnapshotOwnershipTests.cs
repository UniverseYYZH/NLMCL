using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NLMCL.Abstractions;
using NLMCL.App.ViewModels;
using NLMCL.Core;
using NLMCL.Core.Snapshots;
using Xunit;

namespace NLMCL.Tests
{
    public sealed class SnapshotOwnershipTests : IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "nlmcl-owner-" + Guid.NewGuid().ToString("N"));
        private readonly AppPaths paths;
        private readonly SnapshotService service;
        private readonly MainViewModel vm;
        private string A => Path.Combine(root, "A");
        private string B => Path.Combine(root, "B");

        public SnapshotOwnershipTests()
        {
            paths = new AppPaths(root, portable: true);
            service = new SnapshotService(paths);
            vm = TestSupport.CreateMain(new TestSupport.EmptyCatalog(), paths, snapshotService: service);
            foreach (string directory in new[] { A, B })
            {
                string instance = Path.Combine(directory, "versions", "Pack");
                Directory.CreateDirectory(Path.Combine(instance, "saves", "world"));
                Directory.CreateDirectory(Path.Combine(instance, "config"));
                File.WriteAllText(Path.Combine(instance, "saves", "world", "level.dat"), directory + " world");
                File.WriteAllText(Path.Combine(instance, "config", "test.toml"), directory + " config");
                File.WriteAllText(Path.Combine(instance, "options.txt"), directory + " options");
            }
            Select(A);
        }

        private void Select(string directory, string folder = "Pack") =>
            vm.SelectVersion(new VersionItem(new MinecraftVersion(folder, folder, VersionKind.Release, null), false, directory));

        private Task<SnapshotInfo> Save(string directory, string note = "manual") =>
            service.CreateAsync(directory, "Pack", note, CancellationToken.None);

        private string Metadata(SnapshotInfo info) =>
            Path.Combine(paths.SnapshotDirectory, info.Id, SnapshotService.MetadataFileName);

        private void MakeOlder(SnapshotInfo info, bool legacy = false)
        {
            JObject data = JObject.Parse(File.ReadAllText(Metadata(info)));
            data["createdAt"] = DateTimeOffset.Now.AddDays(-2).ToString("o");
            if (legacy) data.Remove("gameDirectory");
            File.WriteAllText(Metadata(info), data.ToString());
        }

        [Fact]
        public async Task Metadata_and_safety_backup_record_normalized_game_directory()
        {
            SnapshotInfo a = await Save(Path.Combine(A, ".") + Path.DirectorySeparatorChar);
            SnapshotInfo b = await Save(B);
            await service.RestoreAsync(a, A.ToLowerInvariant(), CancellationToken.None);
            var all = await service.ListAsync(CancellationToken.None);
            Assert.Equal(3, all.Count);
            foreach (SnapshotInfo item in all)
            {
                string expected = item.Id == b.Id ? B : A;
                Assert.Equal(expected, JObject.Parse(File.ReadAllText(Metadata(item))).Value<string>("gameDirectory"), true);
                Assert.Equal(expected + " options", File.ReadAllText(Path.Combine(paths.SnapshotDirectory, item.Id, "options.txt")));
            }
        }

        [Fact]
        public async Task Switching_directory_or_instance_refreshes_only_owned_snapshots()
        {
            SnapshotInfo a = await Save(A);
            SnapshotInfo b = await Save(B);
            await vm.OpenSnapshotsAsync();
            Assert.Equal(a.Id, Assert.Single(vm.Snapshots).Id);
            Assert.StartsWith("1 个", vm.SnapshotTotalText);
            vm.SelectedGameDirectory = B;
            Assert.Empty(vm.Snapshots);
            Select(B);
            await vm.SelectionSnapshotRefresh;
            Assert.Equal(b.Id, Assert.Single(vm.Snapshots).Id);
            Select(B, "Other");
            await vm.SelectionSnapshotRefresh;
            Assert.Empty(vm.Snapshots);
            Select(A);
            await vm.SelectionSnapshotRefresh;
            Assert.Equal(a.Id, Assert.Single(vm.Snapshots).Id);
        }

        [Fact]
        public async Task Cross_directory_restore_preserves_both_instances_and_snapshot_store()
        {
            SnapshotInfo a = await Save(A);
            await Save(B);
            var before = Directory.GetFiles(root, "*", SearchOption.AllDirectories).ToDictionary(p => p, File.ReadAllBytes);
            var error = await Record.ExceptionAsync(() => service.RestoreAsync(a, B, CancellationToken.None));
            Assert.Multiple(
                () => Assert.IsType<InvalidOperationException>(error),
                () => Assert.Equal(2, Directory.GetDirectories(paths.SnapshotDirectory).Length),
                () => Assert.All(before, file => Assert.Equal(file.Value, File.ReadAllBytes(file.Key))));
        }

        [Fact]
        public async Task Retention_preserves_older_auto_snapshots_in_other_directories()
        {
            SnapshotInfo b = await Save(B, "[自动] B");
            SnapshotInfo a = await Save(A, "[自动] A");
            MakeOlder(a);
            MakeOlder(b);
            vm.AutoSnapshotBeforeLaunch = true;
            vm.SnapshotRetention = 1;
            await vm.CreateAutoSnapshotAsync();
            Assert.True(File.Exists(Metadata(b)));
            Assert.False(File.Exists(Metadata(a)));
            Assert.Equal(2, Directory.GetDirectories(paths.SnapshotDirectory).Length);
        }

        [Fact]
        public async Task Clear_only_removes_current_directory_snapshots()
        {
            SnapshotInfo a = await Save(A);
            SnapshotInfo b = await Save(B);
            await vm.OpenSnapshotsAsync();
            await vm.ClearSnapshotsCommand.ExecuteAsync(null);
            Assert.False(File.Exists(Metadata(a)));
            Assert.True(File.Exists(Metadata(b)));
        }

        [Fact]
        public async Task Legacy_snapshots_are_unknown_and_excluded_from_restore_retention_and_clear()
        {
            SnapshotInfo old = await Save(A, "[自动] legacy");
            MakeOlder(old, legacy: true);
            SnapshotInfo legacy = Assert.Single(await service.ListAsync(CancellationToken.None));
            await vm.OpenSnapshotsAsync();
            Assert.Equal(old.Id, Assert.Single(vm.LegacySnapshots).Id);
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.RestoreAsync(old, A, CancellationToken.None));
            var error = await Record.ExceptionAsync(() => service.RestoreAsync(legacy, A, CancellationToken.None));
            Assert.Multiple(
                () => Assert.IsType<InvalidOperationException>(error),
                () => Assert.Single(Directory.GetDirectories(paths.SnapshotDirectory)),
                () => Assert.Empty(vm.Snapshots),
                () => Assert.Contains("旧版快照，来源未知", legacy.Summary));
            vm.AutoSnapshotBeforeLaunch = true;
            vm.SnapshotRetention = 1;
            await vm.CreateAutoSnapshotAsync();
            Assert.True(File.Exists(Metadata(old)));
            await vm.OpenSnapshotsAsync();
            await vm.ClearSnapshotsCommand.ExecuteAsync(null);
            Assert.True(File.Exists(Metadata(old)));
        }

        public void Dispose() => Directory.Delete(root, true);
    }
}
