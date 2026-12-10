using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace GitSynchron.App.Services;

/// <summary>Настоящее окно сохранения файла: использует StorageProvider главного окна Avalonia.</summary>
public sealed class FileDialogService : IFileDialogService
{
    /// <inheritdoc />
    public async Task<string?> PickSaveFileAsync(string title, string suggestedFileName, string filterName, string pattern)
    {
        // Окно выбора файла привязывается к главному окну приложения.
        var lifetime = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        TopLevel? topLevel = lifetime?.MainWindow;
        if (topLevel == null)
        {
            return null;
        }

        var options = new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedFileName,
            DefaultExtension = Path.GetExtension(pattern),
            FileTypeChoices = new[] { new FilePickerFileType(filterName) { Patterns = new[] { pattern } } },
        };

        IStorageFile? file = await topLevel.StorageProvider.SaveFilePickerAsync(options);
        return file?.TryGetLocalPath();
    }
}
