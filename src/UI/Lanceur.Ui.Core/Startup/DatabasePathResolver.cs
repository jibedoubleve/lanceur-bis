using System.IO;
using Lanceur.Core.Configuration.Configurations;
using Lanceur.Core.Constants;
using Lanceur.Core.Services;
using Lanceur.Core.Utils;
using Microsoft.Extensions.Logging;

namespace Lanceur.Ui.Core.Startup;

public class DatabasePathResolver
{
    #region Fields

    private readonly IConnectionString _conn;
    private readonly ISettingsProvider<InfrastructureSettings> _infraSettings;
    private readonly ILogger _logger;
    private readonly IUserDialogueService _userDialogueService;

    #endregion

    #region Constructors

    public DatabasePathResolver(
        IConnectionString conn,
        ILogger logger,
        ISettingsProvider<InfrastructureSettings> infraSettings,
        IUserDialogueService userDialogueService)
    {
        _conn = conn;
        _infraSettings = infraSettings;
        _userDialogueService = userDialogueService;
        _logger = logger;
    }

    #endregion

    #region Methods

    public async Task<bool> ResolveAsync()
    {
        if (_conn.DatabasePathExists())
        {
            return true;
        }

        var action = File.Exists(Paths.DefaultDb) ? "use the default database" : "create a default database";
        var message = $"""
                       The database file could not be found or the path is invalid:
                       {_conn.ToPath()}

                       Do you want to {action} at this location?
                       {Paths.DefaultDb}

                       Click 'No' to exit the application.
                       """;
        var isYes = await _userDialogueService.AskAsync(
            message,
            "Database not found"
        );

        if (!isYes) { return false; }

        _logger.LogWarning("Database {DbPath} not found. Falling back to default database {DefaultDb}",
            _conn.ToPath(),
            Paths.DefaultDb);
        _infraSettings.Value.Database.DbPath = Paths.DefaultDb;
        _infraSettings.Save();

        return true;
    }

    #endregion
}