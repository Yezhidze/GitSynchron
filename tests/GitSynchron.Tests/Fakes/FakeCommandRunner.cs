using GitSynchron.Infrastructure.Secrets;

namespace GitSynchron.Tests.Fakes;

/// <summary>
/// Поддельный запуск программ: запоминает вызовы (программа, аргументы, stdin) и возвращает
/// заданный результат. Так хранилища macOS и Linux проверяются на Windows и в CI.
/// </summary>
public sealed class FakeCommandRunner : ICommandRunner
{
    /// <summary>Один вызов программы.</summary>
    public sealed record Call(string FileName, IReadOnlyList<string> Arguments, string? StandardInput);

    /// <summary>Все вызовы по порядку.</summary>
    public List<Call> Calls { get; } = new();

    /// <summary>Что вернуть на следующий вызов (по умолчанию — успех без вывода).</summary>
    public CommandResult Result { get; set; } = new(0, string.Empty);

    /// <inheritdoc />
    public Task<CommandResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string? standardInput = null,
        CancellationToken ct = default)
    {
        Calls.Add(new Call(fileName, arguments.ToList(), standardInput));
        return Task.FromResult(Result);
    }
}
