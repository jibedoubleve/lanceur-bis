using Lanceur.Core.Configuration;
using Lanceur.Core.Configuration.Sections.Infrastructure;
using Lanceur.Core.Utils;
using Lanceur.SharedKernel.Extensions;
using Microsoft.Extensions.Logging;

namespace Lanceur.Infra.SQLite.ConnectionStrings;

public sealed class ConnectionString : BaseConnectionString, IConnectionString
{
    #region Fields

    private readonly string _dbPath;
    private readonly ILogger<ConnectionString> _logger;

    #endregion

    #region Constructors

    public ConnectionString(
        ISection<DatabaseSection> databaseSection,
        ILogger<ConnectionString> logger)
    {
        ArgumentNullException.ThrowIfNull(databaseSection);
        ArgumentNullException.ThrowIfNull(logger);

        if (databaseSection.Value.DbPath.IsNullOrWhiteSpace())
        {
            throw new ArgumentException(
                "Database path should have a value",
                nameof(databaseSection)
            );
        }

        _logger = logger;
        var s = databaseSection.Value;
        _dbPath = s.DbPath.ExpandPath();
    }

    #endregion

    #region Methods

    /// <inheritdoc/>
    public bool DatabasePathExists() => File.Exists(_dbPath);
    /// <inheritdoc/>
    public string ToPath() => _dbPath;
    /// <inheritdoc/>
    public override string ToString()
    {
        if (!File.Exists(_dbPath))
        {
            _logger.LogWarning("The path {DbPath} doesn't exist. A new database should be created!", _dbPath);
        }

        return ConnectionStringPattern.Format(_dbPath);
    }

    #endregion
}