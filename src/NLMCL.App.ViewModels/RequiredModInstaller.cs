using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NLMCL.Abstractions;
using NLMCL.Core.Resources;

namespace NLMCL.App.ViewModels
{
    /// <summary>只接受已确认的 Modrinth 项目引用，共用兼容性选择、队列与校验。</summary>
    internal sealed class RequiredModInstaller
    {
        private readonly IResourceCatalog _catalog;
        private readonly IResourceInstaller _installer;
        private readonly DownloadQueue _queue;

        public RequiredModInstaller(IResourceCatalog catalog, IResourceInstaller installer, DownloadQueue queue)
        { _catalog = catalog; _installer = installer; _queue = queue; }

        public async Task<List<ResourceFile>> PlanAsync(IEnumerable<ResourceDependency> dependencies,
            string game, string loader, HashSet<string> visited, CancellationToken token)
        {
            var plan = new List<ResourceFile>();
            foreach (var dependency in dependencies)
            {
                if (!dependency.IsRequired) continue;
                if (string.IsNullOrWhiteSpace(dependency.ProjectId))
                    throw new InvalidOperationException("前置来源不完整，请在「导入资源」按依赖名称查找兼容版本。");
                if (!visited.Add(dependency.ProjectId)) continue;
                var files = await _catalog.GetFilesAsync(dependency.ProjectId, ResourceKind.Mod, game, loader, token);
                var file = ResourceViewModel.SelectDependencyFile(files, dependency, game, loader);
                if (file == null) throw new InvalidOperationException("前置 " + dependency.ProjectId
                    + " 没有兼容 " + game + " / " + loader + " 的版本，请在「导入资源」查找或手动补装。");
                plan.AddRange(await PlanAsync(file.Dependencies, game, loader, visited, token));
                plan.Add(file);
            }
            return plan;
        }

        public async Task InstallAsync(IEnumerable<ResourceFile> plan, string directory, string folder,
            CancellationToken token)
        {
            foreach (var file in plan)
            {
                await _queue.RunAsync("补装前置 " + file.Name, async () =>
                {
                    string path = await _installer.InstallAsync(file, ResourceKind.Mod, directory, folder, token);
                    if (!string.IsNullOrWhiteSpace(file.Sha1)
                        && !ResourceInstaller.IsChecksumValid(path, file.Sha1, out _, out _))
                    {
                        File.Delete(path);
                        throw new InvalidDataException("前置校验失败：" + file.Name);
                    }
                }, token);
            }
        }
    }
}
