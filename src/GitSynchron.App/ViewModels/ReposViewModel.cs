using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Services;

namespace GitSynchron.App.ViewModels;

/// <summary>Логика экрана со списком репозиториев: загрузка, поиск, фильтры, выбор и счётчики.</summary>
public partial class ReposViewModel : ViewModelBase
{
    private readonly IGitHubService _gitHub;
    private readonly JournalService _journal;
    private readonly string _token;

    // Все загруженные репозитории. На экране показываются только подходящие под поиск и фильтры (ShownRepos).
    private readonly List<RepoItemViewModel> _allRepos = new();

    /// <summary>Текст поиска по имени и описанию.</summary>
    [ObservableProperty]
    private string _searchText = string.Empty;

    /// <summary>Фильтр «Только форки»: показывать только форки.</summary>
    [ObservableProperty]
    private bool _onlyForks;

    /// <summary>Фильтр «Только приватные»: показывать только приватные репозитории.</summary>
    [ObservableProperty]
    private bool _onlyPrivate;

    /// <summary>Идёт загрузка списка.</summary>
    [ObservableProperty]
    private bool _isBusy;

    /// <summary>Текст ошибки для пользователя; <c>null</c>, если ошибки нет.</summary>
    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>Сколько репозиториев загружено всего.</summary>
    [ObservableProperty]
    private int _totalCount;

    /// <summary>Сколько репозиториев сейчас видно (после поиска и фильтров).</summary>
    [ObservableProperty]
    private int _shownCount;

    /// <summary>Сколько репозиториев отмечено галочкой.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedCommand))]
    private int _selectedCount;

    /// <summary>Создаёт view-модель списка.</summary>
    /// <param name="gitHub">Сервис GitHub.</param>
    /// <param name="journal">Журнал: сюда записывается загрузка списка.</param>
    /// <param name="token">Токен, с которым пользователь вошёл.</param>
    /// <param name="user">Вошедший пользователь.</param>
    public ReposViewModel(IGitHubService gitHub, JournalService journal, string token, GitHubUser user)
    {
        _gitHub = gitHub;
        _journal = journal;
        _token = token;
        UserLogin = user.Login;
    }

    /// <summary>Пользователь нажал «Удалить выбранные»: передаёт список выбранных репозиториев.</summary>
    public event Action<IReadOnlyList<Repo>>? DeleteRequested;

    /// <summary>Пользователь нажал «Выйти».</summary>
    public event Action? LogoutRequested;

    /// <summary>Пользователь нажал «Журнал».</summary>
    public event Action? JournalRequested;

    /// <summary>Логин вошедшего пользователя (для заголовка).</summary>
    public string UserLogin { get; }

    /// <summary>Репозитории, которые видны на экране после поиска и фильтров.</summary>
    public ObservableCollection<RepoItemViewModel> ShownRepos { get; } = new();

    /// <summary>Команда «Обновить»: загружает список репозиториев с GitHub.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            IReadOnlyList<Repo> repos = await _gitHub.GetRepositoriesAsync(_token);

            _allRepos.Clear();
            foreach (Repo repo in repos)
            {
                _allRepos.Add(new RepoItemViewModel(repo, UpdateSelectedCount));
            }

            TotalCount = _allRepos.Count;
            ApplyFilter();
            await _journal.LogLoadReposAsync(UserLogin, null);
        }
        catch (GitHubApiException ex)
        {
            ErrorMessage = ex.Message;
            await _journal.LogLoadReposAsync(UserLogin, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Команда «Выбрать все»: отмечает все видимые репозитории.</summary>
    [RelayCommand]
    private void SelectAll()
    {
        foreach (RepoItemViewModel item in ShownRepos)
        {
            item.IsSelected = true;
        }
    }

    /// <summary>Команда «Снять выбор»: снимает все галочки.</summary>
    [RelayCommand]
    private void ClearSelection()
    {
        foreach (RepoItemViewModel item in _allRepos)
        {
            item.IsSelected = false;
        }
    }

    /// <summary>Команда «Удалить выбранные»: передаёт выбранные репозитории на экран подтверждения.</summary>
    [RelayCommand(CanExecute = nameof(CanDeleteSelected))]
    private void DeleteSelected()
    {
        var selected = new List<Repo>();
        foreach (RepoItemViewModel item in _allRepos)
        {
            if (item.IsSelected)
            {
                selected.Add(item.Repo);
            }
        }

        DeleteRequested?.Invoke(selected);
    }

    /// <summary>Удалять можно, только если что-то выбрано.</summary>
    private bool CanDeleteSelected()
    {
        return SelectedCount > 0;
    }

    /// <summary>Команда «Журнал»: открывает окно журнала операций.</summary>
    [RelayCommand]
    private void OpenJournal()
    {
        JournalRequested?.Invoke();
    }

    /// <summary>Команда «Выйти».</summary>
    [RelayCommand]
    private void Logout()
    {
        LogoutRequested?.Invoke();
    }

    /// <summary>Вызывается CommunityToolkit при каждом изменении текста поиска.</summary>
    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    /// <summary>Вызывается CommunityToolkit, когда включают или выключают «Только форки».</summary>
    partial void OnOnlyForksChanged(bool value)
    {
        ApplyFilter();
    }

    /// <summary>Вызывается CommunityToolkit, когда включают или выключают «Только приватные».</summary>
    partial void OnOnlyPrivateChanged(bool value)
    {
        ApplyFilter();
    }

    /// <summary>
    /// Заново заполняет <see cref="ShownRepos"/> по тексту поиска и фильтрам (все условия вместе, через «И»).
    /// Со скрытых репозиториев галочка снимается, чтобы не удалить то, чего пользователь не видит.
    /// </summary>
    private void ApplyFilter()
    {
        string text = (SearchText ?? string.Empty).Trim();

        ShownRepos.Clear();
        foreach (RepoItemViewModel item in _allRepos)
        {
            if (Matches(item.Repo, text) && PassesFilters(item.Repo))
            {
                ShownRepos.Add(item);
            }
            else
            {
                item.IsSelected = false;
            }
        }

        ShownCount = ShownRepos.Count;
        UpdateSelectedCount();
    }

    /// <summary>Подходит ли репозиторий под включённые фильтры «Только форки» и «Только приватные».</summary>
    private bool PassesFilters(Repo repo)
    {
        if (OnlyForks && !repo.IsFork)
        {
            return false;
        }

        if (OnlyPrivate && !repo.IsPrivate)
        {
            return false;
        }

        return true;
    }

    /// <summary>Подходит ли репозиторий под текст поиска (без учёта регистра).</summary>
    private static bool Matches(Repo repo, string text)
    {
        if (text.Length == 0)
        {
            return true;
        }

        if (repo.FullName.Contains(text, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return repo.Description != null
            && repo.Description.Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Пересчитывает, сколько репозиториев отмечено.</summary>
    private void UpdateSelectedCount()
    {
        int count = 0;
        foreach (RepoItemViewModel item in _allRepos)
        {
            if (item.IsSelected)
            {
                count++;
            }
        }

        SelectedCount = count;
    }
}
