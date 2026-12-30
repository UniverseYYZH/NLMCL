using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NLMCL.Abstractions;

namespace NLMCL.Core.Snapshots
{
    /// <summary>
    /// 实例快照：备份 / 回滚 <c>saves</c>、<c>config</c>、<c>options.txt</c>。
    ///
    /// 数据位置要按"版本隔离"判断——这是 v1.0.0 的 bug 所在：
    /// PCL 的隔离实例把存档放在 <c>versions\&lt;实例&gt;\</c>，
    /// 老实现只在 <c>.minecraft</c> 根找，于是一备份就报"没有可备份的内容"。
    /// 这里两个位置都看，优先隔离目录。
    /// </summary>
    public sealed class SnapshotService : ISnapshotService
    {
        internal static readonly string[] Items = { "saves", "config", "options.txt" };

        public const string MetadataFileName = "snapshot.json";

        private readonly IAppPaths _paths;
        // 防止同秒创建争用快照 ID，以及恢复时删除正在读取的快照。
        private readonly SemaphoreSlim _writes = new(1, 1);

        internal Action<string>? FileCopied { get; set; }

        public SnapshotService(IAppPaths paths)
        {
            _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        }

        public Task<IReadOnlyList<SnapshotInfo>> ListAsync(CancellationToken cancellationToken)
            => Task.Run(() => ListCore(cancellationToken), cancellationToken);

        private IReadOnlyList<SnapshotInfo> ListCore(CancellationToken cancellationToken)
        {
            List<SnapshotInfo> result = new List<SnapshotInfo>();

            string root = _paths.SnapshotDirectory;
            if (!Directory.Exists(root))
            {
                return result;
            }

            foreach (string directory in Directory.EnumerateDirectories(root))
            {
                cancellationToken.ThrowIfCancellationRequested();
                SnapshotInfo? info = ReadMetadata(directory);
                if (info != null)
                {
                    result.Add(info);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            return result.OrderByDescending(item => item.CreatedAt).ToList();
        }

        public async Task<SnapshotInfo> CreateAsync(
            string minecraftDirectory, string versionFolder, string note, CancellationToken cancellationToken)
        {
            await _writes.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                return await Task.Run(() => CreateCore(minecraftDirectory, versionFolder, note, cancellationToken),
                    cancellationToken).ConfigureAwait(false);
            }
            finally { _writes.Release(); }
        }

        private SnapshotInfo CreateCore(
            string minecraftDirectory, string versionFolder, string note, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(minecraftDirectory))
            {
                throw new ArgumentException("游戏目录为空。", nameof(minecraftDirectory));
            }

            minecraftDirectory = SnapshotInfo.NormalizeDirectory(minecraftDirectory);
            string dataDirectory = ResolveDataDirectory(minecraftDirectory, versionFolder, cancellationToken);

            List<string> present = FindPresentItems(dataDirectory, cancellationToken);

            if (present.Count == 0)
            {
                throw new InvalidOperationException(
                    "没有可备份的内容：在 " + dataDirectory + " 下没有找到 saves、config 或 options.txt。"
                    + "先进入游戏保存一次，或在实例里玩过再备份。");
            }

            cancellationToken.ThrowIfCancellationRequested();
            return CreateSnapshot(minecraftDirectory, dataDirectory, versionFolder, note, present, cancellationToken);
        }

        private SnapshotInfo CreateSnapshot(
            string minecraftDirectory, string dataDirectory, string versionFolder, string note, List<string> present,
            CancellationToken cancellationToken)
        {
            string folder = string.IsNullOrWhiteSpace(versionFolder) ? "unknown" : versionFolder!;
            string id = BuildId(folder, cancellationToken);
            string target = Path.Combine(_paths.SnapshotDirectory, id);

            cancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(target);
            try
            {
                long size = 0;
                int files = 0;
                foreach (string item in present)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    CopyItem(Path.Combine(dataDirectory, item), Path.Combine(target, item), cancellationToken,
                        file =>
                        {
                            size += new FileInfo(file).Length;
                            files++;
                        });
                }

                cancellationToken.ThrowIfCancellationRequested();

                JObject metadata = new JObject
                {
                    ["id"] = id,
                    ["versionId"] = folder,
                    ["folderName"] = folder,
                    ["gameDirectory"] = minecraftDirectory,
                    ["note"] = note ?? string.Empty,
                    ["createdAt"] = DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture),
                    ["sizeBytes"] = size,
                    ["fileCount"] = files,
                    ["items"] = new JArray(present)
                };

                string pending = Path.Combine(target, MetadataFileName + ".tmp");
                File.WriteAllText(pending, metadata.ToString());
                cancellationToken.ThrowIfCancellationRequested();
                File.Move(pending, Path.Combine(target, MetadataFileName));

                return new SnapshotInfo(
                    id, folder, folder, note ?? string.Empty, DateTimeOffset.Now, size, files, present, minecraftDirectory);
            }
            catch
            {
                // 半截快照没有意义，不能留在列表里
                TryDeleteDirectory(target);
                throw;
            }
        }

        public async Task RestoreAsync(
            SnapshotInfo snapshot, string minecraftDirectory, CancellationToken cancellationToken)
        {
            await _writes.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await Task.Run(() => RestoreCore(snapshot, minecraftDirectory, cancellationToken),
                    cancellationToken).ConfigureAwait(false);
            }
            finally { _writes.Release(); }
        }

        private void RestoreCore(
            SnapshotInfo snapshot, string minecraftDirectory, CancellationToken cancellationToken)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            string source = Path.Combine(_paths.SnapshotDirectory, snapshot.Id);
            if (!Directory.Exists(source))
            {
                throw new InvalidOperationException("快照目录不存在：" + source);
            }

            SnapshotInfo? stored = ReadMetadata(source);
            if (stored == null || !stored.HasKnownSource || !snapshot.HasKnownSource)
            {
                throw new InvalidOperationException("快照来源未知，已停止恢复。");
            }
            if (!stored.BelongsTo(minecraftDirectory, snapshot.FolderName)
                || !snapshot.BelongsTo(minecraftDirectory, stored.FolderName))
            {
                throw new InvalidOperationException("快照与目标游戏目录或实例不匹配，已停止恢复。");
            }

            snapshot = stored;
            minecraftDirectory = SnapshotInfo.NormalizeDirectory(minecraftDirectory);
            string dataDirectory = ResolveDataDirectory(minecraftDirectory, snapshot.FolderName, cancellationToken);

            // 回滚前先存一份当前状态：否则"回滚错了"就再也回不来
            List<string> present = FindPresentItems(dataDirectory, cancellationToken);
            if (present.Count > 0)
            {
                try
                {
                    CreateSnapshot(minecraftDirectory, dataDirectory, snapshot.FolderName,
                        "回滚前自动备份（" + snapshot.Title + "）", present, cancellationToken);
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    throw new IOException("回滚前自动备份失败，已停止恢复，当前存档和配置未改动。", error);
                }
            }

            // 提交点：保护快照已完成，开始替换后不再因取消而中断。
            cancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(dataDirectory);

            foreach (string item in snapshot.Items.Count > 0 ? snapshot.Items : Items)
            {
                string from = Path.Combine(source, item);
                if (!Exists(from))
                {
                    continue;
                }

                string to = Path.Combine(dataDirectory, item);
                DeleteIfExists(to);
                CopyItem(from, to, CancellationToken.None);
            }
        }

        public async Task DeleteAsync(string snapshotId, CancellationToken cancellationToken)
        {
            await _writes.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await Task.Run(() => DeleteCore(snapshotId, cancellationToken), cancellationToken).ConfigureAwait(false);
            }
            finally { _writes.Release(); }
        }

        private void DeleteCore(string snapshotId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(snapshotId))
            {
                throw new ArgumentException("快照 id 为空。", nameof(snapshotId));
            }

            string target = Path.Combine(_paths.SnapshotDirectory, snapshotId);
            if (!Directory.Exists(target)) return;
            cancellationToken.ThrowIfCancellationRequested();
            // 先撤下元数据，即使后续文件被占用，残缺快照也不会重新出现在列表中。
            File.Delete(Path.Combine(target, MetadataFileName));
            Directory.Delete(target, recursive: true);
        }

        /// <summary>
        /// 隔离实例的数据在 <c>versions\&lt;实例&gt;\</c>，非隔离在 <c>.minecraft</c> 根。
        /// 两边都看，哪边真的有东西就用哪边（隔离目录优先）。
        /// </summary>
        internal static string ResolveDataDirectory(string minecraftDirectory, string versionFolder,
            CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(versionFolder))
            {
                string isolated = Path.Combine(minecraftDirectory, "versions", versionFolder!);

                // 实例目录整个消失时不能再回落到 .minecraft 根：
                // 那会把快照写进别的实例/根目录，造成跨实例污染。
                if (!Directory.Exists(isolated))
                {
                    throw new InvalidOperationException(
                        "实例目录不存在，已停止回滚：" + isolated);
                }

                if (FindPresentItems(isolated, cancellationToken).Count > 0)
                {
                    return isolated;
                }
            }

            return minecraftDirectory;
        }

        private string BuildId(string folder, CancellationToken cancellationToken)
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string safe = SafeName(folder);
            string root = _paths.SnapshotDirectory;

            string id = stamp + "-" + safe;
            int suffix = 1;
            while (Directory.Exists(Path.Combine(root, id)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                id = stamp + "-" + safe + "-" + suffix;
                suffix++;
            }

            return id;
        }

        private SnapshotInfo? ReadMetadata(string directory)
        {
            string file = Path.Combine(directory, MetadataFileName);
            if (!File.Exists(file))
            {
                return null;
            }

            try
            {
                JObject root = JObject.Parse(File.ReadAllText(file));

                DateTimeOffset created = DateTimeOffset.TryParse(
                    root.Value<string>("createdAt"),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTimeOffset parsed)
                    ? parsed
                    : new DateTimeOffset(Directory.GetCreationTime(directory));

                string[] items = root["items"] == null
                    ? Items
                    : root["items"]!.Select(token => token.Value<string>() ?? string.Empty)
                        .Where(text => text.Length > 0)
                        .ToArray();

                return new SnapshotInfo(
                    Path.GetFileName(directory),
                    root.Value<string>("versionId") ?? string.Empty,
                    root.Value<string>("folderName") ?? string.Empty,
                    root.Value<string>("note") ?? string.Empty,
                    created,
                    root.Value<long?>("sizeBytes") ?? 0,
                    root.Value<int?>("fileCount") ?? 0,
                    items,
                    root.Value<string>("gameDirectory"));
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string SafeName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            return new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        }

        private static List<string> FindPresentItems(string directory, CancellationToken cancellationToken)
        {
            List<string> present = new List<string>();
            foreach (string item in Items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    File.GetAttributes(Path.Combine(directory, item));
                    present.Add(item);
                }
                catch (FileNotFoundException)
                {
                }
                catch (DirectoryNotFoundException)
                {
                }
            }

            return present;
        }

        private static bool Exists(string path) => Directory.Exists(path) || File.Exists(path);

        private void CopyItem(string source, string target, CancellationToken cancellationToken,
            Action<string>? measure = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Directory.Exists(source))
            {
                Directory.CreateDirectory(target);
                foreach (string entry in Directory.EnumerateFileSystemEntries(source))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    CopyItem(entry, Path.Combine(target, Path.GetFileName(entry)), cancellationToken, measure);
                }
                return;
            }

            File.Copy(source, target, overwrite: true);
            FileCopied?.Invoke(target);
            cancellationToken.ThrowIfCancellationRequested();
            measure?.Invoke(target);
        }

        private static void DeleteIfExists(string path)
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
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
