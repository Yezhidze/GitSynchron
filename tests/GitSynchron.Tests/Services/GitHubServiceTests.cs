using System.Net;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.Services;

/// <summary>
/// Тесты <see cref="GitHubService"/>. Вместо настоящего GitHub используется <see cref="FakeHttpHandler"/>:
/// проверяем, какие запросы уходят и как разбираются ответы и ошибки.
/// </summary>
public sealed class GitHubServiceTests
{
    private readonly FakeHttpHandler _handler = new();
    private readonly GitHubService _service;

    public GitHubServiceTests()
    {
        _service = new GitHubService(new HttpClient(_handler));
    }

    [Fact]
    public async Task GetCurrentUser_SendsTokenAndHeaders_AndReadsUser()
    {
        _handler.Returns(HttpStatusCode.OK, """{"id":5,"login":"Yezhidze","name":"Алексей"}""");

        var user = await _service.GetCurrentUserAsync("  tok123  ");

        Assert.Equal("Yezhidze", user.Login);
        Assert.Equal("Алексей", user.Name);
        var request = Assert.Single(_handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.github.com/user", request.RequestUri!.ToString());
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal("tok123", request.Headers.Authorization.Parameter); // пробелы вокруг токена убраны
        Assert.Contains("GitSynchron", request.Headers.UserAgent.ToString());
        Assert.Equal("application/vnd.github+json", request.Headers.Accept.ToString());
        Assert.Equal("2022-11-28", request.Headers.GetValues("X-GitHub-Api-Version").Single());
    }

    [Fact]
    public async Task GetCurrentUser_ReadsExpirationScopesAndAvatar_FromResponse()
    {
        _handler.Returns(HttpStatusCode.OK, """{"id":5,"login":"Yezhidze","avatar_url":"https://avatars.githubusercontent.com/u/5"}""",
            response =>
            {
                response.Headers.Add("github-authentication-token-expiration", "2026-12-31 00:00:00 UTC");
                response.Headers.Add("X-OAuth-Scopes", "repo, delete_repo");
            });

        var user = await _service.GetCurrentUserAsync("t");

        Assert.Equal("https://avatars.githubusercontent.com/u/5", user.AvatarUrl);
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero), user.TokenExpiresAt);
        Assert.Equal(new[] { "repo", "delete_repo" }, user.TokenScopes);
    }

    [Fact]
    public async Task GetCurrentUser_WithoutTokenHeaders_GivesNoExpiryAndNoScopes()
    {
        _handler.Returns(HttpStatusCode.OK, """{"id":5,"login":"Yezhidze"}""");

        var user = await _service.GetCurrentUserAsync("t");

        Assert.Null(user.TokenExpiresAt);
        Assert.Empty(user.TokenScopes);
        Assert.Null(user.AvatarUrl);
        Assert.Equal("Yezhidze", user.Login); // прежние поля читаются как раньше
    }

    [Fact]
    public async Task GetCurrentUser_FineGrainedToken_EmptyScopesHeader_GivesEmptyList()
    {
        _handler.Returns(HttpStatusCode.OK, """{"id":5,"login":"Yezhidze"}""",
            response => response.Headers.Add("X-OAuth-Scopes", ""));

        var user = await _service.GetCurrentUserAsync("github_pat_x");

        Assert.Empty(user.TokenScopes);
    }
    [Fact]
    public async Task GetRepositories_ReadsAllPages_UntilShortPage()
    {
        _handler.Returns(HttpStatusCode.OK, FakeHttpHandler.ReposJson(100))
                .Returns(HttpStatusCode.OK, FakeHttpHandler.ReposJson(3, start: 100));

        var repos = await _service.GetRepositoriesAsync("t");

        Assert.Equal(103, repos.Count);
        Assert.Equal(2, _handler.Requests.Count);
        Assert.Contains("per_page=100&page=1", _handler.Requests[0].RequestUri!.Query);
        Assert.Contains("page=2", _handler.Requests[1].RequestUri!.Query);
        Assert.Equal("me", repos[0].Owner);
    }

    [Fact]
    public async Task GetRepositories_StopsOnEmptyPage()
    {
        _handler.Returns(HttpStatusCode.OK, FakeHttpHandler.ReposJson(100)).Returns(HttpStatusCode.OK, "[]");

        var repos = await _service.GetRepositoriesAsync("t");

        Assert.Equal(100, repos.Count);
        Assert.Equal(2, _handler.Requests.Count);
    }

    [Fact]
    public async Task Delete_SendsDeleteRequestToRepositoryUrl()
    {
        _handler.Returns(HttpStatusCode.NoContent);

        await _service.DeleteRepositoryAsync("t", "Yezhidze", "old.repo");

        var request = Assert.Single(_handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.github.com/repos/Yezhidze/old.repo", request.RequestUri!.ToString());
    }

    [Fact]
    public async Task Status401_GivesRussianTokenMessage()
    {
        _handler.Returns(HttpStatusCode.Unauthorized);

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.GetCurrentUserAsync("bad"));

        Assert.Equal(401, ex.StatusCode);
        Assert.Contains("Токен", ex.Message);
        Assert.False(ex.IsRateLimit);
        Assert.False(ex.IsNetworkError);
    }

    [Fact]
    public async Task Status403OnDelete_MentionsDeleteRepoScope()
    {
        _handler.Returns(HttpStatusCode.Forbidden);

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.DeleteRepositoryAsync("t", "a", "b"));

        Assert.Equal(403, ex.StatusCode);
        Assert.Contains("delete_repo", ex.Message);
    }

    [Fact]
    public async Task Status404OnDelete_SaysNotFound()
    {
        _handler.Returns(HttpStatusCode.NotFound);

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.DeleteRepositoryAsync("t", "a", "b"));

        Assert.Equal(404, ex.StatusCode);
        Assert.Contains("не найден", ex.Message);
        Assert.False(ex.IsNetworkError);
    }

    [Fact]
    public async Task Status403WithZeroRemaining_IsRateLimit_WithResetTime()
    {
        _handler.Returns(HttpStatusCode.Forbidden, "", response =>
        {
            response.Headers.Add("X-RateLimit-Remaining", "0");
            response.Headers.Add("X-RateLimit-Reset", "1800000000");
        });

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.GetRepositoriesAsync("t"));

        Assert.True(ex.IsRateLimit);
        Assert.Contains("лимит", ex.Message);
        Assert.Contains("после", ex.Message);
    }

    [Fact]
    public async Task Status429_IsRateLimit()
    {
        _handler.Returns(HttpStatusCode.TooManyRequests);

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.GetRepositoriesAsync("t"));

        Assert.True(ex.IsRateLimit);
        Assert.Equal(429, ex.StatusCode);
        Assert.False(ex.IsNetworkError);
    }

    [Fact]
    public async Task Status5xx_SaysServerUnavailable_WithCode()
    {
        _handler.Returns(HttpStatusCode.BadGateway);

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.GetRepositoriesAsync("t"));

        Assert.Contains("502", ex.Message);
    }

    [Fact]
    public async Task NoInternet_GivesNetworkError()
    {
        _handler.Throws(new HttpRequestException("dns"));

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.GetCurrentUserAsync("t"));

        Assert.Equal(GitHubErrorTranslator.NoInternetMessage, ex.Message);
        Assert.Null(ex.StatusCode);
        Assert.IsType<HttpRequestException>(ex.InnerException);
        Assert.True(ex.IsNetworkError);
    }

    [Fact]
    public async Task Timeout_GivesTimeoutMessage_AndCountsAsNetworkError()
    {
        _handler.Throws(new TaskCanceledException("timeout"));

        var ex = await Assert.ThrowsAsync<GitHubApiException>(() => _service.DeleteRepositoryAsync("t", "o", "n"));

        Assert.Equal(GitHubErrorTranslator.TimeoutMessage, ex.Message);
        Assert.True(ex.IsNetworkError);
    }

    [Fact]
    public async Task UserCancellation_IsNotTurnedIntoGitHubError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _service.DeleteRepositoryAsync("t", "a", "b", cts.Token));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyToken_IsRejectedBeforeRequest(string token)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetCurrentUserAsync(token));
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public void IsNetworkError_OnlyForExceptionsCausedByConnection()
    {
        Assert.True(new GitHubApiException("m", new HttpRequestException()).IsNetworkError);
        Assert.False(new GitHubApiException("m").IsNetworkError);
        Assert.False(new GitHubApiException("m", 403).IsNetworkError);
        Assert.False(new GitHubApiException("m", 429, true).IsNetworkError);
    }
}
