using Lanceur.Core.Utils;
using Lanceur.SharedKernel.Extensions;
using Lanceur.Tests.Tools.Helpers;

namespace Lanceur.Tests.Tools;

public static class ConnectionStringFactory
{
    #region Fields

    private const string InMemoryPath = ":memory:";

    #endregion

    #region Properties

    /// <summary>
    ///     Creates a connection string for a SQLite database stored on the desktop in the "Databases" folder.
    ///     The file is named "Output_Test_Database__{date-and-time}.sqlite", where {date-and-time} represents the current
    ///     timestamp.
    ///     This configuration is intended for debugging purposes only and should not be used in CI/CD environments.
    /// </summary>
    public static IConnectionString InDesktop
    {
        get
        {
            var desktop = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), path2: "Databases");
            if (!Directory.Exists(desktop)) { Directory.CreateDirectory(desktop); }

            var path = Path.Join(
                desktop,
                $"Output_Test_Database__{DateTime.Now:yyyy-MM-dd_HH-mm-ss_}{Any.String(size: 8)}.sqlite"
            );
            return new ConnectionString(path);
        }
    }

    /// <summary>
    ///     Creates a connection string for an in-memory SQLite database.
    /// </summary>
    public static IConnectionString InMemory => new ConnectionString(InMemoryPath);

    #endregion

    private sealed class ConnectionString : IConnectionString
    {
        #region Fields

        private readonly string _connectionString;
        private readonly string _dbPath;

        #endregion

        #region Constructors

        public ConnectionString(string dbPath)
        {
            _connectionString = dbPath.ToSQLiteConnectionString();
            _dbPath = dbPath;
        }

        #endregion

        #region Methods

        /// <inheritdoc />
        public bool DatabasePathExists() => _dbPath == InMemoryPath || File.Exists(_dbPath);

        /// <inheritdoc />
        public string ToPath() => _dbPath;

        public override string ToString() => _connectionString;

        #endregion
    }
}