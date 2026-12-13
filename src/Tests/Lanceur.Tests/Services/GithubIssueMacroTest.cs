using System.Security.Cryptography;
using Lanceur.Core.Configuration;
using Lanceur.Core.Configuration.Sections.Application;
using Lanceur.Core.Models;
using Lanceur.Core.Services;
using Lanceur.Infra.Macros;
using Lanceur.Tests.Tools.Extensions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Xunit;

namespace Lanceur.Tests.Services;

public sealed class GithubIssueMacroTest
{
    #region Fields

    private const string EncryptionPrefix = "encrypted:";

    #endregion

    #region Methods

    private static string Encrypted(string value) => $"{EncryptionPrefix}{value}";

    private static Fixture CreateFixture(string? token)
    {
        var logger = Substitute.For<ILogger<GithubIssueMacro>>();
        var githubService = Substitute.For<IGithubService>();
        var notification = Substitute.For<IUserGlobalNotificationService>();

        var enigma = Substitute.For<IEnigma>();
        enigma.Decrypt(Arg.Any<string>()).Returns(ci => ci.Arg<string>()[EncryptionPrefix.Length..]);

        var settings = Substitute.For<ISection<GithubSection>>();
        settings.Value.Returns(new GithubSection { Token = token });

        var sut = new GithubIssueMacro(logger,
            githubService,
            notification,
            enigma,
            settings);
        return new Fixture(sut,
            logger,
            githubService,
            notification,
            enigma);
    }

    private static Cmdline IssueCmdline() => new("github_issue", "The issue title");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task When_no_token_is_stored_Then_user_is_warned_and_no_issue_is_created(string? token)
    {
        var f = CreateFixture(token);

        await f.Sut.ExecuteAsync(IssueCmdline());

        f.Notification.Received(1).Warning(Arg.Any<string>());
        await f.GithubService.DidNotReceive().CreateIssueAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task When_token_is_stored_Then_issue_is_created_with_decrypted_token()
    {
        var f = CreateFixture(Encrypted("secret"));

        await f.Sut.ExecuteAsync(IssueCmdline());

        await f.GithubService.Received(1).CreateIssueAsync("The issue title", "secret");
    }

    [Fact]
    public async Task When_stored_token_cannot_be_decrypted_Then_user_is_warned_and_no_issue_is_created()
    {
        var f = CreateFixture("encrypted-on-another-machine");
        f.Enigma.Decrypt(Arg.Any<string>())
         .Throws(new CryptographicException("Key not valid for use in specified state."));

        await Should.NotThrowAsync(() => f.Sut.ExecuteAsync(IssueCmdline()));

        f.Notification.Received(1).Warning(Arg.Any<string>());
        await f.GithubService.DidNotReceive().CreateIssueAsync(Arg.Any<string>(), Arg.Any<string>());
        f.Logger.ReceivedLog(LogLevel.Warning).ShouldBeTrue();
    }

    #endregion

    #region Nested type: Fixture

    private sealed record Fixture(
        GithubIssueMacro Sut,
        ILogger<GithubIssueMacro> Logger,
        IGithubService GithubService,
        IUserGlobalNotificationService Notification,
        IEnigma Enigma
    );

    #endregion
}