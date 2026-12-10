using System.Text;

namespace GitSynchron.Infrastructure.Persistence;

/// <summary>
/// Помощник для записи CSV: правильно экранирует разделитель, кавычки и переводы строк.
/// Разделитель — точка с запятой, а не запятая: в русской Windows Excel считает разделителем списка
/// именно «;» (запятая у него — десятичный знак). Поэтому файл с «;» открывается двойным щелчком
/// сразу по столбцам, а файл с запятыми превратился бы в один длинный столбец.
/// </summary>
internal static class CsvWriter
{
    /// <summary>Разделитель столбцов.</summary>
    public const char Separator = ';';

    /// <summary>Собирает одну строку CSV из значений и добавляет в конец перевод строки.</summary>
    /// <param name="values">Значения по столбцам; <c>null</c> превращается в пустое поле.</param>
    public static string BuildLine(params string?[] values)
    {
        var line = new StringBuilder();

        for (int i = 0; i < values.Length; i++)
        {
            if (i > 0)
            {
                line.Append(Separator);
            }

            line.Append(Escape(values[i]));
        }

        line.Append("\r\n");
        return line.ToString();
    }

    /// <summary>
    /// Если в тексте есть «;», кавычка или перевод строки, весь текст берётся в кавычки,
    /// а кавычки внутри удваиваются (так велит стандарт CSV): <c>он сказал "да"</c> → <c>"он сказал ""да"""</c>.
    /// </summary>
    internal static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        bool needsQuotes = value.Contains(Separator) || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        if (!needsQuotes)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
