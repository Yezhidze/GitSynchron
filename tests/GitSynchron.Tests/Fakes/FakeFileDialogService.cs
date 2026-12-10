using GitSynchron.App.Services;

namespace GitSynchron.Tests.Fakes;

/// <summary>
/// Поддельное окно «Сохранить как»: сразу возвращает заданный путь
/// (или <c>null</c>, как будто пользователь нажал «Отмена») и запоминает, с чем его открывали.
/// </summary>
public sealed class FakeFileDialogService : IFileDialogService
{
    /// <summary>Путь, который «выберет» пользователь; <c>null</c> — отмена.</summary>
    public string? PathToReturn { get; set; }

    /// <summary>Сколько раз открывали окно.</summary>
    public int Calls { get; private set; }

    /// <summary>Заголовок последнего окна.</summary>
    public string? LastTitle { get; private set; }

    /// <summary>Предложенное имя файла в последнем окне.</summary>
    public string? LastSuggestedName { get; private set; }

    /// <summary>Фильтр файлов в последнем окне (например, <c>*.csv</c>).</summary>
    public string? LastPattern { get; private set; }

    /// <inheritdoc />
    public Task<string?> PickSaveFileAsync(string title, string suggestedFileName, string filterName, string pattern)
    {
        Calls++;
        LastTitle = title;
        LastSuggestedName = suggestedFileName;
        LastPattern = pattern;
        return Task.FromResult(PathToReturn);
    }
}
