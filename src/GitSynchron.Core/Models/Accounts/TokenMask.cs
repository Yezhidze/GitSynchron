namespace GitSynchron.Core.Models.Accounts;

/// <summary>
/// «Маска» токена: его вид и последние четыре символа. По маске токен восстановить нельзя,
/// поэтому её безопасно хранить в обычном файле и показывать на экране.
/// Сам токен в этом типе не хранится: метод <see cref="From"/> читает его и сразу забывает.
/// </summary>
/// <param name="Type">Вид токена: классический, fine-grained или неизвестный.</param>
/// <param name="Tail">Последние четыре символа токена; пустая строка, если токен слишком короткий.</param>
public readonly record struct TokenMask(TokenType Type, string Tail)
{
    /// <summary>Префикс классического токена.</summary>
    public const string ClassicPrefix = "ghp_";

    /// <summary>Префикс токена с точной настройкой прав.</summary>
    public const string FineGrainedPrefix = "github_pat_";

    /// <summary>Сколько последних символов токена показывать.</summary>
    public const int TailLength = 4;

    /// <summary>
    /// Токен короче этой длины считается подозрительно коротким: «хвост» у него не показываем,
    /// иначе вместе с префиксом мы выдали бы заметную часть секрета.
    /// </summary>
    public const int MinLengthForTail = 8;

    /// <summary>Префикс для показа на экране: <c>ghp_</c>, <c>github_pat_</c> или пустая строка.</summary>
    public string Prefix => Type switch
    {
        TokenType.Classic => ClassicPrefix,
        TokenType.FineGrained => FineGrainedPrefix,
        _ => string.Empty,
    };

    /// <summary>Строит маску из настоящего токена. Токен нигде не сохраняется.</summary>
    /// <param name="token">Токен, как его ввёл пользователь (пробелы по краям игнорируются).</param>
    /// <exception cref="ArgumentException">Токен пустой.</exception>
    public static TokenMask From(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        string trimmed = token.Trim();

        // Префикс сравниваем строго с учётом регистра: GitHub выдаёт его только строчными буквами.
        TokenType type;
        if (trimmed.StartsWith(FineGrainedPrefix, StringComparison.Ordinal))
        {
            type = TokenType.FineGrained;
        }
        else if (trimmed.StartsWith(ClassicPrefix, StringComparison.Ordinal))
        {
            type = TokenType.Classic;
        }
        else
        {
            type = TokenType.Unknown;
        }

        string tail = trimmed.Length >= MinLengthForTail ? trimmed[^TailLength..] : string.Empty;
        return new TokenMask(type, tail);
    }
}
