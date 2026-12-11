using System.Net;
using System.Text;

namespace GitSynchron.Tests.Fakes;

/// <summary>
/// Поддельный обработчик HTTP для <see cref="HttpClient"/>. Вместо настоящего GitHub
/// отдаёт заранее заготовленные ответы по очереди и запоминает все запросы,
/// чтобы тест мог проверить адрес, метод и заголовки.
/// </summary>
public sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();

    /// <summary>Все запросы, которые отправил сервис.</summary>
    public List<HttpRequestMessage> Requests { get; } = new();

    /// <summary>Добавляет в очередь ответ с кодом и телом JSON.</summary>
    public FakeHttpHandler Returns(HttpStatusCode code, string json = "", Action<HttpResponseMessage>? setup = null)
    {
        _responses.Enqueue(() =>
        {
            var response = new HttpResponseMessage(code)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };
            setup?.Invoke(response);
            return response;
        });
        return this;
    }

    /// <summary>Добавляет в очередь «ответ»-исключение: так изображается обрыв сети или тайм-аут.</summary>
    public FakeHttpHandler Throws(Exception exception)
    {
        _responses.Enqueue(() => throw exception);
        return this;
    }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requests.Add(request);
        return Task.FromResult(_responses.Dequeue()());
    }

    /// <summary>JSON-массив из <paramref name="count"/> репозиториев, как его возвращает GitHub.</summary>
    public static string ReposJson(int count, int start = 0)
    {
        IEnumerable<string> items = Enumerable.Range(start, count).Select(i =>
            $"{{\"id\":{i},\"name\":\"r{i}\",\"full_name\":\"me/r{i}\",\"owner\":{{\"login\":\"me\"}}," +
            $"\"html_url\":\"https://github.com/me/r{i}\",\"private\":false,\"fork\":false,\"archived\":false," +
            "\"updated_at\":\"2026-01-01T00:00:00Z\"}");
        return "[" + string.Join(",", items) + "]";
    }
}
