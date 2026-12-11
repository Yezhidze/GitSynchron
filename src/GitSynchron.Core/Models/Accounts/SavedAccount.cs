using System.Globalization;
using System.Text.Json.Serialization;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.Core.Models.Accounts;

/// <summary>
/// Сохранённый аккаунт для выпадающего списка на экране входа. Это только метаданные:
/// сам токен здесь <b>не хранится</b> и в <c>accounts.json</c> не попадает. Токен лежит
/// в хранилище секретов ОС (<see cref="Abstractions.Accounts.ITokenStore"/>) под ключом <see cref="Login"/>.
/// </summary>
public sealed record SavedAccount
{
    /// <summary>Логин на GitHub. Он же ключ: по нему аккаунт ищется и в списке, и в хранилище токенов.</summary>
    public string Login { get; init; } = string.Empty;

    /// <summary>Адрес аватара; <c>null</c>, если GitHub его не вернул.</summary>
    public string? AvatarUrl { get; init; }

    /// <summary>Вид токена: классический, fine-grained или неизвестный.</summary>
    public TokenType TokenType { get; init; }

    /// <summary>Последние четыре символа токена. Нужны только для того, чтобы отличать токены друг от друга.</summary>
    public string TokenTail { get; init; } = string.Empty;

    /// <summary>Когда токен перестанет действовать; <c>null</c>, если срока нет.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Права классического токена (<c>repo</c>, <c>delete_repo</c> и т. д.). У fine-grained токена список пуст.</summary>
    public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();

    /// <summary>Когда пользователь последний раз входил под этим токеном.</summary>
    public DateTimeOffset LastLoginAt { get; init; }

    /// <summary>
    /// Текст для выпадающего списка: <c>Yezhidze · ghp_…a1b2 · до 31.12.2026</c>
    /// или <c>Yezhidze · ghp_…a1b2 · бессрочный</c>.
    /// </summary>
    [JsonIgnore]
    public string DisplayText => $"{Login} · {MaskedToken} · {ExpirationText}";

    /// <summary>Токен в замаскированном виде: префикс, многоточие и последние четыре символа.</summary>
    [JsonIgnore]
    public string MaskedToken => new TokenMask(TokenType, TokenTail).Prefix + "…" + TokenTail;

    /// <summary>Срок действия словами: «до 31.12.2026» или «бессрочный».</summary>
    [JsonIgnore]
    public string ExpirationText => ExpiresAt is { } expires
        ? "до " + expires.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
        : "бессрочный";

    /// <summary>За сколько дней до окончания срока предупреждать пользователя.</summary>
    public const int ExpiryWarningDays = 7;

    /// <summary>
    /// Предупреждение о сроке действия токена: если срок уже прошёл или закончится
    /// в ближайшие <see cref="ExpiryWarningDays"/> дней. Иначе <c>null</c>.
    /// </summary>
    /// <param name="now">Текущее время. Передаётся снаружи, чтобы тест мог подставить своё.</param>
    public string? GetExpiryWarning(DateTimeOffset now)
    {
        if (ExpiresAt is not { } expires)
        {
            return null;
        }

        string date = expires.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        if (expires <= now)
        {
            return $"Срок действия токена истёк {date}. Создайте новый токен на GitHub.";
        }

        TimeSpan left = expires - now;
        if (left <= TimeSpan.FromDays(ExpiryWarningDays))
        {
            int days = Math.Max(1, (int)Math.Ceiling(left.TotalDays));
            return $"Токен перестанет действовать {date} (осталось дней: {days}). Создайте новый токен заранее.";
        }

        return null;
    }
    /// <summary>
    /// Собирает запись по ответу GitHub и введённому токену. Из токена берётся только маска
    /// (<see cref="TokenMask"/>), поэтому сам токен в запись не попадает.
    /// </summary>
    /// <param name="user">Пользователь, которого вернула проверка токена.</param>
    /// <param name="token">Токен, под которым только что вошли.</param>
    /// <param name="now">Время входа. Передаётся снаружи, чтобы тест мог подставить своё.</param>
    public static SavedAccount FromLogin(GitHubUser user, string token, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(user);

        TokenMask mask = TokenMask.From(token);
        return new SavedAccount
        {
            Login = user.Login,
            AvatarUrl = user.AvatarUrl,
            TokenType = mask.Type,
            TokenTail = mask.Tail,
            ExpiresAt = user.TokenExpiresAt,
            Scopes = user.TokenScopes,
            LastLoginAt = now,
        };
    }
}
