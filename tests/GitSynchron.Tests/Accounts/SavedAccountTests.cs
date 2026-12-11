using System.Text.Json;
using GitSynchron.Core.Models.Accounts;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.Tests.Accounts;

/// <summary>Тесты <see cref="SavedAccount"/>: текст для списка и создание записи из ответа GitHub.</summary>
public sealed class SavedAccountTests
{
    private static SavedAccount Account(DateTimeOffset? expires, TokenType type = TokenType.Classic, string tail = "a1b2") => new()
    {
        Login = "Yezhidze",
        TokenType = type,
        TokenTail = tail,
        ExpiresAt = expires,
    };

    [Fact]
    public void DisplayText_ForClassicToken_ShowsPrefixTailAndExpiry()
    {
        var account = Account(new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal("Yezhidze · ghp_…a1b2 · до 31.12.2026", account.DisplayText);
    }

    [Fact]
    public void DisplayText_WithoutExpiry_SaysNoExpiry()
    {
        var account = Account(null);

        Assert.Equal("Yezhidze · ghp_…a1b2 · бессрочный", account.DisplayText);
    }

    [Fact]
    public void DisplayText_ForFineGrainedToken_UsesLongPrefix()
    {
        var account = Account(null, TokenType.FineGrained, "9876");

        Assert.Equal("Yezhidze · github_pat_…9876 · бессрочный", account.DisplayText);
    }

    [Fact]
    public void DisplayText_ForUnknownToken_HasNoPrefix()
    {
        var account = Account(null, TokenType.Unknown, "4567");

        Assert.Equal("Yezhidze · …4567 · бессрочный", account.DisplayText);
    }

    [Fact]
    public void FromLogin_CopiesUserData_AndKeepsOnlyMaskOfToken()
    {
        const string token = "ghp_SECRETSECRETSECRETSECRETa1b2";
        var user = new GitHubUser
        {
            Login = "Yezhidze",
            AvatarUrl = "https://avatars.githubusercontent.com/u/5",
            TokenExpiresAt = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero),
            TokenScopes = new[] { "repo", "delete_repo" },
        };
        var now = new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);

        SavedAccount account = SavedAccount.FromLogin(user, token, now);

        Assert.Equal("Yezhidze", account.Login);
        Assert.Equal("https://avatars.githubusercontent.com/u/5", account.AvatarUrl);
        Assert.Equal(TokenType.Classic, account.TokenType);
        Assert.Equal("a1b2", account.TokenTail);
        Assert.Equal(user.TokenExpiresAt, account.ExpiresAt);
        Assert.Equal(new[] { "repo", "delete_repo" }, account.Scopes);
        Assert.Equal(now, account.LastLoginAt);
    }

    [Fact]
    public void Serialized_DoesNotContainTheToken_AndWritesTypeAsWord()
    {
        const string token = "ghp_SECRETSECRETSECRETSECRETa1b2";
        SavedAccount account = SavedAccount.FromLogin(new GitHubUser { Login = "me" }, token, DateTimeOffset.UnixEpoch);

        string json = JsonSerializer.Serialize(account);

        Assert.DoesNotContain("SECRET", json);
        Assert.Contains("\"TokenType\":\"Classic\"", json);
        Assert.Contains("\"TokenTail\":\"a1b2\"", json);

        SavedAccount? back = JsonSerializer.Deserialize<SavedAccount>(json);
        Assert.Equal(account.Login, back!.Login);
        Assert.Equal(TokenType.Classic, back.TokenType);
    }
}
