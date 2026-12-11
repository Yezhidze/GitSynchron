using Avalonia.Controls;

namespace GitSynchron.App.Views;

/// <summary>Экран прогресса удаления и итогового отчёта. Вся логика — во view-модели, здесь только разметка.</summary>
public partial class DeleteView : UserControl
{
    /// <summary>Создаёт экран и загружает разметку из AXAML-файла.</summary>
    public DeleteView()
    {
        InitializeComponent();
    }
}
