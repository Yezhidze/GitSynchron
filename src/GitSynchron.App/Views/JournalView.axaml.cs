using Avalonia.Controls;

namespace GitSynchron.App.Views;

/// <summary>Окно журнала. Вся логика — во view-модели, окно выбора файла открывает <c>IFileDialogService</c>.</summary>
public partial class JournalView : UserControl
{
    /// <summary>Создаёт экран и загружает разметку из AXAML-файла.</summary>
    public JournalView()
    {
        InitializeComponent();
    }
}
