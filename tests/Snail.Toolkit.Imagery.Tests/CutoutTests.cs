using System.Net;
using Snail.Toolkit.Imagery.Cutouts;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client sends for a cutout, and how it follows and reads it.</summary>
public sealed class CutoutTests
{
    private const string Missing = """{"error":"there is no such cutout","hint":null,"type":"notFound"}""";

    private static readonly Guid Id = Guid.Parse("0193b1f0-0000-7000-8000-000000000001");

    private static readonly byte[] Picture = "the bytes of a picture"u8.ToArray();

    [Fact]
    public async Task StartCutout_OfAPicture_SendsTheRequestAndThePictureAsParts()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")));
        CutoutRequest request = new() { Boxes = [new PictureBox(0.1, 0.2, 0.3, 0.4)], Urgency = Urgency.High };

        CutoutReport report = await server.Client().StartCutoutAsync(Id, Picture, request);

        (HttpMethod method, string address, string body) = Assert.Single(server.Requests);

        Assert.Equal((HttpMethod.Put, $"/cutouts/{Id:D}"), (method, address));
        Assert.Contains("name=request", body, StringComparison.Ordinal);
        Assert.Contains("""{"left":0.1,"top":0.2,"right":0.3,"bottom":0.4}""", body, StringComparison.Ordinal);
        Assert.Contains("\"urgency\":\"high\"", body, StringComparison.Ordinal);
        Assert.Contains("name=picture", body, StringComparison.Ordinal);
        Assert.Contains("the bytes of a picture", body, StringComparison.Ordinal);
        Assert.Equal((CutoutState.Waiting, 0), (report.State, report.Silhouettes.Count));
    }

    [Fact]
    public async Task CutOut_UntilCut_ReportsEveryAnswer()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Report("cutting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Report("cut")));
        Heard heard = new();

        CutoutReport report = await server.Client().CutOutAsync(Picture, progress: heard);

        Assert.Equal([CutoutState.Waiting, CutoutState.Cutting, CutoutState.Cut], heard.States);
        Assert.Equal(new Silhouette(1, 0.25, null), Assert.Single(report.Silhouettes));
    }

    [Fact]
    public async Task CutOut_WhenItFails_AnswersWithTheFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Report("failed")));

        CutoutReport report = await server.Client().CutOutAsync(Picture);

        Assert.Equal(RefusalTypes.Engine, report.Failure!.Type);
    }

    [Fact]
    public async Task CutOut_ThroughARestartOfTheServer_GoesOn()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Report("waiting")),
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.OK, Report("cut")));

        CutoutReport report = await server.Client().CutOutAsync(Picture);

        Assert.Equal(CutoutState.Cut, report.State);
    }

    [Fact]
    public async Task CutOut_Cancelled_RemovesTheCutoutFromTheServer()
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

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.Client().CutOutAsync(Picture, cancellationToken: source.Token));

        Assert.Equal((HttpMethod.Delete, server.Requests[0].Address), (server.Requests[^1].Method, server.Requests[^1].Address));
    }

    [Theory]
    [InlineData(SilhouetteForm.Cutout, "silhouettes/2")]
    [InlineData(SilhouetteForm.Mask, "silhouettes/2/mask")]
    [InlineData(SilhouetteForm.Preview, "silhouettes/2/preview")]
    public async Task ReadSilhouette_InAForm_ReadsItsBytes(SilhouetteForm form, string path)
    {
        ScriptedServer server = new(() => new HttpResponseMessage { Content = new ByteArrayContent(Picture) });

        byte[]? read = await server.Client().ReadSilhouetteAsync(Id, 2, form);

        Assert.Equal(Picture, read);
        Assert.Equal($"/cutouts/{Id:D}/{path}", server.Requests[0].Address);
    }

    [Fact]
    public async Task Cutout_TheServerDoesNotKnow_IsAbsentAndNotAFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Missing));

        Assert.Null(await server.Client().FindCutoutAsync(Id));
        Assert.Null(await server.Client().ReadSilhouetteAsync(Id, 1));
        Assert.False(await server.Client().TryRemoveCutoutAsync(Id));
    }

    private static string Report(string state) =>
        $$"""
        {
          "id": "{{Id}}", "state": "{{state}}", "model": "birefnet", "urgency": "normal", "width": 640, "height": 480, "askedAt": "2026-12-16T10:00:00Z",
          "failure": {{(state == "failed" ? """{"error":"it broke","hint":null,"type":"engine"}""" : "null")}}
          {{(state == "cut" ? ""","silhouettes":[{"number":1,"coverage":0.25,"sureness":null}]""" : "")}}
        }
        """;

    private sealed class Heard : IProgress<CutoutReport>
    {
        public List<CutoutState> States { get; } = [];

        public void Report(CutoutReport value) => States.Add(value.State);
    }
}
