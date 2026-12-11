using GitSynchron.Core.Services;

namespace GitSynchron.Tests.Accounts;

/// <summary>Тесты разбора заголовков срока действия и прав токена.</summary>
public sealed class GitHubTokenHeadersTests
{
    [Fact]
    public void ParseExpiration_ReadsGitHubFormat_AsUtc()
    {
        DateTimeOffset? result = GitHubTokenHeaders.ParseExpiration("2026-12-31 23:59:58 UTC");

        Assert.Equal(new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.Zero), result);
        Assert.Equal(TimeSpan.Zero, result!.Value.Offset);
    }

    [Fact]
    public void ParseExpiration_ReadsIsoFormat_AsFallback()
    {
        DateTimeOffset? result = GitHubTokenHeaders.ParseExpiration("2026-12-31T10:00:00Z");

        Assert.Equal(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero), result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("когда-нибудь")]
    public void ParseExpiration_ReturnsNull_ForMissingOrBrokenValue(string? value)
    {
        Assert.Null(GitHubTokenHeaders.ParseExpiration(value));
    }

    [Fact]
    public void ParseScopes_SplitsByComma_AndTrimsSpaces()
    {
        IReadOnlyList<string> scopes = GitHubTokenHeaders.ParseScopes("repo, delete_repo ,read:org");

        Assert.Equal(new[] { "repo", "delete_repo", "read:org" }, scopes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseScopes_ReturnsEmptyList_ForMissingValue(string? value)
    {
        Assert.Empty(GitHubTokenHeaders.ParseScopes(value));
    }
}
