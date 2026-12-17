using System.Net;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>The words of the server that differ from the names of the properties they are read into.</summary>
public sealed class WireTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FindCutout_InTheWordsOfTheServer_ReadsThemAll()
    {
        ScriptedServer server = new(ScriptedServer.Answers(
            HttpStatusCode.OK,
            """
            {
              "id": "0193b1f0-0000-7000-8000-000000000001", "state": "cut", "ahead": 2, "model": "m", "urgency": "normal", "width": 640, "height": 480,
              "askedAt": "2026-12-16T12:00:00Z", "keptUntil": "2026-12-16T12:00:00Z", "silhouettes": [{"number":1,"coverage":0.25,"sureness":0.9}]
            }
            """));

        CutoutReport? report = await server.Client().Cutouts.FindAsync(Guid.Empty);

        Assert.Equal((2, Noon, Noon), (report!.QueuedAhead, report.CreatedAt, report.ExpiresAt));
        Assert.Equal(0.9, Assert.Single(report.Silhouettes).Confidence);
    }

    [Fact]
    public async Task FindModel_InTheWordsOfTheServer_ReadsThemAll()
    {
        ScriptedServer server = new(ScriptedServer.Answers(
            HttpStatusCode.OK,
            """
            {
              "name": "z", "title": "Z", "purpose": "drawing", "license": "MIT", "isInstalled": false, "isDefault": false, "usualSteps": 4, "bytes": 10, "revision": "r1",
              "installation": {"askedAt":"2026-12-16T12:00:00Z","doneBytes":5,"failure":{"error":"no network","hint":null,"type":"engine"}}
            }
            """));

        ImageryModel? model = await server.Client().Models.FindAsync("z");

        Assert.Equal((4, Noon), (model!.DefaultSteps, model.Installation!.CreatedAt));
        Assert.Equal("no network", model.Installation.Failure!.Message);
    }
}
