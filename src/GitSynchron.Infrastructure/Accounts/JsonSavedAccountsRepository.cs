using System.Text.Json;
using GitSynchron.Core.Abstractions.Accounts;
using GitSynchron.Core.Models.Accounts;

namespace GitSynchron.Infrastructure.Accounts;

/// <summary>
/// Список сохранённых аккаунтов в файле <c>accounts.json</c>. Хранит только метаданные
/// (<see cref="SavedAccount"/>); токенов в файле нет, они лежат в <see cref="ITokenStore"/>.
/// </summary>
public sealed class JsonSavedAccountsRepository : ISavedAccountsRepository
{
    /// <summary>Отступы в JSON: файл удобно открыть и прочитать глазами.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _path;

    // Один «пропуск» на чтение-изменение-запись. Без него два одновременных SaveAsync
    // прочитали бы один и тот же старый список, и вторая запись затёрла бы первую.
    // SemaphoreSlim, а не lock: внутри есть await, а lock с await не работает.
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Создаёт хранилище.</summary>
    /// <param name="path">Путь к файлу. В программе это <see cref="GetDefaultPath"/>, в тестах — временная папка.</param>
    public JsonSavedAccountsRepository(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    /// <summary>Путь к файлу, с которым работает хранилище.</summary>
    public string FilePath => _path;

    /// <summary>
    /// Путь по умолчанию: <c>%APPDATA%\GitSynchron\accounts.json</c> на Windows
    /// и <c>~/.config/GitSynchron/accounts.json</c> на Linux и macOS
    /// (<see cref="Environment.SpecialFolder.ApplicationData"/> сам выбирает нужную папку).
    /// </summary>
    public static string GetDefaultPath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "GitSynchron", "accounts.json");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SavedAccount>> GetAllAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            return await ReadAsync(ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(SavedAccount account, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentException.ThrowIfNullOrWhiteSpace(account.Login);

        await _gate.WaitAsync(ct);
        try
        {
            List<SavedAccount> accounts = await ReadAsync(ct);

            // Upsert: старую запись с тем же логином (без учёта регистра) убираем, новую добавляем.
            accounts.RemoveAll(a => SameLogin(a.Login, account.Login));
            accounts.Add(account);

            await WriteAsync(accounts, ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string login, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        await _gate.WaitAsync(ct);
        try
        {
            List<SavedAccount> accounts = await ReadAsync(ct);
            if (accounts.RemoveAll(a => SameLogin(a.Login, login)) > 0)
            {
                await WriteAsync(accounts, ct);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Читает файл. Нет файла, файл пустой или испорчен — возвращает пустой список:
    /// сохранённые аккаунты — это удобство, и из-за них программа не должна падать на старте.
    /// Список отсортирован так, что последний вход сверху.
    /// </summary>
    private async Task<List<SavedAccount>> ReadAsync(CancellationToken ct)
    {
        if (!File.Exists(_path))
        {
            return new List<SavedAccount>();
        }

        try
        {
            await using FileStream stream = File.OpenRead(_path);
            List<SavedAccount>? accounts = await JsonSerializer.DeserializeAsync<List<SavedAccount>>(stream, JsonOptions, ct);

            return (accounts ?? new List<SavedAccount>())
                .Where(a => a != null && !string.IsNullOrWhiteSpace(a.Login))
                .OrderByDescending(a => a.LastLoginAt)
                .ToList();
        }
        catch (JsonException)
        {
            return new List<SavedAccount>();
        }
    }

    /// <summary>
    /// Атомарная запись: сначала пишем во временный файл рядом, потом одной операцией
    /// <see cref="File.Move(string, string, bool)"/> заменяем им настоящий. Если программа упадёт
    /// посреди записи, испортится только временный файл, а старый <c>accounts.json</c> останется целым.
    /// </summary>
    private async Task WriteAsync(List<SavedAccount> accounts, CancellationToken ct)
    {
        string? folder = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        List<SavedAccount> ordered = accounts.OrderByDescending(a => a.LastLoginAt).ToList();
        string tempPath = _path + ".tmp";

        await using (FileStream stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, ordered, JsonOptions, ct);
        }

        File.Move(tempPath, _path, overwrite: true);
    }

    /// <summary>Логины на GitHub не различают регистр: <c>Yezhidze</c> и <c>yezhidze</c> — один аккаунт.</summary>
    private static bool SameLogin(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
