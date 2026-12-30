using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NLMCL.Core.Versions;
using Xunit;

namespace NLMCL.Tests
{
    /// <summary>实例管理：重命名、复制、删除、名字校验。</summary>
    public class VersionManagerTests
    {
        private static string NewMinecraft()
        {
            string root = Path.Combine(Path.GetTempPath(), "nlmcl-vm-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "versions"));
            return root;
        }

        private static void CreateInstance(string mc, string name, string extraFile = "options.txt")
        {
            string dir = Path.Combine(mc, "versions", name);
            Directory.CreateDirectory(Path.Combine(dir, "mods"));
            File.WriteAllText(
                Path.Combine(dir, name + ".json"),
                @"{ ""id"": """ + name + @""", ""inheritsFrom"": ""1.20.1"" }");
            File.WriteAllText(Path.Combine(dir, extraFile), "data");
            File.WriteAllText(Path.Combine(dir, "mods", "a.jar"), "jar");
        }

        [Fact]
        public async Task Rename_moves_folder_and_updates_id()
        {
            string mc = NewMinecraft();

            try
            {
                CreateInstance(mc, "Old");

                await new VersionManager().RenameAsync(mc, "Old", "New", CancellationToken.None);

                string target = Path.Combine(mc, "versions", "New");
                Assert.True(Directory.Exists(target));
                Assert.False(Directory.Exists(Path.Combine(mc, "versions", "Old")));
                Assert.True(File.Exists(Path.Combine(target, "mods", "a.jar")));

                string json = File.ReadAllText(Path.Combine(target, "New.json"));
                Assert.Contains("\"New\"", json);
                Assert.Equal("New", JObject.Parse(json).Value<string>("id"));
                Assert.Equal("1.20.1", JObject.Parse(json).Value<string>("inheritsFrom"));
                Assert.Equal("jar", File.ReadAllText(Path.Combine(target, "mods", "a.jar")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(target, "options.txt")));
                Assert.False(File.Exists(Path.Combine(target, "Old.json")));
            }
            finally
            {
                Directory.Delete(mc, true);
            }
        }

        [Fact]
        public async Task Copy_creates_independent_instance()
        {
            string mc = NewMinecraft();

            try
            {
                CreateInstance(mc, "Src");
                string source = Path.Combine(mc, "versions", "Src");
                var before = ReadFiles(source);

                string created = await new VersionManager()
                    .CopyAsync(mc, "Src", "Copy", CancellationToken.None);

                Assert.Equal("Copy", created);

                string target = Path.Combine(mc, "versions", "Copy");
                Assert.True(File.Exists(Path.Combine(target, "options.txt")));
                Assert.True(File.Exists(Path.Combine(target, "mods", "a.jar")));
                Assert.True(Directory.Exists(Path.Combine(mc, "versions", "Src")));
                Assert.Contains("\"Copy\"", File.ReadAllText(Path.Combine(target, "Copy.json")));
                Assert.Equal("Copy", JObject.Parse(File.ReadAllText(Path.Combine(target, "Copy.json"))).Value<string>("id"));
                Assert.False(File.Exists(Path.Combine(target, "Src.json")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(target, "options.txt")));
                Assert.Equal("jar", File.ReadAllText(Path.Combine(target, "mods", "a.jar")));
                File.WriteAllText(Path.Combine(target, "mods", "a.jar"), "changed");
                Assert.Equal(before, ReadFiles(source));
            }
            finally
            {
                Directory.Delete(mc, true);
            }
        }

        private static string[] ReadFiles(string root) =>
            Directory.GetFiles(root, "*", SearchOption.AllDirectories)
                .OrderBy(path => path)
                .Select(path => path.Substring(root.Length) + ":" + Convert.ToBase64String(File.ReadAllBytes(path)))
                .ToArray();

        [Theory]
        [InlineData(true, "missing")]
        [InlineData(false, "missing")]
        [InlineData(true, "malformed")]
        [InlineData(false, "malformed")]
        [InlineData(true, "readonly")]
        [InlineData(false, "readonly")]
        [InlineData(true, "conflict")]
        [InlineData(false, "conflict")]
        [InlineData(false, "locked")]
        public async Task Failure_preserves_source_and_leaves_no_partial_instance(bool rename, string failure)
        {
            string mc = NewMinecraft();
            try
            {
                CreateInstance(mc, "Old");
                string source = Path.Combine(mc, "versions", "Old");
                string json = Path.Combine(source, "Old.json");
                if (failure == "missing") File.Delete(json);
                if (failure == "conflict") File.WriteAllText(Path.Combine(source, "New.json"), "keep me");
                if (failure == "malformed") File.WriteAllText(json, "{broken");
                // 只读文件可以随目录移动，但在新 JSON 写完后无法删除。
                if (failure == "readonly") File.SetAttributes(json, FileAttributes.ReadOnly);
                var files = ReadFiles(mc);
                var directories = Directory.GetDirectories(mc, "*", SearchOption.AllDirectories).OrderBy(p => p).ToArray();
                var manager = new VersionManager();
                Exception? error;
                using (failure == "locked"
                    ? File.Open(Path.Combine(source, "mods", "a.jar"), FileMode.Open, FileAccess.Read, FileShare.None)
                    : null)
                {
                    error = await Record.ExceptionAsync(() => rename
                        ? manager.RenameAsync(mc, "Old", "New", CancellationToken.None)
                        : manager.CopyAsync(mc, "Old", "New", CancellationToken.None));
                }

                Assert.Multiple(
                    () => Assert.NotNull(error),
                    () => Assert.Equal(directories, Directory.GetDirectories(mc, "*", SearchOption.AllDirectories).OrderBy(p => p).ToArray()),
                    () => Assert.Equal(files, ReadFiles(mc)));
                if (failure == "missing" || failure == "malformed")
                    Assert.IsType<InvalidDataException>(error);
                else
                    Assert.True(error is IOException || error is UnauthorizedAccessException, error?.ToString());
            }
            finally
            {
                foreach (string file in Directory.GetFiles(mc, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(mc, true);
            }
        }

        [Fact]
        public async Task Delete_removes_whole_directory()
        {
            string mc = NewMinecraft();

            try
            {
                CreateInstance(mc, "Gone");

                await new VersionManager().DeleteAsync(mc, "Gone", CancellationToken.None);

                Assert.False(Directory.Exists(Path.Combine(mc, "versions", "Gone")));
            }
            finally
            {
                Directory.Delete(mc, true);
            }
        }

        [Fact]
        public void Name_validation_rejects_conflicts_and_bad_chars()
        {
            string mc = NewMinecraft();

            try
            {
                CreateInstance(mc, "Existing");
                VersionManager manager = new VersionManager();

                Assert.True(manager.IsNameAvailable(mc, "Fresh"));
                Assert.False(manager.IsNameAvailable(mc, "Existing"));
                Assert.False(manager.IsNameAvailable(mc, "bad/name"));
                Assert.False(manager.IsNameAvailable(mc, "   "));
                Assert.False(manager.IsNameAvailable(mc, "Existing", ignoreFolder: "Existing"));
            }
            finally
            {
                Directory.Delete(mc, true);
            }
        }

        [Fact]
        public void Cleanup_removes_only_strict_abandoned_copy_directories()
        {
            string mc = NewMinecraft();
            try
            {
                string valid = Path.Combine(mc, ".nlmcl-copy-0123456789abcdef0123456789abcdef");
                string keep = Path.Combine(mc, ".nlmcl-copy-not-a-guid");
                Directory.CreateDirectory(valid);
                Directory.CreateDirectory(keep);
                File.WriteAllText(Path.Combine(valid, "payload"), "partial");
                File.WriteAllText(keep + ".owner", Path.GetFileName(keep));
                Assert.Equal(0, VersionManager.CleanupAbandonedCopies(mc));
                Assert.True(Directory.Exists(valid));
                File.WriteAllText(valid + ".owner", Path.GetFileName(valid));
                using (File.Open(valid + ".owner", FileMode.Open, FileAccess.Write, FileShare.None))
                {
                    Assert.Equal(0, VersionManager.CleanupAbandonedCopies(mc));
                    Assert.Equal("partial", File.ReadAllText(Path.Combine(valid, "payload")));
                }
                string legacy = "~.nlmcl-copy-0123456789abcdef0123456789abcdef";
                CreateInstance(mc, legacy);

                Assert.Equal(1, VersionManager.CleanupAbandonedCopies(mc));
                Assert.False(Directory.Exists(valid));
                Assert.False(File.Exists(valid + ".owner"));
                Assert.Equal("data", File.ReadAllText(Path.Combine(mc, "versions", legacy, "options.txt")));
                Assert.True(Directory.Exists(keep));
                Assert.Equal(0, VersionManager.CleanupAbandonedCopies(mc));
            }
            finally
            {
                Directory.Delete(mc, true);
            }
        }
    }
}
