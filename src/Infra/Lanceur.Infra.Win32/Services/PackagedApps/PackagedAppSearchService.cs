using Lanceur.Core.Models;
using Lanceur.Core.Services;
using Lanceur.SharedKernel.Extensions;
using Microsoft.Extensions.Logging;

namespace Lanceur.Infra.Win32.Services.PackagedApps;

internal sealed class PackagedAppSearchService(ILoggerFactory factory, IPackageSource packageSource)
    : AbstractPackagedAppSearchService(factory, packageSource), IPackagedAppSearchService
{
    #region Methods

    /// <inheritdoc />
    public async Task<IEnumerable<PackagedApp>> GetByInstalledDirectoryAsync(string fileName)
    {
        fileName = fileName.Replace(oldValue: "package:", newValue: "");
        var installedDir = fileName.GetDirectoryName() ?? string.Empty;

        var packages = await Task.Run(GetUserPackageInfos);

        return packages.Where(p => p is { IsFramework: false, IsDevelopmentMode: false } &&
                                   (installedDir.StartsWith(p.InstalledLocationPath) ||
                                    p.IsAppUserModelId(fileName))
                       )
                       .Select(p => new PackagedApp
                           {
                               AppUserModelId = p.AppUserModelId,
                               InstalledLocation = p.InstalledLocationPath,
                               Logo = p.Logo,
                               Description = p.Description,
                               DisplayName = p.DisplayName
                           }
                       )
                       .Where(e => !string.IsNullOrEmpty(e.AppUserModelId))
                       .ToArray();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<PackagedApp>> GetInstalledUwpAppsAsync()
    {
        var packages = await Task.Run(GetUserPackageInfos);
        return packages.AsParallel()
                       .AsOrdered()
                       .Select(PackagedApp? (package) => {
                           if (package.AppListEntries.Count == 0) { return null; }

                           return new PackagedApp
                           {
                               AppUserModelId = package.AppUserModelId,
                               InstalledLocation = package.InstalledLocationPath,
                               Logo = package.Logo,
                               Description = package.Description,
                               DisplayName = package.DisplayName
                           };
                       })
                       .OfType<PackagedApp>()
                       .ToArray();
    }

    /// <inheritdoc />
    public async Task<bool> TryResolveDetailsAsync(AliasQueryResult queryResult)
    {
        ArgumentNullException.ThrowIfNull(queryResult);
        if (queryResult.FileName.IsNullOrEmpty()) { return false; }

        var results = await GetByInstalledDirectoryAsync(queryResult.FileName!);
        results = results.ToArray();

        if (!results.Any()) { return false; }

        var result = results.First();
        if (queryResult.Description.IsNullOrEmpty()) { queryResult.Description = result.DisplayName ?? "Packaged App"; }

        queryResult.FileName = result.FileName;
        return true;
    }

    #endregion
}