using System.Net;
using System.Text.Json.Nodes;
using Snail.Toolkit.Imagery.Drawings;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client sends for a drawing, and how it follows and reads it.</summary>
public sealed class DrawingTests
{
    private static readonly Guid Id = Guid.Parse("0193b1f0-0000-7000-8000-000000000001");

    private static readonly DrawingRequest Lemon = new() { Prompt = "a lemon" };

    [Fact]
    public async Task StartDrawing_ForARequest_PutsItUnderTheIdOfTheClient()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")));

        DrawingReport report = await server.Client().Drawings.StartAsync(Id, new DrawingRequest { Prompt = "a lemon", Seeds = [7], Urgency = Urgency.High });

        (HttpMethod method, string address, string body) = Assert.Single(server.Requests);
        JsonNode sent = JsonNode.Parse(body)!;

        Assert.Equal(HttpMethod.Put, method);
        Assert.Equal($"/drawings/{Id:D}", address);
        Assert.Equal("a lemon", sent["prompt"]!.GetValue<string>());
        Assert.Equal("high", sent["urgency"]!.GetValue<string>());
        Assert.Equal(7, sent["seeds"]![0]!.GetValue<int>());
        Assert.Equal(DrawingState.Waiting, report.State);
    }

    [Fact]
    public async Task StartDrawing_Refused_ThrowsWhatTheServerSaid()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.TooManyRequests, """{"error":"too many","hint":"wait","type":"tooMany"}"""));

        ImageryException refused = await Assert.ThrowsAsync<ImageryException>(() => server.Client().Drawings.StartAsync(Id, Lemon));

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(new ImageryError("too many", "wait", ErrorTypes.TooMany), refused.Error);
    }

    [Fact]
    public async Task FindDrawing_Unknown_IsNull()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Reports.Missing));

        Assert.Null(await server.Client().Drawings.FindAsync(Id));
    }

    /// <summary>A proxy without a route answers 404 too, and that says nothing about the drawing.</summary>
    [Fact]
    public async Task FindDrawing_NotFoundByAProxy_IsNotAnAbsentDrawing()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, "404 page not found"));

        await Assert.ThrowsAsync<ImageryException>(() => server.Client().Drawings.FindAsync(Id));
    }

    [Fact]
    public async Task FindDrawing_WithAWait_AsksTheServerToHold()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawing")));

        await server.Client().Drawings.FindAsync(Id, TimeSpan.FromSeconds(1.5));

        Assert.Equal($"/drawings/{Id:D}?wait=1.5", server.Requests[0].Address);
    }

    [Fact]
    public async Task FindDrawing_WithAWaitPastTheMost_IsRefusedBeforeItIsSent()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawing")));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.Client().Drawings.FindAsync(Id, ImageryLimits.MaxWait + TimeSpan.FromSeconds(1)));

        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Draw_UntilDrawn_ReportsEveryAnswer()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawing")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));
        RecordedProgress<DrawingReport> heard = new();

        DrawingReport report = await server.Client().Drawings.DrawAsync(Lemon, heard);

        Assert.Equal([DrawingState.Waiting, DrawingState.Drawing, DrawingState.Drawn], heard.Reports.Select(report => report.State));
        Assert.Equal(new DrawnPicture(1, 7, 1024, 1024, 12), Assert.Single(report.Pictures));
    }

    [Fact]
    public async Task Draw_WhenItFails_AnswersWithTheFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("failed")));

        DrawingReport report = await server.Client().Drawings.DrawAsync(Lemon);

        Assert.Equal(ErrorTypes.Engine, report.Failure!.Type);
    }

    /// <summary>A server that restarts keeps its drawings: the client asks again instead of losing one.</summary>
    [Fact]
    public async Task Draw_ThroughARestartOfTheServer_GoesOn()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")),
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.ServiceUnavailable),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client().Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
    }

    [Fact]
    public async Task Draw_WhenTheServerStaysGone_GivesUpAfterTheRetryTimeout()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")), ScriptedServer.IsGone());

        HttpRequestException silence = await Assert.ThrowsAsync<HttpRequestException>(() => server.Client(TimeSpan.FromSeconds(10)).Drawings.DrawAsync(Lemon));

        Assert.Equal(7, server.Requests.Count);
        Assert.Equal(server.Requests[0].Address, $"/drawings/{silence.Data["WorkId"]}");
    }

    [Fact]
    public async Task Draw_RemovedBySomebodyElse_SaysSo()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")), ScriptedServer.Answers(HttpStatusCode.NotFound, Reports.Missing));

        ImageryException failure = await Assert.ThrowsAsync<ImageryException>(() => server.Client().Drawings.DrawAsync(Lemon));

        Assert.Equal(ErrorTypes.NotFound, failure.Error.Type);
        Assert.Empty(failure.Data);
    }

    [Fact]
    public async Task Draw_Cancelled_RemovesTheDrawingFromTheServer()
    {
        using CancellationTokenSource source = new();
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")),
            () =>
            {
                source.Cancel();
                throw new OperationCanceledException(source.Token);
            },
            ScriptedServer.Answers(HttpStatusCode.NoContent));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.Client().Drawings.DrawAsync(Lemon, cancellationToken: source.Token));

        Assert.Equal(HttpMethod.Delete, server.Requests[^1].Method);
        Assert.Equal(server.Requests[0].Address, server.Requests[^1].Address);
    }

    /// <summary>Its caller hears the exception and no id: left there, the drawing would go on for nobody.</summary>
    [Fact]
    public async Task Draw_WhenTheListenerThrows_RemovesTheDrawingFromTheServer()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")), ScriptedServer.Answers(HttpStatusCode.NoContent));

        await Assert.ThrowsAsync<InvalidOperationException>(() => server.Client().Drawings.DrawAsync(Lemon, new ClosedWindow()));

        Assert.Equal([HttpMethod.Put, HttpMethod.Delete], server.Requests.Select(request => request.Method));
        Assert.Equal(server.Requests[0].Address, server.Requests[1].Address);
    }

    [Theory]
    [InlineData(PictureVariant.Original, "pictures/2")]
    [InlineData(PictureVariant.Preview, "pictures/2/preview")]
    public async Task ReadPicture_InAVariant_ReadsItsBytes(PictureVariant variant, string path)
    {
        byte[] bytes = [1, 2, 3];
        ScriptedServer server = new(() => new HttpResponseMessage { Content = new ByteArrayContent(bytes) });

        byte[]? read = await server.Client().Drawings.ReadPictureAsync(Id, 2, variant);

        Assert.Equal(bytes, read);
        Assert.Equal($"/drawings/{Id:D}/{path}", server.Requests[0].Address);
    }

    [Fact]
    public async Task ReadPicture_ThatIsNotThere_IsNull()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Reports.Missing));

        Assert.Null(await server.Client().Drawings.ReadPictureAsync(Id, 1));
    }

    [Theory]
    [InlineData(HttpStatusCode.NoContent, "", true)]
    [InlineData(HttpStatusCode.NotFound, Reports.Missing, false)]
    public async Task TryRemoveDrawing_SaysWhetherThereWasOne(HttpStatusCode status, string body, bool isRemoved)
    {
        ScriptedServer server = new(ScriptedServer.Answers(status, body));

        Assert.Equal(isRemoved, await server.Client().Drawings.TryRemoveAsync(Id));
    }

    /// <summary>An init property with a default is written over with nothing by the generated reader when its field is left out.</summary>
    [Fact]
    public async Task FindDrawing_WithFieldsLeftOut_KeepsTheirDefaults()
    {
        ScriptedServer server = new(ScriptedServer.Answers(
            HttpStatusCode.OK,
            $$"""{"id":"{{Id}}","state":"waiting","model":"m","steps":4,"urgency":"low","askedAt":"2026-12-16T10:00:00Z"}"""));

        DrawingReport? report = await server.Client().Drawings.FindAsync(Id);

        Assert.Empty(report!.Pictures);
    }

    /// <summary>The server tells what is left open from what is given; a null would be neither to a server of an earlier version.</summary>
    [Fact]
    public async Task StartDrawing_WithNothingButWords_LeavesTheRestOut()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")));

        await server.Client().Drawings.StartAsync(Id, Lemon);

        Assert.Equal(["prompt", "seeds", "urgency"], JsonNode.Parse(server.Requests[0].Body)!.AsObject().Select(property => property.Key));
    }

    private sealed class ClosedWindow : IProgress<DrawingReport>
    {
        public void Report(DrawingReport value) => throw new InvalidOperationException("the window is closed");
    }
}
