using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NLMCL.Abstractions;
using NLMCL.App.ViewModels;
using NLMCL.Core;
using Xunit;

namespace NLMCL.Tests
{
    public sealed class ResourceInstallCommandTests
    {
        [Fact]
        public void Install_command_exists_for_the_view()
        {
            ResourceViewModel vm = new ResourceViewModel(new StubCatalog(), new StubInstaller());

            // XAML 里绑的是 InstallCommand；为 null 的话按钮点了不会有任何反应
            Assert.NotNull(vm.InstallCommand);
        }

        [Fact]
        public async Task Executing_install_downloads_the_first_matching_file()
        {
            StubInstaller installer = new StubInstaller();
            ResourceViewModel vm = new ResourceViewModel(new StubCatalog(), installer);

            vm.MinecraftDirectory = @"C:\Temp\roaming\.minecraft";
            vm.VersionFolder = "1.21.1";

            ResourceSummary item = new ResourceSummary(
                "238222", "jei", "JEI", "desc", null, null, 10, ResourceKind.Mod);

            await vm.InstallAsync(item);

            Assert.Equal(1, installer.Calls);
            Assert.Contains("已安装", vm.StatusText);
        }

        [Fact]
        public async Task Rejects_a_downloaded_file_with_a_wrong_sha1()
        {
            string root = Path.Combine(Path.GetTempPath(), "nlmcl-res-" + Guid.NewGuid().ToString("N"));
            try
            {
                ResourceViewModel vm = new ResourceViewModel(
                    new ShaCatalog(),
                    new StubInstaller(),
                    fileDownloader: new WritingDownloader());

                vm.MinecraftDirectory = root;
                vm.VersionFolder = "1.21.1";

                ResourceSummary item = new ResourceSummary(
                    "238222", "jei", "JEI", "desc", null, null, 10, ResourceKind.Mod);

                await vm.InstallAsync(item);

                Assert.Contains("校验失败", vm.StatusText);
                Assert.False(File.Exists(
                    Path.Combine(root, "versions", "1.21.1", "mods", "jei.jar")));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        [Fact]
        public async Task Installs_required_dependencies_before_the_selected_mod()
        {
            DependencyCatalog catalog = new DependencyCatalog();
            StubInstaller installer = new StubInstaller();
            ResourceViewModel vm = new ResourceViewModel(catalog, installer)
            {
                MinecraftDirectory = @"C:\Temp\roaming\.minecraft",
                VersionFolder = "1.21.1"
            };

            ResourceSummary item = new ResourceSummary(
                "root", "root", "Root Mod", "desc", null, null, 10, ResourceKind.Mod);

            await vm.InstallAsync(item);

            Assert.Equal(2, installer.Calls);
            Assert.Contains("fabric-api", catalog.RequestedProjectIds);
            Assert.Contains("已安装", vm.StatusText);
        }

        [Fact]
        public void Dependency_selection_prefers_the_newest_matching_version_and_honors_a_pinned_id()
        {
            ResourceFile older = new ResourceFile(
                "fabric-api-old.jar", "https://example.com/old.jar", 50, "0.1",
                new[] { "1.21.1" }, "fabric", versionId: "old",
                publishedAt: new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
            ResourceFile newer = new ResourceFile(
                "fabric-api-new.jar", "https://example.com/new.jar", 60, "0.2",
                new[] { "1.21.1" }, "fabric", versionId: "new",
                publishedAt: new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero));

            ResourceFile? latest = ResourceViewModel.SelectDependencyFile(
                new[] { older, newer },
                new ResourceDependency("fabric-api", null, "required"),
                "1.21.1",
                "fabric");
            Assert.Same(newer, latest);

            ResourceFile? pinned = ResourceViewModel.SelectDependencyFile(
                new[] { older, newer },
                new ResourceDependency("fabric-api", "old", "required"),
                "1.21.1",
                "fabric");
            Assert.Same(older, pinned);
        }

        [Theory]
        [InlineData("1.20.1", "fabric")]
        [InlineData("1.21.1", "forge")]
        public void Incompatible_dependency_is_never_selected_even_when_pinned(string game, string loader)
        {
            var file = new ResourceFile("bad.jar", "https://example.org/bad", 1, "1",
                new[] { game }, loader, versionId: "pinned");
            Assert.Null(ResourceViewModel.SelectDependencyFile(new[] { file },
                new ResourceDependency("dep", "pinned", "required"), "1.21.1", "fabric"));
        }

        private sealed class DependencyCatalog : IResourceCatalog
        {
            public List<string> RequestedProjectIds { get; } = new List<string>();

            public Task<IReadOnlyList<ResourceSummary>> SearchAsync(
                ResourceQuery query, CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<ResourceSummary>>(Array.Empty<ResourceSummary>());

            public Task<IReadOnlyList<ResourceFile>> GetFilesAsync(
                string projectId, ResourceKind kind, string? gameVersion, string? loader,
                CancellationToken cancellationToken)
            {
                RequestedProjectIds.Add(projectId);

                if (projectId == "root")
                {
                    return Task.FromResult<IReadOnlyList<ResourceFile>>(new[]
                    {
                        new ResourceFile(
                            "root.jar", "https://example.com/root.jar", 100, "1", new[] { "1.21.1" }, "fabric",
                            dependencies: new[] { new ResourceDependency("fabric-api", null, "required") })
                    });
                }

                return Task.FromResult<IReadOnlyList<ResourceFile>>(new[]
                {
                    new ResourceFile(
                        "fabric-api.jar", "https://example.com/fabric-api.jar", 50, "1",
                        new[] { "1.21.1" }, "fabric")
                });
            }
        }

        private sealed class ShaCatalog : IResourceCatalog
        {
            public Task<IReadOnlyList<ResourceSummary>> SearchAsync(
                ResourceQuery query, CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<ResourceSummary>>(Array.Empty<ResourceSummary>());

            public Task<IReadOnlyList<ResourceFile>> GetFilesAsync(
                string projectId, ResourceKind kind, string? gameVersion, string? loader,
                CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<ResourceFile>>(new[]
                {
                    new ResourceFile(
                        "jei.jar", "https://example.com/jei.jar", 5, "1",
                        new[] { "1.21.1" }, "fabric",
                        "0000000000000000000000000000000000000000")
                });
        }

        private sealed class WritingDownloader : IFileDownloader
        {
            public Task DownloadAsync(string url, string targetPath, CancellationToken cancellationToken)
                => DownloadAsync(url, targetPath, null, cancellationToken);

            public Task DownloadAsync(
                string url, string targetPath, IProgress<double>? progress, CancellationToken cancellationToken)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
                File.WriteAllText(targetPath, "not-the-expected-content", Encoding.UTF8);
                progress?.Report(1);
                return Task.CompletedTask;
            }

            public Task<string> GetStringAsync(string url, CancellationToken cancellationToken)
                => Task.FromResult(string.Empty);
        }

        private sealed class StubCatalog : IResourceCatalog
        {
            public Task<IReadOnlyList<ResourceSummary>> SearchAsync(
                ResourceQuery query, CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<ResourceSummary>>(Array.Empty<ResourceSummary>());

            public Task<IReadOnlyList<ResourceFile>> GetFilesAsync(
                string projectId, ResourceKind kind, string? gameVersion, string? loader,
                CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<ResourceFile>>(new[]
                {
                    new ResourceFile("jei.jar", "https://example.com/jei.jar", 100, "1", new[] { "1.21.1" }, "fabric")
                });
        }

        private sealed class StubInstaller : IResourceInstaller
        {
            public int Calls { get; private set; }

            public Task<string> InstallAsync(
                ResourceFile file, ResourceKind kind, string minecraftDirectory, string versionFolder,
                CancellationToken cancellationToken)
            {
                Calls++;
                return Task.FromResult(minecraftDirectory + "/" + file.Name);
            }
        }
    }
}