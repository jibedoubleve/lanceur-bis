using Lanceur.SharedKernel.Extensions;

namespace Lanceur.Core.Constants;

public static class Paths
{
    #region Fields

    public const string GithubUrl = "https://github.com/jibedoubleve/lanceur-bis";

    private const string BaseDir = @"%appdata%\probel\lanceur2";

    #endregion

    #region Properties

    public static string ClefLogFile { get; } = @$"{BaseDir}\logs\clef\lanceur..clef".ExpandPath();

    public static string DebugClefLogFile { get; }
        = @$"{BaseDir}\debug\clef\lanceur..clef".ExpandPath();

    public static string DebugRawLogFile { get; }
        = @$"{BaseDir}\debug\log\lanceur..log".ExpandPath();

    public static string DefaultDb { get; } = @$"{BaseDir}\data.sqlite".ExpandPath();
    public static string ImageRepository { get; } = @$"{BaseDir}\thumbnails".ExpandPath();
    public static string LogRepository { get; } = @$"{BaseDir}\logs".ExpandPath();
    public static string RawLogFile { get; } = @$"{BaseDir}\logs\log\lanceur..log".ExpandPath();
    public static string ReleasesUrl => $"{GithubUrl}/releases/latest";
    public static string Settings { get; } = @$"{BaseDir}\settings.json".ExpandPath();

    #endregion
}