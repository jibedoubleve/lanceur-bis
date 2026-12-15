using System.Security.Principal;

namespace Lanceur.Infra.Win32.Services.PackagedApps;

internal interface IPackageSource
{
    #region Methods

    IReadOnlyCollection<IMappablePackage> GetPackages(SecurityIdentifier? user);

    #endregion
}