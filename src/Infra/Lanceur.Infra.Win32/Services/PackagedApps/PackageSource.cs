using System.Security.Principal;
using Windows.Management.Deployment;

namespace Lanceur.Infra.Win32.Services.PackagedApps;

internal class PackageSource : IPackageSource
{
    #region Methods

    public IReadOnlyCollection<IMappablePackage> GetPackages(SecurityIdentifier? user)
    {
        if (user is null) { return []; }

        return new PackageManager().FindPackagesForUser(user.Value)
                                   .Where(p => p is not null)
                                   .Select(p => new MappablePackage(p))
                                   .ToList();
    }

    #endregion
}