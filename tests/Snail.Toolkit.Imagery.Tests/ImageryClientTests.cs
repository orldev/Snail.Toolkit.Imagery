using System.Net;
using System.Text.Json.Nodes;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client sends, and how it reads every kind of answer.</summary>
public sealed class ImageryClientTests
{
    private const string Missing = """{"error":"there is no such drawing","hint":null,"type":"notFound"}""";

    private static readonly Guid Id = Guid.Parse("0193b1f0-0000-7000-8000-000000000001");

    [Fact]
    public async Task StartDrawing_ForARequest_PutsItUnderTheIdOfTheClient()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")));

        DrawingReport report = await server.Client().StartDrawingAsync(Id, new DrawingRequest { Prompt = "a lemon", Seeds = [7], Urgency = Urgency.High });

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

        ImageryException refused = await Assert.ThrowsAsync<ImageryException>(() => server.Client().StartDrawingAsync(Id, new DrawingRequest { Prompt = "a lemon" }));

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(new ImageryRefusal("too many", "wait", RefusalTypes.TooMany), refused.Refusal);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway, "<html>bad gateway</html>")]
    [InlineData(HttpStatusCode.OK, "<html>a login page</html>")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "null")]
    public async Task GetStatus_AnsweredBySomethingElse_ThrowsAnInternalRefusal(HttpStatusCode status, string body)
    {
        ScriptedServer server = new(ScriptedServer.Answers(status, body));

        ImageryException failure = await Assert.ThrowsAsync<ImageryException>(() => server.Client().GetStatusAsync());

        Assert.Equal(RefusalTypes.Internal, failure.Refusal.Type);
    }

    [Fact]
    public async Task FindDrawing_Unknown_IsNull()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Missing));

        Assert.Null(await server.Client().FindDrawingAsync(Id));
    }

    /// <summary>A proxy without a route answers 404 too, and that says nothing about the drawing.</summary>
    [Fact]
    public async Task FindDrawing_NotFoundByAProxy_IsNotAnAbsentDrawing()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, "404 page not found"));

        await Assert.ThrowsAsync<ImageryException>(() => server.Client().FindDrawingAsync(Id));
    }

    [Fact]
    public async Task FindDrawing_WithAWait_AsksTheServerToHold()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Report("drawing")));

        await server.Client().FindDrawingAsync(Id, TimeSpan.FromSeconds(1.5));

        Assert.Equal($"/drawings/{Id:D}?wait=1.5", server.Requests[0].Address);
    }

    [Fact]
    public async Task FindDrawing_WithAWaitPastTheMost_IsRefusedBeforeItIsSent()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Report("drawing")));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.Client().FindDrawingAsync(Id, DrawingLimits.MostWait + TimeSpan.FromSeconds(1)));

        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task Draw_UntilDrawn_ReportsEveryAnswer()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Report("drawing")),
            ScriptedServer.Answers(HttpStatusCode.OK, Report("drawn")));
        Heard heard = new();

        DrawingReport report = await server.Client().DrawAsync(new DrawingRequest { Prompt = "a lemon" }, heard);

        Assert.Equal([DrawingState.Waiting, DrawingState.Drawing, DrawingState.Drawn], heard.States);
        Assert.Equal(new DrawnPicture(1, 7, 1024, 1024, 12), Assert.Single(report.Pictures));
    }

    [Fact]
    public async Task Draw_WhenItFails_AnswersWithTheFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Report("failed")));

        DrawingReport report = await server.Client().DrawAsync(new DrawingRequest { Prompt = "a lemon" });

        Assert.Equal(RefusalTypes.Engine, report.Failure!.Type);
    }

    /// <summary>A server that restarts keeps its drawings: the client asks again instead of losing one.</summary>
    [Fact]
    public async Task Draw_ThroughARestartOfTheServer_GoesOn()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")),
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.ServiceUnavailable),
            ScriptedServer.Answers(HttpStatusCode.OK, Report("drawn")));

        DrawingReport report = await server.Client().DrawAsync(new DrawingRequest { Prompt = "a lemon" });

        Assert.Equal(DrawingState.Drawn, report.State);
    }

    [Fact]
    public async Task Draw_WhenTheServerStaysGone_GivesUpAfterThePatience()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")), ScriptedServer.IsGone());

        await Assert.ThrowsAsync<HttpRequestException>(() => server.Client(TimeSpan.FromSeconds(10)).DrawAsync(new DrawingRequest { Prompt = "a lemon" }));

        Assert.Equal(7, server.Requests.Count);
    }

    [Fact]
    public async Task Draw_RemovedBySomebodyElse_SaysSo()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")), ScriptedServer.Answers(HttpStatusCode.NotFound, Missing));

        ImageryException failure = await Assert.ThrowsAsync<ImageryException>(() => server.Client().DrawAsync(new DrawingRequest { Prompt = "a lemon" }));

        Assert.Equal(RefusalTypes.NotFound, failure.Refusal.Type);
    }

    [Fact]
    public async Task Draw_Cancelled_RemovesTheDrawingFromTheServer()
    {
        using CancellationTokenSource source = new();
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")),
            () =>
            {
                source.Cancel();
                throw new OperationCanceledException(source.Token);
            },
            ScriptedServer.Answers(HttpStatusCode.NoContent));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.Client().DrawAsync(new DrawingRequest { Prompt = "a lemon" }, cancellationToken: source.Token));

        Assert.Equal(HttpMethod.Delete, server.Requests[^1].Method);
        Assert.Equal(server.Requests[0].Address, server.Requests[^1].Address);
    }

    [Theory]
    [InlineData(PictureForm.Original, "pictures/2")]
    [InlineData(PictureForm.Preview, "pictures/2/preview")]
    public async Task ReadPicture_InAForm_ReadsItsBytes(PictureForm form, string path)
    {
        byte[] bytes = [1, 2, 3];
        ScriptedServer server = new(() => new HttpResponseMessage { Content = new ByteArrayContent(bytes) });

        byte[]? read = await server.Client().ReadPictureAsync(Id, 2, form);

        Assert.Equal(bytes, read);
        Assert.Equal($"/drawings/{Id:D}/{path}", server.Requests[0].Address);
    }

    [Fact]
    public async Task ReadPicture_ThatIsNotThere_IsNull()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Missing));

        Assert.Null(await server.Client().ReadPictureAsync(Id, 1));
    }

    [Theory]
    [InlineData(HttpStatusCode.NoContent, "", true)]
    [InlineData(HttpStatusCode.NotFound, Missing, false)]
    public async Task TryRemoveDrawing_SaysWhetherThereWasOne(HttpStatusCode status, string body, bool isRemoved)
    {
        ScriptedServer server = new(ScriptedServer.Answers(status, body));

        Assert.Equal(isRemoved, await server.Client().TryRemoveDrawingAsync(Id));
    }

    [Fact]
    public async Task GetModels_OfTheServer_ReadsThem()
    {
        ScriptedServer server = new(ScriptedServer.Answers(
            HttpStatusCode.OK,
            """[{"name":"flux2-klein-4b","title":"FLUX.2 klein 4B","purpose":"drawing","license":"Apache-2.0","isInstalled":true,"isDefault":true,"usualSteps":4,"bytes":15,"revision":"r1","usedBy":["folio"]}]"""));

        ImageryModel model = Assert.Single(await server.Client().GetModelsAsync());

        Assert.True(model.IsInstalled);
        Assert.Equal(["folio"], model.UsedBy);
        Assert.Empty(model.SharedWith);
        Assert.Equal((ModelPurpose.Drawing, 4), (model.Purpose, model.UsualSteps));
    }

    /// <summary>An init property with a default is written over with nothing by the generated reader when its field is left out.</summary>
    [Fact]
    public async Task FindDrawing_WithFieldsLeftOut_KeepsTheirDefaults()
    {
        ScriptedServer server = new(ScriptedServer.Answers(
            HttpStatusCode.OK,
            $$"""{"id":"{{Id}}","state":"waiting","model":"m","steps":4,"urgency":"low","askedAt":"2026-12-16T10:00:00Z"}"""));

        DrawingReport? report = await server.Client().FindDrawingAsync(Id);

        Assert.Empty(report!.Pictures);
    }

    [Fact]
    public async Task FindModel_Unknown_IsNull()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Missing));

        Assert.Null(await server.Client().FindModelAsync("a/b"));
        Assert.Equal("/models/a%2Fb", server.Requests[0].Address);
    }

    [Fact]
    public async Task InstallModel_UntilInstalled_ReportsHowFarItIs()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Model(doneBytes: 0)),
            ScriptedServer.Answers(HttpStatusCode.OK, Model(doneBytes: 9)),
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.OK, Model(isInstalled: true)));
        Followed followed = new();

        ImageryModel model = await server.Client().InstallModelAsync("z", followed);

        Assert.True(model.IsInstalled);
        Assert.Equal([0, 9, null], followed.DoneBytes);
        Assert.Equal((HttpMethod.Put, "/models/z"), (server.Requests[0].Method, server.Requests[0].Address));
        Assert.Equal((HttpMethod.Get, "/models/z?wait=10"), (server.Requests[1].Method, server.Requests[1].Address));
    }

    [Fact]
    public async Task InstallModel_WhenItFails_AnswersWithTheFailure()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Model(doneBytes: 0)),
            ScriptedServer.Answers(HttpStatusCode.OK, Model(doneBytes: 5, failure: "no network")));

        ImageryModel model = await server.Client().InstallModelAsync("z");

        Assert.Equal("no network", model.Installation!.Failure!.Error);
    }

    /// <summary>The model is neither there nor on its way: somebody removed it, and answering with it would read as success.</summary>
    [Fact]
    public async Task InstallModel_StoppedBySomebodyElse_SaysSo()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Model(doneBytes: 0)),
            ScriptedServer.Answers(HttpStatusCode.OK, Model()));

        ImageryException refused = await Assert.ThrowsAsync<ImageryException>(() => server.Client().InstallModelAsync("z"));

        Assert.Equal(RefusalTypes.NotFound, refused.Refusal.Type);
    }

    /// <summary>A full disk answers with a status of 507, which is no outage: asking for the whole patience would only delay the answer.</summary>
    [Fact]
    public async Task InstallModel_WithoutRoomForIt_SaysSoAtOnce()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.InsufficientStorage, """{"error":"The disk is full.","hint":null,"type":"noSpace"}"""));

        ImageryException refused = await Assert.ThrowsAsync<ImageryException>(() => server.Client().InstallModelAsync("z"));

        Assert.Equal(RefusalTypes.NoSpace, refused.Refusal.Type);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(false, "/models/z")]
    [InlineData(true, "/models/z?evenIfUsed=true")]
    public async Task TryRemoveModel_AsksAsItIsTold(bool evenIfUsed, string address)
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NoContent));

        Assert.True(await server.Client().TryRemoveModelAsync("z", evenIfUsed));
        Assert.Equal((HttpMethod.Delete, address), (server.Requests[0].Method, server.Requests[0].Address));
    }

    private static string Model(long? doneBytes = null, bool isInstalled = false, string? failure = null) =>
        $$"""
        {
          "name": "z", "title": "Z", "purpose": "drawing", "license": "Apache-2.0", "isInstalled": {{(isInstalled ? "true" : "false")}}, "isDefault": false, "usualSteps": 9, "bytes": 10, "revision": "r1",
          "installation": {{(doneBytes is null ? "null" : $$"""{"askedAt":"2026-12-16T10:00:00Z","doneBytes":{{doneBytes}},"failure":{{(failure is null ? "null" : $$"""{"error":"{{failure}}","hint":null,"type":"engine"}""")}}}""")}}
        }
        """;

    private static string Report(string state) =>
        $$"""
        {
          "id": "{{Id}}", "state": "{{state}}", "model": "flux2-klein-4b", "steps": 4, "urgency": "normal", "askedAt": "2026-12-16T10:00:00Z",
          "failure": {{(state == "failed" ? """{"error":"it broke","hint":null,"type":"engine"}""" : "null")}},
          "pictures": {{(state == "drawn" ? """[{"number":1,"seed":7,"width":1024,"height":1024,"bytes":12}]""" : "[]")}}
        }
        """;

    private sealed class Heard : IProgress<DrawingReport>
    {
        public List<DrawingState> States { get; } = [];

        public void Report(DrawingReport value) => States.Add(value.State);
    }

    private sealed class Followed : IProgress<ImageryModel>
    {
        public List<long?> DoneBytes { get; } = [];

        public void Report(ImageryModel value) => DoneBytes.Add(value.Installation?.DoneBytes);
    }
}
