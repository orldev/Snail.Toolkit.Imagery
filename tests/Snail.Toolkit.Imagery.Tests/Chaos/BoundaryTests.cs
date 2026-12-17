using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Extensions;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests.Chaos;

/// <summary>Values at the edges: of a wait, of the settings and of what a server answers, and two hundred calls at once.</summary>
public sealed class BoundaryTests
{
    /// <summary>Sent, it makes the server close the connection, which reads as an outage: the file went out again and again until the retry timeout was over.</summary>
    [Fact]
    public async Task Work_OverAPictureTooLarge_IsRefusedBeforeItIsSent()
    {
        ReadOnlyMemory<byte> picture = new byte[ImageryLimits.MaxPictureBytes + 1];
        ScriptedServer server = new(ScriptedServer.IsGone());
        ImageryClient client = server.Client();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Cutouts.CutOutAsync(picture));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Enlargements.EnlargeAsync(picture));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Drawings.EditAsync([picture], new DrawingRequest { Prompt = "a lemon" }));

        Assert.Empty(server.Requests);
    }

    /// <summary>The server closes the connection on megabytes of words as it does on a picture too large.</summary>
    [Fact]
    public async Task Words_InMegabytes_AreRefusedBeforeTheyAreSent()
    {
        string words = new('x', 5_000_000);
        ScriptedServer server = new(ScriptedServer.IsGone());
        ImageryClient client = server.Client();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Drawings.DrawAsync(new DrawingRequest { Prompt = words }));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Drawings.EditAsync([new byte[] { 1 }], new DrawingRequest { Prompt = words }));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Embeddings.EmbedTextAsync(new TextEmbeddingRequest { Texts = [words] }));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Embeddings.EmbedTextAsync(new TextEmbeddingRequest { Texts = [words[..60_000], words[..60_000]] }));

        Assert.Empty(server.Requests);
    }

    /// <summary>Up to there the server says what is wrong with them, and in better words: a program shows its refusal as it is.</summary>
    [Fact]
    public async Task Words_PastTheLimitOfTheServer_AreLeftToItsRefusal()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.BadRequest, Reports.OfRefusal(ErrorTypes.Arguments)));
        ImageryClient client = server.Client();
        DrawingRequest drawing = new() { Prompt = new string('x', DrawingLimits.MaxPromptLength + 1) };
        TextEmbeddingRequest texts = new() { Texts = [new string('x', EmbeddingLimits.MaxTextLength + 1)] };

        ImageryException ofDrawing = await Assert.ThrowsAsync<ImageryException>(() => client.Drawings.DrawAsync(drawing));
        ImageryException ofTexts = await Assert.ThrowsAsync<ImageryException>(() => client.Embeddings.EmbedTextAsync(texts));

        Assert.Equal((ErrorTypes.Arguments, ErrorTypes.Arguments), (ofDrawing.Error.Type, ofTexts.Error.Type));
    }

    [Fact]
    public async Task CutOut_OfTheLargestPicture_IsSent()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfCutout("cut")));

        await server.Client().Cutouts.CutOutAsync(new byte[ImageryLimits.MaxPictureBytes]);

        Assert.Single(server.Requests);
    }

    /// <summary>Cut at 4096 characters a refusal is no JSON: its type was lost, and a full disk was asked again for a minute as if the server were down.</summary>
    [Fact]
    public async Task InstallModel_RefusedInAVeryLongMessage_IsRefusedAtOnceAndForItsReason()
    {
        string body = $$"""{"error":"{{new string('x', 5000)}}","hint":null,"type":"noSpace"}""";
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.InsufficientStorage, body));

        ImageryException refusal = await Assert.ThrowsAsync<ImageryException>(() => server.Client().Models.InstallAsync("z"));

        Assert.Equal(ErrorTypes.NoSpace, refusal.Error.Type);
        Assert.Single(server.Requests);
    }

    /// <summary>A server that answers at once instead of holding the question got two thousand of them in 14 ms.</summary>
    [Fact]
    public async Task Draw_AgainstAServerThatDoesNotHoldTheQuestion_PausesBetweenQuestions()
    {
        InstantTime time = new();
        long start = time.GetTimestamp();
        Func<HttpResponseMessage>[] unfinished = [.. Enumerable.Repeat(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawing")), 10)];
        ScriptedServer server = new([.. unfinished, ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn"))]);

        await server.Client(time: time).Drawings.DrawAsync(new DrawingRequest { Prompt = "a lemon" });

        Assert.Equal(TimeSpan.FromSeconds(2), time.GetElapsedTime(start));
    }

    [Fact]
    public async Task InstallModel_AgainstAServerThatDoesNotHoldTheQuestion_PausesBetweenQuestions()
    {
        InstantTime time = new();
        long start = time.GetTimestamp();
        Func<HttpResponseMessage>[] unfinished = [.. Enumerable.Repeat(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfModelOnItsWay(1)), 10)];
        ScriptedServer server = new([.. unfinished, ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfInstalledModel())]);

        await server.Client(time: time).Models.InstallAsync("z");

        Assert.Equal(TimeSpan.FromSeconds(2), time.GetElapsedTime(start));
    }

    /// <summary>The server reads a wait as digits with a point (Waits.Of) and refuses "1E-05", which is how .NET writes ten microseconds.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(1_000)]
    [InlineData(499_999_999)]
    public async Task FindDrawing_WithAnyWaitItAllows_WritesItAsTheServerReadsIt(long ticks)
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawing")));

        await server.Client().Drawings.FindAsync(Guid.Empty, TimeSpan.FromTicks(ticks));

        string wait = server.Requests[0].Address.Split("wait=")[1];

        Assert.True(double.TryParse(wait, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _), $"wait={wait}");
    }

    /// <summary>A newer server has a model of a purpose this client was not built with: the models it does know stay readable.</summary>
    [Fact]
    public async Task GetModels_WithOneOfAPurposeNotYetKnown_StillReadsTheOthers()
    {
        string[] purposes = ["drawing", "subject", "boxes", "upscaling"];
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, $"[{string.Join(',', purposes.Select(Reports.OfInstalledModel))}]"));

        IReadOnlyList<ImageryModel> models = await server.Client().Models.GetAllAsync();

        Assert.Equal([ModelPurpose.Drawing, ModelPurpose.Subject, ModelPurpose.Boxes, ModelPurpose.Unknown], models.Select(model => model.Purpose));
    }

    /// <summary>A number is no state, and what is neither waiting nor drawing would read as finished.</summary>
    [Fact]
    public async Task Draw_WithANumberForAState_DoesNotTakeItForTheEnd()
    {
        string unknown = Reports.OfDrawing("waiting").Replace("\"waiting\"", "9", StringComparison.Ordinal);
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, unknown));

        await Assert.ThrowsAsync<ImageryException>(() => server.Client().Drawings.DrawAsync(new DrawingRequest { Prompt = "a lemon" }));
    }

    /// <summary>"ApiKey": null in a settings file reaches the options as null.</summary>
    [Fact]
    public void AddImagery_WithAKeyOfNull_IsRefusedInWords()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Imagery:Address"] = "http://mini.test", ["Imagery:ApiKey"] = null })
            .Build();
        using ServiceProvider services = new ServiceCollection().AddImagery(configuration).BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<ImageryOptions>>().Value);
    }

    /// <summary>HttpClient takes no timeout past 24 days: unchecked, it would throw where the client is first resolved, without naming the setting.</summary>
    [Fact]
    public void AddImagery_WithATimeoutNoHttpClientTakes_IsRefusedInWords()
    {
        using ServiceProvider services = new ServiceCollection()
            .AddImagery(options =>
            {
                options.Address = "http://mini.test";
                options.ApiKey = "k1";
                options.Timeout = TimeSpan.FromDays(30);
            })
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IImageryClient>());
    }

    /// <summary>Two hundred drawings at once over one client: no answer reaches another's caller, and none is asked for twice.</summary>
    [Fact]
    public async Task Draw_TwoHundredAtOnce_KeepsThemApart()
    {
        WaitedServer server = new();
        using HttpClient http = new(server) { BaseAddress = new Uri("http://imagery.test/") };
        ImageryClient client = new(http, Options.Create(new ImageryOptions()));

        DrawingReport[] reports = await Task.WhenAll(Enumerable.Range(0, 200).Select(seed => client.Drawings.DrawAsync(new DrawingRequest { Prompt = "a lemon", Seeds = [seed] })));

        Assert.Equal(Enumerable.Range(0, 200), reports.Select(report => Assert.Single(report.Pictures).Seed));
        Assert.Equal(200, server.Seeds.Count);
    }

    /// <summary>Draws the seed it was sent, after one question it answers with "drawing".</summary>
    private sealed class WaitedServer : HttpMessageHandler
    {
        private readonly ConcurrentDictionary<Guid, int> _asked = [];

        public ConcurrentDictionary<Guid, int> Seeds { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Guid id = Guid.Parse(request.RequestUri!.Segments[^1]);
            await Task.Yield();

            if (request.Method == HttpMethod.Put)
            {
                string body = await request.Content!.ReadAsStringAsync(cancellationToken);

                return Seeds.TryAdd(id, JsonNode.Parse(body)!["seeds"]![0]!.GetValue<int>())
                    ? Answer("waiting", id)
                    : new HttpResponseMessage(HttpStatusCode.Conflict);
            }

            return Answer(_asked.AddOrUpdate(id, 1, (_, asked) => asked + 1) > 1 ? "drawn" : "drawing", id);
        }

        private HttpResponseMessage Answer(string state, Guid id) =>
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing(state, id, Seeds[id]))();
    }
}
