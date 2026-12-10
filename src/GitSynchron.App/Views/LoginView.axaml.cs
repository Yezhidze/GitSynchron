using Avalonia.Controls;

namespace GitSynchron.App.Views;

/// <summary>Экран входа. Вся логика — во view-модели, здесь только разметка.</summary>
public partial class LoginView : UserControl
{
    /// <summary>Создаёт экран и загружает разметку из AXAML-файла.</summary>
    public LoginView()
    {
        InitializeComponent();
    }
}
