using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Extensions;
using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>What the client hands to the history of the program, and when it does not.</summary>
public sealed class HistoryTests
{
    private static readonly DrawingRequest Lemon = new() { Prompt = "a lemon" };

    [Fact]
    public async Task Draw_WithAStore_RecordsWhatThePictureWasMadeOf()
    {
        KeptHistory history = new();

        DrawingReport report = await Drawn(history).Drawings.DrawAsync(Lemon);

        HistoryEntry entry = Assert.Single(history.Entries);
        Assert.Equal((WorkKind.Drawing, report.Id, "a lemon", "m", 4, 0), (entry.Kind, entry.Id, entry.Prompt, entry.Model, entry.Steps, entry.Photos));
        Assert.Equal(7, Assert.Single(entry.Pictures).Seed);
    }

    /// <summary>A drawing may stand in the line for an hour, so when it was asked for says little of when it was made.</summary>
    [Fact]
    public async Task Draw_WithAStore_RecordsWhenItEnded()
    {
        KeptHistory history = new();
        string report = Reports.OfDrawing("drawn").Replace("\"failure\"", "\"endedAt\": \"2026-12-16T11:00:00Z\", \"failure\"", StringComparison.Ordinal);

        await Answering(report, history).Drawings.DrawAsync(Lemon);

        Assert.Equal(new DateTimeOffset(2026, 12, 16, 11, 0, 0, TimeSpan.Zero), Assert.Single(history.Entries).EndedAt);
    }

    [Fact]
    public async Task Edit_WithAStore_CountsThePhotos()
    {
        KeptHistory history = new();

        await Drawn(history).Drawings.EditAsync([new byte[] { 1 }, new byte[] { 2 }], Lemon);

        HistoryEntry entry = Assert.Single(history.Entries);
        Assert.Equal((WorkKind.Editing, 2), (entry.Kind, entry.Photos));
    }

    [Fact]
    public async Task CutOut_WithAStore_RecordsTheBoxesAndWhatWasFound()
    {
        KeptHistory history = new();
        Box box = new(0.1, 0.2, 0.3, 0.4);

        CutoutReport report = await Answering(Reports.OfCutout("cut"), history).Cutouts.CutOutAsync(new byte[] { 1 }, new CutoutRequest { Boxes = [box] });

        HistoryEntry entry = Assert.Single(history.Entries);
        Assert.Equal((WorkKind.Cutout, report.Id, "m", 640, 480), (entry.Kind, entry.Id, entry.Model, entry.Width, entry.Height));
        Assert.Equal((box, 0.25), (Assert.Single(entry.Boxes), Assert.Single(entry.Silhouettes).Coverage));
        Assert.Null(entry.Prompt);
    }

    [Fact]
    public async Task CutOut_ThatFoundNothing_RecordsNothing()
    {
        KeptHistory history = new();
        string empty = Reports.OfCutout("cut").Replace("""[{"number":1,"coverage":0.25,"sureness":null}]""", "[]", StringComparison.Ordinal);

        await Answering(empty, history).Cutouts.CutOutAsync(new byte[] { 1 });

        Assert.Empty(history.Entries);
    }

    [Fact]
    public async Task Enlarge_WithAStore_RecordsTheScale()
    {
        KeptHistory history = new();

        EnlargementReport report = await Answering(Reports.OfEnlargement("enlarged"), history).Enlargements.EnlargeAsync(new byte[] { 1 }, new EnlargementRequest { Scale = 3 });

        HistoryEntry entry = Assert.Single(history.Entries);
        Assert.Equal((WorkKind.Enlargement, report.Id, 3, 1280, 960), (entry.Kind, entry.Id, entry.Scale, entry.Width, entry.Height));
    }

    [Fact]
    public async Task CutOutAndEnlarge_ThatFailed_RecordNothing()
    {
        KeptHistory history = new();

        await Answering(Reports.OfCutout("failed"), history).Cutouts.CutOutAsync(new byte[] { 1 });
        await Answering(Reports.OfEnlargement("failed"), history).Enlargements.EnlargeAsync(new byte[] { 1 });

        Assert.Empty(history.Entries);
    }

    [Fact]
    public async Task Draw_ThatFailed_RecordsNothing()
    {
        KeptHistory history = new();
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("failed")));

        await server.Client(history: history).Drawings.DrawAsync(Lemon);

        Assert.Empty(history.Entries);
    }

    /// <summary>The pictures took minutes to make: a database that is down must not take them from their caller.</summary>
    [Fact]
    public async Task Draw_WhenTheStoreFails_StillAnswers()
    {
        RecordedLog written = new();
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client(logger: written, history: new BrokenHistory()).Drawings.DrawAsync(Lemon);

        Assert.Equal(DrawingState.Drawn, report.State);
        Assert.Contains(written.Lines, line => line.Text.Contains("history", StringComparison.Ordinal));
    }

    /// <summary>The picture is handed over, so how it was made is kept too, however late its caller gave up.</summary>
    [Fact]
    public async Task Draw_CancelledAfterItsEnd_IsRecorded()
    {
        using CancellationTokenSource source = new();
        KeptHistory history = new();
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client(history: history).Drawings.DrawAsync(Lemon, new CancelledByItsListener(source), source.Token);

        Assert.Equal(DrawingState.Drawn, report.State);
        Assert.Single(history.Entries);
    }

    [Fact]
    public async Task AddImagery_WithAStoreRegistered_UsesIt()
    {
        KeptHistory history = new();
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));
        await using ServiceProvider services = new ServiceCollection()
            .AddSingleton<IHistoryStore>(history)
            .AddImagery(
                options =>
                {
                    options.Address = "http://imagery.test";
                    options.ApiKey = "key";
                },
                client => client.ConfigurePrimaryHttpMessageHandler(() => server))
            .BuildServiceProvider();

        await services.GetRequiredService<IImageryClient>().Drawings.DrawAsync(Lemon);

        Assert.Single(history.Entries);
    }

    private static ImageryClient Drawn(IHistoryStore history) => Answering(Reports.OfDrawing("drawn"), history);

    private static ImageryClient Answering(string report, IHistoryStore history) =>
        new ScriptedServer(ScriptedServer.Answers(HttpStatusCode.OK, report)).Client(history: history);

    private sealed class KeptHistory : IHistoryStore
    {
        public List<HistoryEntry> Entries { get; } = [];

        public Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Entries.Add(entry);

            return Task.CompletedTask;
        }
    }

    private sealed class CancelledByItsListener(CancellationTokenSource source) : IProgress<DrawingReport>
    {
        public void Report(DrawingReport value) => source.Cancel();
    }

    private sealed class BrokenHistory : IHistoryStore
    {
        public Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken) => throw new TimeoutException("the database is down");
    }
}
