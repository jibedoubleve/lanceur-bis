namespace Lanceur.Core.Utils;

public interface IConnectionString
{
    #region Methods

    /// <summary>
    ///     Indicates whether the database file exists on disk.
    /// </summary>
    /// <returns><c>true</c> if the database path exists; otherwise <c>false</c>.</returns>
    bool DatabasePathExists();

    /// <summary>
    ///     Gets the database file path, with environment variables expanded.
    /// </summary>
    string ToPath();

    /// <summary>
    ///     Builds the connection string used to open the database.
    /// </summary>
    string ToString();

    #endregion
}