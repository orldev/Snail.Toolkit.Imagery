using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Snail.Toolkit.Imagery;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Extensions;

IConfiguration configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Imagery:Address"] = "http://imagery.probe",
        ["Imagery:ApiKey"] = "secret",
        ["Imagery:Patience"] = "00:00:05"
    })
    .Build();

Answers answers = new();

await using ServiceProvider services = new ServiceCollection()
    .AddImagery(configuration, client => client.ConfigurePrimaryHttpMessageHandler(() => answers))
    .BuildServiceProvider();

IImageryClient imagery = services.GetRequiredService<IImageryClient>();

DrawingReport report = await imagery.DrawAsync(new DrawingRequest { Prompt = "a lemon", Seeds = [7], Urgency = Urgency.High });
byte[]? picture = await imagery.ReadPictureAsync(report.Id, 1);
bool isRemoved = await imagery.TryRemoveDrawingAsync(report.Id);

bool isWritten = answers.Sent.Contains("\"urgency\":\"high\"", StringComparison.Ordinal) && answers.Sent.Contains("\"seeds\":[7]", StringComparison.Ordinal);
bool isRead = report is { State: DrawingState.Drawn, Pictures: [{ Seed: 7 }] } && picture is { Length: > 0 } && !isRemoved;

Console.WriteLine($"written: {isWritten}, read: {isRead}");

return isWritten && isRead ? 0 : 1;

/// <summary>A server in memory: a finished drawing for every request but a removal, which finds nothing.</summary>
internal sealed class Answers : HttpMessageHandler
{
    private const string Drawn =
        """{"id":"0193b1f0-0000-7000-8000-000000000001","state":"drawn","model":"m","steps":4,"urgency":"high","askedAt":"2026-12-16T10:00:00Z","pictures":[{"number":1,"seed":7,"width":16,"height":16,"bytes":3}]}""";

    private const string Missing = """{"error":"there is no such drawing","hint":null,"type":"notFound"}""";

    public string Sent { get; private set; } = "";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is not null)
            Sent = await request.Content.ReadAsStringAsync(cancellationToken);

        bool isRemoval = request.Method == HttpMethod.Delete;

        return new HttpResponseMessage(isRemoval ? HttpStatusCode.NotFound : HttpStatusCode.OK)
        {
            Content = new StringContent(isRemoval ? Missing : Drawn, Encoding.UTF8, "application/json")
        };
    }
}
