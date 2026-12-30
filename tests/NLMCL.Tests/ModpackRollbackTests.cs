using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLMCL.Abstractions;
using NLMCL.App.ViewModels;
using NLMCL.Core;
using Xunit;

namespace NLMCL.Tests
{
    public sealed class ModpackRollbackTests : IDisposable
    {
        private readonly string root = TestSupport.CreateTemporaryDirectory("nlmcl-pack-target-");
        private string A => Path.Combine(root, "A");
        private string B => Path.Combine(root, "B");
        private static string Pack(string directory, string name = "Pack") => Path.Combine(directory, "versions", name);
        private readonly Services services = new();
        private readonly MainViewModel vm;
        private readonly ResourceViewModel resource;

        public ModpackRollbackTests()
        {
            foreach (var path in new[] { Pack(A), Pack(B), Pack(A, "Result"), Pack(B, "Other") })
                Directory.CreateDirectory(path);
            resource = new ResourceViewModel(new TestSupport.NoopResourceCatalog(), new TestSupport.NoopResourceInstaller(),
                filePicker: services, modpackInstaller: services, javaLocator: new TestSupport.NoopJavaLocator());
            vm = TestSupport.CreateMain(services, new AppPaths(root, portable: true), dialogs: services,
                resource: resource, filePicker: services, versionManager: services, modpackUpdates: services,
                modpackInstaller: services, fileDownloader: services, instancePackages: services);
            vm.GameDirectories.Add(A);
            vm.GameDirectories.Add(B);
            vm.SelectedGameDirectory = A;
        }

        public void Dispose() => Directory.Delete(root, true);

        private VersionItem Select(string directory, string name = "Pack")
        {
            var item = vm.Versions.Single(v => v.InstancePath == Pack(directory, name));
            vm.SelectVersion(item);
            return item;
        }

        private void AssertSelected(string directory, string name = "Pack")
        {
            Assert.Equal(directory, vm.CurrentGameDirectory);
            Assert.Equal(directory, vm.SelectedVersion?.GameDirectory);
            Assert.Equal(Pack(directory, name), vm.SelectedVersion?.InstancePath);
            Assert.Same(vm.SelectedVersion, Assert.Single(vm.Versions, v => v.IsSelected));
        }

        private async Task Pause(Task operation)
        {
            Assert.True(await Task.WhenAny(services.Entered.Task, operation) == services.Entered.Task, vm.StatusText);
        }

        [Fact]
        public async Task Declining_confirmation_does_not_restore_the_instance()
        {
            await vm.RefreshAsync();
            Select(A);
            await vm.BackupModpackAsync();
            Assert.True(vm.HasModpackBackup);
            services.ConfirmResult = false;
            await vm.RollbackModpackUpdateAsync();
            Assert.Empty(services.Restores);
            Assert.Contains("已取消回滚", vm.ModpackUpdateMessage);
            Assert.False(vm.IsModpackUpdateBusy);
        }

        [Fact]
        public async Task Same_named_instances_do_not_share_modpack_backup_state()
        {
            await vm.RefreshAsync();
            Select(A);
            await vm.BackupModpackAsync();
            Assert.True(vm.HasModpackBackup);
            // 列表绑定先改变选择，尚未读取新实例清单时也不能沿用上一个备份。
            vm.SelectedVersion = vm.Versions.Single(v => v.InstancePath == Pack(B));
            Assert.False(vm.HasModpackBackup);
            await vm.RollbackModpackUpdateAsync();
            Assert.Empty(services.Restores);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Success_reselects_refreshed_B_and_uses_its_own_backup(bool rollback)
        {
            await vm.RefreshAsync();
            Assert.Equal(A, vm.Versions.First(v => v.FolderName == "Pack").GameDirectory);
            var original = Select(B);
            if (rollback)
            {
                await vm.BackupModpackAsync();
                await vm.RollbackModpackUpdateAsync();
                Assert.Equal((Pack(B), Pack(B) + ".zip"), Assert.Single(services.Restores));
            }
            else
            {
                await vm.CheckModpackUpdateAsync();
                await vm.ApplyModpackUpdateAsync();
                Assert.Equal(Pack(B), Assert.Single(services.Updates));
            }
            Assert.Equal(Pack(B), Assert.Single(services.Backups));
            AssertSelected(B);
            Assert.NotSame(original, vm.SelectedVersion);
            Assert.Equal(!rollback, vm.HasModpackBackup);
            Assert.Contains(rollback ? "已回滚" : "已更新", vm.ModpackUpdateMessage);
        }

        [Theory]
        [InlineData("restore")]
        [InlineData("backup")]
        [InlineData("update")]
        [InlineData("update-error")]
        [InlineData("download")]
        [InlineData("missing")]
        [InlineData("mismatch")]
        [InlineData("download-error")]
        public async Task Switching_during_operation_keeps_B_state_and_A_target(string stage)
        {
            await vm.RefreshAsync();
            Select(B);
            await vm.BackupModpackAsync();
            Select(A);
            Assert.False(vm.HasModpackBackup);
            bool rollback = stage == "restore";
            services.Stage = stage;
            if (rollback) await vm.BackupModpackAsync();
            else await vm.CheckModpackUpdateAsync();
            Task operation = rollback ? vm.RollbackModpackUpdateAsync() : vm.ApplyModpackUpdateAsync();
            await Pause(operation);
            Select(B);
            Assert.True(vm.HasModpackBackup);
            string message = vm.ModpackUpdateMessage;
            string status = vm.StatusText;
            Assert.Contains(Pack(B), message);
            services.Release.SetResult(true);
            await operation;
            Assert.False(vm.IsModpackUpdateBusy);
            AssertSelected(B);
            Assert.True(vm.HasModpackBackup);
            Assert.Equal(message, vm.ModpackUpdateMessage);
            Assert.Equal(status, vm.StatusText);
            Assert.False(File.Exists(Path.Combine(Pack(B), "updated")));
            Assert.False(File.Exists(Path.Combine(Pack(B), "restored")));
            if (rollback)
            {
                Assert.Equal((Pack(A), Pack(A) + ".zip"), Assert.Single(services.Restores));
                Assert.Equal(Pack(A), File.ReadAllText(Path.Combine(Pack(A), "restored")));
            }
            else
            {
                Assert.Equal(Pack(A), services.Checked);
                Assert.Equal("https://example.invalid/A", services.Downloaded);
                if (stage == "missing" || stage == "mismatch" || stage == "download-error")
                {
                    Assert.Empty(services.Updates);
                    Assert.Equal(Pack(B), Assert.Single(services.Backups));
                }
                else
                {
                    Assert.Equal(Pack(A), services.Backups.Last());
                    Assert.Equal(Pack(A), Assert.Single(services.Updates));
                    Assert.Equal(stage != "update-error", File.Exists(Path.Combine(Pack(A), "updated")));
                }
            }
            await vm.RollbackModpackUpdateAsync();
            Assert.Equal((Pack(B), Pack(B) + ".zip"), services.Restores.Last());
        }

        [Theory]
        [InlineData("rename", false)]
        [InlineData("copy", false)]
        [InlineData("import", false)]
        [InlineData("external", false)]
        [InlineData("rename", true)]
        [InlineData("copy", true)]
        [InlineData("import", true)]
        [InlineData("external", true)]
        [InlineData("read", true)]
        public async Task Completed_instance_uses_install_directory_and_respects_switch(string kind, bool change)
        {
            await vm.RefreshAsync();
            Select(B);
            vm.ActivateResourceTab();
            services.Stage = kind;
            string? eventPath = null;
            resource.ModpackImported += (_, path) => eventPath = path;
            Task operation = kind switch
            {
                "rename" => vm.RenameVersionAsync(),
                "copy" => vm.CopyVersionAsync(),
                "import" => vm.ImportInstanceAsync(),
                _ => resource.ImportModpackAsync()
            };
            await Pause(operation);
            if (change)
            {
                Select(A);
                vm.ActivateResourceTab();
            }
            services.Release.SetResult(true);
            await operation;
            Assert.Equal(Pack(B, "Result"), services.Created);
            if (kind == "external" || kind == "read")
                Assert.Equal(services.Created, eventPath);
            Assert.Contains(vm.Versions, v => v.InstancePath == services.Created);
            AssertSelected(change ? A : B, change ? "Pack" : "Result");
        }

        private sealed class Services : IVersionCatalog, IModpackInstaller, IModpackUpdateService,
            IFileDownloader, IInstancePackageService, IVersionManager, IDialogService, IFilePicker
        {
            public string Stage = "";
            public bool ConfirmResult = true;
            public string? Checked, Downloaded, Created;
            public readonly List<string> Backups = new(), Updates = new();
            public readonly List<(string Target, string Archive)> Restores = new();
            public readonly TaskCompletionSource<bool> Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public readonly TaskCompletionSource<bool> Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private Task Gate(string stage)
            {
                if (Stage != stage) return Task.CompletedTask;
                Entered.TrySetResult(true);
                return Release.Task;
            }

            public Task<IReadOnlyList<MinecraftVersion>> GetInstalledAsync(string dir, CancellationToken token) =>
                Task.FromResult<IReadOnlyList<MinecraftVersion>>(Directory.GetDirectories(Path.Combine(dir, "versions"))
                    .OrderBy(path => path).Select(path => new MinecraftVersion(Path.GetFileName(path),
                        Path.GetFileName(path), VersionKind.Release, null, hasClientJar: true)).ToList());

            public Task<ModpackManifest?> ReadAsync(string path, CancellationToken token) =>
                Task.FromResult<ModpackManifest?>(new ModpackManifest { Name = path, LastBackup = path + ".zip" });

            public Task<ModpackUpdateInfo?> CheckAsync(string path, CancellationToken token) => throw new NotSupportedException();
            public Task<ModpackUpdateCheckResult> CheckDetailedAsync(string path, CancellationToken token)
            {
                Checked = path;
                string hash = Stage == "missing" ? "" : Stage == "mismatch" ? new string('0', 40)
                    : "a9993e364706816aba3e25717850c26c9cd0d89d";
                return Task.FromResult(ModpackUpdateCheckResult.Available(new ModpackUpdateInfo(
                    new ModpackManifest(), "2", "2", "https://example.invalid/" + Directory.GetParent(path)!.Parent!.Name,
                    "file.mrpack", null, hash)));
            }

            public async Task<string> BackupAsync(string path, CancellationToken token)
            {
                Backups.Add(path);
                await Gate("backup");
                File.WriteAllText(path + ".zip", path);
                return path + ".zip";
            }

            public async Task DownloadAsync(string url, string path, CancellationToken token)
            {
                Downloaded = url;
                await Gate(Stage == "missing" || Stage == "mismatch" || Stage == "download-error" ? Stage : "download");
                if (Stage == "download-error") throw new IOException("download error");
                File.WriteAllBytes(path, new byte[] { 97, 98, 99 });
            }
            public Task DownloadAsync(string url, string path, IProgress<double>? progress, CancellationToken token)
                => DownloadAsync(url, path, token);
            public Task<string> GetStringAsync(string url, CancellationToken token) => throw new NotSupportedException();

            public async Task UpdateAsync(string file, string path, IProgress<InstallProgress>? progress, CancellationToken token)
            {
                Updates.Add(path);
                await Gate(Stage == "update-error" ? Stage : "update");
                if (Stage == "update-error") throw new IOException("update error");
                File.WriteAllText(Path.Combine(path, "updated"), file);
            }
            public async Task RestoreAsync(string archive, string path, CancellationToken token)
            {
                Restores.Add((path, archive));
                await Gate("restore");
                File.WriteAllText(Path.Combine(path, "restored"), File.ReadAllText(archive));
                File.Delete(archive);
            }

            public bool Confirm(string title, string message) => ConfirmResult;
            public string? Prompt(string title, string message, string? initialValue = null) => "Result";
            public string? PickFile(string title, string filter) => "pack.zip";
            public bool IsNameAvailable(string dir, string name, string? ignoreFolder = null) => !Directory.Exists(Pack(dir, name));
            public Task DeleteAsync(string dir, string folder, CancellationToken token) => throw new NotSupportedException();
            public async Task RenameAsync(string dir, string folder, string name, CancellationToken token)
            {
                await Gate("rename");
                Directory.Move(Pack(dir, folder), Created = Pack(dir, name));
            }
            private async Task<string> Create(string stage, string versions, string name)
            {
                await Gate(stage);
                Directory.CreateDirectory(Created = Path.Combine(versions, name));
                return name;
            }
            public Task<string> CopyAsync(string dir, string folder, string name, CancellationToken token)
                => Create("copy", Path.Combine(dir, "versions"), name);
            public Task<string> ExportAsync(string path, string zip, CancellationToken token) => throw new NotSupportedException();
            public async Task<string> ImportAsync(string zip, string versions, CancellationToken token)
                => Path.Combine(versions, await Create("import", versions, "Result"));
            async Task<ModpackInfo> IModpackInstaller.ReadAsync(string path, CancellationToken token)
            {
                await Gate("read");
                return new ModpackInfo("Result", "1", "1.21.1", ModpackLoader.Fabric, "0.16.10", 1);
            }
            public Task<string> InstallAsync(string file, string dir, string java, IProgress<InstallProgress>? progress, CancellationToken token)
                => Create("external", Path.Combine(dir, "versions"), "Result");
        }
    }
}
