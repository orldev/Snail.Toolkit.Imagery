using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests.Chaos;

/// <summary>A server and a network that fail at every moment of a drawing, a cutout and an installation.</summary>
public sealed class OutageTests
{
    private static readonly DrawingRequest Lemon = new() { Prompt = "a lemon" };

    /// <summary>
    /// The server accepts the drawing and the connection breaks before it says so. The id makes asking again safe, and nobody
    /// outside DrawAsync knows it: given up here, the server draws for nobody, and the caller's own retry draws a second time.
    /// </summary>
    [Fact]
    public async Task Draw_WhenTheAnswerToTheStartIsLost_AsksAgainUnderTheSameId()
    {
        ScriptedServer server = new(
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("waiting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client().Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
        Assert.Equal((HttpMethod.Put, server.Requests[0].Address), (server.Requests[1].Method, server.Requests[1].Address));
    }

    /// <summary>The same for a cutout, whose start carries up to 50 MB and so is the likeliest call to break.</summary>
    [Fact]
    public async Task CutOut_WhenTheServerRestartsDuringTheStart_AsksAgainUnderTheSameId()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.ServiceUnavailable),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfCutout("cut")));

        CutoutReport report = await server.Client().Cutouts.CutOutAsync(new byte[] { 1, 2, 3 });

        Assert.Equal(CutoutState.Cut, report.State);
        Assert.Equal(server.Requests[0].Address, server.Requests[1].Address);
    }

    /// <summary>The same for an installation: asking for a model already on its way changes nothing.</summary>
    [Fact]
    public async Task InstallModel_WhenTheAnswerToTheStartIsLost_AsksAgain()
    {
        ScriptedServer server = new(ScriptedServer.IsGone(), ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfInstalledModel()));

        ImageryModel model = await server.Client().Models.InstallAsync("z");

        Assert.True(model.IsInstalled);
    }

    /// <summary>
    /// The network swallows a held question: no reset, only the timeout of the call, 100 seconds by default. That is past the
    /// default retry timeout of 60, so one counted from the question is over before the first retry.
    /// </summary>
    [Fact]
    public async Task Draw_WhenAQuestionTimesOutUnderTheDefaultSettings_AsksAgain()
    {
        InstantTime time = new();
        ImageryOptions usual = new();
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")),
            () =>
            {
                time.Pass(usual.Timeout);
                throw new TaskCanceledException("the timeout of the call", new TimeoutException());
            },
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client(usual.RetryTimeout, time).Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
    }

    /// <summary>The same with the timeout of a real HttpClient on the real clock, in the proportion of the default settings.</summary>
    [Fact]
    public async Task Draw_WhenARealCallTimesOut_AsksAgain()
    {
        using HttpClient http = new(new SwallowingServer()) { BaseAddress = new Uri("http://imagery.test/"), Timeout = TimeSpan.FromSeconds(1) };
        ImageryClient client = new(http, Options.Create(new ImageryOptions { RetryTimeout = TimeSpan.FromSeconds(0.6) }));

        DrawingReport report = await client.Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
    }

    /// <summary>A fault of the program is no silence of the server: asked again, it would come back as the same fault a minute later.</summary>
    [Fact]
    public async Task Draw_WhenAHandlerOfTheProgramFails_IsNotAskedAgain()
    {
        ScriptedServer server = new(() => throw new InvalidOperationException("the handler is broken"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => server.Client().Drawings.DrawAsync(Lemon));

        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Draw_WhenTheServerBreaksOnAQuestion_GoesOn()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")),
            ScriptedServer.Answers(HttpStatusCode.InternalServerError, Reports.OfRefusal(ErrorTypes.Internal)),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client().Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
    }

    /// <summary>The server dies 50 seconds into a held question and is back 30 seconds later: half of the minute promised.</summary>
    [Fact]
    public async Task Draw_WhenTheServerDiesLateInAHeldQuestion_StillHasItsWholeRetryTimeout()
    {
        InstantTime time = new();
        Func<HttpResponseMessage>[] gone = [.. Enumerable.Repeat(ScriptedServer.IsGone(), 15)];
        ScriptedServer server = new(
        [
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("drawing")),
            () =>
            {
                time.Pass(ImageryLimits.MaxWait);
                throw new HttpRequestException("connection reset");
            },
            .. gone,
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn"))
        ]);

        DrawingReport report = await server.Client(TimeSpan.FromMinutes(1), time).Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
    }

    /// <summary>The connection breaks in the middle of a body, after a good status.</summary>
    [Fact]
    public async Task Draw_WhenTheConnectionBreaksInsideAnAnswer_GoesOn()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")),
            () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new BrokenContent() },
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client().Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
    }

    /// <summary>The drawing is done and the connection breaks on the way to its picture: given up here, the caller pays for it twice.</summary>
    [Fact]
    public async Task ReadPicture_ThroughARestartOfTheServer_ReadsIt()
    {
        ScriptedServer server = new(
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.ServiceUnavailable),
            ScriptedServer.Answers(HttpStatusCode.OK, "png"));

        Assert.Equal("png"u8.ToArray(), await server.Client().Drawings.ReadPictureAsync(Guid.Empty, 1));
    }

    [Fact]
    public async Task ReadSilhouette_WhenTheConnectionBreaksInsideTheFile_ReadsItAgain()
    {
        ScriptedServer server = new(
            () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new BrokenContent() },
            ScriptedServer.Answers(HttpStatusCode.OK, "png"));

        Assert.Equal("png"u8.ToArray(), await server.Client().Cutouts.ReadSilhouetteAsync(Guid.Empty, 1));
    }

    /// <summary>Without a word a minute of retries looks like a long drawing; with a word per try it is thirty of them.</summary>
    [Fact]
    public async Task Draw_ThroughASilence_IsLoggedAtItsStartAndItsEnd()
    {
        RecordedLog log = new();
        ScriptedServer server = new(
            ScriptedServer.IsGone(),
            ScriptedServer.IsGone(),
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        await server.Client(logger: log).Drawings.DrawAsync(Lemon);

        Assert.Equal([LogLevel.Warning, LogLevel.Information], log.Lines.Select(line => line.Level));
        Assert.Contains("connection refused", log.Lines[0].Text, StringComparison.Ordinal);
        Assert.Contains("00:00:06", log.Lines[1].Text, StringComparison.Ordinal);
    }

    /// <summary>Cancelled while the server swallows everything: the caller gets its thread back within the removal's five seconds.</summary>
    [Fact]
    public async Task Draw_CancelledWhileTheServerIsSilent_EndsSoon()
    {
        using CancellationTokenSource source = new(TimeSpan.FromMilliseconds(100));
        using HttpClient http = new(new SilentServer()) { BaseAddress = new Uri("http://imagery.test/") };
        ImageryClient client = new(http, Options.Create(new ImageryOptions()));

        Task<DrawingReport> drawing = client.Drawings.DrawAsync(Lemon, cancellationToken: source.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => drawing.WaitAsync(TimeSpan.FromSeconds(8)));
        Assert.True(drawing.IsCanceled);
    }

    /// <summary>Accepts the start, never answers the first question, answers the second.</summary>
    private sealed class SwallowingServer : HttpMessageHandler
    {
        private int _asked;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            int asked = Interlocked.Increment(ref _asked);

            if (asked == 2)
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            return ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing(asked == 1 ? "waiting" : "drawn"))();
        }
    }

    private sealed class SilentServer : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            return new HttpResponseMessage();
        }
    }

    private sealed class BrokenContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
            throw new IOException("the connection was reset");

        protected override bool TryComputeLength(out long length)
        {
            length = 0;

            return false;
        }
    }
}
