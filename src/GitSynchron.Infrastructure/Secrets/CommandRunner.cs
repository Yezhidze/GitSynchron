using System.Diagnostics;

namespace GitSynchron.Infrastructure.Secrets;

/// <summary>Настоящий запуск программ через <see cref="Process"/>.</summary>
public sealed class CommandRunner : ICommandRunner
{
    /// <inheritdoc />
    public async Task<CommandResult> RunAsync(string fileName, IReadOnlyList<string> arguments,
        string? standardInput = null, CancellationToken ct = default)
    {
        var info = new ProcessStartInfo(fileName)
        {
            // Без оболочки (cmd/bash): аргументы не разбираются заново, поэтому кавычки
            // и спецсимволы в логине не могут превратиться в лишнюю команду.
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        foreach (string argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = info };
        process.Start();

        if (standardInput != null)
        {
            await process.StandardInput.WriteAsync(standardInput.AsMemory(), ct);
        }

        // Закрываем stdin, чтобы программа поняла, что ввод закончился.
        process.StandardInput.Close();

        Task<string> output = process.StandardOutput.ReadToEndAsync(ct);
        Task<string> errors = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);
        await errors; // текст ошибок не показываем: в нём может оказаться служебная информация

        return new CommandResult(process.ExitCode, await output);
    }

    /// <summary>Ищет программу в папках из переменной <c>PATH</c>; <c>null</c>, если не нашлась.</summary>
    /// <param name="fileName">Имя программы, например <c>secret-tool</c>.</param>
    public static string? FindOnPath(string fileName)
    {
        string? path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        foreach (string folder in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = Path.Combine(folder, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
