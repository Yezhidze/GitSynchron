using CommunityToolkit.Mvvm.ComponentModel;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.App.ViewModels;

/// <summary>Одна строка в списке репозиториев: сам репозиторий и галочка «выбран».</summary>
public partial class RepoItemViewModel : ObservableObject
{
    private readonly Action _selectionChanged;

    /// <summary>Отмечен ли репозиторий галочкой для удаления.</summary>
    [ObservableProperty]
    private bool _isSelected;

    /// <summary>Создаёт строку списка.</summary>
    /// <param name="repo">Репозиторий из GitHub.</param>
    /// <param name="selectionChanged">Что вызвать, когда меняется галочка (пересчёт счётчика).</param>
    public RepoItemViewModel(Repo repo, Action selectionChanged)
    {
        Repo = repo;
        _selectionChanged = selectionChanged;
    }

    /// <summary>Репозиторий, который показывает эта строка.</summary>
    public Repo Repo { get; }

    /// <summary>Вызывается CommunityToolkit после изменения <see cref="IsSelected"/>.</summary>
    partial void OnIsSelectedChanged(bool value)
    {
        _selectionChanged();
    }
}
