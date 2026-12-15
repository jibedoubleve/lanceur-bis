using Windows.ApplicationModel;

namespace Lanceur.Infra.Win32.Services.PackagedApps;

internal class MappablePackage(Package package) : IMappablePackage
{
    #region Fields

    private readonly Package _package = package;

    #endregion

    #region Properties

    public string FullName => _package.Id.FullName;

    #endregion

    #region Methods

    public PackageInfo Map() => _package.ToPackageInfo();

    #endregion
}