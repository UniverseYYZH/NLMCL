using System;
using System.Collections.Generic;
using NLMCL.Abstractions;
using NLMCL.App.ViewModels;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLMCL.Core.Mods;
using Xunit;

namespace NLMCL.Tests
{
    public sealed class ModDependencyTests
    {
        [Fact]
        public async Task Mod_with_missing_dependency_is_flagged()
        {
            string dir = NewDirectory();

            WriteJar(Path.Combine(dir, "shooting-star.jar"), "shooting_star_demo_multi",
                ("fabric-api", "*"), ("rimulib", "^1.2.2"), ("minecraft", "1.21.1"), ("java", ">=17"),
                ("fabricloader", ">=0.15.0"));

            ModManager manager = new ModManager();
            var mods = await manager.ListAsync(dir, CancellationToken.None);

            var entry = mods.Single();
            Assert.True(entry.HasMissingDependencies);
            Assert.Contains("fabric-api", entry.MissingDependencies);
            Assert.Contains("rimulib", entry.MissingDependencies);

            // 游戏/Java/加载器本身不该算缺失
            Assert.DoesNotContain("minecraft", entry.MissingDependencies);
            Assert.DoesNotContain("java", entry.MissingDependencies);
            Assert.DoesNotContain("fabricloader", entry.MissingDependencies);
        }

        [Fact]
        public async Task Dependency_present_in_mods_folder_is_not_flagged()
        {
            string dir = NewDirectory();

            WriteJar(Path.Combine(dir, "shooting-star.jar"), "shooting_star_demo_multi",
                ("fabric-api", "*"), ("rimulib", "^1.2.2"));
            WriteJar(Path.Combine(dir, "fabric-api.jar"), "fabric-api", ("minecraft", "*"));
            WriteJar(Path.Combine(dir, "rimulib.jar"), "rimulib", ("minecraft", "*"));

            var mods = await new ModManager().ListAsync(dir, CancellationToken.None);

            Assert.All(mods, mod => Assert.False(mod.HasMissingDependencies));
        }

        [Fact]
        public async Task Disabled_dependency_does_not_count_as_installed()
        {
            string dir = NewDirectory();

            WriteJar(Path.Combine(dir, "shooting-star.jar"), "shooting_star_demo_multi", ("rimulib", "*"));
            WriteJar(Path.Combine(dir, "rimulib.jar.disabled"), "rimulib", ("minecraft", "*"));

            var mods = await new ModManager().ListAsync(dir, CancellationToken.None);

            var star = mods.Single(item => item.FileName.StartsWith("shooting-star", StringComparison.Ordinal));
            Assert.Contains("rimulib", star.MissingDependencies);
        }

        [Theory]
        [InlineData("cycle", "安装完成")]
        [InlineData("unknown", "来源无法唯一确认")]
        [InlineData("forge", "没有兼容")]
        [InlineData("failure", "下载失败")]
        [InlineData("cancel", "已取消")]
        public async Task Repair_checks_the_installed_jars_and_reports_unresolved_dependencies(string mode, string expected)
        {
            string root = NewDirectory();
            try
            {
                string dir = Directory.CreateDirectory(Path.Combine(root, "mods")).FullName;
                string missing = mode == "unknown" ? "unknown-lib" : "fabric-api";
                WriteJar(Path.Combine(dir, "demo.jar"), "demo", (missing, "*"));
                var source = new Source(mode);
                var vm = new ModsViewModel(new ModManager(), catalog: source, installer: source, dialogs: source);
                vm.SetInstance(dir, "Pack", "1.21.1", "fabric");
                var entry = Assert.Single(vm.Mods);
                Assert.Contains(missing, entry.MissingDependencies);
                await vm.InstallMissingAsync(entry);
                Assert.False(vm.IsBusy);
                Assert.Contains(expected, vm.StatusText);
                if (mode == "cycle")
                {
                    Assert.Equal(new[] { "child.jar", "fabric-api.jar" }, source.Installed);
                    Assert.Contains("child.jar", source.Preview);
                    Assert.Contains("fabric-api.jar", source.Preview);
                    Assert.Equal(3, vm.Mods.Count);
                    Assert.All(vm.Mods, mod => Assert.False(mod.HasMissingDependencies));
                }
                else
                {
                    Assert.Empty(source.Installed);
                    Assert.Contains(missing, Assert.Single(vm.Mods).MissingDependencies);
                    if (mode != "cancel")
                    {
                        Assert.Contains("demo", vm.StatusText);
                        Assert.Contains(missing, vm.StatusText);
                        Assert.Contains("1.21.1", vm.StatusText);
                    }
                }
            }
            finally { Directory.Delete(root, true); }
        }

        private sealed class Source(string mode) : IResourceCatalog, IResourceInstaller, IDialogService
        {
            public readonly List<string> Installed = new List<string>();
            public string Preview = string.Empty;
            public bool Confirm(string title, string message)
            {
                Preview = message;
                return mode != "cancel";
            }
            public string? Prompt(string title, string message, string initialValue) => null;
            public Task<IReadOnlyList<ResourceSummary>> SearchAsync(ResourceQuery query, CancellationToken token)
                => throw new NotSupportedException();
            public Task<IReadOnlyList<ResourceFile>> GetFilesAsync(string projectId, ResourceKind kind,
                string? gameVersion, string? loader, CancellationToken token)
            {
                Assert.Equal("1.21.1", gameVersion);
                Assert.Equal("fabric", loader);
                Assert.Contains(projectId, new[] { "P7dR8mSH", "child" });
                bool api = projectId == "P7dR8mSH";
                var next = new ResourceDependency(api ? "child" : "P7dR8mSH", null, "required");
                var file = new ResourceFile(api ? "fabric-api.jar" : "child.jar", "https://example.invalid/file", 1,
                    "1", new[] { "1.21.1" }, mode == "forge" ? "forge" : "fabric", dependencies: new[] { next });
                return Task.FromResult<IReadOnlyList<ResourceFile>>(new[] { file });
            }
            public Task<string> InstallAsync(ResourceFile file, ResourceKind kind, string minecraftDirectory,
                string versionFolder, CancellationToken token)
            {
                Assert.Contains(file.Name, Preview);
                if (mode == "failure") throw new IOException("下载失败");
                string path = Path.Combine(minecraftDirectory, "mods", file.Name);
                WriteJar(path, Path.GetFileNameWithoutExtension(file.Name), ("minecraft", "*"));
                Installed.Add(file.Name);
                return Task.FromResult(path);
            }
        }

        private static string NewDirectory()
        {
            string dir = Path.Combine(Path.GetTempPath(), "nlmcl-moddep-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void WriteJar(string path, string id, params (string Id, string Version)[] depends)
        {
            string dependsJson = string.Join(",", depends.Select(
                item => "\"" + item.Id + "\":\"" + item.Version + "\""));

            string json = "{\"schemaVersion\":1,\"id\":\"" + id + "\",\"name\":\"" + id
                + "\",\"version\":\"1.0.0\",\"depends\":{" + dependsJson + "}}";

            using (FileStream stream = File.Create(path))
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                ZipArchiveEntry entry = archive.CreateEntry("fabric.mod.json");
                using (StreamWriter writer = new StreamWriter(entry.Open()))
                {
                    writer.Write(json);
                }
            }
        }
    }
}
