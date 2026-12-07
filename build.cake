
/* ----------------------------------------------------------------------------
 * Build script for Lanceur Bis
 * ----------------------------------------------------------------------------
 * This script uses environment variables. To run correctly, this script needs
 * these variables to be set: 
 *  - CAKE_PUBLIC_GITHUB_TOKEN    - Github token of the repository
 *  - CAKE_PUBLIC_GITHUB_USERNAME - Github username with R/W for LogReader repository
 */
///////////////////////////////////////////////////////////////////////////////
// TOOLS / ADDINS
///////////////////////////////////////////////////////////////////////////////
#tool nuget:?package=Tools.InnoSetup&version=7.1.1
#tool nuget:?package=vswhere&version=3.1.7
// Keep in sync with .config/dotnet-tools.json
#tool dotnet:?package=GitVersion.Tool&version=6.8.2

///////////////////////////////////////////////////////////////////////////////
/// USINGS & NAMESPACES
///////////////////////////////////////////////////////////////////////////////
#r "Spectre.Console"
using Spectre.Console

///////////////////////////////////////////////////////////////////////////////
// PREPARATION
///////////////////////////////////////////////////////////////////////////////
var solution = "./Lanceur.sln";

///////////////////////////////////////////////////////////////////////////////
// ARGUMENTS
///////////////////////////////////////////////////////////////////////////////
var repoName = "lanceur-bis";

var target          = Argument("target", "Default");
var configuration   = Argument("configuration", "Release").ToLower();
var verbosity       = Argument("verbosity", Verbosity.Minimal);

var binDirectory    = $"./src/UI/Lanceur.Ui.WPF/bin/{configuration}/net10.0-windows10.0.19041.0/";
var setupIconFile   = $"./src/UI/Lanceur.Ui.WPF/Assets/appIcon.ico";
var publishDir      = "./Publish";
var inno_setup      = "./setup.iss";

GitVersion gitVersion;
string zipName;
string innoSetupName;

///////////////////////////////////////////////////////////////////////////////
// SETUP / TEARDOWN
///////////////////////////////////////////////////////////////////////////////

Setup(ctx =>
{

    // https://gitversion.net/docs/usage/cli/arguments
    // https://cakebuild.net/api/Cake.Core.Tooling/ToolSettings/50AAB3A8
    gitVersion = GitVersion(new GitVersionSettings 
    { 
        OutputType            = GitVersionOutput.Json,
        Verbosity             = GitVersionVerbosity.Verbose,        
    });
    var branchName = gitVersion.BranchName;

    zipName         = new FilePath(publishDir + "/Lanceur." + gitVersion.SemVer + ".bin.zip").FullPath;
    innoSetupName   = new FilePath(publishDir + "/Lanceur." + gitVersion.SemVer + ".setup.exe").FullPath;

    if(!IsRunningOnWindows())
    {
        throw new NotImplementedException($"{repoName} should only run on Windows");
    }
    
    
    AnsiConsole.Write(
        new FigletText($"{repoName}")
            .LeftJustified()
            .Color(Color.Red));

    Information("Configuration             : {0}", configuration);
    Information("Branch                    : {0}", branchName);
    Information("Informational      Version: {0}", gitVersion.InformationalVersion);
    Information("SemVer             Version: {0}", gitVersion.SemVer);
    Information("AssemblySemVer     Version: {0}", gitVersion.AssemblySemVer);
    Information("AssemblySemFileVer Version: {0}", gitVersion.AssemblySemFileVer);
    Information("MajorMinorPatch    Version: {0}", gitVersion.MajorMinorPatch);
});

///////////////////////////////////////////////////////////////////////////////
// TASKS
///////////////////////////////////////////////////////////////////////////////
Task("info")
    .Does(()=> { 
        /*Does nothing but specifying information of the build*/ 
});

Task("clean")
    .Does(()=> {
        Information("Cleaning files...");
        var dirToDelete = GetDirectories("./**/obj")
                            .Concat(GetDirectories("./**/bin"))
                            .Concat(GetDirectories("./**/Output"))
                            .Concat(GetDirectories("./**/Publish"));
        DeleteDirectories(dirToDelete, new DeleteDirectorySettings{ Recursive = true, Force = true});

        DotNetTool(
            solution,
            "clean"
        );
});

Task("restore")
    .Does(()=>{

        DotNetTool(
            solution,
            "restore"
        );
});

Task("build")
    .Does(() => {
        DotNetTool(
            solution,
            "build",
            "--no-restore -c release " +
            $"-p:Version={gitVersion.SemVer} " +
            $"-p:AssemblyVersion={gitVersion.AssemblySemVer} " +
            $"-p:FileVersion={gitVersion.AssemblySemFileVer} " +
            $"-p:InformationalVersion={gitVersion.InformationalVersion}"
        );
});

Task("test")
    .Does(()=>{

        DotNetTool(
            solution,
            "test",
            "--no-restore --no-build -c release"
        );
});

Task("zip")
    .Does(()=> {
        var path = MakeAbsolute(Directory(binDirectory));

        Information("Bin path   : {0}", path);
        Information("Output dir : {0}", zipName);

        EnsureDirectoryExists(Directory(publishDir));
        Zip(path, zipName);
});

Task("inno-setup")
    .Does(() => {
        var path = MakeAbsolute(Directory(binDirectory));

        Information("Bin path      : {0}", path);
        Information("Output dir    : {0}", publishDir);
        Information("MyAppVersion  : {0}", gitVersion?.SemVer ?? "<NULL>");
        Information("BinDirectory  : {0}", path?.FullPath ?? "<NULL>");
        Information("SetupIconFile : {0}", setupIconFile ?? "<NULL>");

        InnoSetup(inno_setup, new InnoSetupSettings { 
            OutputDirectory = publishDir,
            Defines = new Dictionary<string, string> {
                { "MyAppVersion", gitVersion.SemVer },
                { "BinDirectory", path.FullPath + "/" },
                { "SetupIconFile", setupIconFile },
            }
        });
});

///////////////////////////////////////////////////////////////////////////////
// BATCHES
///////////////////////////////////////////////////////////////////////////////
Task("relnote")
    .Does(()=>{
        var fZip = MakeAbsolute(File(zipName));
        var fInn = MakeAbsolute(File(innoSetupName));

        var alphaVersions = new[] { "alpha", "beta" };
        var isPrerelease = alphaVersions.Any(x => gitVersion.SemVer.ToLower().Contains(x));

        if(isPrerelease) { Information("This is a prerelease"); }
        Information("Zip            : {0}", fZip);
        Information("Inno setup     : {0}", fInn);

        CreateRelease(isPrerelease, $"{fZip},{fInn}");
    });

// Creates the draft of the final release X.Y.Z, run by release_draft.yml when the tag X.Y.Z is pushed.
// The binaries, the 'Latest' flag and the cleanup of a draft left by the betas are handled
// by the workflow with the GitHub CLI: GitReleaseManager can't do it (see https://github.com/jibedoubleve/lanceur-bis/wiki/how_to_release).
Task("release-draft")
    .Does(()=>{
        var tag = EnvironmentVariable("RELEASE_TAG");
        if(string.IsNullOrEmpty(tag))
        {
            throw new CakeException("RELEASE_TAG is required to create the release draft.");
        }
        if(gitVersion.SemVer != tag)
        {
            throw new CakeException($"The version '{gitVersion.SemVer}' computed by GitVersion is not the tag '{tag}': no draft is created.");
        }

        CreateRelease(isPrerelease: false, assets: null);
    });


Task("default")
    .IsDependentOn("clean")
    .IsDependentOn("restore")
    .IsDependentOn("build")
    .IsDependentOn("test");

Task("bin")
    .IsDependentOn("default")
    .IsDependentOn("zip")
    .IsDependentOn("inno-setup");

    
Task("github")
    .IsDependentOn("bin")
    .IsDependentOn("relnote");

Task("github-release-draft")
    .IsDependentOn("bin")
    .IsDependentOn("release-draft");

RunTarget(target);

///////////////////////////////////////////////////////////////////////////////
// HELPERS
///////////////////////////////////////////////////////////////////////////////

// Creates (or updates) the draft release of the milestone MajorMinorPatch, with its notes.
// assets: comma-separated paths, or null to attach nothing.
void CreateRelease(bool isPrerelease, string assets)
{
    //https://stackoverflow.com/questions/42761777/hide-services-passwords-in-cake-build
    var token = EnvironmentVariable("CAKE_PUBLIC_GITHUB_TOKEN");
    var owner = EnvironmentVariable("CAKE_PUBLIC_GITHUB_USERNAME");

    Information("Has token      : {0}", !string.IsNullOrEmpty(token));
    Information("Has owner      : {0}", !string.IsNullOrEmpty(owner));

    var parameters = $"create --token {token} -o {owner} -r {repoName} " +
                     $"--milestone {gitVersion.MajorMinorPatch} --name {gitVersion.SemVer} " +
                     $"{(isPrerelease ? "--pre" : "")} " +
                     $"--targetDirectory {Environment.CurrentDirectory} " +
                     $"{(assets is null ? "" : $"--assets {assets}")}"
                     // + "--debug --verbose"
                     ;
    DotNetTool(
        solution,
        "gitreleasemanager",
        parameters
    );
}
