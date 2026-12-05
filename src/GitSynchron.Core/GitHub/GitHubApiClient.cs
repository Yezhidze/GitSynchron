using System.Net.Http.Json;
using System.Text.Json;

namespace GitSynchron.Core.GitHub;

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
    /// <c>GET /users/{owner}/repos</c>. Токен доступа (если задан) передаётся
    /// заголовком <c>Authorization: Bearer</c>.
    /// </summary>
    public async Task<IReadOnlyList<GitHubRepository>> GetRepositoriesAsync(
        string owner, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);

        var uri = $"users/{Uri.EscapeDataString(owner)}/repos?per_page=100";
        var items = await _http.GetFromJsonAsync<List<GitHubRepositoryDto>>(
            uri, JsonOptions, cancellationToken).ConfigureAwait(false);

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