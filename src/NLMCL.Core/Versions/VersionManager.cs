using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NLMCL.Abstractions;

namespace NLMCL.Core.Versions
{
    /// <summary>
    /// 实例管理：重命名 / 复制 / 删除。
    ///
    /// 一个实例 = <c>versions/&lt;名字&gt;/</c> + 同名 <c>.json</c>。
    /// 改名时必须同时改 JSON 里的 <c>id</c>，否则 PCL 扫描出来的名字会和目录不一致。
    /// </summary>
    public sealed class VersionManager : IVersionManager
    {
        private static readonly char[] Forbidden = Path.GetInvalidFileNameChars();
        private const string CopyPrefix = ".nlmcl-copy-";
        private const string OwnerSuffix = ".owner";

        public Task RenameAsync(
            string minecraftDirectory, string folder, string newName, CancellationToken cancellationToken)
        {
            Validate(minecraftDirectory, folder, newName, ignoreFolder: folder);

            string versions = Path.Combine(minecraftDirectory, "versions");
            string source = Path.Combine(versions, folder);
            string target = Path.Combine(versions, newName);

            string json = PrepareJson(source, folder, newName);
            Directory.Move(source, target);
            try
            {
                WriteRenamedJson(target, folder, newName, json);
            }
            catch (Exception failure)
            {
                try
                {
                    Directory.Move(target, source);
                }
                catch (Exception rollback)
                {
                    throw new AggregateException("重命名失败，无法移回原目录，请检查：" + target, failure, rollback);
                }
                throw;
            }

            return Task.CompletedTask;
        }

        public Task<string> CopyAsync(
            string minecraftDirectory, string folder, string newName, CancellationToken cancellationToken)
        {
            Validate(minecraftDirectory, folder, newName, ignoreFolder: folder);

            string versions = Path.Combine(minecraftDirectory, "versions");
            string source = Path.Combine(versions, folder);
            string target = Path.Combine(versions, newName);

            string json = PrepareJson(source, folder, newName);
            string staging = Path.Combine(minecraftDirectory, CopyPrefix + Guid.NewGuid().ToString("N"));
            string owner = staging + OwnerSuffix;
            // 旁文件随进程退出释放锁，发布时不会被移入实例。
            var lease = new FileStream(owner, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                byte[] marker = Encoding.ASCII.GetBytes(Path.GetFileName(staging));
                lease.Write(marker, 0, marker.Length);
                lease.Flush();
                CopyAndPublish(source, staging, target, folder, newName, json);
            }
            finally
            {
                lease.Dispose();
                if (!Directory.Exists(staging))
                    TryRemoveOwner(owner);
            }

            return Task.FromResult(newName);
        }

        private static void CopyAndPublish(string source, string staging, string target, string folder, string newName, string json)
        {
            Directory.CreateDirectory(staging);
            try
            {
                CopyDirectory(source, staging);
                WriteRenamedJson(staging, folder, newName, json);
                Directory.Move(staging, target);
            }
            catch (Exception failure)
            {
                try
                {
                    DeleteCopy(staging);
                }
                catch (Exception cleanup)
                {
                    throw new AggregateException("复制失败，无法清理临时目录：" + staging, failure, cleanup);
                }
                throw;
            }

        }

        public Task DeleteAsync(string minecraftDirectory, string folder, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("实例名不能为空。", nameof(folder));
            }

            string target = Path.Combine(minecraftDirectory, "versions", folder);

            if (!Directory.Exists(target))
            {
                throw new DirectoryNotFoundException("实例不存在：" + folder);
            }

            // 防呆：确认真的在 versions 下（而不是被传了个相对路径）
            string full = Path.GetFullPath(target);
            string root = Path.GetFullPath(Path.Combine(minecraftDirectory, "versions"));

            if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("拒绝删除 versions 目录之外的路径：" + full);
            }

            Directory.Delete(target, recursive: true);

            return Task.CompletedTask;
        }

        public static int CleanupAbandonedCopies(string minecraftDirectory)
        {
            if (string.IsNullOrWhiteSpace(minecraftDirectory) || !Directory.Exists(minecraftDirectory))
                return 0;

            int removed = 0;
            string[] owners;
            try
            {
                owners = Directory.GetFiles(minecraftDirectory, CopyPrefix + "*" + OwnerSuffix);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return 0;
            }
            foreach (string owner in owners)
            {
                if (!owner.EndsWith(OwnerSuffix, StringComparison.Ordinal)) continue;
                string directory = owner.Substring(0, owner.Length - OwnerSuffix.Length);
                string name = Path.GetFileName(directory);
                if (!IsCopyStagingName(name))
                    continue;
                try
                {
                    if ((File.GetAttributes(owner) & FileAttributes.ReparsePoint) != 0) continue;
                    using (var lease = new FileStream(owner, FileMode.Open, FileAccess.Read, FileShare.None))
                    {
                        if (lease.Length != name.Length) continue;
                        using var reader = new StreamReader(lease, Encoding.ASCII);
                        if (reader.ReadToEnd() != name) continue;
                        if (Directory.Exists(directory))
                        {
                            DeleteCopy(directory);
                            removed++;
                        }
                    }
                    TryRemoveOwner(owner);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
            return removed;
        }

        private static void TryRemoveOwner(string owner)
        {
            try { File.Delete(owner); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // 已发布的实例不受影响，下次扫描重试。
            }
        }

        public bool IsNameAvailable(string minecraftDirectory, string name, string? ignoreFolder = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string trimmed = name.Trim();

            if (trimmed.IndexOfAny(Forbidden) >= 0 || trimmed.IndexOfAny(new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' }) >= 0)
            {
                return false;
            }

            if (trimmed == "." || trimmed == "..")
            {
                return false;
            }

            if (ignoreFolder != null && string.Equals(trimmed, ignoreFolder, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string versions = Path.Combine(minecraftDirectory, "versions");

            if (!Directory.Exists(versions))
            {
                return true;
            }

            return !Directory.EnumerateDirectories(versions)
                .Any(path => string.Equals(Path.GetFileName(path), trimmed, StringComparison.OrdinalIgnoreCase));
        }

        private static void Validate(
            string minecraftDirectory, string folder, string newName, string? ignoreFolder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("旧实例名不能为空。", nameof(folder));
            }

            string trimmed = (newName ?? string.Empty).Trim();

            if (trimmed.Length == 0)
            {
                throw new ArgumentException("新名字不能为空。", nameof(newName));
            }

            if (trimmed.IndexOfAny(Forbidden) >= 0)
            {
                throw new ArgumentException("新名字包含非法字符。", nameof(newName));
            }

            string target = Path.Combine(minecraftDirectory, "versions", trimmed);

            if (Directory.Exists(target))
            {
                throw new IOException("已经有同名实例：" + trimmed);
            }

            string source = Path.Combine(minecraftDirectory, "versions", folder);

            if (!Directory.Exists(source))
            {
                throw new DirectoryNotFoundException("实例不存在：" + folder);
            }
        }

        private static string PrepareJson(string instanceDirectory, string oldName, string newName)
        {
            string oldJson = Path.Combine(instanceDirectory, oldName + ".json");
            string newJson = Path.Combine(instanceDirectory, newName + ".json");

            if (File.Exists(newJson) || Directory.Exists(newJson))
            {
                throw new IOException("实例内已存在同名文件或目录：" + newJson);
            }

            JObject json;

            try
            {
                json = JObject.Parse(File.ReadAllText(oldJson));
            }
            catch (FileNotFoundException ex)
            {
                throw new InvalidDataException("缺少版本 JSON：" + oldJson, ex);
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                throw new InvalidDataException("版本 JSON 无法解析：" + oldJson, ex);
            }

            json["id"] = newName;

            return json.ToString();
        }

        private static void WriteRenamedJson(string directory, string oldName, string newName, string json)
        {
            string newJson = Path.Combine(directory, newName + ".json");
            // 只清理本次独占创建的文件，旧 JSON 保留到写入并关闭成功。
            var stream = new FileStream(newJson, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (stream)
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                    writer.Write(json);
                File.Delete(Path.Combine(directory, oldName + ".json"));
            }
            catch (Exception failure)
            {
                try
                {
                    File.Delete(newJson);
                }
                catch (Exception cleanup)
                {
                    throw new AggregateException("版本 JSON 更新失败，无法清理：" + newJson, failure, cleanup);
                }
                throw;
            }
        }

        private static void CopyDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);

            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), overwrite: true);
            }

            foreach (string directory in Directory.GetDirectories(source))
            {
                CopyDirectory(directory, Path.Combine(target, Path.GetFileName(directory)));
            }
        }

        private static void DeleteCopy(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("跳过重解析点：" + path);
            foreach (string directory in Directory.GetDirectories(path))
                DeleteCopy(directory);
            foreach (string file in Directory.GetFiles(path))
            {
                FileAttributes attributes = File.GetAttributes(file);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("跳过重解析点：" + file);
                if ((attributes & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);
                File.Delete(file);
            }
            Directory.Delete(path);
        }

        private static bool IsCopyStagingName(string name)
        {
            if (!name.StartsWith(CopyPrefix, StringComparison.Ordinal))
                return false;
            string suffix = name.Substring(CopyPrefix.Length);
            return suffix.Length == 32 && suffix.All(ch =>
                (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f'));
        }
    }
}
