using System.Text.Json.Serialization;

namespace GitSynchron.Core.Models.GitHub;

/// <summary>
/// Репозиторий GitHub в том виде, в котором он нужен приложению для списка и удаления.
/// Поля соответствуют ответу REST API (<c>GET /user/repos</c>).
/// </summary>
public sealed class Repo
{
    /// <summary>Числовой идентификатор репозитория на GitHub.</summary>
    [JsonPropertyName("id")]
    public long Id { get; init; }

    /// <summary>Короткое имя репозитория без владельца, например <c>GitSynchron</c>.</summary>
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Вложенный объект <c>owner</c> из ответа GitHub. Нужен только для чтения JSON,
    /// в коде приложения используйте свойство <see cref="Owner"/>.
    /// </summary>
    [JsonPropertyName("owner")]
    public RepoOwner? OwnerInfo { get; init; }

    /// <summary>Логин владельца (пользователя или организации). Берётся из <see cref="OwnerInfo"/>.</summary>
    [JsonIgnore]
    public string Owner => OwnerInfo?.Login ?? string.Empty;

    /// <summary>Полное имя в формате <c>владелец/репозиторий</c>.</summary>
    [JsonPropertyName("full_name")]
    public string FullName { get; init; } = string.Empty;

    /// <summary>Ссылка на страницу репозитория в браузере.</summary>
    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; init; } = string.Empty;

    /// <summary>Описание репозитория; <c>null</c>, если оно не задано.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>Признак приватного репозитория.</summary>
    [JsonPropertyName("private")]
    public bool IsPrivate { get; init; }

    /// <summary>Признак того, что репозиторий является форком.</summary>
    [JsonPropertyName("fork")]
    public bool IsFork { get; init; }

    /// <summary>Признак архивированного (только для чтения) репозитория.</summary>
    [JsonPropertyName("archived")]
    public bool IsArchived { get; init; }

    /// <summary>Дата и время последнего обновления репозитория.</summary>
    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; init; }
}

/// <summary>Вложенный объект <c>owner</c> из ответа GitHub: нам нужен только логин.</summary>
public sealed class RepoOwner
{
    /// <summary>Логин владельца репозитория.</summary>
    [JsonPropertyName("login")]
    public string Login { get; init; } = string.Empty;
}
