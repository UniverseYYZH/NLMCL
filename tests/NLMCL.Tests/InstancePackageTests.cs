using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NLMCL.Core.Instances;
using Xunit;

namespace NLMCL.Tests
{
    public sealed class InstancePackageTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "nlmcl-instance-package-" + Guid.NewGuid().ToString("N").Substring(0, 8));

        [Fact]
        public async Task Import_rejects_empty_package_without_creating_instance()
        {
            string zip = Path.Combine(_root, "empty.zip");
            Directory.CreateDirectory(Path.Combine(_root, "versions"));
            using (ZipFile.Open(zip, ZipArchiveMode.Create)) { }
            await AssertImportRejectedAndCleanAsync(zip);
        }

        [Fact]
        public async Task Import_rejects_package_without_version_json_without_creating_instance()
        {
            string zip = CreateImportZip("missing", includeJson: false);
            await AssertImportRejectedAndCleanAsync(zip);
        }

        [Fact]
        public async Task Import_rejects_malformed_version_json_without_creating_instance()
        {
            string zip = CreateImportZip("bad", includeJson: true, json: "{bad");
            await AssertImportRejectedAndCleanAsync(zip);
        }

        [Fact]
        public async Task Import_cancellation_cleans_staging_and_final_paths()
        {
            string zip = CreateImportZip("cancel", includeJson: true);
            string versions = Directory.CreateDirectory(Path.Combine(_root, "versions")).FullName;
            using var cts = new CancellationTokenSource();
            var service = new InstancePackageService();
            int extracted = 0;
            bool published = false;
            service.ImportEntryExtracted = () =>
            {
                extracted++;
                published = Directory.GetFileSystemEntries(versions).Length != 0;
                cts.Cancel();
            };
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.ImportAsync(zip, versions, cts.Token));
            Assert.Equal(1, extracted);
            AssertClean(versions, zip);
            Assert.False(published);
        }

        [Fact]
        public async Task Import_rejects_invalid_path_without_leaving_extracted_content()
        {
            string zip = Path.Combine(_root, "evil-import.zip");
            Directory.CreateDirectory(_root);
            using (ZipArchive archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                WriteEntry(archive, "nlmcl-package.json", "{\"format\":1,\"name\":\"evil\",\"sourceFolder\":\"evil\"}");
                WriteEntry(archive, "mods/test.jar", "jar");
                archive.CreateEntry("../outside.txt");
            }
            await AssertImportRejectedAndCleanAsync(zip);
        }

        [Fact]
        public async Task Import_publishes_complete_instance_and_preserves_existing_instance_on_conflict()
        {
            string zip = CreateImportZip("Pack", true, "{\"id\":\"original\"}");
            string versions = Path.Combine(_root, "versions");
            var service = new InstancePackageService();
            foreach (string name in new[] { "Pack", "Pack-imported" })
            {
                string result = await service.ImportAsync(zip, versions);
                Assert.Equal(Path.Combine(versions, name), result);
                Assert.Equal(name, JObject.Parse(File.ReadAllText(Path.Combine(result, name + ".json"))).Value<string>("id"));
                string mod = Path.Combine(result, "mods", "test.jar");
                Assert.Equal("jar", File.ReadAllText(mod));
                if (name == "Pack") File.WriteAllText(mod, "player");
            }
            Assert.Equal("player", File.ReadAllText(Path.Combine(versions, "Pack", "mods", "test.jar")));
            Assert.Equal(2, Directory.GetFileSystemEntries(versions).Length);
            Assert.Equal(2, Directory.GetFileSystemEntries(_root).Length);
        }

        private string CreateImportZip(string name, bool includeJson, string? json = null)
        {
            Directory.CreateDirectory(_root);
            string zip = Path.Combine(_root, name + ".zip");
            using (ZipArchive archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                WriteEntry(archive, "nlmcl-package.json", "{\"format\":1,\"name\":\"" + name + "\",\"sourceFolder\":\"" + name + "\"}");
                if (includeJson) WriteEntry(archive, name + ".json", json ?? "{\"id\":\"" + name + "\"}");
                WriteEntry(archive, "mods/test.jar", "jar");
            }
            return zip;
        }

        private async Task AssertImportRejectedAndCleanAsync(string zip)
        {
            string versions = Directory.CreateDirectory(Path.Combine(_root, "versions")).FullName;
            Exception? error = await Record.ExceptionAsync(() =>
                new InstancePackageService().ImportAsync(zip, versions, CancellationToken.None));
            Assert.Multiple(() => Assert.IsType<InvalidDataException>(error), () => AssertClean(versions, zip));
        }

        private void AssertClean(string versions, string zip)
        {
            Assert.Empty(Directory.GetFileSystemEntries(versions));
            Assert.True(File.Exists(zip));
            Assert.Equal(2, Directory.GetFileSystemEntries(_root).Length);
        }

        private static void WriteEntry(ZipArchive archive, string name, string content)
        {
            using var writer = new StreamWriter(archive.CreateEntry(name).Open());
            writer.Write(content);
        }

        [Fact]
        public async Task Export_and_import_preserve_files_and_rewrite_the_version_id()
        {
            string instance = Path.Combine(_root, "versions", "my-instance");
            Directory.CreateDirectory(Path.Combine(instance, "mods"));
            Directory.CreateDirectory(Path.Combine(instance, "logs"));
            Directory.CreateDirectory(Path.Combine(instance, "crash-reports"));
            File.WriteAllText(Path.Combine(instance, "my-instance.json"), "{\"id\":\"my-instance\",\"inheritsFrom\":\"1.21.1\"}");
            File.WriteAllText(Path.Combine(instance, "mods", "test.jar"), "jar");
            File.WriteAllText(Path.Combine(instance, "logs", "latest.log"), "secret");
            File.WriteAllText(Path.Combine(instance, "crash-reports", "crash.txt"), "secret");

            string zip = Path.Combine(_root, "out", "instance.zip");
            var service = new InstancePackageService();
            await service.ExportAsync(instance, zip, CancellationToken.None);

            using (ZipArchive archive = ZipFile.OpenRead(zip))
            {
                Assert.Contains(archive.Entries, entry => entry.FullName == "nlmcl-package.json");
                Assert.Contains(archive.Entries, entry => entry.FullName == "mods/test.jar");
                Assert.DoesNotContain(archive.Entries, entry => entry.FullName.StartsWith("logs/", StringComparison.Ordinal));
                Assert.DoesNotContain(archive.Entries, entry => entry.FullName.StartsWith("crash-reports/", StringComparison.Ordinal));
            }

            string versions = Path.Combine(_root, "imported", "versions");
            Directory.CreateDirectory(Path.Combine(versions, "my-instance"));
            string imported = await service.ImportAsync(zip, versions, CancellationToken.None);

            Assert.Equal("my-instance-imported", Path.GetFileName(imported));
            Assert.True(File.Exists(Path.Combine(imported, "mods", "test.jar")));
            JObject json = JObject.Parse(File.ReadAllText(Path.Combine(imported, "my-instance-imported.json")));
            Assert.Equal("my-instance-imported", (string?)json["id"]);
            Assert.False(File.Exists(Path.Combine(imported, "my-instance.json")));
            Assert.False(Directory.Exists(Path.Combine(imported, "logs")));
        }

        [Fact]
        public async Task Restore_replaces_the_instance_with_the_backup_contents()
        {
            string instance = Path.Combine(_root, "versions", "my-instance");
            Directory.CreateDirectory(Path.Combine(instance, "mods"));
            File.WriteAllText(Path.Combine(instance, "my-instance.json"), "{\"id\":\"my-instance\"}");
            File.WriteAllText(Path.Combine(instance, "mods", "test.jar"), "old");

            string zip = Path.Combine(_root, "backup.zip");
            var service = new InstancePackageService();
            await service.ExportAsync(instance, zip, CancellationToken.None);

            File.WriteAllText(Path.Combine(instance, "mods", "test.jar"), "new");
            File.WriteAllText(Path.Combine(instance, "mods", "added-later.jar"), "added");

            await service.RestoreAsync(zip, instance, CancellationToken.None);

            Assert.Equal("old", File.ReadAllText(Path.Combine(instance, "mods", "test.jar")));
            Assert.False(File.Exists(Path.Combine(instance, "mods", "added-later.jar")));
            JObject json = JObject.Parse(File.ReadAllText(Path.Combine(instance, "my-instance.json")));
            Assert.Equal("my-instance", (string?)json["id"]);
            Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(instance)!, "my-instance.nlmcl-restore-*"));
            Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(instance)!, "my-instance.nlmcl-rollback-*"));
        }

        [Fact]
        public async Task Restore_rejects_an_empty_backup_and_preserves_the_instance()
        {
            Directory.CreateDirectory(_root);
            string zip = Path.Combine(_root, "backup.zip");
            using (ZipFile.Open(zip, ZipArchiveMode.Create)) { }

            await AssertRejectedRestorePreservesInstanceAsync(zip);
        }

        [Fact]
        public async Task Restore_rejects_a_backup_without_version_json_and_preserves_the_instance()
        {
            Directory.CreateDirectory(_root);
            string zip = Path.Combine(_root, "backup.zip");
            using (ZipArchive archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                using (var writer = new StreamWriter(archive.CreateEntry("nlmcl-package.json").Open()))
                {
                    writer.Write("{\"format\":1,\"name\":\"my-instance\",\"sourceFolder\":\"my-instance\"}");
                }
                using (var writer = new StreamWriter(archive.CreateEntry("mods/test.jar").Open()))
                {
                    writer.Write("backup mod");
                }
            }

            await AssertRejectedRestorePreservesInstanceAsync(zip);
        }

        private async Task AssertRejectedRestorePreservesInstanceAsync(string zip)
        {
            string versions = Path.Combine(_root, "versions");
            string instance = Path.Combine(versions, "my-instance");
            string json = Path.Combine(instance, "my-instance.json");
            string mod = Path.Combine(instance, "mods", "test.jar");
            const string originalJson = "{\"id\":\"my-instance\",\"inheritsFrom\":\"1.21.1\"}";
            Directory.CreateDirectory(Path.Combine(instance, "mods"));
            File.WriteAllText(json, originalJson);
            File.WriteAllText(mod, "original mod");

            var service = new InstancePackageService();
            Exception? error = await Record.ExceptionAsync(() =>
                service.RestoreAsync(zip, instance, CancellationToken.None));

            Assert.Multiple(
                () => Assert.IsType<InvalidDataException>(error),
                () => Assert.True(Directory.Exists(instance), instance),
                () => Assert.NotEmpty(Directory.GetFileSystemEntries(instance)),
                () => Assert.Equal(originalJson, File.Exists(json) ? File.ReadAllText(json) : null),
                () => Assert.Equal("original mod", File.Exists(mod) ? File.ReadAllText(mod) : null),
                () => Assert.Empty(Directory.GetDirectories(versions, "my-instance.nlmcl-restore-*")),
                () => Assert.Empty(Directory.GetDirectories(versions, "my-instance.nlmcl-rollback-*")));
        }

        [Fact]
        public async Task Import_rejects_entries_that_escape_the_instance_directory()
        {
            string zip = Path.Combine(_root, "evil.zip");
            Directory.CreateDirectory(_root);
            using (ZipArchive archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                ZipArchiveEntry manifest = archive.CreateEntry("nlmcl-package.json");
                using (var writer = new StreamWriter(manifest.Open()))
                {
                    writer.Write("{\"format\":1,\"name\":\"evil\",\"sourceFolder\":\"evil\"}");
                }

                archive.CreateEntry("../outside.txt");
            }

            var service = new InstancePackageService();
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                service.ImportAsync(zip, Path.Combine(_root, "versions"), CancellationToken.None));
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_root))
                {
                    Directory.Delete(_root, recursive: true);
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
