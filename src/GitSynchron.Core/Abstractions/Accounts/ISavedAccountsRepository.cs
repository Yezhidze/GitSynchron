using GitSynchron.Core.Models.Accounts;

namespace GitSynchron.Core.Abstractions.Accounts;

/// <summary>
/// Список сохранённых аккаунтов (файл <c>accounts.json</c>). Хранит только метаданные
/// (<see cref="SavedAccount"/>), токены лежат отдельно, в <see cref="ITokenStore"/>.
/// Логины на GitHub не различают регистр, поэтому реализация сравнивает их без учёта регистра.
/// </summary>
public interface ISavedAccountsRepository
{
    /// <summary>Возвращает все сохранённые аккаунты; пустой список, если файла ещё нет.</summary>
    /// <param name="ct">Токен отмены операции.</param>
    Task<IReadOnlyList<SavedAccount>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Сохраняет аккаунт: добавляет новый или заменяет существующий с тем же логином.</summary>
    /// <param name="account">Аккаунт для сохранения.</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task SaveAsync(SavedAccount account, CancellationToken ct = default);

    /// <summary>Удаляет аккаунт из списка. Если такого логина нет, ничего не делает.</summary>
    /// <param name="login">Логин аккаунта.</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task RemoveAsync(string login, CancellationToken ct = default);
}
