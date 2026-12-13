using Lanceur.Core.Utils;
using Lanceur.SharedKernel.Extensions;

namespace Lanceur.Infra.SQLite.ConnectionStrings;

public sealed class LightConnectionString : BaseConnectionString, IConnectionString
{
    #region Fields

    private readonly string _connectionString;
    private readonly string _dbPath;

    #endregion

    #region Constructors

    private LightConnectionString(string dbPath)
    {
        ArgumentNullException.ThrowIfNull(dbPath);
        if (!Path.Exists(dbPath))
        {
            throw new InvalidDataException(
                "The path of the SQLite database does not exist or is invalid."
            );
        }

        _dbPath = dbPath.ExpandPath();
        _connectionString = ConnectionStringPattern.Format(_dbPath);
    }

    #endregion

    #region Methods

    /// <inheritdoc/>
    public bool DatabasePathExists() => File.Exists(_dbPath);

    public static LightConnectionString FromFile(string dbPath) => new(dbPath);

    /// <inheritdoc/>
    public string ToPath() => _dbPath;

    public override string ToString() => _connectionString;

    #endregion
}