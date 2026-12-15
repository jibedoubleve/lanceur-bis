using Windows.ApplicationModel;

namespace Lanceur.Infra.Win32.Services;

internal static class PackageInfoExtensions
{
    #region Methods

    public static bool IsAppUserModelId(this PackageInfo package, string fileName)
        => package.AppListEntries
                  .FirstOrDefault(e => !string.IsNullOrEmpty(e) && e == fileName) is not null;

    public static PackageInfo ToPackageInfo(this Package package)
    {
        var appListEntries = package.GetAppListEntries()
                                    .Where(e => !string.IsNullOrEmpty(e.AppUserModelId))
                                    .Select(e => e.AppUserModelId)
                                    .ToArray();
        return new PackageInfo
        {
            InstalledLocationPath = package.InstalledLocation.Path,
            Logo = package.Logo,
            Description = package.Description,
            DisplayName = package.DisplayName,
            IsFramework = package.IsFramework,
            IsDevelopmentMode = package.IsDevelopmentMode,
            AppListEntries = appListEntries,
            AppUserModelId = appListEntries.FirstOrDefault() ?? string.Empty
        };
    }

    #endregion
}