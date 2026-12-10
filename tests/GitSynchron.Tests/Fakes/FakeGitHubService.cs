using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Services;

namespace GitSynchron.Tests.Fakes;

/// <summary>
/// Поддельный сервис GitHub для тестов view-моделей. Ничего не отправляет в сеть:
/// возвращает заданный список репозиториев, «удаляет» их в память и умеет изображать
/// ошибки GitHub и пропажу интернета.
/// </summary>
public sealed class FakeGitHubService : IGitHubService
{
    private volatile bool _online = true;
    private int _userChecks;

    /// <summary>Репозитории, которые вернёт <see cref="GetRepositoriesAsync"/>.</summary>
    public List<Repo> Repos { get; } = new();

    /// <summary>Если задано, вход заканчивается этой ошибкой.</summary>
    public Exception? LoginError { get; set; }

    /// <summary>Если задано, загрузка списка заканчивается этой ошибкой.</summary>
    public Exception? LoadError { get; set; }

    /// <summary>Ошибки удаления по имени репозитория.</summary>
    public Dictionary<string, Exception> DeleteErrors { get; } = new();

    /// <summary>Успешно «удалённые» репозитории в формате <c>владелец/имя</c>, по порядку.</summary>
    public List<string> Deleted { get; } = new();

    /// <summary>Вызывается перед каждым удалением (например, чтобы нажать «Остановить»).</summary>
    public Action<string>? OnDelete { get; set; }

    /// <summary>Есть ли «интернет». Без него все запросы бросают <see cref="NetworkError"/>.</summary>
    public bool Online
    {
        get => _online;
        set => _online = value;
    }

    /// <summary>Перед удалением репозитория с этим именем интернет «пропадёт» (один раз).</summary>
    public string? DropConnectionBefore { get; set; }

    /// <summary>Какой ошибкой изображается отсутствие интернета.</summary>
    public Exception NetworkError { get; set; } =
        new GitHubApiException(GitHubErrorTranslator.NoInternetMessage, new HttpRequestException("нет сети"));

    /// <summary>Сколько раз вызывали проверку пользователя (по ней приложение проверяет, вернулся ли интернет).</summary>
    public int UserChecks => _userChecks;

    /// <inheritdoc />
    public Task<GitHubUser> GetCurrentUserAsync(string token, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _userChecks);
        if (!Online)
        {
            throw NetworkError;
        }

        if (LoginError != null)
        {
            throw LoginError;
        }

        return Task.FromResult(new GitHubUser { Id = 1, Login = "me" });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Repo>> GetRepositoriesAsync(string token, CancellationToken ct = default)
    {
        if (LoadError != null)
        {
            throw LoadError;
        }

        return Task.FromResult<IReadOnlyList<Repo>>(Repos.ToList());
    }

    /// <inheritdoc />
    public Task DeleteRepositoryAsync(string token, string owner, string name, CancellationToken ct = default)
    {
        OnDelete?.Invoke(name);

        if (name == DropConnectionBefore && Online)
        {
            Online = false;
            DropConnectionBefore = null;
        }

        if (!Online)
        {
            throw NetworkError;
        }

        if (DeleteErrors.TryGetValue(name, out Exception? error))
        {
            throw error;
        }

        lock (Deleted)
        {
            Deleted.Add(owner + "/" + name);
        }

        return Task.CompletedTask;
    }

    /// <summary>Короткий способ создать репозиторий пользователя <c>me</c> для теста.</summary>
    public static Repo R(string name, string? description = null, bool fork = false, bool isPrivate = false) => new()
    {
        Name = name,
        FullName = "me/" + name,
        Description = description,
        IsFork = fork,
        IsPrivate = isPrivate,
        OwnerInfo = new RepoOwner { Login = "me" },
    };
}
