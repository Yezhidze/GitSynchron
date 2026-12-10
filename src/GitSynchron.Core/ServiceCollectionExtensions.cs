using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.Core;

/// <summary>Расширения для регистрации сервисов ядра в DI-контейнере.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Регистрирует сервисы GitSynchron.Core.</summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="gitHubToken">Необязательный персональный токен GitHub API.</param>
    public static IServiceCollection AddGitSynchronCore(
        this IServiceCollection services,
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

        // Новый сервис GitHub: токен передаётся в каждый запрос, поэтому здесь его нет.
        services.AddHttpClient<IGitHubService, GitHubService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }
}