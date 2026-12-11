using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Services;

namespace GitSynchron.App.ViewModels;

/// <summary>Логика экрана входа: пользователь вводит токен и нажимает «Войти».</summary>
public partial class LoginViewModel : ViewModelBase
{
    private readonly IGitHubService _gitHub;
    private readonly JournalService _journal;

    /// <summary>Персональный токен GitHub, который ввёл пользователь.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private string _token = string.Empty;

    /// <summary>Идёт проверка токена (кнопку «Войти» в это время нажать нельзя).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private bool _isBusy;

    /// <summary>Текст ошибки для пользователя; <c>null</c>, если ошибки нет.</summary>
    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>Создаёт view-модель входа.</summary>
    /// <param name="gitHub">Сервис GitHub для проверки токена.</param>
    /// <param name="journal">Журнал: сюда записывается результат входа.</param>
    public LoginViewModel(IGitHubService gitHub, JournalService journal)
    {
        _gitHub = gitHub;
        _journal = journal;
    }

    /// <summary>Возникает после успешного входа: передаёт токен и пользователя.</summary>
    public event Action<string, GitHubUser>? LoggedIn;

    /// <summary>Команда «Войти»: проверяет токен запросом к GitHub.</summary>
    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            string token = Token.Trim();
            GitHubUser user = await _gitHub.GetCurrentUserAsync(token);
            await _journal.LogLoginAsync(user.Login, null);
            LoggedIn?.Invoke(token, user);
        }
        catch (GitHubApiException ex)
        {
            ErrorMessage = ex.Message;
            await _journal.LogLoginAsync(null, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Войти можно, если токен введён и проверка сейчас не идёт.</summary>
    private bool CanLogin()
    {
        return !IsBusy && !string.IsNullOrWhiteSpace(Token);
    }
}
