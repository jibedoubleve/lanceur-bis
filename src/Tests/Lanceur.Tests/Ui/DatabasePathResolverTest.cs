using Lanceur.Core.Configuration.Configurations;
using Lanceur.Core.Constants;
using Lanceur.Core.Services;
using Lanceur.Core.Utils;
using Lanceur.Ui.Core.Startup;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Lanceur.Tests.Ui;

public sealed class DatabasePathResolverTest
{
    #region Fields

    private const string MissingPath = @"C:\does\not\exist\data.sqlite";

    #endregion

    #region Methods

    private static Fixture CreateFixture(bool databaseExists, bool userAnswersYes = false)
    {
        var conn = Substitute.For<IConnectionString>();
        conn.DatabasePathExists().Returns(databaseExists);
        conn.ToPath().Returns(MissingPath);

        var settings = new InfrastructureSettings { Database = { DbPath = MissingPath } };
        var infra = Substitute.For<ISettingsProvider<InfrastructureSettings>>();
        infra.Value.Returns(settings);

        var dialogue = Substitute.For<IUserDialogueService>();
        dialogue.AskAsync(Arg.Any<string>(),
                    Arg.Any<string>(),
                    Arg.Any<string>(),
                    Arg.Any<string>())
                .Returns(userAnswersYes);

        var sut = new DatabasePathResolver(conn,
            NullLogger.Instance,
            infra,
            dialogue);
        return new Fixture(sut, infra, dialogue);
    }

    [Fact]
    public async Task When_database_exists_Then_user_is_not_asked_and_settings_are_not_saved()
    {
        // Arrange
        var f = CreateFixture(databaseExists: true);

        // Act
        var isValid = await f.Sut.ResolveAsync();

        // Assert
        f.Sut.ShouldSatisfyAllConditions(
            () => isValid.ShouldBeTrue(),
            () => f.Dialogue.DidNotReceiveWithAnyArgs().AskAsync(null!),
            () => f.Infra.Value.Database.DbPath.ShouldBe(MissingPath),
            () => f.Infra.DidNotReceive().Save()
        );
    }

    [Fact]
    public async Task When_database_is_missing_and_user_accepts_Then_default_database_is_saved()
    {
        // Arrange
        var f = CreateFixture(databaseExists: false, userAnswersYes: true);

        // Act
        var isValid = await f.Sut.ResolveAsync();

        // Assert
        f.Sut.ShouldSatisfyAllConditions(
            () => isValid.ShouldBeTrue(),
            () => f.Infra.Value.Database.DbPath.ShouldBe(Paths.DefaultDb),
            () => f.Infra.Received(requiredNumberOfCalls: 1).Save()
        );
    }

    [Fact]
    public async Task When_database_is_missing_and_user_refuses_Then_settings_are_left_untouched()
    {
        // Arrange
        var f = CreateFixture(databaseExists: false, userAnswersYes: false);

        // Act
        var isValid = await f.Sut.ResolveAsync();

        // Assert
        f.Sut.ShouldSatisfyAllConditions(
            () => isValid.ShouldBeFalse(),
            () => f.Infra.Value.Database.DbPath.ShouldBe(MissingPath),
            () => f.Infra.DidNotReceive().Save()
        );
    }

    #endregion

    private sealed record Fixture(
        DatabasePathResolver Sut,
        ISettingsProvider<InfrastructureSettings> Infra,
        IUserDialogueService Dialogue
    );
}