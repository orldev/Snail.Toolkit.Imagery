using System.Net;
using Snail.Toolkit.Imagery.Cutouts;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client sends for a cutout, and how it follows and reads it.</summary>
public sealed class CutoutTests
{
    private static readonly Guid Id = Guid.Parse("0193b1f0-0000-7000-8000-000000000001");

    private static readonly byte[] Picture = "the bytes of a picture"u8.ToArray();

    [Fact]
    public async Task StartCutout_OfAPicture_SendsTheRequestAndThePictureAsParts()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfCutout("waiting")));
        CutoutRequest request = new() { Boxes = [new Box(0.1, 0.2, 0.3, 0.4)], Urgency = Urgency.High };

        CutoutReport report = await server.Client().Cutouts.StartAsync(Id, Picture, request);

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
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfCutout("waiting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfCutout("cutting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfCutout("cut")));
        RecordedProgress<CutoutReport> heard = new();

        CutoutReport report = await server.Client().Cutouts.CutOutAsync(Picture, progress: heard);

        Assert.Equal([CutoutState.Waiting, CutoutState.Cutting, CutoutState.Cut], heard.Reports.Select(report => report.State));
        Assert.Equal(new Silhouette(1, 0.25, null), Assert.Single(report.Silhouettes));
    }

    [Fact]
    public async Task CutOut_WhenItFails_AnswersWithTheFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfCutout("failed")));

        CutoutReport report = await server.Client().Cutouts.CutOutAsync(Picture);

        Assert.Equal(ErrorTypes.Engine, report.Failure!.Type);
    }

    [Fact]
    public async Task CutOut_ThroughARestartOfTheServer_GoesOn()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfCutout("waiting")),
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfCutout("cut")));

        CutoutReport report = await server.Client().Cutouts.CutOutAsync(Picture);

        Assert.Equal(CutoutState.Cut, report.State);
    }

    [Fact]
    public async Task CutOut_Cancelled_RemovesTheCutoutFromTheServer()
    {
        using CancellationTokenSource source = new();
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfCutout("waiting")),
            () =>
            {
                source.Cancel();
                throw new OperationCanceledException(source.Token);
            },
            ScriptedServer.Answers(HttpStatusCode.NoContent));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.Client().Cutouts.CutOutAsync(Picture, cancellationToken: source.Token));

        Assert.Equal((HttpMethod.Delete, server.Requests[0].Address), (server.Requests[^1].Method, server.Requests[^1].Address));
    }

    [Theory]
    [InlineData(SilhouetteVariant.Cutout, "silhouettes/2")]
    [InlineData(SilhouetteVariant.Mask, "silhouettes/2/mask")]
    [InlineData(SilhouetteVariant.Preview, "silhouettes/2/preview")]
    public async Task ReadSilhouette_InAVariant_ReadsItsBytes(SilhouetteVariant variant, string path)
    {
        ScriptedServer server = new(() => new HttpResponseMessage { Content = new ByteArrayContent(Picture) });

        byte[]? read = await server.Client().Cutouts.ReadSilhouetteAsync(Id, 2, variant);

        Assert.Equal(Picture, read);
        Assert.Equal($"/cutouts/{Id:D}/{path}", server.Requests[0].Address);
    }

    [Fact]
    public async Task Cutout_TheServerDoesNotKnow_IsAbsentAndNotAFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Reports.Missing));

        Assert.Null(await server.Client().Cutouts.FindAsync(Id));
        Assert.Null(await server.Client().Cutouts.ReadSilhouetteAsync(Id, 1));
        Assert.False(await server.Client().Cutouts.TryRemoveAsync(Id));
    }
}
