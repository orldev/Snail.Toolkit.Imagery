using System.Net;
using System.Text.Json.Nodes;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client sends to embed pictures and texts, and how it reads their vectors.</summary>
public sealed class EmbeddingTests
{
    private static readonly IReadOnlyList<ReadOnlyMemory<byte>> Pictures = ["the car"u8.ToArray(), "the road"u8.ToArray()];

    [Fact]
    public async Task Embed_TwoPictures_SendsThemInTheirOrder()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEmbeddings()));

        await server.Client().Embeddings.EmbedAsync(Pictures, new EmbeddingRequest { Model = "siglip2" });

        (HttpMethod method, string address, string body) = Assert.Single(server.Requests);

        Assert.Equal((HttpMethod.Post, "/embeddings"), (method, address));
        Assert.Contains("name=request", body, StringComparison.Ordinal);
        Assert.Contains("""{"model":"siglip2"}""", body, StringComparison.Ordinal);
        Assert.Equal(3, body.Split("; name=picture;").Length);
        Assert.InRange(body.IndexOf("the car\r\n", StringComparison.Ordinal), 0, body.IndexOf("the road\r\n", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Embed_WithoutARequest_LeavesTheModelToTheServer()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEmbeddings()));

        await server.Client().Embeddings.EmbedAsync(Pictures);

        Assert.DoesNotContain("model", server.Requests[0].Body, StringComparison.Ordinal);
    }

    /// <summary>A vector is kept for years and compared with others: its numbers come through to the last bit.</summary>
    [Fact]
    public async Task Embed_WithOnePictureRefused_ReadsTheVectorsAndTheRefusal()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEmbeddings()));

        EmbeddingReport report = await server.Client().Embeddings.EmbedAsync(Pictures);

        Assert.Equal(("m", "r1", "onnx 1", 3), (report.Model, report.Revision, report.Engine, report.Dimensions));
        Assert.Equal([1, 2], report.Embeddings.Select(embedding => embedding.Number));
        Assert.Equal([0.6f, -0.8f, 1.1754944E-38f], report.Embeddings[0].Vector.ToArray());
        Assert.Null(report.Embeddings[0].Failure);
        Assert.True(report.Embeddings[1].Vector.IsEmpty);
        Assert.Equal(RefusalTypes.Arguments, report.Embeddings[1].Failure!.Type);
    }

    [Fact]
    public async Task Embed_WithAModelThatIsNotInstalled_IsRefused()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Conflict, Reports.OfRefusal(RefusalTypes.NotInstalled)));

        ImageryException refused = await Assert.ThrowsAsync<ImageryException>(() => server.Client().Embeddings.EmbedAsync(Pictures));

        Assert.Equal((HttpStatusCode.Conflict, RefusalTypes.NotInstalled), (refused.StatusCode, refused.Refusal.Type));
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Embed_ThroughALostAnswer_SendsThePicturesAgain()
    {
        ScriptedServer server = new(ScriptedServer.IsGone(), ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEmbeddings()));

        EmbeddingReport report = await server.Client().Embeddings.EmbedAsync(Pictures);

        Assert.Equal(2, report.Embeddings.Count);
        Assert.Contains("the road", server.Requests[1].Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(EmbeddingLimits.MostPictures + 1)]
    public async Task Embed_WithABatchOfAnotherSize_IsRefusedBeforeTheServer(int count)
    {
        ScriptedServer server = new();
        ReadOnlyMemory<byte>[] pictures = [.. Enumerable.Repeat(Pictures[0], count)];

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.Client().Embeddings.EmbedAsync(pictures));

        Assert.Empty(server.Requests);
    }

    /// <summary>The server may drop the connection on a body past its limit, which would be waited out as an outage for a minute.</summary>
    [Fact]
    public async Task Embed_WithFilesTooLargeTogether_IsRefusedBeforeTheServer()
    {
        ScriptedServer server = new();
        ReadOnlyMemory<byte> half = new byte[(EmbeddingLimits.MostBytes / 2) + 1];

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => server.Client().Embeddings.EmbedAsync([half, half]));

        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task EmbedText_TwoTexts_SendsThemAsJson()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEmbeddings()));

        EmbeddingReport report = await server.Client().Embeddings.EmbedTextAsync(new TextEmbeddingRequest { Texts = ["a red dress", "красное платье"], Model = "siglip2" });

        (HttpMethod method, string address, string body) = Assert.Single(server.Requests);
        JsonNode sent = JsonNode.Parse(body)!;

        Assert.Equal((HttpMethod.Post, "/embeddings"), (method, address));
        Assert.Equal(["a red dress", "красное платье"], sent["texts"]!.AsArray().Select(text => text!.GetValue<string>()));
        Assert.Equal("siglip2", sent["model"]!.GetValue<string>());
        Assert.Equal([1, 2], report.Embeddings.Select(embedding => embedding.Number));
    }

    [Fact]
    public async Task EmbedText_ThroughALostAnswer_SendsTheTextsAgain()
    {
        ScriptedServer server = new(ScriptedServer.IsGone(), ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfEmbeddings()));

        await server.Client().Embeddings.EmbedTextAsync(new TextEmbeddingRequest { Texts = ["a red dress"] });

        Assert.Equal(2, server.Requests.Count);
        Assert.Equal("""{"texts":["a red dress"]}""", server.Requests[1].Body);
    }

    [Fact]
    public async Task GetModels_WithOneThatEmbeds_ReadsItsPurpose()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, $"[{Reports.OfInstalledModel("embedding")}]"));

        ImageryModel model = Assert.Single(await server.Client().Models.GetAllAsync());

        Assert.Equal(ModelPurpose.Embedding, model.Purpose);
    }
}
