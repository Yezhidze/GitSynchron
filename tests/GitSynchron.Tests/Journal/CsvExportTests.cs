using System.Text;
using GitSynchron.Core.Models.Journal;
using GitSynchron.Infrastructure.Persistence;
using static GitSynchron.Tests.Journal.JournalTestData;

namespace GitSynchron.Tests.Journal;

/// <summary>
/// Тесты экспорта журнала в CSV: экранирование значений (<see cref="CsvWriter"/>),
/// разделитель <c>;</c>, кодировка UTF-8 с BOM и экспорт выбранных записей.
/// Записи берутся из базы в памяти, а CSV пишется во временный файл.
/// </summary>
public sealed class CsvExportTests : IDisposable
{
    private const string Header = "Дата и время;Аккаунт;Репозиторий;Действие;Результат;Ошибка";

    private readonly InMemoryLogDatabase _database = new();
    private readonly LogRepository _repository;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "gs-csv-" + Guid.NewGuid().ToString("N"));

    public CsvExportTests()
    {
        _repository = _database.CreateRepository();
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        _database.Dispose();
        Directory.Delete(_folder, true);
    }

    private string FilePath(string name) => Path.Combine(_folder, name);

    /// <summary>Текст файла без первых трёх байтов BOM.</summary>
    private static string ReadWithoutBom(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("plain", "plain")]
    [InlineData("Привет", "Привет")]
    [InlineData("a;b", "\"a;b\"")]                         // разделитель внутри значения
    [InlineData("a,b", "a,b")]                             // запятая больше не разделитель — кавычки не нужны
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]       // кавычки удваиваются
    [InlineData("line1\nline2", "\"line1\nline2\"")]       // перевод строки
    [InlineData("a\rb", "\"a\rb\"")]
    public void Escape_QuotesOnlyWhenNeeded(string? input, string expected)
    {
        Assert.Equal(expected, CsvWriter.Escape(input));
    }

    [Fact]
    public void BuildLine_JoinsWithSemicolon_AndEndsWithCrLf()
    {
        Assert.Equal("a;\"b;c\";;d\r\n", CsvWriter.BuildLine("a", "b;c", null, "d"));
    }

    [Fact]
    public async Task Export_StartsWithBom_HasHeader_AndEscapesValues()
    {
        await _repository.AddEntryAsync(Entry(Local(12, 1, 10), "me/a"));
        await _repository.AddEntryAsync(Entry(Local(12, 1, 11), "me/репо", LogResult.Error, "Нет прав; \"delete_repo\"\nвторая строка"));
        string path = FilePath("all.csv");

        int count = await _repository.ExportCsvAsync(path);

        Assert.Equal(2, count);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(path).Take(3).ToArray());
        string text = ReadWithoutBom(path);
        Assert.StartsWith(Header + "\r\n", text);
        Assert.Contains(";me;me/репо;Удаление;Ошибка;\"Нет прав; \"\"delete_repo\"\"\nвторая строка\"", text);
        Assert.Contains(";me;me/a;Удаление;Успех;", text);
        Assert.True(text.IndexOf("me/репо", StringComparison.Ordinal) < text.IndexOf("me/a;", StringComparison.Ordinal)); // новые сверху
    }

    [Fact]
    public async Task Export_WritesLocalTime()
    {
        var time = Local(12, 3, 14, 5);
        await _repository.AddEntryAsync(Entry(time));
        string path = FilePath("time.csv");

        await _repository.ExportCsvAsync(path);

        Assert.Contains("2026-12-03 14:05:00;", ReadWithoutBom(path));
    }

    [Fact]
    public async Task Export_EmptyJournal_WritesOnlyHeader()
    {
        string path = FilePath("empty.csv");

        Assert.Equal(0, await _repository.ExportCsvAsync(path));
        Assert.Equal(Header + "\r\n", ReadWithoutBom(path));
    }

    [Fact]
    public async Task Export_GivenEntries_WritesOnlyThem_InGivenOrder()
    {
        for (int day = 1; day <= 5; day++)
        {
            await _repository.AddEntryAsync(Entry(Local(12, day), "me/r" + day));
        }

        var all = await _repository.GetEntriesAsync();
        var chosen = all.Where(e => e.Repository is "me/r2" or "me/r4").ToList();
        string path = FilePath("chosen.csv");

        int count = await _repository.ExportCsvAsync(path, chosen);

        Assert.Equal(2, count);
        string[] lines = ReadWithoutBom(path).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.Contains("me/r4", lines[1]);
        Assert.Contains("me/r2", lines[2]);
    }
}
