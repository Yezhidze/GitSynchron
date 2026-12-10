using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.App.ViewModels;

/// <summary>Логика экрана подтверждения перед удалением.</summary>
public partial class ConfirmViewModel : ViewModelBase
{
    /// <summary>Пользователь поставил галочку «Я понимаю, что удаление необратимо».</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private bool _isConfirmed;

    /// <summary>Создаёт view-модель подтверждения.</summary>
    /// <param name="repos">Репозитории, которые пользователь выбрал для удаления.</param>
    public ConfirmViewModel(IReadOnlyList<Repo> repos)
    {
        Repos = repos;

        int forks = 0;
        foreach (Repo repo in repos)
        {
            if (repo.IsFork)
            {
                forks++;
            }
        }

        ForkCount = forks;
    }

    /// <summary>Пользователь подтвердил удаление: передаёт список репозиториев.</summary>
    public event Action<IReadOnlyList<Repo>>? Confirmed;

    /// <summary>Пользователь отказался и хочет вернуться к списку.</summary>
    public event Action? Cancelled;

    /// <summary>Репозитории, которые будут удалены.</summary>
    public IReadOnlyList<Repo> Repos { get; }

    /// <summary>Сколько репозиториев будет удалено.</summary>
    public int Count => Repos.Count;

    /// <summary>Сколько среди выбранных форков.</summary>
    public int ForkCount { get; }

    /// <summary>Есть ли среди выбранных форки (чтобы показать предупреждение).</summary>
    public bool HasForks => ForkCount > 0;

    /// <summary>Главное предупреждение.</summary>
    public string Warning =>
        $"Будет удалено репозиториев: {Count}. Удаление необратимо — восстановить их будет нельзя.";

    /// <summary>Предупреждение про форки; пустая строка, если форков нет.</summary>
    public string ForkWarning => HasForks
        ? $"Среди выбранных есть форки: {ForkCount}. Исходные репозитории не пострадают, "
            + "но ваши изменения в этих форках будут потеряны."
        : string.Empty;

    /// <summary>Команда «Удалить»: доступна только после галочки подтверждения.</summary>
    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        Confirmed?.Invoke(Repos);
    }

    /// <summary>Подтвердить можно только после галочки.</summary>
    private bool CanConfirm()
    {
        return IsConfirmed;
    }

    /// <summary>Команда «Отмена»: вернуться к списку без удаления.</summary>
    [RelayCommand]
    private void Cancel()
    {
        Cancelled?.Invoke();
    }
}
