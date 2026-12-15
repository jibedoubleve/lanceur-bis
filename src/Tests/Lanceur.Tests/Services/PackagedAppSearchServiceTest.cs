using System.Security.Principal;
using Lanceur.Infra.Win32.Services;
using Lanceur.Infra.Win32.Services.PackagedApps;
using Lanceur.Tests.Tools;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Xunit;

namespace Lanceur.Tests.Services;

public sealed class PackagedAppSearchServiceTest : TestBase
{
    #region Constructors

    public PackagedAppSearchServiceTest(ITestOutputHelper output) : base(output) { }

    #endregion

    #region Methods

    private static IMappablePackage BrokenPackage(string fullName)
    {
        var package = Substitute.For<IMappablePackage>();
        package.FullName.Returns(fullName);
        package.Map()
               .Throws(new FileNotFoundException(message: "The system cannot find the file specified. (0x80070002)"));
        return package;
    }

    private PackagedAppSearchService CreateSut(params IMappablePackage[] packages)
    {
        var source = Substitute.For<IPackageSource>();
        source.GetPackages(Arg.Any<SecurityIdentifier?>()).Returns(packages);
        return new PackagedAppSearchService(LoggerFactory, source);
    }

    private static IMappablePackage HealthyPackage(string displayName, params string[] appListEntries)
    {
        var package = Substitute.For<IMappablePackage>();
        package.FullName.Returns(displayName);
        package.Map()
               .Returns(
                   new PackageInfo
                   {
                       AppListEntries = appListEntries,
                       AppUserModelId = appListEntries.FirstOrDefault() ?? string.Empty,
                       Description = $"Description of {displayName}",
                       DisplayName = displayName,
                       InstalledLocationPath = $@"C:\Program Files\WindowsApps\{displayName}",
                       IsDevelopmentMode = false,
                       IsFramework = false,
                       Logo = new Uri($@"C:\Program Files\WindowsApps\{displayName}\logo.png")
                   }
               );
        return package;
    }

    [Fact]
    public async Task When_a_package_cannot_be_read_Then_it_is_skipped()
    {
        var sut = CreateSut(
            HealthyPackage(displayName: "Calculator", "Microsoft.WindowsCalculator!App"),
            BrokenPackage(fullName: "Broken.Package_1.0.0.0_x64__abc"),
            HealthyPackage(displayName: "Photos", "Microsoft.Windows.Photos!App")
        );

        var apps = await sut.GetInstalledUwpAppsAsync();

        apps.Select(e => e.DisplayName).ShouldBe(["Calculator", "Photos"]);
    }

    [Fact]
    public async Task When_a_package_has_no_app_list_entry_Then_it_is_not_listed()
    {
        var sut = CreateSut(
            HealthyPackage(displayName: "Calculator", "Microsoft.WindowsCalculator!App"),
            HealthyPackage(displayName: "Framework without entry")
        );

        var apps = await sut.GetInstalledUwpAppsAsync();

        apps.Select(e => e.DisplayName).ShouldBe(["Calculator"]);
    }

    [Fact]
    public async Task When_every_package_cannot_be_read_Then_no_app_is_returned()
    {
        var sut = CreateSut(BrokenPackage(fullName: "Broken.A"), BrokenPackage(fullName: "Broken.B"));

        var apps = await sut.GetInstalledUwpAppsAsync();

        apps.ShouldBeEmpty();
    }

    [Fact]
    public async Task When_packages_are_listed_Then_they_are_sorted_by_display_name()
    {
        var sut = CreateSut(
            HealthyPackage(displayName: "Photos", "Microsoft.Windows.Photos!App"),
            BrokenPackage(fullName: "Broken.Package"),
            HealthyPackage(displayName: "Calculator", "Microsoft.WindowsCalculator!App"),
            HealthyPackage(displayName: "Mail", "microsoft.windowscommunicationsapps!App")
        );

        var apps = await sut.GetInstalledUwpAppsAsync();

        apps.Select(e => e.DisplayName).ShouldBe(["Calculator", "Mail", "Photos"]);
    }

    #endregion
}