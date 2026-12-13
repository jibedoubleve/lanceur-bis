using Lanceur.SharedKernel.Extensions;
using Shouldly;
using Xunit;

namespace Lanceur.Tests.SharedKernel;

public sealed class PathExtensionsTest
{
    #region Methods

    [Theory]
    [InlineData(@"C:\folder\data.sqlite", @"C:\folder\data.sqlite")]
    [InlineData(@"""C:\my folder\data.sqlite""", @"C:\my folder\data.sqlite")]
    [InlineData(@"'C:\my folder\data.sqlite'", @"C:\my folder\data.sqlite")]
    [InlineData(@"   ""C:\data.sqlite""   ", @"C:\data.sqlite")]
    [InlineData(@""" C:\data.sqlite """, @"C:\data.sqlite")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void When_normalising_path_Then_surrounding_quotes_and_whitespace_are_removed(
        string input,
        string expected
    ) => input.NormalisePath().ShouldBe(expected);

    #endregion
}
