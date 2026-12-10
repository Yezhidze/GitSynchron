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

    /// <summary>Возвращает записи одной операции удаления (по её <see cref="LogEntry.OperationId"/>).</summary>
    /// <param name="operationId">Номер операции.</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task<IReadOnlyList<LogEntry>> GetOperationEntriesAsync(Guid operationId, CancellationToken ct = default);

    /// <summary>
    /// Сохраняет весь журнал в CSV-файл: UTF-8 с BOM, чтобы Excel правильно показал русский текст,
    /// столбцы разделены точкой с запятой (так русский Excel открывает файл сразу по столбцам).
    /// Существующий файл перезаписывается.
    /// </summary>
    /// <param name="filePath">Путь к файлу, например <c>C:\Users\Me\Desktop\journal.csv</c>.</param>
    /// <param name="ct">Токен отмены операции.</param>
    /// <returns>Сколько записей записано в файл (без строки заголовка).</returns>
    Task<int> ExportCsvAsync(string filePath, CancellationToken ct = default);

    /// <summary>
    /// Сохраняет в CSV-файл только переданные записи (например, то, что осталось после фильтров в окне журнала).
    /// Формат такой же, как у <see cref="ExportCsvAsync(string, CancellationToken)"/>.
    /// </summary>
    /// <param name="filePath">Путь к файлу.</param>
    /// <param name="entries">Записи, которые нужно сохранить.</param>
    /// <param name="ct">Токен отмены операции.</param>
    /// <returns>Сколько записей записано в файл (без строки заголовка).</returns>
    Task<int> ExportCsvAsync(string filePath, IReadOnlyList<LogEntry> entries, CancellationToken ct = default);
}
