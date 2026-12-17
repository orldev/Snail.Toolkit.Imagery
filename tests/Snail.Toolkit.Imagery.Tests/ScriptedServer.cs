using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>Answers requests one after another as the test scripted them and keeps what was sent.</summary>
internal sealed class ScriptedServer(params Func<HttpResponseMessage>[] answers) : HttpMessageHandler
{
    private int _next;

    public List<(HttpMethod Method, string Address, string Body)> Requests { get; } = [];

    public static Func<HttpResponseMessage> Answers(HttpStatusCode status, string body = "") =>
        () => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public static Func<HttpResponseMessage> IsGone() => () => throw new HttpRequestException("connection refused");

    public ImageryClient Client(TimeSpan? retryTimeout = null, TimeProvider? time = null, ILogger<ImageryClient>? logger = null, IHistoryStore? history = null)
    {
        HttpClient http = new(this) { BaseAddress = new Uri("http://imagery.test/") };
        ImageryOptions options = new() { RetryTimeout = retryTimeout ?? TimeSpan.FromMinutes(1) };

        return new ImageryClient(http, Microsoft.Extensions.Options.Options.Create(options), time ?? new InstantTime(), logger, history);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);

        Requests.Add((request.Method, request.RequestUri!.PathAndQuery, body));
        cancellationToken.ThrowIfCancellationRequested();

        return answers[Math.Min(_next++, answers.Length - 1)]();
    }
}
