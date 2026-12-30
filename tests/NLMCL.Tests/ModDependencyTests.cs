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

        [Theory]
        [InlineData("forge", "mandatory=true")]
        [InlineData("neoforge", "type='required'")]
        public async Task Toml_reports_only_client_requirements_and_repairs_known_projects(string loader, string required)
        {
            string root = NewDirectory();
            try
            {
                string dir = Directory.CreateDirectory(Path.Combine(root, "mods")).FullName;
                void Jar(string id, string extra = "")
                {
                    using var zip = ZipFile.Open(Path.Combine(dir, id + ".jar"), ZipArchiveMode.Create);
                    var path = loader == "forge" ? "META-INF/mods.toml" : "META-INF/neoforge.mods.toml";
                    using var writer = new StreamWriter(zip.CreateEntry(path).Open());
                    writer.WriteLine("[[mods]]\nmodId='" + id + "'\ndisplayName=\"" + id + "\"\n" + extra);
                }
                string Block(string id, string flags) =>
                    "[[dependencies.demo]]\nmodId='" + id + "' # comment\n" + flags + "\n";
                Jar("present");
                Jar("demo", "description='''\n" + Block("example", required) + "'''\n"
                    + string.Concat(new[] { "minecraft", "java", "forge", "neoforge", "loader", "javafml",
                        "present", "architectury", "architectury" }.Select(id => Block(id, required)))
                    + Block("server", required + "\nside='SERVER'")
                    + Block("optional", "mandatory=false") + Block("extra", "type='optional'")
                    + Block("conflict", "type='incompatible'")
                    + "[[dependencies.other]]\nmodId='foreign'\n" + required);
                var source = new Source(loader);
                var vm = new ModsViewModel(new ModManager(), catalog: source, installer: source, dialogs: source);
                vm.SetInstance(dir, "Pack", "1.21.1", loader);
                var demo = vm.Mods.Single(m => m.ModId == "demo");
                Assert.Equal(loader, demo.Loader);
                Assert.Equal(new[] { "architectury" }, demo.MissingDependencies);
                await vm.InstallMissingAsync(demo);
                Assert.Equal(new[] { "architectury.jar" }, source.Installed);
                Assert.All(vm.Mods, m => Assert.False(m.HasMissingDependencies));

                Jar("another", "[[dependencies.another]]\nmodId='private_lib'\n" + required);
                await vm.RefreshAsync();
                await vm.InstallMissingAsync(vm.Mods.Single(m => m.ModId == "another"));
                foreach (string hint in new[] { "another", "private_lib", loader, "1.21.1", "导入资源" })
                    Assert.Contains(hint, vm.StatusText);
                Assert.Equal(1, source.Lookups);
                Assert.Single(source.Installed);
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public async Task Switching_instance_during_resolution_prevents_confirmation_and_install()
        {
            string root = NewDirectory();
            try
            {
                string dir = Directory.CreateDirectory(Path.Combine(root, "mods")).FullName;
                string other = Directory.CreateDirectory(Path.Combine(root, "other", "mods")).FullName;
                WriteJar(Path.Combine(dir, "demo.jar"), "demo", ("architectury", "*"));
                var source = new Source("fabric");
                var vm = new ModsViewModel(new ModManager(), catalog: source, installer: source, dialogs: source);
                vm.SetInstance(dir, "Pack", "1.21.1", "fabric");
                source.OnLookup = () => vm.SetInstance(other, "Other", "1.21.1", "fabric");
                await vm.InstallMissingAsync(Assert.Single(vm.Mods));
                Assert.Equal("Other", vm.InstanceText);
                Assert.Empty(source.Preview);
                Assert.Empty(source.Installed);
                Assert.Empty(vm.Mods);
                Assert.False(vm.IsBusy);
            }
            finally { Directory.Delete(root, true); }
        }

        private sealed class Source(string mode) : IResourceCatalog, IResourceInstaller, IDialogService
        {
            public Action? OnLookup;
            public int Lookups;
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
                Lookups++;
                OnLookup?.Invoke();
                Assert.Equal("1.21.1", gameVersion);
                if (projectId == "lhGA9TYQ")
                {
                    Assert.Equal(mode, loader);
                    return Task.FromResult<IReadOnlyList<ResourceFile>>(new[]
                    {
                        new ResourceFile("architectury.jar", "https://example.invalid/file", 1, "1",
                            new[] { "1.21.1" }, mode)
                    });
                }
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
                if (file.Name == "architectury.jar" && mode != "fabric")
                {
                    using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
                    string metadata = mode == "forge" ? "META-INF/mods.toml" : "META-INF/neoforge.mods.toml";
                    using var writer = new StreamWriter(zip.CreateEntry(metadata).Open());
                    writer.WriteLine("[[mods]]\nmodId=\"architectury\"");
                }
                else WriteJar(path, Path.GetFileNameWithoutExtension(file.Name), ("minecraft", "*"));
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
