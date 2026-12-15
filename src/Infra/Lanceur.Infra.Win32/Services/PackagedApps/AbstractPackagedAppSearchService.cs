using System.Security.Principal;
using Microsoft.Extensions.Logging;

namespace Lanceur.Infra.Win32.Services.PackagedApps;

internal abstract class AbstractPackagedAppSearchService
{
    #region Fields

    private SecurityIdentifier? _currentUser;
    private readonly IPackageSource _packageSource;

    private IReadOnlyCollection<PackageInfo>? _packages;

    #endregion

    #region Constructors

    protected AbstractPackagedAppSearchService(ILoggerFactory loggerFactory, IPackageSource packageSource)
    {
        _packageSource = packageSource;
        Logger = loggerFactory.CreateLogger(GetType());
    }

    #endregion

    #region Properties

    private ILogger Logger { get; }

    #endregion

    #region Methods

    private SecurityIdentifier? GetCurrentUser()
    {
        _currentUser ??= WindowsIdentity.GetCurrent().User;
        return _currentUser;
    }

    internal IReadOnlyCollection<PackageInfo> GetUserPackageInfos()
    {
        if (_packages is not null) { return _packages; }

        _packages = _packageSource.GetPackages(GetCurrentUser()).AsParallel()
                                  .Select(PackageInfo? (p) => {
                                      try { return p.Map(); }
                                      catch (Exception e)
                                      {
                                          Logger.LogWarning(
                                              e,
                                              message:
                                              "Skipping packaged app {PackageFullName}: failed to read its metadata.",
                                              p.FullName
                                          );
                                          return null;
                                      }
                                  })
                                  .OfType<PackageInfo>()
                                  .OrderBy(e => e.DisplayName, StringComparer.InvariantCulture)
                                  .ToList();
        return _packages;
    }

    #endregion
}