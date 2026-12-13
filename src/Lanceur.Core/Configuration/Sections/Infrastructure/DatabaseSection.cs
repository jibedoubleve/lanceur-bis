using Lanceur.Core.Constants;
using Lanceur.SharedKernel.Extensions;

namespace Lanceur.Core.Configuration.Sections.Infrastructure;

public sealed class DatabaseSection
{
    #region Properties

    /// <summary>
    ///     Gets or sets the file system path to the SQLite database.
    ///     The value is normalised when set: surrounding whitespace and quotes are removed.
    /// </summary>
    public string DbPath
    {
        get;
        set => field = value.NormalisePath();
    } = Paths.DefaultDb;

    #endregion
}