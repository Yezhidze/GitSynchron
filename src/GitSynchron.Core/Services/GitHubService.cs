using System.Net.Http.Headers;
using System.Net.Http.Json;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.Core.Services;

/// <summary>
/// Реализация <see cref="IGitHubService"/> через GitHub REST API и <see cref="HttpClient"/>.
/// </summary>
public sealed class GitHubService : IGitHubService
{
    /// <summary>Адрес GitHub REST API.</summary>
    public const string ApiBaseUrl = "https://api.github.com/";

    /// <summary>Сколько репозиториев просить за один запрос (максимум, который разрешает GitHub).</summary>
    public const int PageSize = 100;

    private readonly HttpClient _http;

    /// <summary>Создаёт сервис. <see cref="HttpClient"/> передаёт DI-контейнер (AddHttpClient).</summary>
    /// <param name="http">HTTP-клиент для запросов к GitHub.</param>
    public GitHubService(HttpClient http)
    {
        _http = http;
    }

    /// <inheritdoc />
    public async Task<GitHubUser> GetCurrentUserAsync(string token, CancellationToken ct = default)
    {
        using HttpResponseMessage response =
            await SendAsync(HttpMethod.Get, "user", token, GitHubOperation.CheckToken, ct);

        GitHubUser? user = await response.Content.ReadFromJsonAsync<GitHubUser>(ct);
        if (user == null)
        {
            throw new GitHubApiException("GitHub вернул пустой ответ о пользователе.");
        }

        // Срок действия и права токена приходят в заголовках, а не в теле ответа.
        // Поля init-only, поэтому собираем новый объект, а не дописываем в готовый.
        return new GitHubUser
        {
            Id = user.Id,
            Login = user.Login,
            Name = user.Name,
            AvatarUrl = user.AvatarUrl,
            TokenExpiresAt = GitHubTokenHeaders.ReadExpiration(response.Headers),
            TokenScopes = GitHubTokenHeaders.ReadScopes(response.Headers),
        };
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Repo>> GetRepositoriesAsync(string token, CancellationToken ct = default)
    {
        var allRepos = new List<Repo>();
        int page = 1;

        // GitHub отдаёт список страницами по 100 штук.
        // Запрашиваем страницы по очереди, пока не придёт пустая или неполная страница.
        while (true)
        {
            string url = $"user/repos?per_page={PageSize}&page={page}"
                + "&affiliation=owner,collaborator,organization_member&sort=full_name";

            using HttpResponseMessage response =
                await SendAsync(HttpMethod.Get, url, token, GitHubOperation.LoadRepositories, ct);

            List<Repo>? pageRepos = await response.Content.ReadFromJsonAsync<List<Repo>>(ct);
            if (pageRepos == null || pageRepos.Count == 0)
            {
                break;
            }

            allRepos.AddRange(pageRepos);

            if (pageRepos.Count < PageSize)
            {
                break;
            }

            page++;
        }

        return allRepos;
    }

    /// <inheritdoc />
    public async Task DeleteRepositoryAsync(string token, string owner, string name, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        string url = $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(name)}";

        // При успехе GitHub отвечает 204 No Content, читать из ответа нечего.
        using HttpResponseMessage response =
            await SendAsync(HttpMethod.Delete, url, token, GitHubOperation.DeleteRepository, ct);
    }

    /// <summary>
    /// Отправляет запрос с нужными заголовками и токеном. При ошибке бросает
    /// <see cref="GitHubApiException"/> с понятным сообщением.
    /// </summary>
    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string relativeUrl, string token, GitHubOperation operation, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        using var request = new HttpRequestMessage(method, ApiBaseUrl + relativeUrl);
        request.Headers.UserAgent.ParseAdd("GitSynchron/1.0");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new GitHubApiException(GitHubErrorTranslator.NoInternetMessage, ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            // Отмену никто не просил, значит, истёк таймаут HttpClient.
            throw new GitHubApiException(GitHubErrorTranslator.TimeoutMessage, ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            GitHubApiException error = GitHubErrorTranslator.FromResponse(response, operation);
            response.Dispose();
            throw error;
        }

        return response;
    }
}
