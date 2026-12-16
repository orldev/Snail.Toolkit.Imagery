using System.Net;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Models;
using Snail.Toolkit.Imagery.Tests.Chaos;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client sends for a drawing that begins with photos, and how it follows it.</summary>
public sealed class EditingTests
{
    private static readonly Guid Id = Guid.Parse("0193b1f0-0000-7000-8000-000000000001");

    private static readonly DrawingRequest Request = new() { Prompt = "the car of the first photo on the road of the second", Width = 1152 };

    private static readonly IReadOnlyList<ReadOnlyMemory<byte>> Photos = ["the car"u8.ToArray(), "the road"u8.ToArray()];

    [Fact]
    public async Task StartEditing_WithTwoPhotos_SendsTheRequestAndThePhotosInTheirOrder()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting", Id)));

        DrawingReport report = await server.Client().StartEditingAsync(Id, Photos, Request);

        (HttpMethod method, string address, string body) = Assert.Single(server.Requests);

        Assert.Equal((HttpMethod.Put, $"/drawings/{Id:D}"), (method, address));
        Assert.Contains("name=request", body, StringComparison.Ordinal);
        Assert.Contains("\"width\":1152", body, StringComparison.Ordinal);
        Assert.Equal(3, body.Split("; name=photo;").Length);
        Assert.InRange(body.IndexOf("the car\r\n", StringComparison.Ordinal), 0, body.IndexOf("the road\r\n", StringComparison.Ordinal));
        Assert.Equal(DrawingState.Waiting, report.State);
    }

    /// <summary>The server tells a side left out from one that is given; a null would be neither to a server of an earlier version.</summary>
    [Fact]
    public async Task StartDrawing_WithoutASize_LeavesItOut()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting", Id)));

        await server.Client().StartDrawingAsync(Id, new DrawingRequest { Prompt = "a lemon" });

        Assert.DoesNotContain("width", server.Requests[0].Body, StringComparison.Ordinal);
        Assert.DoesNotContain("height", server.Requests[0].Body, StringComparison.Ordinal);
    }

    /// <summary>The first answer is lost: what is sent the second time is the same drawing, photos and all.</summary>
    [Fact]
    public async Task Edit_ThroughALostAnswer_SendsThePhotosAgainUnderTheSameId()
    {
        ScriptedServer server = new(
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawing")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client().EditAsync(Photos, Request);

        Assert.Equal(DrawingState.Drawn, report.State);
        Assert.Equal(server.Requests[0].Address, server.Requests[1].Address);
        Assert.Contains("the car", server.Requests[1].Body, StringComparison.Ordinal);
        Assert.Contains("the road", server.Requests[1].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Edit_Cancelled_RemovesTheDrawingFromTheServer()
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

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.Client().EditAsync(Photos, Request, cancellationToken: source.Token));

        Assert.Equal((HttpMethod.Delete, server.Requests[0].Address), (server.Requests[^1].Method, server.Requests[^1].Address));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(DrawingLimits.MostPhotos + 1)]
    public async Task Edit_WithNoPhotosOrTooMany_IsRefusedBeforeItIsSent(int count)
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfDrawing("waiting")));
        IReadOnlyList<ReadOnlyMemory<byte>> photos = [.. Enumerable.Repeat(Photos[0], count)];

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.Client().EditAsync(photos, Request));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.Client().StartEditingAsync(Id, photos, Request));

        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task GetModels_WithOneThatEdits_KnowsItsPurpose()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, $"[{Reports.OfInstalledModel("editing")}]"));

        ImageryModel model = Assert.Single(await server.Client().GetModelsAsync());

        Assert.Equal(ModelPurpose.Editing, model.Purpose);
    }
}
