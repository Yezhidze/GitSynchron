using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.App.Services;
using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Core.Models.Journal;

namespace GitSynchron.App.ViewModels;

/// <summary>
/// Логика окна журнала: загружает записи (сначала новые), фильтрует их по дате, результату и тексту
/// и сохраняет в CSV то, что осталось после фильтров.
/// </summary>
public partial class JournalViewModel : ViewModelBase
{
    /// <summary>Значение фильтра «Все результаты».</summary>
    public const string AllResults = "Все";

    /// <summary>Значение фильтра «только успешные».</summary>
    public const string SuccessOnly = "Успех";

    /// <summary>Значение фильтра «только ошибки».</summary>
    public const string ErrorsOnly = "Ошибка";

    /// <summary>Значение фильтра «только пропущенные».</summary>
    public const string SkippedOnly = "Пропущен";

    private readonly ILogRepository _log;
    private readonly IFileDialogService _files;

    // Все записи из базы. На экране показываются только подходящие под фильтры (Entries).
    private readonly List<LogEntry> _all = new();

    /// <summary>Фильтр «с даты» (включительно); <c>null</c> — без ограничения.</summary>
    [ObservableProperty]
    private DateTimeOffset? _dateFrom;

    /// <summary>Фильтр «по дату» (включительно); <c>null</c> — без ограничения.</summary>
    [ObservableProperty]
    private DateTimeOffset? _dateTo;

    /// <summary>Выбранный результат: «Все», «Успех» или «Ошибка».</summary>
    [ObservableProperty]
    private string _selectedResult = AllResults;

    /// <summary>Текст поиска по аккаунту, репозиторию и тексту ошибки.</summary>
    [ObservableProperty]
    private string _searchText = string.Empty;

    /// <summary>Идёт загрузка записей из базы.</summary>
    [ObservableProperty]
    private bool _isBusy;

    /// <summary>Сколько записей в журнале всего.</summary>
    [ObservableProperty]
    private int _totalCount;

    /// <summary>Сколько записей видно после фильтров.</summary>
    [ObservableProperty]
    private int _shownCount;

    /// <summary>Сообщение внизу окна: «Сохранено N записей в …» или текст ошибки.</summary>
    [ObservableProperty]
    private string? _statusMessage;

    /// <summary>Создаёт view-модель журнала.</summary>
    /// <param name="log">Хранилище журнала.</param>
    /// <param name="files">Окно «Сохранить как…».</param>
    public JournalViewModel(ILogRepository log, IFileDialogService files)
    {
        _log = log;
        _files = files;
    }

    /// <summary>Пользователь нажал «Назад».</summary>
    public event Action? BackRequested;

    /// <summary>Варианты для списка «Результат».</summary>
    public IReadOnlyList<string> ResultOptions { get; } = new[] { AllResults, SuccessOnly, ErrorsOnly, SkippedOnly };

    /// <summary>Записи, которые видны после фильтров (сначала самые новые).</summary>
    public ObservableCollection<LogEntry> Entries { get; } = new();

    /// <summary>Команда загрузки: читает все записи из базы и применяет фильтры.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            IReadOnlyList<LogEntry> entries = await _log.GetEntriesAsync();

            _all.Clear();
            _all.AddRange(entries);
            TotalCount = _all.Count;
            ApplyFilters();
        }
        catch (Exception ex)
        {
            StatusMessage = "Не удалось прочитать журнал: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Команда «Экспорт в CSV»: сохраняет в файл только записи, оставшиеся после фильтров.</summary>
    [RelayCommand]
    private async Task ExportAsync()
    {
        // Копия списка: пока открыто окно выбора файла, фильтры могут измениться.
        var toExport = Entries.ToList();
        if (toExport.Count == 0)
        {
            StatusMessage = "Нет записей для экспорта.";
            return;
        }

        string fileName = $"GitSynchron_журнал_{DateTime.Now:yyyy-MM-dd}.csv";
        string? path = await _files.PickSaveFileAsync("Экспорт журнала в CSV", fileName, "CSV-файл", "*.csv");
        if (path == null)
        {
            return;
        }

        try
        {
            int count = await _log.ExportCsvAsync(path, toExport);
            StatusMessage = $"Сохранено {count} {Pluralize(count)} в {path}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusMessage = "Не удалось сохранить файл: " + ex.Message;
        }
    }

    /// <summary>Команда «Сбросить»: убирает все фильтры.</summary>
    [RelayCommand]
    private void ClearFilters()
    {
        DateFrom = null;
        DateTo = null;
        SelectedResult = AllResults;
        SearchText = string.Empty;
    }

    /// <summary>Команда «Назад».</summary>
    [RelayCommand]
    private void Back()
    {
        BackRequested?.Invoke();
    }

    // CommunityToolkit вызывает эти методы при каждом изменении фильтра.
    partial void OnDateFromChanged(DateTimeOffset? value) => ApplyFilters();

    partial void OnDateToChanged(DateTimeOffset? value) => ApplyFilters();

    partial void OnSelectedResultChanged(string value) => ApplyFilters();

    partial void OnSearchTextChanged(string value) => ApplyFilters();

    /// <summary>Заново заполняет <see cref="Entries"/>: запись должна подойти под все фильтры сразу.</summary>
    private void ApplyFilters()
    {
        string text = (SearchText ?? string.Empty).Trim();

        Entries.Clear();
        foreach (LogEntry entry in _all)
        {
            if (Matches(entry, text))
            {
                Entries.Add(entry);
            }
        }

        ShownCount = Entries.Count;
    }

    /// <summary>Подходит ли запись под даты, результат и текст поиска.</summary>
    private bool Matches(LogEntry entry, string text)
    {
        // Сравниваем только дни (по местному времени), поэтому «по дату» включает весь этот день.
        DateTime day = entry.Timestamp.ToLocalTime().Date;
        if (DateFrom != null && day < DateFrom.Value.Date)
        {
            return false;
        }

        if (DateTo != null && day > DateTo.Value.Date)
        {
            return false;
        }

        if (SelectedResult == SuccessOnly && entry.Result != LogResult.Success)
        {
            return false;
        }

        if (SelectedResult == ErrorsOnly && entry.Result != LogResult.Error)
        {
            return false;
        }

        if (SelectedResult == SkippedOnly && entry.Result != LogResult.Skipped)
        {
            return false;
        }

        if (text.Length == 0)
        {
            return true;
        }

        return Contains(entry.Account, text) || Contains(entry.Repository, text) || Contains(entry.ErrorMessage, text);
    }

    /// <summary>Есть ли <paramref name="text"/> в строке (без учёта регистра).</summary>
    private static bool Contains(string? value, string text)
    {
        return value != null && value.Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Склоняет слово «запись» для сообщения: 1 запись, 2 записи, 5 записей.</summary>
    private static string Pluralize(int count)
    {
        int lastTwo = count % 100;
        int last = count % 10;

        if (lastTwo is >= 11 and <= 14)
        {
            return "записей";
        }

        return last switch
        {
            1 => "запись",
            2 or 3 or 4 => "записи",
            _ => "записей",
        };
    }
}
