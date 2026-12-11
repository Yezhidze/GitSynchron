using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.Core.Abstractions.Accounts;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.Accounts;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Services;

namespace GitSynchron.App.ViewModels;

/// <summary>
/// Логика экрана входа: пользователь вводит токен (или выбирает сохранённый аккаунт) и нажимает «Войти».
/// Сохранённые аккаунты — по желанию: без хранилищ (<c>null</c>) экран работает как раньше.
/// </summary>
public partial class LoginViewModel : ViewModelBase
{
    private readonly IGitHubService _gitHub;
    private readonly JournalService _journal;
    private readonly ISavedAccountsRepository? _accounts;
    private readonly ITokenStore? _tokens;
    private readonly TimeProvider _time;

    // Какой сохранённый аккаунт подставил токен и какой именно токен. Нужно, чтобы при ошибке 401
    // удалить из списка именно его, а не аккаунт, если пользователь потом вписал другой токен вручную.
    private string? _loadedLogin;
    private string? _loadedToken;

    /// <summary>Персональный токен GitHub, который ввёл пользователь или подставил сохранённый аккаунт.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private string _token = string.Empty;

    /// <summary>Идёт проверка токена (кнопку «Войти» в это время нажать нельзя).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedCommand))]
    private bool _isBusy;

    /// <summary>Текст ошибки для пользователя; <c>null</c>, если ошибки нет.</summary>
    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>Сообщение для пользователя (например, что аккаунт удалён из списка); <c>null</c>, если его нет.</summary>
    [ObservableProperty]
    private string? _infoMessage;

    /// <summary>Предупреждение о сроке действия выбранного токена; <c>null</c>, если всё в порядке.</summary>
    [ObservableProperty]
    private string? _expiryWarning;

    /// <summary>Аккаунт, выбранный в выпадающем списке.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedCommand))]
    private SavedAccount? _selectedAccount;

    /// <summary>Флажок «Запомнить токен».</summary>
    [ObservableProperty]
    private bool _rememberToken;

    /// <summary>Создаёт view-модель входа.</summary>
    /// <param name="gitHub">Сервис GitHub для проверки токена.</param>
    /// <param name="journal">Журнал: сюда записывается результат входа.</param>
    /// <param name="accounts">Список сохранённых аккаунтов; <c>null</c> — функция выключена.</param>
    /// <param name="tokens">Защищённое хранилище токенов; <c>null</c> — функция выключена.</param>
    /// <param name="time">Источник текущего времени; в тестах подменяется.</param>
    public LoginViewModel(IGitHubService gitHub, JournalService journal,
        ISavedAccountsRepository? accounts = null, ITokenStore? tokens = null, TimeProvider? time = null)
    {
        _gitHub = gitHub;
        _journal = journal;
        _accounts = accounts;
        _tokens = tokens;
        _time = time ?? TimeProvider.System;

        // Когда список меняется, разметка должна узнать, показывать ли его.
        SavedAccounts.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasSavedAccounts));
    }

    /// <summary>Возникает после успешного входа: передаёт токен и пользователя.</summary>
    public event Action<string, GitHubUser>? LoggedIn;

    /// <summary>Сохранённые аккаунты для выпадающего списка (последний вход сверху).</summary>
    public ObservableCollection<SavedAccount> SavedAccounts { get; } = new();

    /// <summary>Есть ли что показать в выпадающем списке.</summary>
    public bool HasSavedAccounts => SavedAccounts.Count > 0;

    /// <summary>
    /// Можно ли запоминать токены: оба хранилища переданы и на этой системе есть защищённое хранилище.
    /// Если нельзя, флажок «Запомнить токен» скрыт.
    /// </summary>
    public bool CanRemember => _accounts != null && _tokens is { IsSupported: true };

    /// <summary>Загружает сохранённые аккаунты в выпадающий список.</summary>
    [RelayCommand]
    private async Task LoadSavedAccountsAsync()
    {
        if (!CanRemember)
        {
            return;
        }

        try
        {
            IReadOnlyList<SavedAccount> accounts = await _accounts!.GetAllAsync();
            SavedAccounts.Clear();
            foreach (SavedAccount account in accounts)
            {
                SavedAccounts.Add(account);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Файл недоступен — просто не показываем список, вход по токену работает как обычно.
            SavedAccounts.Clear();
        }
    }

    /// <summary>
    /// Срабатывает при выборе аккаунта в списке (метод генерирует CommunityToolkit.Mvvm для
    /// свойства <see cref="SelectedAccount"/>). Запускает подстановку токена из хранилища.
    /// </summary>
    partial void OnSelectedAccountChanged(SavedAccount? value)
    {
        _ = ApplySelectedAccountAsync(value);
    }

    /// <summary>Достаёт токен выбранного аккаунта из хранилища и подставляет его в скрытое поле.</summary>
    private async Task ApplySelectedAccountAsync(SavedAccount? account)
    {
        // Снятие выбора (null) сообщения не трогает: иначе стёрлось бы, например, сообщение об ошибке 401.
        if (account == null || _tokens == null)
        {
            return;
        }

        ErrorMessage = null;
        InfoMessage = null;
        ExpiryWarning = null;

        try
        {
            string? token = await _tokens.GetTokenAsync(account.Login);
            if (token == null)
            {
                ErrorMessage = $"Токен для {account.Login} не найден в хранилище. Введите его заново.";
                ForgetLoadedToken();
                return;
            }

            Token = token;
            _loadedLogin = account.Login;
            _loadedToken = token;
            RememberToken = true;
            ExpiryWarning = account.GetExpiryWarning(_time.GetUtcNow());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ErrorMessage = "Не удалось прочитать токен из хранилища системы: " + ex.Message;
            ForgetLoadedToken();
        }
    }

    /// <summary>Команда «Удалить из списка»: удаляет и метаданные, и сам токен из хранилища.</summary>
    [RelayCommand(CanExecute = nameof(CanRemoveSelected))]
    private async Task RemoveSelectedAsync()
    {
        if (SelectedAccount is not { } account)
        {
            return;
        }

        await ForgetAccountAsync(account.Login);
        InfoMessage = $"Аккаунт {account.Login} удалён из списка, его токен стёрт из хранилища.";
    }

    private bool CanRemoveSelected() => !IsBusy && SelectedAccount != null;

    /// <summary>Команда «Войти»: проверяет токен запросом к GitHub.</summary>
    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        InfoMessage = null;

        string token = Token.Trim();
        try
        {
            GitHubUser user = await _gitHub.GetCurrentUserAsync(token);
            await _journal.LogLoginAsync(user.Login, null);
            await RememberAfterLoginAsync(user, token);
            LoggedIn?.Invoke(token, user);
        }
        catch (GitHubApiException ex)
        {
            ErrorMessage = ex.Message;
            await _journal.LogLoginAsync(null, ex.Message);

            // 401 на сохранённом токене: токен отозван или истёк, хранить его дальше бессмысленно.
            if (ex.StatusCode == 401 && _loadedLogin is { } login && token == _loadedToken)
            {
                await ForgetAccountAsync(login);
                InfoMessage = $"Сохранённый токен для {login} больше не действует. Аккаунт удалён из списка.";
            }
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

    /// <summary>
    /// После успешного входа: если стоит «Запомнить токен», сохраняет токен в хранилище системы,
    /// а метаданные — в <c>accounts.json</c> (заодно обновляется время последнего входа).
    /// Ошибка сохранения не мешает войти: сохранение — только удобство.
    /// </summary>
    private async Task RememberAfterLoginAsync(GitHubUser user, string token)
    {
        if (!CanRemember || !RememberToken)
        {
            return;
        }

        try
        {
            SavedAccount account = SavedAccount.FromLogin(user, token, _time.GetUtcNow());
            await _tokens!.SaveTokenAsync(user.Login, token);
            await _accounts!.SaveAsync(account);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Вход уже прошёл, поэтому ошибку сохранения не считаем ошибкой входа,
            // но и не прячем: пользователь должен знать, что токен не запомнен.
            InfoMessage = "Вход выполнен, но токен не удалось запомнить: " + ex.Message;
        }
    }

    /// <summary>Удаляет аккаунт из списка и его токен из хранилища.</summary>
    private async Task ForgetAccountAsync(string login)
    {
        try
        {
            if (_tokens != null)
            {
                await _tokens.DeleteTokenAsync(login);
            }

            if (_accounts != null)
            {
                await _accounts.RemoveAsync(login);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ErrorMessage = "Не удалось удалить сохранённый аккаунт: " + ex.Message;
        }

        SavedAccount? item = SavedAccounts.FirstOrDefault(a => string.Equals(a.Login, login, StringComparison.OrdinalIgnoreCase));
        if (item != null)
        {
            SavedAccounts.Remove(item);
        }

        if (string.Equals(_loadedLogin, login, StringComparison.OrdinalIgnoreCase))
        {
            // Подставленный токен тоже убираем, чтобы он не остался в поле после удаления.
            if (Token == _loadedToken)
            {
                Token = string.Empty;
            }

            ForgetLoadedToken();
        }

        SelectedAccount = null;
        ExpiryWarning = null;
    }

    private void ForgetLoadedToken()
    {
        _loadedLogin = null;
        _loadedToken = null;
    }
}
