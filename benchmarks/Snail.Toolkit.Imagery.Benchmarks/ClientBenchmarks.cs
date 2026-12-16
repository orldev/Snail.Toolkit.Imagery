using System.Net;
using System.Text;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Drawings;

namespace Snail.Toolkit.Imagery.Benchmarks;

/// <summary>One call of the client over a server in memory; the shared perf workflow compares its allocations with the baseline.</summary>
[MemoryDiagnoser]
public class ClientBenchmarks
{
    private readonly ImageryClient _client = new(new HttpClient(new Answers()) { BaseAddress = new Uri("http://imagery.test/") }, Options.Create(new ImageryOptions()));

    /// <summary>Asking where a drawing stands: what a waiting client repeats.</summary>
    [Benchmark]
    public Task<DrawingReport?> FindDrawing() => _client.Drawings.FindAsync(Guid.Empty);

    private sealed class Answers : HttpMessageHandler
    {
        private static readonly byte[] Waiting = Encoding.UTF8.GetBytes(
            """{"id":"0193b1f0-0000-7000-8000-000000000001","state":"waiting","ahead":2,"model":"m","steps":4,"urgency":"normal","askedAt":"2026-12-16T10:00:00Z"}""");

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Waiting) });
    }
}
