using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Snail.Toolkit.Imagery;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Extensions;
using Snail.Toolkit.Imagery.History;
using Snail.Toolkit.Imagery.Models;

IConfiguration configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Imagery:Address"] = "http://imagery.probe",
        ["Imagery:ApiKey"] = "secret",
        ["Imagery:RetryTimeout"] = "00:00:05"
    })
    .Build();

Answers answers = new();
KeptHistory history = new();

await using ServiceProvider services = new ServiceCollection()
    .AddSingleton<IHistoryStore>(history)
    .AddImagery(configuration, client => client.ConfigurePrimaryHttpMessageHandler(() => answers))
    .BuildServiceProvider();

IImageryClient imagery = services.GetRequiredService<IImageryClient>();

DrawingReport report = await imagery.Drawings.DrawAsync(new DrawingRequest { Prompt = "a lemon", Seeds = [7], Urgency = Urgency.High });
byte[]? picture = await imagery.Drawings.ReadPictureAsync(report.Id, 1);
bool isRemoved = await imagery.Drawings.TryRemoveAsync(report.Id);

string sentDrawing = answers.Sent;
CutoutReport cutout = await imagery.Cutouts.CutOutAsync(new byte[] { 1, 2, 3 }, new CutoutRequest { Boxes = [new Box(0.1, 0.2, 0.3, 0.4)] });

string sentCutout = answers.Sent;
DrawingReport edited = await imagery.Drawings.EditAsync([new byte[] { 1, 2, 3 }], new DrawingRequest { Prompt = "the lemon of the photo" });

string sentEditing = answers.Sent;
EnlargementReport enlargement = await imagery.Enlargements.EnlargeAsync(new byte[] { 1, 2, 3 }, new EnlargementRequest { Scale = 3 });

string sentEnlargement = answers.Sent;
EmbeddingReport embedded = await imagery.Embeddings.EmbedAsync([new byte[] { 1, 2, 3 }, new byte[] { 4 }], new EmbeddingRequest { Model = "v" });

string sentEmbedding = answers.Sent;
EmbeddingReport described = await imagery.Embeddings.EmbedTextAsync(new TextEmbeddingRequest { Texts = ["a lemon"] });

string sentText = answers.Sent;
IReadOnlyList<ImageryModel> models = await imagery.Models.GetAllAsync();
IReadOnlyList<UnlistedModel> unlisted = await imagery.Models.GetUnlistedAsync();

await imagery.Models.AddAsync(new ModelAddition { Repository = "a/e", Purpose = ModelPurpose.Editing });
string sentAddition = answers.Sent;

bool isWritten = sentDrawing.Contains("\"urgency\":\"high\"", StringComparison.Ordinal)
    && sentDrawing.Contains("\"seeds\":[7]", StringComparison.Ordinal)
    && sentCutout.Contains("\"left\":0.1", StringComparison.Ordinal)
    && sentEditing.Contains("name=photo", StringComparison.Ordinal)
    && sentEnlargement.Contains("\"scale\":3", StringComparison.Ordinal)
    && sentEmbedding.Contains("\"model\":\"v\"", StringComparison.Ordinal)
    && sentText == """{"texts":["a lemon"]}"""
    && sentAddition == """{"repository":"a/e","purpose":"editing"}""";
bool isRead = report is { State: DrawingState.Drawn, Pictures: [{ Seed: 7 }] }
    && picture is { Length: > 0 }
    && !isRemoved
    && cutout is { State: CutoutState.Cut, Silhouettes: [{ Coverage: 0.5 }] }
    && edited is { State: DrawingState.Drawn }
    && enlargement is { State: EnlargementState.Enlarged, Width: 48 }
    && embedded is { Dimensions: 2, Embeddings: [{ Vector.Length: 2, Failure: null }, { Vector.IsEmpty: true, Failure.Type: ErrorTypes.Arguments }] }
    && described is { Embeddings.Count: 2 }
    && models is [{ Purpose: ModelPurpose.Editing }, { Purpose: ModelPurpose.Unknown }]
    && unlisted is [{ Repository: "a/u", Bytes: 5 }]
    && history.Entries is [{ Kind: WorkKind.Drawing, Prompt: "a lemon", Pictures: [{ Seed: 7 }] }, { Kind: WorkKind.Cutout }, { Kind: WorkKind.Editing, Photos: 1 }, { Kind: WorkKind.Enlargement, Scale: 3 }];

Console.WriteLine($"written: {isWritten}, read: {isRead}");

return isWritten && isRead ? 0 : 1;

/// <summary>The history of a program that keeps it in memory.</summary>
internal sealed class KeptHistory : IHistoryStore
{
    public List<HistoryEntry> Entries { get; } = [];

    public Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken)
    {
        Entries.Add(entry);

        return Task.CompletedTask;
    }
}

/// <summary>A server in memory: its models, a finished work of the kind asked for, and nothing to remove.</summary>
internal sealed class Answers : HttpMessageHandler
{
    private const string Drawn =
        """{"id":"0193b1f0-0000-7000-8000-000000000001","state":"drawn","model":"m","steps":4,"urgency":"high","askedAt":"2026-12-16T10:00:00Z","pictures":[{"number":1,"seed":7,"width":16,"height":16,"bytes":3}]}""";

    private const string Cut =
        """{"id":"0193b1f0-0000-7000-8000-000000000001","state":"cut","model":"m","urgency":"normal","width":16,"height":16,"askedAt":"2026-12-16T10:00:00Z","silhouettes":[{"number":1,"coverage":0.5,"sureness":0.9}]}""";

    private const string Enlarged =
        """{"id":"0193b1f0-0000-7000-8000-000000000001","state":"enlarged","model":"m","urgency":"normal","width":48,"height":48,"askedAt":"2026-12-16T10:00:00Z"}""";

    private const string Embedded =
        """{"model":"v","revision":"r","engine":"e","dimensions":2,"embeddings":[{"number":1,"vector":[0.6,0.8],"failure":null},{"number":2,"vector":[],"failure":{"error":"no picture","hint":null,"type":"arguments"}}]}""";

    private const string Added = """{"name":"e","title":"E","purpose":"editing","license":"MIT","isInstalled":false,"isDefault":false,"bytes":3,"revision":"r","isAdded":true}""";

    private const string Models =
        """
        [
          {"name":"e","title":"E","purpose":"editing","license":"MIT","isInstalled":true,"isDefault":true,"bytes":3,"revision":"r"},
          {"name":"n","title":"N","purpose":"something newer","license":"MIT","isInstalled":true,"isDefault":true,"bytes":3,"revision":"r"}
        ]
        """;

    private const string Missing = """{"error":"there is no such drawing","hint":null,"type":"notFound"}""";

    public string Sent { get; private set; } = "";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is not null)
            Sent = await request.Content.ReadAsStringAsync(cancellationToken);

        bool isRemoval = request.Method == HttpMethod.Delete;
        bool isAddition = request.Method == HttpMethod.Post;
        string found = request.RequestUri!.Segments[1] switch
        {
            "models" => isAddition ? Added : Models,
            "models/" => """[{"repository":"a/u","bytes":5}]""",
            "cutouts/" => Cut,
            "enlargements/" => Enlarged,
            "embeddings" => Embedded,
            _ => Drawn
        };

        return new HttpResponseMessage(isRemoval ? HttpStatusCode.NotFound : HttpStatusCode.OK)
        {
            Content = new StringContent(isRemoval ? Missing : found, Encoding.UTF8, "application/json")
        };
    }
}
