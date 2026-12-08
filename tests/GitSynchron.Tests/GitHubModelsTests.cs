using System.Text.Json;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.Tests;

public sealed class GitHubModelsTests
{
    [Fact]
    public void Repo_DeserializesAllFieldsFromGitHubJson()
    {
        const string json = """
            {
              "id": 123456,
              "name": "GitSynchron",
              "full_name": "Yezhidze/GitSynchron",
              "html_url": "https://github.com/Yezhidze/GitSynchron",
              "description": "Тестовый репозиторий",
              "private": true,
              "fork": true,
              "archived": true,
              "updated_at": "2026-03-15T10:20:30Z",
              "owner": { "login": "Yezhidze", "id": 1 }
            }
            """;

        var repo = JsonSerializer.Deserialize<Repo>(json);

        Assert.NotNull(repo);
        Assert.Equal(123456, repo.Id);
        Assert.Equal("GitSynchron", repo.Name);
        Assert.Equal("Yezhidze", repo.Owner);
        Assert.Equal("Yezhidze/GitSynchron", repo.FullName);
        Assert.Equal("https://github.com/Yezhidze/GitSynchron", repo.HtmlUrl);
        Assert.Equal("Тестовый репозиторий", repo.Description);
        Assert.True(repo.IsPrivate);
        Assert.True(repo.IsFork);
        Assert.True(repo.IsArchived);
        Assert.Equal(new DateTimeOffset(2026, 3, 15, 10, 20, 30, TimeSpan.Zero), repo.UpdatedAt);
    }

    [Fact]
    public void GitHubUser_DeserializesLoginAndNullName()
    {
        const string json = """{ "id": 73596776, "login": "Yezhidze", "name": null }""";

        var user = JsonSerializer.Deserialize<GitHubUser>(json);

        Assert.NotNull(user);
        Assert.Equal(73596776, user.Id);
        Assert.Equal("Yezhidze", user.Login);
        Assert.Null(user.Name);
    }

    [Fact]
    public void GitHubApiException_StoresStatusCodeAndRateLimitFlag()
    {
        var ex = new GitHubApiException("Лимит запросов исчерпан", 403, isRateLimit: true);

        Assert.Equal("Лимит запросов исчерпан", ex.Message);
        Assert.Equal(403, ex.StatusCode);
        Assert.True(ex.IsRateLimit);

        var plain = new GitHubApiException("Нет сети");
        Assert.Null(plain.StatusCode);
        Assert.False(plain.IsRateLimit);
    }
}
