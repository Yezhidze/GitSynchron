using CommunityToolkit.Mvvm.ComponentModel;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.App.ViewModels;

/// <summary>
/// Главная view-модель окна. Хранит текущий экран (<see cref="CurrentViewModel"/>)
/// и переключает экраны: вход → список → подтверждение → удаление.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly IGitHubService _gitHub;

    // Токен и пользователь после входа. Токен хранится только в памяти, на диск не пишется.
    private string _token = string.Empty;
    private GitHubUser? _user;

    // Экран списка запоминаем, чтобы после «Отмена» вернуться к нему с теми же галочками.
    private ReposViewModel? _reposViewModel;

    /// <summary>Экран, который сейчас показан в окне.</summary>
    [ObservableProperty]
    private ViewModelBase? _currentViewModel;

    /// <summary>Создаёт главную view-модель и открывает экран входа.</summary>
    /// <param name="gitHub">Сервис GitHub (передаётся DI-контейнером).</param>
    public MainViewModel(IGitHubService gitHub)
    {
        _gitHub = gitHub;
        ShowLogin();
    }

    /// <summary>Показывает экран входа и забывает токен.</summary>
    private void ShowLogin()
    {
        _token = string.Empty;
        _user = null;
        _reposViewModel = null;

        var login = new LoginViewModel(_gitHub);
        login.LoggedIn += OnLoggedIn;
        CurrentViewModel = login;
    }

    /// <summary>После входа запоминает токен и пользователя и открывает список.</summary>
    private void OnLoggedIn(string token, GitHubUser user)
    {
        _token = token;
        _user = user;
        ShowRepos();
    }

    /// <summary>Создаёт экран списка и сразу запускает загрузку репозиториев.</summary>
    private void ShowRepos()
    {
        if (_user == null)
        {
            ShowLogin();
            return;
        }

        var repos = new ReposViewModel(_gitHub, _token, _user);
        repos.DeleteRequested += ShowConfirm;
        repos.LogoutRequested += ShowLogin;

        _reposViewModel = repos;
        CurrentViewModel = repos;
        repos.LoadCommand.Execute(null);
    }

    /// <summary>Показывает подтверждение для выбранных репозиториев.</summary>
    private void ShowConfirm(IReadOnlyList<Repo> selected)
    {
        var confirm = new ConfirmViewModel(selected);
        confirm.Confirmed += ShowDelete;
        confirm.Cancelled += BackToRepos;
        CurrentViewModel = confirm;
    }

    /// <summary>Возвращает к списку без перезагрузки (после «Отмена»).</summary>
    private void BackToRepos()
    {
        CurrentViewModel = _reposViewModel;
    }

    /// <summary>Показывает экран удаления и сразу запускает удаление.</summary>
    private void ShowDelete(IReadOnlyList<Repo> repos)
    {
        var delete = new DeleteViewModel(_gitHub, _token, repos);
        delete.BackRequested += ShowRepos;
        CurrentViewModel = delete;
        delete.StartCommand.Execute(null);
    }
}
