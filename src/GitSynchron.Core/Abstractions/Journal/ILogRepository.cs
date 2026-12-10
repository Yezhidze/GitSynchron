using GitSynchron.Core.Models.Journal;

namespace GitSynchron.Core.Abstractions.Journal;

/// <summary>
/// Хранилище журнала операций. Ядро знает только этот интерфейс,
/// а где и как записи хранятся (SQLite), решает проект Infrastructure.
/// </summary>
public interface ILogRepository
{
    /// <summary>Добавляет запись в журнал.</summary>
    /// <param name="entry">Запись. Её <see cref="LogEntry.Id"/> игнорируется: номер назначит база.</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task AddEntryAsync(LogEntry entry, CancellationToken ct = default);

    /// <summary>Возвращает все записи журнала: сначала самые новые.</summary>
    /// <param name="ct">Токен отмены операции.</param>
    Task<IReadOnlyList<LogEntry>> GetEntriesAsync(CancellationToken ct = default);

    /// <summary>
    /// Сохраняет журнал в CSV-файл: UTF-8 с BOM, чтобы Excel правильно показал русский текст.
    /// Существующий файл перезаписывается.
    /// </summary>
    /// <param name="filePath">Путь к файлу, например <c>C:\Users\Me\Desktop\journal.csv</c>.</param>
    /// <param name="ct">Токен отмены операции.</param>
    /// <returns>Сколько записей записано в файл (без строки заголовка).</returns>
    Task<int> ExportCsvAsync(string filePath, CancellationToken ct = default);
}
