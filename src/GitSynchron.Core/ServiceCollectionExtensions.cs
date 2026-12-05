using GitSynchron.Core.Data;
using GitSynchron.Core.GitHub;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Регистрирует сервисы GitSynchron.Core: клиент GitHub API
    /// (как типизированный HttpClient) и репозиторий SQLite/Dapper.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="gitHubToken">Необязательный персональный токен GitHub.</param>
    /// <param name="connectionString">Строка подключения SQLite.</param>
    public static IServiceCollection AddGitSynchronCore(
        this IServiceCollection services,
        string connectionString,
        string? gitHubToken = null)
    {
        services.AddHttpClient<IGitHubApiClient, GitHubApiClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.github.com/", UriKind.Absolute);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("GitSynchron/1.0");

            if (!string.IsNullOrWhiteSpace(gitHubToken))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", gitHubToken);
            }
        });

        services.AddSingleton<ISyncItemRepository>(new SyncItemRepository(connectionString));

        return services;
    }
}