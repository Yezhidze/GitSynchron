namespace GitSynchron.App.Services;

/// <summary>
/// Окно «Сохранить как…». Вынесено в интерфейс, чтобы view-модели не зависели от Avalonia
/// и их можно было проверять без настоящих окон.
/// </summary>
public interface IFileDialogService
{
    /// <summary>Спрашивает у пользователя, куда сохранить файл.</summary>
    /// <param name="title">Заголовок окна.</param>
    /// <param name="suggestedFileName">Имя файла, которое предлагается по умолчанию.</param>
    /// <param name="filterName">Название типа файлов, например «CSV-файл».</param>
    /// <param name="pattern">Шаблон имени, например <c>*.csv</c>.</param>
    /// <returns>Полный путь к файлу или <c>null</c>, если пользователь отказался.</returns>
    Task<string?> PickSaveFileAsync(string title, string suggestedFileName, string filterName, string pattern);
}
