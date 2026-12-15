namespace Lanceur.Infra.Win32.Services;

internal record PackageInfo
{
    #region Properties

    public required IReadOnlyCollection<string> AppListEntries { get; init; }

    public required string Description { get; init; }
    public required string DisplayName { get; init; }
    public required string InstalledLocationPath { get; init; }
    public required bool IsDevelopmentMode { get; init; }
    public required bool IsFramework { get; init; }
    public required Uri Logo { get; init; }
    public required string AppUserModelId { get; init; }

    #endregion
}