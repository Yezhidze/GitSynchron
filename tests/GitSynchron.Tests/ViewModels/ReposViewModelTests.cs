using GitSynchron.App.ViewModels;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Models.Journal;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.ViewModels;

/// <summary>Тесты экрана списка: загрузка, поиск, фильтры «Только форки» / «Только приватные», выбор и журнал.</summary>
public sealed class ReposViewModelTests
{
    private readonly FakeGitHubService _gitHub = new();
    private readonly FakeLogRepository _log = new();

    private async Task<ReposViewModel> LoadedAsync(params Repo[] repos)
    {
        _gitHub.Repos.AddRange(repos);
        var vm = new ReposViewModel(_gitHub, new JournalService(_log), "t", new GitHubUser { Id = 1, Login = "me" });
        await vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }

    private static string[] ShownNames(ReposViewModel vm) => vm.ShownRepos.Select(x => x.Repo.Name).ToArray();

    // Набор для проверки фильтров: обычный, форк, приватный, приватный форк, публичный форк с описанием.
    private Task<ReposViewModel> LoadedForFiltersAsync() => LoadedAsync(
        FakeGitHubService.R("plain"),
        FakeGitHubService.R("fork1", fork: true),
        FakeGitHubService.R("priv1", isPrivate: true),
        FakeGitHubService.R("forkpriv", fork: true, isPrivate: true),
        FakeGitHubService.R("forkpub-abc", "hello", fork: true));

    [Fact]
    public async Task Load_FillsListAndCounters()
    {
        var vm = await LoadedAsync(FakeGitHubService.R("a"), FakeGitHubService.R("b"), FakeGitHubService.R("c"));

        Assert.Equal(3, vm.TotalCount);
        Assert.Equal(3, vm.ShownCount);
        Assert.Equal(0, vm.SelectedCount);
        Assert.False(vm.DeleteSelectedCommand.CanExecute(null));
    }

    [Fact]
    public async Task Load_IsWrittenToJournal()
    {
        await LoadedAsync(FakeGitHubService.R("a"));

        var entry = Assert.Single(_log.Entries);
        Assert.Equal(LogAction.LoadRepos, entry.Action);
        Assert.Equal(LogResult.Success, entry.Result);
        Assert.Equal("me", entry.Account);
    }

    [Fact]
    public async Task LoadError_ShowsMessage_AndIsWrittenToJournal()
    {
        _gitHub.LoadError = new GitHubApiException("Нет подключения к интернету.", new HttpRequestException());

        var vm = await LoadedAsync();

        Assert.Equal("Нет подключения к интернету.", vm.ErrorMessage);
        var entry = Assert.Single(_log.Entries);
        Assert.Equal(LogResult.Error, entry.Result);
        Assert.Equal("Нет подключения к интернету.", entry.ErrorMessage);
    }

    [Fact]
    public async Task Search_ByNameAndDescription_IgnoresCase()
    {
        var vm = await LoadedAsync(FakeGitHubService.R("Alpha"), FakeGitHubService.R("beta", "учебный проект"), FakeGitHubService.R("gamma"));

        vm.SearchText = "ALPHA";
        Assert.Equal(1, vm.ShownCount);
        vm.SearchText = "Учебный";
        Assert.Equal("beta", Assert.Single(vm.ShownRepos).Repo.Name);
        vm.SearchText = "";
        Assert.Equal(3, vm.ShownCount);
    }

    [Fact]
    public async Task OnlyForks_ShowsForksOnly()
    {
        var vm = await LoadedForFiltersAsync();

        vm.OnlyForks = true;

        Assert.Equal(new[] { "fork1", "forkpriv", "forkpub-abc" }, ShownNames(vm));
        Assert.Equal(5, vm.TotalCount);
    }

    [Fact]
    public async Task OnlyPrivate_ShowsPrivateOnly()
    {
        var vm = await LoadedForFiltersAsync();

        vm.OnlyPrivate = true;

        Assert.Equal(new[] { "priv1", "forkpriv" }, ShownNames(vm));
    }

    [Fact]
    public async Task Filters_AndSearch_WorkTogether()
    {
        var vm = await LoadedForFiltersAsync();

        vm.OnlyForks = true;
        vm.OnlyPrivate = true;
        Assert.Equal(new[] { "forkpriv" }, ShownNames(vm));

        vm.OnlyPrivate = false;
        vm.SearchText = "hello";
        Assert.Equal(new[] { "forkpub-abc" }, ShownNames(vm));
    }

    [Fact]
    public async Task HiddenRepos_LoseTheirTick_SoTheyAreNotDeletedByAccident()
    {
        var vm = await LoadedForFiltersAsync();
        vm.SelectAllCommand.Execute(null);
        Assert.Equal(5, vm.SelectedCount);

        vm.OnlyForks = true;   // plain и priv1 скрылись и потеряли галочку
        vm.OnlyForks = false;

        Assert.Equal(3, vm.SelectedCount);
        IReadOnlyList<Repo>? requested = null;
        vm.DeleteRequested += repos => requested = repos;
        vm.DeleteSelectedCommand.Execute(null);
        Assert.All(requested!, repo => Assert.True(repo.IsFork));
    }

    [Fact]
    public async Task NothingShown_DeleteIsDisabled()
    {
        var vm = await LoadedForFiltersAsync();
        vm.SelectAllCommand.Execute(null);

        vm.SearchText = "nothing-matches";

        Assert.Equal(0, vm.SelectedCount);
        Assert.False(vm.DeleteSelectedCommand.CanExecute(null));
    }

    [Fact]
    public async Task DeleteSelected_PassesOnlySelectedRepos()
    {
        var vm = await LoadedAsync(FakeGitHubService.R("a"), FakeGitHubService.R("b"));
        vm.ShownRepos[1].IsSelected = true;
        IReadOnlyList<Repo>? requested = null;
        vm.DeleteRequested += repos => requested = repos;

        vm.DeleteSelectedCommand.Execute(null);

        Assert.Equal("b", Assert.Single(requested!).Name);
    }

    [Fact]
    public async Task JournalButton_RaisesJournalRequested()
    {
        var vm = await LoadedAsync(FakeGitHubService.R("a"));
        bool requested = false;
        vm.JournalRequested += () => requested = true;

        vm.OpenJournalCommand.Execute(null);

        Assert.True(requested);
    }
}
