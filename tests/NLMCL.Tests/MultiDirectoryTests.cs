using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLMCL.Abstractions;
using NLMCL.App.ViewModels;
using NLMCL.Core.Versions;
using Xunit;

namespace NLMCL.Tests
{
    /// <summary>多目录：扫描全部目录，选中版本时切换活动目录。</summary>
    public sealed class MultiDirectoryTests
    {
        [Fact]
        public async Task Scans_all_directories_and_switches_active_directory()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-multi-" + Guid.NewGuid().ToString("N"));
            string first = System.IO.Path.Combine(root, "one");
            string second = System.IO.Path.Combine(root, "two");

            try
            {
                System.IO.Directory.CreateDirectory(first);
                System.IO.Directory.CreateDirectory(second);

                TestSupport.FakeAppSettings settings = new TestSupport.FakeAppSettings();
                settings.Current.GameDirectory = first;
                settings.Current.GameDirectories = new List<string> { first, second };

                MainViewModel vm = TestSupport.CreateMain(
                    new MultiCatalog(first, second),
                    new NLMCL.Core.AppPaths(root),
                    appSettings: settings);

                await vm.InitializeAsync();

                Assert.Equal(2, vm.Versions.Count);
                Assert.Equal(2, vm.GameDirectories.Count);
                Assert.Contains(vm.Versions, item => item.GameDirectory == first);
                Assert.Contains(vm.Versions, item => item.GameDirectory == second);

                VersionItem target = vm.Versions.First(item => item.GameDirectory == second);
                vm.SelectVersion(target);

                Assert.Equal(target.GameDirectory, vm.CurrentGameDirectory);
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Selecting_a_version_from_another_directory_persists_the_active_directory()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-select-version-" + Guid.NewGuid().ToString("N"));
            string first = System.IO.Path.Combine(root, "one");
            string second = System.IO.Path.Combine(root, "two");

            try
            {
                System.IO.Directory.CreateDirectory(first);
                System.IO.Directory.CreateDirectory(second);

                TestSupport.FakeAppSettings settings = new TestSupport.FakeAppSettings();
                settings.Current.GameDirectory = first;
                settings.Current.GameDirectories = new List<string> { first, second };

                MainViewModel vm = TestSupport.CreateMain(
                    new MultiCatalog(first, second),
                    new NLMCL.Core.AppPaths(root),
                    appSettings: settings);
                await vm.InitializeAsync();

                VersionItem target = vm.Versions.First(item =>
                    string.Equals(item.GameDirectory, second, StringComparison.OrdinalIgnoreCase));
                vm.SelectVersion(target);

                for (int i = 0; i < 50
                    && !string.Equals(settings.Current.GameDirectory, second, StringComparison.OrdinalIgnoreCase); i++)
                {
                    await Task.Delay(20);
                }

                Assert.Equal(second, vm.CurrentGameDirectory);
                Assert.Equal(second, settings.Current.GameDirectory);
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Selecting_a_known_directory_persists_the_active_directory()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-select-" + Guid.NewGuid().ToString("N"));
            string first = System.IO.Path.Combine(root, "one");
            string second = System.IO.Path.Combine(root, "two");

            try
            {
                System.IO.Directory.CreateDirectory(first);
                System.IO.Directory.CreateDirectory(second);

                TestSupport.FakeAppSettings settings = new TestSupport.FakeAppSettings();
                settings.Current.GameDirectory = first;
                settings.Current.GameDirectories = new List<string> { first, second };

                MainViewModel vm = TestSupport.CreateMain(
                    new MultiCatalog(first, second),
                    new NLMCL.Core.AppPaths(root),
                    appSettings: settings);
                await vm.InitializeAsync();

                vm.SelectedGameDirectory = second;

                for (int i = 0; i < 50
                    && !string.Equals(settings.Current.GameDirectory, second, StringComparison.OrdinalIgnoreCase); i++)
                {
                    await Task.Delay(20);
                }

                Assert.Equal(second, vm.CurrentGameDirectory);
                Assert.Equal(second, settings.Current.GameDirectory);
                Assert.Contains(second, settings.Current.GameDirectories);
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Removing_the_active_directory_falls_back_to_the_first_remaining()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-remove-" + Guid.NewGuid().ToString("N"));
            string first = System.IO.Path.Combine(root, "one");
            string second = System.IO.Path.Combine(root, "two");

            try
            {
                System.IO.Directory.CreateDirectory(first);
                System.IO.Directory.CreateDirectory(second);

                TestSupport.FakeAppSettings settings = new TestSupport.FakeAppSettings();
                settings.Current.GameDirectory = first;
                settings.Current.GameDirectories = new List<string> { first, second };

                MainViewModel vm = TestSupport.CreateMain(
                    new MultiCatalog(first, second),
                    new NLMCL.Core.AppPaths(root),
                    appSettings: settings);
                await vm.InitializeAsync();

                vm.SelectedGameDirectory = second;
                await vm.RemoveGameDirectoryAsync();

                Assert.Equal(new[] { first }, vm.GameDirectories);
                Assert.Equal(first, vm.CurrentGameDirectory);
                Assert.Equal(first, vm.SelectedGameDirectory);
                Assert.Equal(first, settings.Current.GameDirectory);
                Assert.Equal(new[] { first }, settings.Current.GameDirectories);
                Assert.DoesNotContain(vm.Versions, item =>
                    string.Equals(item.GameDirectory, second, StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Removing_a_directory_stored_with_a_trailing_separator_still_works()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-remove-normalized-" + Guid.NewGuid().ToString("N"));
            string first = System.IO.Path.Combine(root, "one");
            string second = System.IO.Path.Combine(root, "two");

            try
            {
                System.IO.Directory.CreateDirectory(first);
                System.IO.Directory.CreateDirectory(second);

                TestSupport.FakeAppSettings settings = new TestSupport.FakeAppSettings();
                settings.Current.GameDirectory = first;
                settings.Current.GameDirectories = new List<string> { first, second };

                MainViewModel vm = TestSupport.CreateMain(
                    new MultiCatalog(first, second),
                    new NLMCL.Core.AppPaths(root),
                    appSettings: settings);
                await vm.InitializeAsync();

                // 旧设置或手工编辑可能把目录写成带尾部分隔符的形式。
                vm.GameDirectories.Clear();
                vm.GameDirectories.Add(first + System.IO.Path.DirectorySeparatorChar);
                vm.GameDirectories.Add(second + System.IO.Path.DirectorySeparatorChar);
                vm.CurrentGameDirectory = second;

                await vm.RemoveGameDirectoryAsync();

                Assert.Equal(new[] { first }, vm.GameDirectories);
                Assert.Equal(first, vm.CurrentGameDirectory);
                Assert.Equal(first, vm.SelectedGameDirectory);
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Add_folder_button_uses_folder_picker()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-pick-" + Guid.NewGuid().ToString("N"));
            string picked = System.IO.Path.Combine(root, ".minecraft");

            try
            {
                System.IO.Directory.CreateDirectory(picked);

                TestSupport.FakeFolderPicker picker = new TestSupport.FakeFolderPicker
                {
                    Next = picked
                };

                MainViewModel vm = TestSupport.CreateMain(
                    new TestSupport.EmptyCatalog(),
                    new NLMCL.Core.AppPaths(root),
                    folderPicker: picker);

                await vm.InitializeAsync();
                await vm.AddGameDirectoryAsync();

                Assert.Contains(vm.GameDirectories, item =>
                    string.Equals(item, picked, StringComparison.OrdinalIgnoreCase));
                Assert.Equal(picked, vm.CurrentGameDirectory);
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Activating_resource_tab_rebinds_the_current_directory()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-resource-" + Guid.NewGuid().ToString("N"));
            string first = System.IO.Path.Combine(root, "one");
            string second = System.IO.Path.Combine(root, "two");

            try
            {
                System.IO.Directory.CreateDirectory(first);
                System.IO.Directory.CreateDirectory(second);

                TestSupport.FakeAppSettings settings = new TestSupport.FakeAppSettings();
                settings.Current.GameDirectory = first;
                settings.Current.GameDirectories = new List<string> { first, second };

                ResourceViewModel resource = new ResourceViewModel(
                    new TestSupport.NoopResourceCatalog(),
                    new TestSupport.NoopResourceInstaller());
                MainViewModel vm = TestSupport.CreateMain(
                    new MultiCatalog(first, second),
                    new NLMCL.Core.AppPaths(root),
                    appSettings: settings,
                    resource: resource);
                await vm.InitializeAsync();

                vm.CurrentGameDirectory = second;
                vm.ActivateResourceTab();

                Assert.Equal(second, resource.MinecraftDirectory);
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Initialize_keeps_the_saved_current_directory_when_scanning_multiple_directories()
        {
            string root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "nlmcl-multi-current-" + Guid.NewGuid().ToString("N"));
            string first = System.IO.Path.Combine(root, "one");
            string second = System.IO.Path.Combine(root, "two");

            try
            {
                System.IO.Directory.CreateDirectory(first);
                System.IO.Directory.CreateDirectory(second);

                TestSupport.FakeAppSettings settings = new TestSupport.FakeAppSettings();
                settings.Current.GameDirectory = second;
                settings.Current.GameDirectories = new List<string> { first, second };

                MainViewModel vm = TestSupport.CreateMain(
                    new MultiCatalog(first, second),
                    new NLMCL.Core.AppPaths(root),
                    appSettings: settings);

                await vm.InitializeAsync();

                Assert.Equal(second, vm.CurrentGameDirectory);
                Assert.NotNull(vm.SelectedVersion);
                Assert.Equal(second, vm.SelectedVersion!.GameDirectory);
            }
            finally
            {
                try
                {
                    System.IO.Directory.Delete(root, true);
                }
                catch (System.IO.IOException)
                {
                }
            }
        }

        [Fact]
        public async Task Manual_directory_switch_clears_selection_and_prevents_deleting_either_pack()
        {
            string root = TestSupport.CreateTemporaryDirectory("nlmcl-delete-switch-");
            string a = Path.Combine(root, "A");
            string b = Path.Combine(root, "B");
            string packA = Path.Combine(a, "versions", "Pack");
            string packB = Path.Combine(b, "versions", "Pack");
            Directory.CreateDirectory(packA);
            Directory.CreateDirectory(packB);
            string markerA = Path.Combine(packA, "a.txt");
            string markerB = Path.Combine(packB, "b.txt");
            File.WriteAllText(markerA, "original A");
            File.WriteAllText(markerB, "original B");

            var settings = new TestSupport.FakeAppSettings();
            settings.Current.GameDirectory = a;
            settings.Current.GameDirectories = new List<string> { a, b };
            MainViewModel vm = TestSupport.CreateMain(
                new PackCatalog(), new NLMCL.Core.AppPaths(root, portable: true),
                dialogs: new ConfirmDeletion(), appSettings: settings, versionManager: new VersionManager());
            await vm.InitializeAsync();
            Assert.Equal(a, vm.CurrentGameDirectory);
            Assert.Equal(packA, vm.SelectedVersion?.InstancePath);
            Assert.Contains(vm.Versions, item => item.InstancePath == packB);

            vm.SelectedGameDirectory = b;
            Assert.Equal(b, vm.CurrentGameDirectory);
            Assert.Null(vm.SelectedVersion);
            Assert.False(vm.HasSelection);
            await vm.DeleteVersionAsync();

            Assert.Multiple(
                () => Assert.True(Directory.Exists(packA), packA),
                () => Assert.True(Directory.Exists(packB), packB),
                () => Assert.Equal("original A", File.Exists(markerA) ? File.ReadAllText(markerA) : null),
                () => Assert.Equal("original B", File.Exists(markerB) ? File.ReadAllText(markerB) : null));

            VersionItem selectedB = vm.Versions.Single(item => item.InstancePath == packB);
            vm.SelectVersion(selectedB);
            Assert.Equal(b, vm.CurrentGameDirectory);
            Assert.Same(selectedB, vm.SelectedVersion);
            Assert.True(vm.HasSelection);

            await vm.DeleteVersionAsync();

            Assert.False(Directory.Exists(packB));
            Assert.True(Directory.Exists(packA));
            Assert.Equal("original A", File.ReadAllText(markerA));
        }

        private sealed class ConfirmDeletion : IDialogService
        {
            public bool Confirm(string title, string message) => true;
            public string? Prompt(string title, string message, string? initialValue = null) => null;
        }

        private sealed class PackCatalog : IVersionCatalog
        {
            public Task<IReadOnlyList<MinecraftVersion>> GetInstalledAsync(
                string minecraftDirectory, CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<MinecraftVersion>>(
                    Directory.Exists(Path.Combine(minecraftDirectory, "versions", "Pack"))
                        ? new[] { new MinecraftVersion("Pack", "Pack", VersionKind.Release, null) }
                        : Array.Empty<MinecraftVersion>());
        }

        private sealed class MultiCatalog : IVersionCatalog
        {
            private readonly string _first;
            private readonly string _second;

            public MultiCatalog(string first, string second)
            {
                _first = first;
                _second = second;
            }

            public Task<IReadOnlyList<MinecraftVersion>> GetInstalledAsync(
                string minecraftDirectory, CancellationToken cancellationToken)
            {
                string id = string.Equals(minecraftDirectory, _first, StringComparison.OrdinalIgnoreCase)
                    ? "1.20.1"
                    : "1.21.1";

                return Task.FromResult<IReadOnlyList<MinecraftVersion>>(new[]
                {
                    new MinecraftVersion(id, id, VersionKind.Release, DateTimeOffset.Now)
                });
            }
        }
    }
}
