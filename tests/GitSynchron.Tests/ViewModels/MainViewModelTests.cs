using GitSynchron.App.ViewModels;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.ViewModels;

/// <summary>Тесты переходов между экранами в главном окне, включая окно журнала.</summary>
public sealed class MainViewModelTests
{
    private readonly FakeGitHubService _gitHub = new();
    private readonly FakeLogRepository _log = new();

    private MainViewModel CreateMain() => new(_gitHub, new JournalService(_log), _log, new FakeFileDialogService());

    private static async Task<ReposViewModel> LoginAsync(MainViewModel main)
    {
        var login = Assert.IsType<LoginViewModel>(main.CurrentViewModel);
        login.Token = "t";
        await login.LoginCommand.ExecuteAsync(null);
        var repos = Assert.IsType<ReposViewModel>(main.CurrentViewModel);
        await TestHelpers.WaitUntilAsync(() => !repos.IsBusy);
        return repos;
    }

    [Fact]
    public async Task FullFlow_LoginListConfirmDeleteBackLogout()
    {
        _gitHub.Repos.Add(FakeGitHubService.R("a"));
        var main = CreateMain();

        var repos = await LoginAsync(main);
        Assert.Equal(1, repos.TotalCount);
        repos.SelectAllCommand.Execute(null);
        repos.DeleteSelectedCommand.Execute(null);

        var confirm = Assert.IsType<ConfirmViewModel>(main.CurrentViewModel);
        confirm.CancelCommand.Execute(null);
        Assert.Same(repos, main.CurrentViewModel);   // «Отмена» возвращает тот же список

        repos.DeleteSelectedCommand.Execute(null);
        confirm = Assert.IsType<ConfirmViewModel>(main.CurrentViewModel);
        confirm.IsConfirmed = true;
        confirm.ConfirmCommand.Execute(null);

        var delete = Assert.IsType<DeleteViewModel>(main.CurrentViewModel);
        await TestHelpers.WaitUntilAsync(() => delete.IsFinished);
        Assert.Equal(new[] { "me/a" }, _gitHub.Deleted);

        delete.BackCommand.Execute(null);
        var reloaded = Assert.IsType<ReposViewModel>(main.CurrentViewModel);
        reloaded.LogoutCommand.Execute(null);
        Assert.IsType<LoginViewModel>(main.CurrentViewModel);
    }

    [Fact]
    public async Task JournalButton_OpensJournal_WithEntries_AndBackReturnsSameList()
    {
        _gitHub.Repos.Add(FakeGitHubService.R("a"));
        var main = CreateMain();
        var repos = await LoginAsync(main);
        repos.ShownRepos[0].IsSelected = true;

        repos.OpenJournalCommand.Execute(null);

        var journal = Assert.IsType<JournalViewModel>(main.CurrentViewModel);
        await TestHelpers.WaitUntilAsync(() => journal.TotalCount == 2);   // вход и загрузка списка
        journal.BackCommand.Execute(null);
        Assert.Same(repos, main.CurrentViewModel);
        Assert.Equal(1, repos.SelectedCount);                                // отметки сохранились
    }
}
