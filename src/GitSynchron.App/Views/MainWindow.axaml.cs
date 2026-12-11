using Avalonia.Controls;

namespace GitSynchron.App.Views;

/// <summary>
/// Главное окно программы. Внутри него по очереди показываются экраны (вход, список, удаление, журнал):
/// окно показывает <c>CurrentViewModel</c> из <c>MainViewModel</c>, а представление подбирает <see cref="ViewLocator"/>.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Создаёт окно и загружает разметку из AXAML-файла.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }
}