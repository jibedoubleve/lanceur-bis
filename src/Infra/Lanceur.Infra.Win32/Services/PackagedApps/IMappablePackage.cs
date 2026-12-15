namespace Lanceur.Infra.Win32.Services.PackagedApps;

internal interface IMappablePackage
{
    #region Properties

    string FullName { get; }

    #endregion

    #region Methods

    PackageInfo Map();

    #endregion
}