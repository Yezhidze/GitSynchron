using GitSynchron.App.ViewModels;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Services;

namespace GitSynchron.Tests.Fakes;

/// <summary>Общие помощники для тестов.</summary>
public static class TestHelpers
{
    /// <summary>
    /// Ждёт, пока условие станет истинным (удаление идёт в фоне, и тесту нужно дождаться нужного состояния).
    /// Если за 5 секунд условие не выполнилось, тест падает.
    /// </summary>
    public static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 5000)
    {
        DateTime end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > end)
            {
                throw new TimeoutException("Условие не выполнилось вовремя.");
            }

            await Task.Delay(10);
        }
    }

    /// <summary>Список репозиториев пользователя <c>me</c> по именам.</summary>
    public static IReadOnlyList<Repo> Repos(params string[] names)
    {
        return names.Select(name => FakeGitHubService.R(name)).ToList();
    }

    /// <summary>
    /// Создаёт экран удаления с поддельным GitHub и журналом в памяти.
    /// Интервал проверки интернета короткий, чтобы тесты не ждали по 10 секунд.
    /// </summary>
    public static DeleteViewModel CreateDeleteViewModel(FakeGitHubService gitHub, IReadOnlyList<Repo> repos,
        FakeLogRepository? log = null, FakeFileDialogService? files = null, int checkIntervalMs = 30)
    {
        return new DeleteViewModel(gitHub, new JournalService(log ?? new FakeLogRepository()),
            files ?? new FakeFileDialogService(), "token", "me", repos, TimeSpan.FromMilliseconds(checkIntervalMs));
    }
}
