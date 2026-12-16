using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Extensions;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests.Chaos;

/// <summary>Values at the edges: of a wait, of the settings and of what a server answers, and two hundred calls at once.</summary>
public sealed class BoundaryTests
{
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
        PatientServer server = new();
        using HttpClient http = new(server) { BaseAddress = new Uri("http://imagery.test/") };
        ImageryClient client = new(http, Options.Create(new ImageryOptions()));

        DrawingReport[] reports = await Task.WhenAll(Enumerable.Range(0, 200).Select(seed => client.Drawings.DrawAsync(new DrawingRequest { Prompt = "a lemon", Seeds = [seed] })));

        Assert.Equal(Enumerable.Range(0, 200), reports.Select(report => Assert.Single(report.Pictures).Seed));
        Assert.Equal(200, server.Seeds.Count);
    }

    /// <summary>Draws the seed it was sent, after one question it answers with "drawing".</summary>
    private sealed class PatientServer : HttpMessageHandler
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
