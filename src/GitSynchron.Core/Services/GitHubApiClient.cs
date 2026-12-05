using System.Net.Http.Json;
using System.Text.Json;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.Core.Services;

/// <summary>Клиент GitHub API на основе <see cref="HttpClient"/>.</summary>
public sealed class GitHubApiClient : IGitHubApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public GitHubApiClient(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Возвращает публичные репозитории пользователя/организации через
    /// <c>GET /users/{owner}/repos</c>.
    /// </summary>
    public async Task<IReadOnlyList<GitHubRepository>> GetRepositoriesAsync(
        string owner, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        var uri = $"users/{Uri.EscapeDataString(owner)}/repos?per_page=100";

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new GitHubApiException("Не удалось связаться с GitHub API.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new GitHubApiException(
                    $"GitHub API вернул статус {(int)response.StatusCode} ({response.StatusCode}).");
            }

            var items = await response.Content.ReadFromJsonAsync<List<GitHubRepositoryDto>>(
                JsonOptions, cancellationToken).ConfigureAwait(false);

            if (items is null)
            {
                return Array.Empty<GitHubRepository>();
            }

            return items
                .Select(d => new GitHubRepository(
                    d.Id,
                    d.Name,
                    d.FullName,
                    d.Description,
                    d.CloneUrl,
                    d.IsPrivate,
                    d.UpdatedAt ?? default))
                .ToArray();
        }
    }
}