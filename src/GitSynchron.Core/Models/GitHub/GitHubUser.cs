using System.Text.Json.Serialization;

namespace GitSynchron.Core.Models.GitHub;

/// <summary>Текущий пользователь GitHub, которого возвращает <c>GET /user</c>. Нужен для проверки токена.</summary>
public sealed class GitHubUser
{
    /// <summary>Числовой идентификатор пользователя.</summary>
    [JsonPropertyName("id")]
    public long Id { get; init; }

    /// <summary>Логин пользователя на GitHub.</summary>
    [JsonPropertyName("login")]
    public string Login { get; init; } = string.Empty;

    /// <summary>Отображаемое имя; <c>null</c>, если пользователь его не указал.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Адрес аватара; <c>null</c>, если GitHub его не вернул.</summary>
    [JsonPropertyName("avatar_url")]
    public string? AvatarUrl { get; init; }

    /// <summary>
    /// Когда токен перестанет действовать. Берётся не из тела ответа, а из заголовка
    /// <c>github-authentication-token-expiration</c>; <c>null</c>, если срока нет.
    /// </summary>
    [JsonIgnore]
    public DateTimeOffset? TokenExpiresAt { get; init; }

    /// <summary>
    /// Права токена из заголовка <c>X-OAuth-Scopes</c>. У fine-grained токенов список пуст.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<string> TokenScopes { get; init; } = Array.Empty<string>();
}
