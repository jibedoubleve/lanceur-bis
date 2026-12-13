using System.Text.RegularExpressions;
using Lanceur.Core.Configuration;
using Lanceur.Core.Configuration.Sections.Infrastructure;
using Lanceur.Infra.SQLite.ConnectionStrings;
using Lanceur.Tests.Tools.Logging;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Lanceur.Tests.Functional;

public sealed class ConnectionStringTest
{
    #region Fields

    private readonly ITestOutputHelper _output;

    #endregion

    #region Constructors

    public ConnectionStringTest(ITestOutputHelper output) => _output = output;

    #endregion

    #region Methods

    private ILogger<ConnectionString> CreateLogger()
        => new TestOutputHelperDecoratorForMicrosoftLogging<ConnectionString>(_output);

    private string CreateTemporaryFile()
    {
        var tempFilePath = Path.GetTempFileName();
        File.WriteAllText(tempFilePath, "");
        return tempFilePath;
    }

    [Fact]
    public void When_building_connection_string_from_file_Then_data_source_is_file_path()
    {
        // ARRANGE
        var file = Path.GetTempFileName();
        var pattern = "Data Source=(.*);Version=3";
        var cs = LightConnectionString.FromFile(file);

        // ACT
        var dbPAth = new Regex(pattern).Match(cs.ToString()).Groups[1].Value;

        // ASSERT
        dbPAth.ShouldBe(file);
    }

    [Fact]
    public void When_database_file_does_not_exist_Then_ToString_does_not_throw()
    {
        // Arrange
        var config = Substitute.For<ISection<DatabaseSection>>();
        config.Value.Returns(new DatabaseSection { DbPath = "no_file_exists" });

        var cs = new ConnectionString(config, CreateLogger());

        // Act
        var action = cs.ToString;

        // Assert
        action.ShouldNotThrow();
    }

    [Fact]
    public void When_database_file_does_not_exist_Then_configured_path_is_kept_and_not_saved()
    {
        // Arrange
        const string missingPath = @"C:\does\not\exist\data.sqlite";
        var section = new DatabaseSection { DbPath = missingPath };
        var config = Substitute.For<IWriteableSection<DatabaseSection>>();
        config.Value.Returns(section);

        // Act
        var cs = new ConnectionString(config, CreateLogger());
        var dbPath = new Regex("Data Source=(.*);Version=3").Match(cs.ToString()).Groups[1].Value;

        // Assert
        cs.ShouldSatisfyAllConditions(
            () => dbPath.ShouldBe(missingPath),
            () => section.DbPath.ShouldBe(missingPath),
            () => config.DidNotReceive().Save()
        );
    }

    [Fact]
    public void When_database_file_exists_Then_ToString_does_not_throw()
    {
        // Arrange
        var file = CreateTemporaryFile();
        var config = Substitute.For<ISection<DatabaseSection>>();
        config.Value.Returns(new DatabaseSection { DbPath = file });
        var cs = new ConnectionString(config, CreateLogger());

        // Act
        var action = cs.ToString;

        // Assert
        action.ShouldNotThrow();

        //Teardown
        File.Delete(file);
    }

    #endregion
}