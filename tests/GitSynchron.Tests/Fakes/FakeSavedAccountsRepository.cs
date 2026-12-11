using GitSynchron.Core.Abstractions.Accounts;
using GitSynchron.Core.Models.Accounts;

namespace GitSynchron.Tests.Fakes;

/// <summary>Поддельный список сохранённых аккаунтов в памяти (для тестов view-моделей).</summary>
public sealed class FakeSavedAccountsRepository : ISavedAccountsRepository
{
    /// <summary>Сохранённые аккаунты.</summary>
    public List<SavedAccount> Accounts { get; } = new();

    /// <inheritdoc />
    public Task<IReadOnlyList<SavedAccount>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SavedAccount>>(Accounts.OrderByDescending(a => a.LastLoginAt).ToList());

    /// <inheritdoc />
    public Task SaveAsync(SavedAccount account, CancellationToken ct = default)
    {
        Accounts.RemoveAll(a => string.Equals(a.Login, account.Login, StringComparison.OrdinalIgnoreCase));
        Accounts.Add(account);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RemoveAsync(string login, CancellationToken ct = default)
    {
        Accounts.RemoveAll(a => string.Equals(a.Login, login, StringComparison.OrdinalIgnoreCase));
        return Task.CompletedTask;
    }
}
