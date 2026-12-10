using GitSynchron.App.ViewModels;
using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Core.Models.Journal;
using GitSynchron.Tests.Fakes;
using GitSynchron.Tests.Journal;
using static GitSynchron.Tests.Journal.JournalTestData;

namespace GitSynchron.Tests.ViewModels;

/// <summary>
/// Тесты окна журнала: порядок записей, фильтры по дате, результату и поиску,
/// экспорт в CSV только показанных записей и сообщения пользователю.
/// Используется настоящий <c>LogRepository</c> на базе в памяти.
/// </summary>
public sealed class JournalViewModelTests : IDisposable
{
    private readonly InMemoryLogDatabase _database = new();
    private readonly FakeFileDialogService _files = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "gs-journal-vm-" + Guid.NewGuid().ToString("N"));

    public JournalViewModelTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        _database.Dispose();
        Directory.Delete(_folder, true);
    }

    /// <summary>Шесть записей за разные дни: удаления, вход, загрузка, успехи и ошибки.</summary>
    private async Task<JournalViewModel> CreateWithSampleDataAsync()
    {
        var repository = _database.CreateRepository();
        await repository.AddEntryAsync(Entry(Local(12, 1, 9), "me/alpha"));
        await repository.AddEntryAsync(Entry(Local(12, 2, 23), "me/beta", LogResult.Error, "Нет прав на удаление"));
        await repository.AddEntryAsync(Entry(Local(12, 3, 0), null, account: "ann", action: LogAction.Login));
        await repository.AddEntryAsync(Entry(Local(12, 5, 12), "org/gamma", LogResult.Error, "Нет подключения"));
        await repository.AddEntryAsync(Entry(Local(12, 7, 15), "me/delta", LogResult.Skipped, "Удаление остановлено пользователем."));
        await repository.AddEntryAsync(Entry(Local(12, 7, 8), null, LogResult.Error, "Токен неверный", "(неизвестно)", LogAction.Login));

        var vm = new JournalViewModel(repository, _files);
        await vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }

    private static string[] Repositories(JournalViewModel vm) => vm.Entries.Select(e => e.Repository ?? "-").ToArray();

    [Fact]
    public async Task Load_ShowsAllEntries_NewestFirst()
    {
        var vm = await CreateWithSampleDataAsync();

        Assert.Equal(6, vm.TotalCount);
        Assert.Equal(6, vm.ShownCount);
        Assert.Equal("me/delta", vm.Entries[0].Repository);
        Assert.Equal(vm.Entries.OrderByDescending(e => e.Timestamp).Select(e => e.Id), vm.Entries.Select(e => e.Id));
    }

    [Fact]
    public async Task DateFromAndTo_IncludeWholeDays()
    {
        var vm = await CreateWithSampleDataAsync();

        vm.DateFrom = Local(12, 2, 0);
        vm.DateTo = Local(12, 5, 0);
        // 2-го в 23:00, 3-го в 00:00 и 5-го в 12:00 — все внутри диапазона, хотя «по» указано на полночь
        Assert.Equal(new[] { "org/gamma", "-", "me/beta" }, Repositories(vm));

        vm.DateTo = null;
        Assert.Equal(5, vm.ShownCount);

        vm.DateFrom = Local(12, 7, 0);
        vm.DateTo = Local(12, 7, 0);
        Assert.Equal(2, vm.ShownCount);   // один день
    }

    [Fact]
    public async Task ResultFilter_SuccessErrorSkipped()
    {
        var vm = await CreateWithSampleDataAsync();
        Assert.Equal(new[] { "Все", "Успех", "Ошибка", "Пропущен" }, vm.ResultOptions);

        vm.SelectedResult = JournalViewModel.SuccessOnly;
        Assert.Equal(2, vm.ShownCount);
        Assert.All(vm.Entries, e => Assert.Equal(LogResult.Success, e.Result));

        vm.SelectedResult = JournalViewModel.ErrorsOnly;
        Assert.Equal(3, vm.ShownCount);
        Assert.All(vm.Entries, e => Assert.Equal(LogResult.Error, e.Result));

        vm.SelectedResult = JournalViewModel.SkippedOnly;
        Assert.Equal(new[] { "me/delta" }, Repositories(vm));

        vm.SelectedResult = JournalViewModel.AllResults;
        Assert.Equal(6, vm.ShownCount);
    }

    [Fact]
    public async Task Search_InAccountRepositoryAndError_IgnoresCaseAndSpaces()
    {
        var vm = await CreateWithSampleDataAsync();

        vm.SearchText = "ANN";
        Assert.Equal(1, vm.ShownCount);
        vm.SearchText = "gamma";
        Assert.Equal(new[] { "org/gamma" }, Repositories(vm));
        vm.SearchText = "нет прав";
        Assert.Equal(new[] { "me/beta" }, Repositories(vm));
        vm.SearchText = "  подключения ";
        Assert.Equal(new[] { "org/gamma" }, Repositories(vm));
        vm.SearchText = "zzz";
        Assert.Equal(0, vm.ShownCount);
        Assert.Equal(6, vm.TotalCount);
    }

    [Fact]
    public async Task Filters_WorkTogether_AndResetClearsThem()
    {
        var vm = await CreateWithSampleDataAsync();

        vm.SelectedResult = JournalViewModel.ErrorsOnly;
        vm.DateFrom = Local(12, 2, 0);
        vm.SearchText = "me/";
        Assert.Equal(new[] { "me/beta" }, Repositories(vm));

        vm.ClearFiltersCommand.Execute(null);

        Assert.Equal(6, vm.ShownCount);
        Assert.Null(vm.DateFrom);
        Assert.Null(vm.DateTo);
        Assert.Equal(JournalViewModel.AllResults, vm.SelectedResult);
        Assert.Equal(string.Empty, vm.SearchText);
    }

    [Fact]
    public async Task Export_SavesOnlyShownEntries_AndReportsCount()
    {
        var vm = await CreateWithSampleDataAsync();
        string path = Path.Combine(_folder, "journal.csv");
        _files.PathToReturn = path;
        vm.SelectedResult = JournalViewModel.ErrorsOnly;
        vm.SearchText = "нет";

        await vm.ExportCommand.ExecuteAsync(null);

        string text = File.ReadAllText(path);
        Assert.Contains("me/beta", text);
        Assert.Contains("org/gamma", text);
        Assert.DoesNotContain("me/alpha", text);
        Assert.DoesNotContain("me/delta", text);
        Assert.Equal($"Сохранено 2 записи в {path}", vm.StatusMessage);
        Assert.Equal("Экспорт журнала в CSV", _files.LastTitle);
        Assert.Equal("*.csv", _files.LastPattern);
        Assert.Equal($"GitSynchron_журнал_{DateTime.Now:yyyy-MM-dd}.csv", _files.LastSuggestedName);
    }

    [Fact]
    public async Task Export_NothingShown_DoesNotOpenDialog()
    {
        var vm = await CreateWithSampleDataAsync();
        vm.SearchText = "zzz";

        await vm.ExportCommand.ExecuteAsync(null);

        Assert.Equal("Нет записей для экспорта.", vm.StatusMessage);
        Assert.Equal(0, _files.Calls);
    }

    [Fact]
    public async Task Export_Cancelled_WritesNothing()
    {
        var vm = await CreateWithSampleDataAsync();
        _files.PathToReturn = null;

        await vm.ExportCommand.ExecuteAsync(null);

        Assert.Null(vm.StatusMessage);
        Assert.Equal(1, _files.Calls);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task Export_BadFolder_ShowsMessage()
    {
        var vm = await CreateWithSampleDataAsync();
        _files.PathToReturn = Path.Combine(_folder, "no-such-folder", "x.csv");

        await vm.ExportCommand.ExecuteAsync(null);

        Assert.StartsWith("Не удалось сохранить файл", vm.StatusMessage);
    }

    [Theory]
    [InlineData(1, "запись")]
    [InlineData(2, "записи")]
    [InlineData(5, "записей")]
    [InlineData(11, "записей")]
    [InlineData(21, "запись")]
    [InlineData(22, "записи")]
    public async Task Export_Message_UsesRightWordForm(int count, string word)
    {
        var repository = _database.CreateRepository();
        for (int i = 0; i < count; i++)
        {
            await repository.AddEntryAsync(Entry(Local(12, 1), "me/r" + i));
        }

        string path = Path.Combine(_folder, $"n{count}.csv");
        _files.PathToReturn = path;
        var vm = new JournalViewModel(repository, _files);
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.ExportCommand.ExecuteAsync(null);

        Assert.Equal($"Сохранено {count} {word} в {path}", vm.StatusMessage);
    }

    [Fact]
    public async Task LoadError_ShowsMessage()
    {
        var vm = new JournalViewModel(new BrokenLogRepository(), _files);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.StartsWith("Не удалось прочитать журнал", vm.StatusMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Back_RaisesBackRequested()
    {
        var vm = await CreateWithSampleDataAsync();
        bool back = false;
        vm.BackRequested += () => back = true;

        vm.BackCommand.Execute(null);

        Assert.True(back);
    }

    /// <summary>Журнал, который не удаётся прочитать (например, файл базы повреждён).</summary>
    private sealed class BrokenLogRepository : ILogRepository
    {
        public Task AddEntryAsync(LogEntry entry, CancellationToken ct = default) => Task.CompletedTask;

        public Task<IReadOnlyList<LogEntry>> GetEntriesAsync(CancellationToken ct = default) => throw new IOException("Файл занят");

        public Task<IReadOnlyList<LogEntry>> GetOperationEntriesAsync(Guid operationId, CancellationToken ct = default) => throw new IOException();

        public Task<int> ExportCsvAsync(string filePath, CancellationToken ct = default) => throw new IOException();

        public Task<int> ExportCsvAsync(string filePath, IReadOnlyList<LogEntry> entries, CancellationToken ct = default) => throw new IOException();
    }
}
