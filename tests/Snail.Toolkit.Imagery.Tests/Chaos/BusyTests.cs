using System.Net;
using Microsoft.Extensions.Logging;
using Snail.Toolkit.Imagery.Embeddings;

namespace Snail.Toolkit.Imagery.Tests.Chaos;

/// <summary>A server that is there and has no room for a batch: it is neither an outage nor a refusal.</summary>
public sealed class BusyTests
{
    private static readonly IReadOnlyList<ReadOnlyMemory<byte>> Pictures = [new byte[] { 1, 2, 3 }];

    /// <summary>A drawing from photos holds the memory for five minutes, five times the default retry timeout.</summary>
    [Fact]
    public async Task Embed_WhileTheServerIsBusyLongerThanTheRetryTimeout_WaitsForIt()
    {
        InstantTime time = new();
        ScriptedServer server = new([.. Enumerable.Repeat(IsBusy(time), 7), IsDone()]);

        EmbeddingReport report = await server.Client(TimeSpan.FromMinutes(1), time).Embeddings.EmbedAsync(Pictures);

        Assert.Equal(2, report.Embeddings.Count);
        Assert.Equal(8, server.Requests.Count);
    }

    /// <summary>Busy is an answer: two silences with one in between are not one long silence.</summary>
    [Fact]
    public async Task Embed_WithABusyServerBetweenTwoSilences_HasItsWholeRetryTimeoutForEach()
    {
        InstantTime time = new();
        Func<HttpResponseMessage>[] silence = [.. Enumerable.Repeat(ScriptedServer.IsGone(), 20)];
        ScriptedServer server = new([.. silence, IsBusy(time), .. silence, IsDone()]);

        EmbeddingReport report = await server.Client(TimeSpan.FromMinutes(1), time).Embeddings.EmbedAsync(Pictures);

        Assert.Equal(2, report.Embeddings.Count);
    }

    /// <summary>A retry timeout of zero is for a silent server; a busy one is waited for all the same.</summary>
    [Fact]
    public async Task Embed_WithNoRetryTimeout_StillWaitsForABusyServer()
    {
        InstantTime time = new();
        ScriptedServer server = new(IsBusy(time), IsDone());

        EmbeddingReport report = await server.Client(TimeSpan.Zero, time).Embeddings.EmbedAsync(Pictures);

        Assert.Equal(2, report.Embeddings.Count);
    }

    [Fact]
    public async Task Embed_CancelledWhileTheServerIsBusy_Ends()
    {
        using CancellationTokenSource source = new();
        InstantTime time = new();
        ScriptedServer server = new(IsBusy(time), IsBusy(time), () =>
        {
            source.Cancel();

            return IsBusy(time)();
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.Client(time: time).Embeddings.EmbedAsync(Pictures, cancellationToken: source.Token));

        Assert.Equal(3, server.Requests.Count);
    }

    [Fact]
    public async Task Embed_WhileTheServerIsBusy_IsLoggedOnce()
    {
        RecordedLog log = new();
        InstantTime time = new();
        ScriptedServer server = new(ScriptedServer.IsGone(), IsBusy(time), IsBusy(time), IsBusy(time), IsDone());

        await server.Client(time: time, logger: log).Embeddings.EmbedAsync(Pictures);

        Assert.Equal([LogLevel.Warning, LogLevel.Information, LogLevel.Information], log.Lines.Select(line => line.Level));
        Assert.Contains("answers again", log.Lines[1].Text, StringComparison.Ordinal);
        Assert.Contains("busy", log.Lines[2].Text, StringComparison.Ordinal);
    }

    private static Func<HttpResponseMessage> IsBusy(InstantTime time) => () =>
    {
        time.Pass(ImageryLimits.MaxWait);

        return ScriptedServer.Answers(HttpStatusCode.ServiceUnavailable, Reports.OfRefusal(ErrorTypes.Busy))();
    };

    private static Func<HttpResponseMessage> IsDone() => ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEmbeddings());
}
