using System.Net;
using System.Text;
using System.Text.Json;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Services;

namespace GitSynchron.Tests;

public sealed class GitHubApiClientTests
{
    [Fact]
    public async Task GetRepositoriesAsync_ReturnsExpectedRepositories()
    {
        var payload = """
            [
              { "id": 1, "name": "repo-a", "full_name": "dotnet/repo-a", "description": "First", "clone_url": "https://github.com/dotnet/repo-a.git", "private": false, "updated_at": "2026-01-01T00:00:00Z" },
              { "id": 2, "name": "repo-b", "full_name": "dotnet/repo-b", "description": null, "clone_url": "https://github.com/dotnet/repo-b.git", "private": true, "updated_at": null }
            ]
            """;

        var handler = new FakeHandler(HttpStatusCode.OK, payload);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.github.com/") };
        var client = new GitHubApiClient(http);

        var repos = await client.GetRepositoriesAsync("dotnet");

        Assert.Equal(2, repos.Count);
        Assert.Equal("dotnet/repo-a", repos[0].FullName);
        Assert.Equal("First", repos[0].Description);
        Assert.False(repos[0].IsPrivate);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), repos[0].UpdatedAt);
        Assert.Equal("dotnet/repo-b", repos[1].FullName);
        Assert.True(repos[1].IsPrivate);
    }

    [Fact]
    public async Task GetRepositoriesAsync_BuildsAgentHeaderAndOwnerPath()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, "[]");
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.github.com/") };
        var client = new GitHubApiClient(http);

        await client.GetRepositoriesAsync("octo-cat");

        Assert.Equal("/users/octo-cat/repos?per_page=100", handler.LastPath);
        Assert.NotNull(handler.LastUserAgent);
    }

    [Fact]
    public async Task GetRepositoriesAsync_ThrowsOnNullOwner()
    {
        using var http = new HttpClient { BaseAddress = new Uri("https://api.github.com/") };
        var client = new GitHubApiClient(http);

        await Assert.ThrowsAsync<ArgumentNullException>(() => client.GetRepositoriesAsync(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetRepositoriesAsync_ThrowsOnEmptyOwner(string owner)
    {
        using var http = new HttpClient { BaseAddress = new Uri("https://api.github.com/") };
        var client = new GitHubApiClient(http);

        await Assert.ThrowsAsync<ArgumentException>(() => client.GetRepositoriesAsync(owner));
    }

    private sealed class FakeHandler(HttpStatusCode statusCode, string json) : HttpMessageHandler
    {
        public string? LastPath { get; private set; }

        public string? LastUserAgent { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastPath = request.RequestUri?.PathAndQuery;
            LastUserAgent = request.Headers.UserAgent.ToString();

            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };

            return Task.FromResult(response);
        }
    }
}