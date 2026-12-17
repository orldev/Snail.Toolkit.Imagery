using System.Net;
using Snail.Toolkit.Imagery.Enlargements;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client sends for an enlargement, and how it follows and reads it.</summary>
public sealed class EnlargementTests
{
    private static readonly Guid Id = Guid.Parse("0193b1f0-0000-7000-8000-000000000001");

    private static readonly byte[] Picture = "the bytes of a picture"u8.ToArray();

    [Fact]
    public async Task StartEnlargement_OfAPicture_SendsTheRequestAndThePictureAsParts()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfEnlargement("waiting", Id)));

        EnlargementReport report = await server.Client().Enlargements.StartAsync(Id, Picture, new EnlargementRequest { Scale = 4 });

        (HttpMethod method, string address, string body) = Assert.Single(server.Requests);

        Assert.Equal((HttpMethod.Put, $"/enlargements/{Id:D}"), (method, address));
        Assert.Contains("name=request", body, StringComparison.Ordinal);
        Assert.Contains("""{"scale":4,"urgency":"normal"}""", body, StringComparison.Ordinal);
        Assert.Contains("name=picture", body, StringComparison.Ordinal);
        Assert.Contains("the bytes of a picture", body, StringComparison.Ordinal);
        Assert.Equal((EnlargementState.Waiting, 1280, 960), (report.State, report.Width, report.Height));
    }

    [Fact]
    public async Task Enlarge_WithoutARequest_AsksForTwiceAndReportsEveryAnswer()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfEnlargement("waiting")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEnlargement("enlarging")),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEnlargement("enlarged")));
        RecordedProgress<EnlargementReport> heard = new();

        await server.Client().Enlargements.EnlargeAsync(Picture, progress: heard);

        Assert.Contains("\"scale\":2", server.Requests[0].Body, StringComparison.Ordinal);
        Assert.Equal([EnlargementState.Waiting, EnlargementState.Enlarging, EnlargementState.Enlarged], heard.Reports.Select(report => report.State));
    }

    [Fact]
    public async Task Enlarge_WhenItFails_AnswersWithTheFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEnlargement("failed")));

        EnlargementReport report = await server.Client().Enlargements.EnlargeAsync(Picture);

        Assert.Equal(ErrorTypes.Engine, report.Failure!.Type);
    }

    /// <summary>The first answer is lost: what is sent the second time is the same enlargement, picture and all.</summary>
    [Fact]
    public async Task Enlarge_ThroughALostAnswer_SendsThePictureAgainUnderTheSameId()
    {
        ScriptedServer server = new(ScriptedServer.IsGone(), ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEnlargement("enlarged")));

        EnlargementReport report = await server.Client().Enlargements.EnlargeAsync(Picture);

        Assert.Equal(EnlargementState.Enlarged, report.State);
        Assert.Equal(server.Requests[0].Address, server.Requests[1].Address);
        Assert.Contains("the bytes of a picture", server.Requests[1].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Enlarge_Cancelled_RemovesTheEnlargementFromTheServer()
    {
        using CancellationTokenSource source = new();
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfEnlargement("waiting")),
            () =>
            {
                source.Cancel();
                throw new OperationCanceledException(source.Token);
            },
            ScriptedServer.Answers(HttpStatusCode.NoContent));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => server.Client().Enlargements.EnlargeAsync(Picture, cancellationToken: source.Token));

        Assert.Equal((HttpMethod.Delete, server.Requests[0].Address), (server.Requests[^1].Method, server.Requests[^1].Address));
    }

    [Theory]
    [InlineData(PictureVariant.Original, "picture")]
    [InlineData(PictureVariant.Preview, "picture/preview")]
    public async Task ReadEnlargement_InAVariant_ReadsItsBytes(PictureVariant variant, string path)
    {
        ScriptedServer server = new(() => new HttpResponseMessage { Content = new ByteArrayContent(Picture) });

        byte[]? read = await server.Client().Enlargements.ReadPictureAsync(Id, variant);

        Assert.Equal(Picture, read);
        Assert.Equal($"/enlargements/{Id:D}/{path}", server.Requests[0].Address);
    }

    [Fact]
    public async Task Enlargement_TheServerDoesNotKnow_IsAbsentAndNotAFailure()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Reports.Missing));

        Assert.Null(await server.Client().Enlargements.FindAsync(Id));
        Assert.Null(await server.Client().Enlargements.ReadPictureAsync(Id));
        Assert.False(await server.Client().Enlargements.TryRemoveAsync(Id));
    }
}
