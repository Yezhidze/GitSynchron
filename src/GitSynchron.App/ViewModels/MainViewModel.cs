using CommunityToolkit.Mvvm.ComponentModel;
using GitSynchron.App.Services;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Services;

namespace GitSynchron.App.ViewModels;

/// <summary>
/// Главная view-модель окна. Хранит текущий экран (<see cref="CurrentViewModel"/>)
/// и переключает экраны: вход → список → подтверждение → удаление; из списка можно открыть журнал.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly IGitHubService _gitHub;
    private readonly JournalService _journal;
    private readonly ILogRepository _log;
    private readonly IFileDialogService _files;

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
    /// <param name="journal">Запись в журнал (вход, список, удаление).</param>
    /// <param name="log">Хранилище журнала для окна журнала.</param>
    /// <param name="files">Окно «Сохранить как…».</param>
    public MainViewModel(IGitHubService gitHub, JournalService journal, ILogRepository log, IFileDialogService files)
    {
        _gitHub = gitHub;
        _journal = journal;
        _log = log;
        _files = files;
        ShowLogin();
    }

    /// <summary>Показывает экран входа и забывает токен.</summary>
    private void ShowLogin()
    {
        _token = string.Empty;
        _user = null;
        _reposViewModel = null;

        var login = new LoginViewModel(_gitHub, _journal);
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

        var repos = new ReposViewModel(_gitHub, _journal, _token, _user);
        repos.DeleteRequested += ShowConfirm;
        repos.LogoutRequested += ShowLogin;
        repos.JournalRequested += ShowJournal;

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

    /// <summary>Показывает окно журнала. «Назад» возвращает к списку с теми же галочками.</summary>
    private void ShowJournal()
    {
        var journal = new JournalViewModel(_log, _files);
        journal.BackRequested += BackToRepos;
        CurrentViewModel = journal;
        journal.LoadCommand.Execute(null);
    }

    /// <summary>Показывает экран удаления и сразу запускает удаление.</summary>
    private void ShowDelete(IReadOnlyList<Repo> repos)
    {
        var delete = new DeleteViewModel(_gitHub, _journal, _files, _token, _user?.Login ?? string.Empty, repos);
        delete.BackRequested += ShowRepos;
        CurrentViewModel = delete;
        delete.StartCommand.Execute(null);
    }
}
