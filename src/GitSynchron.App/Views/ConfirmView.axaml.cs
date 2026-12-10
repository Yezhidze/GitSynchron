using Avalonia.Controls;

namespace GitSynchron.App.Views;

/// <summary>Экран подтверждения удаления. Вся логика — во view-модели, здесь только разметка.</summary>
public partial class ConfirmView : UserControl
{
    /// <summary>Создаёт экран и загружает разметку из AXAML-файла.</summary>
    public ConfirmView()
    {
        InitializeComponent();
    }
}
