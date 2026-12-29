using System;
using System.IO;
using NLMCL.Core.Installing;
using Xunit;

namespace NLMCL.Tests
{
    public sealed class ModpackRecoveryTests : IDisposable
    {
        private readonly string _root;

        public ModpackRecoveryTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "nlmcl-modpack-recovery-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "versions"));
        }

        [Fact]
        public void Restores_the_old_instance_when_the_swap_was_interrupted()
        {
            string versions = Path.Combine(_root, "versions");
            string old = Path.Combine(versions, $"~.nlmcl-old-{Guid.NewGuid():N}-Pack");
            Directory.CreateDirectory(old);
            File.WriteAllText(Path.Combine(old, "marker.txt"), "old");

            int recovered = ModpackInstaller.RecoverInterruptedUpdates(versions);

            Assert.Equal(1, recovered);
            Assert.True(Directory.Exists(Path.Combine(versions, "Pack")));
            Assert.True(File.Exists(Path.Combine(versions, "Pack", "marker.txt")));
            Assert.False(Directory.Exists(old));
        }

        [Fact]
        public void Removes_stale_old_and_staging_directories_when_the_instance_exists()
        {
            string versions = Path.Combine(_root, "versions");
            string instance = Path.Combine(versions, "Pack");
            Directory.CreateDirectory(instance);
            File.WriteAllText(Path.Combine(instance, "marker.txt"), "new");
            string old = Path.Combine(versions, $"~.nlmcl-old-{Guid.NewGuid():N}-Pack");
            string staging = Path.Combine(versions, $"~.nlmcl-staging-{Guid.NewGuid():N}-Pack");
            Directory.CreateDirectory(old);
            Directory.CreateDirectory(staging);

            int recovered = ModpackInstaller.RecoverInterruptedUpdates(versions);

            Assert.Equal(0, recovered);
            Assert.True(File.Exists(Path.Combine(instance, "marker.txt")));
            Assert.False(Directory.Exists(old));
            Assert.False(Directory.Exists(staging));
        }

        [Fact]
        public void Restores_the_complete_instance_name_even_when_it_contains_an_old_marker()
        {
            string versions = Path.Combine(_root, "versions");
            const string name = "Foo.nlmcl-old-0123456789abcdef0123456789abcdef";
            string old = Path.Combine(versions, $"~.nlmcl-old-{Guid.NewGuid():N}-{name}");
            Directory.CreateDirectory(old);
            File.WriteAllText(Path.Combine(old, "marker.txt"), "original");

            int recovered = ModpackInstaller.RecoverInterruptedUpdates(versions);

            Assert.Equal(1, recovered);
            Assert.Equal("original", File.ReadAllText(Path.Combine(versions, name, "marker.txt")));
            Assert.False(Directory.Exists(old));
            Assert.False(Directory.Exists(Path.Combine(versions, "Foo")));
        }

        [Theory]
        [InlineData("~.nlmcl-old-deadbeef-Pack")]
        [InlineData("~.nlmcl-staging-0123456789ABCDEF0123456789ABCDEF-Pack")]
        [InlineData("~.nlmcl-old-0123456789abcdef0123456789abcdef_Pack")]
        [InlineData("~.nlmcl-staging-0123456789abcdef0123456789abcdef-")]
        public void Ignores_malformed_swap_names(string name)
        {
            string versions = Path.Combine(_root, "versions");
            string directory = Path.Combine(versions, name);
            Directory.CreateDirectory(directory);

            Assert.Equal(0, ModpackInstaller.RecoverInterruptedUpdates(versions));
            Assert.True(Directory.Exists(directory));
        }

        [Theory]
        [InlineData("Foo.nlmcl-old-demo", false)]
        [InlineData("Foo.nlmcl-old-demo", true)]
        [InlineData("Foo.nlmcl-old-0123456789abcdef0123456789abcdef", false)]
        [InlineData("Foo.nlmcl-old-0123456789abcdef0123456789abcdef", true)]
        [InlineData("Foo.nlmcl-staging-demo", false)]
        [InlineData("Foo.nlmcl-staging-demo", true)]
        [InlineData("Foo.nlmcl-staging-0123456789abcdef0123456789abcdef", false)]
        [InlineData("Foo.nlmcl-staging-0123456789abcdef0123456789abcdef", true)]
        public void Recovery_preserves_legitimate_instances_with_swap_markers(
            string instanceName, bool fooExists)
        {
            string versions = Path.Combine(_root, "versions");
            string instance = Path.Combine(versions, instanceName);
            string foo = Path.Combine(versions, "Foo");
            string marker = Path.Combine(instance, "marker.txt");
            string fooMarker = Path.Combine(foo, "marker.txt");
            const string sentinel = "original instance data";
            const string fooSentinel = "original Foo data";
            Directory.CreateDirectory(instance);
            File.WriteAllText(Path.Combine(instance, instanceName + ".json"), "{\"id\":\"" + instanceName + "\"}");
            File.WriteAllText(marker, sentinel);
            if (fooExists)
            {
                Directory.CreateDirectory(foo);
                File.WriteAllText(Path.Combine(foo, "Foo.json"), "{\"id\":\"Foo\"}");
                File.WriteAllText(fooMarker, fooSentinel);
            }

            int recovered = ModpackInstaller.RecoverInterruptedUpdates(versions);

            Assert.Multiple(
                () =>
                {
                    Assert.True(Directory.Exists(instance), instanceName);
                    Assert.Equal(sentinel, File.ReadAllText(marker));
                },
                () =>
                {
                    Assert.Equal(fooExists, Directory.Exists(foo));
                    if (fooExists)
                    {
                        Assert.Equal(fooSentinel, File.ReadAllText(fooMarker));
                        Assert.Equal("{\"id\":\"Foo\"}", File.ReadAllText(Path.Combine(foo, "Foo.json")));
                    }
                },
                () => Assert.Equal(0, recovered));
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(_root, true);
            }
            catch (IOException)
            {
            }
        }
    }
}
