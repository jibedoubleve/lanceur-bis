using System.Data;
using System.Reflection;
using Dapper;
using Hirondelle;
using Lanceur.Core.Services;
using Lanceur.SharedKernel.Extensions;
using Microsoft.Extensions.Logging;

namespace Lanceur.Infra.SQLite;

/// <inheritdoc />
public sealed class SQLiteUpdater : IDatabaseUpdater
{
    #region Fields

    private readonly Assembly _assembly;
    private readonly IDbConnection _dbConnection;

    private readonly ILogger<SQLiteUpdater> _logger;
    private readonly IMigrator _migrator;

    #endregion

    #region Constructors

    public SQLiteUpdater(
        ILoggerFactory logFactory,
        IDbConnection dbConnection,
        Assembly assembly,
        IMigrator migrator
    )
    {
        _dbConnection = dbConnection;
        _assembly = assembly;
        _logger = logFactory.CreateLogger<SQLiteUpdater>();
        _migrator = migrator;
    }

    #endregion

    #region Methods

    private static void CreateDirectory(string dbPath)
    {
        var dir = dbPath.GetDirectoryName();
        if (dir is null)
        {
            throw new DirectoryNotFoundException(
                $"Failed to create the directory because the provided path is invalid or null. Path: [{dbPath}]"
            );
        }

        if (!Directory.Exists(dir)) { Directory.CreateDirectory(dir); }
    }


    /// <inheritdoc />
    public void Update(string connectionString)
    {
        var dbPath = connectionString.ExtractPathFromSQLiteCString();
        if (!File.Exists(dbPath))
        {
            CreateDirectory(dbPath);
            _logger.LogInformation("Creating a new database in {DbPath}", dbPath);
        }

        var legacy = new LegacyMigrations(_dbConnection);

        if (legacy.CheckLegacy())
        {
            var baselineVersion = legacy.GetBaselineVersion();

            _logger.LogInformation("Baseline to version {BaselineVersion}", baselineVersion);
            _migrator.Baseline(
                _dbConnection,
                _assembly,
                baselineVersion
            );
            legacy.FinalizeLegacy();
        }

        _migrator.Migrate(_dbConnection, _assembly);
    }

    #endregion
}

internal class LegacyMigrations
{
    #region Fields

    private const string CheckSettingsTable = """
                                              select count(*) from sqlite_schema
                                              where 
                                                  type = 'table'
                                                  and name = 'settings'
                                              """;

    private const string QueryDbVersion = "select s_value from settings where s_key = 'db_version'";

    private readonly IDbConnection _dbConnection;

    #endregion

    #region Constructors

    public LegacyMigrations(IDbConnection dbConnection) => _dbConnection = dbConnection;

    #endregion

    #region Methods

    public bool CheckLegacy()
    {
        var isLegacy = _dbConnection.ExecuteScalar<long>(CheckSettingsTable) > 0;

        return isLegacy
               && _dbConnection.Query<string>(QueryDbVersion).Any();
    }

    public void FinalizeLegacy()
        => _dbConnection.Execute(
            "delete from settings where  s_key = 'db_version'"
        );

    public Version GetBaselineVersion()
    {
        var version = _dbConnection.Query<string>(QueryDbVersion).FirstOrDefault();
        if (version is null) { throw new NotSupportedException("No legacy migrations found."); }

        var v = Version.Parse(version);
        // '0.4' has no build number: Hirondelle names it '0.4.0'
        return new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
    }

    #endregion
}