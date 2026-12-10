using Avalonia.Controls;

namespace GitSynchron.App.Views;

/// <summary>Экран со списком репозиториев. Вся логика — во view-модели, здесь только разметка.</summary>
public partial class ReposView : UserControl
{
    /// <summary>Создаёт экран и загружает разметку из AXAML-файла.</summary>
    public ReposView()
    {
        InitializeComponent();
    }
}
