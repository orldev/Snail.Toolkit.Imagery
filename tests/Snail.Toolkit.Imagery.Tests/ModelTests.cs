using System.Net;
using System.Text.Json;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>How the client reads, installs and removes the models of the server.</summary>
public sealed class ModelTests
{
    [Fact]
    public async Task GetModels_OfTheServer_ReadsThem()
    {
        ScriptedServer server = new(ScriptedServer.Answers(
            HttpStatusCode.OK,
            """[{"name":"flux2-klein-4b","title":"FLUX.2 klein 4B","purpose":"drawing","license":"Apache-2.0","isInstalled":true,"isDefault":true,"usualSteps":4,"bytes":15,"revision":"r1","usedBy":["folio"]}]"""));

        ImageryModel model = Assert.Single(await server.Client().Models.GetAllAsync());

        Assert.True(model.IsInstalled);
        Assert.Equal(["folio"], model.UsedBy);
        Assert.Empty(model.SharedWith);
        Assert.Null(model.UnusedSince);
        Assert.Equal((ModelPurpose.Drawing, 4), (model.Purpose, model.DefaultSteps));
    }

    [Fact]
    public async Task FindModel_Unknown_IsNull()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NotFound, Reports.Missing));

        Assert.Null(await server.Client().Models.FindAsync("a/b"));
        Assert.Equal("/models/a%2Fb", server.Requests[0].Address);
    }

    [Fact]
    public async Task InstallModel_UntilInstalled_ReportsHowFarItIs()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfModelOnItsWay(0)),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfModelOnItsWay(9)),
            ScriptedServer.IsGone(),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfInstalledModel()));
        RecordedProgress<ImageryModel> heard = new();

        ImageryModel model = await server.Client().Models.InstallAsync("z", heard);

        Assert.True(model.IsInstalled);
        Assert.Equal([0, 9, null], heard.Reports.Select(model => model.Installation?.DoneBytes));
        Assert.Equal((HttpMethod.Put, "/models/z"), (server.Requests[0].Method, server.Requests[0].Address));
        Assert.Equal((HttpMethod.Get, "/models/z?wait=10"), (server.Requests[1].Method, server.Requests[1].Address));
    }

    [Fact]
    public async Task InstallModel_WhenItFails_AnswersWithTheFailure()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfModelOnItsWay(0)),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfModelOnItsWay(5, "no network")));

        ImageryModel model = await server.Client().Models.InstallAsync("z");

        Assert.Equal("no network", model.Installation!.Failure!.Message);
    }

    /// <summary>The model is neither there nor on its way: somebody removed it, and answering with it would read as success.</summary>
    [Fact]
    public async Task InstallModel_StoppedBySomebodyElse_SaysSo()
    {
        ScriptedServer server = new(
            ScriptedServer.Answers(HttpStatusCode.Accepted, Reports.OfModelOnItsWay(0)),
            ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfAbsentModel()));

        ImageryException refused = await Assert.ThrowsAsync<ImageryException>(() => server.Client().Models.InstallAsync("z"));

        Assert.Equal(ErrorTypes.NotFound, refused.Error.Type);
    }

    /// <summary>A full disk answers with a status of 507, which is no outage: asking for the whole retry timeout would only delay the answer.</summary>
    [Fact]
    public async Task InstallModel_WithoutRoomForIt_SaysSoAtOnce()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.InsufficientStorage, """{"error":"The disk is full.","hint":null,"type":"noSpace"}"""));

        ImageryException refused = await Assert.ThrowsAsync<ImageryException>(() => server.Client().Models.InstallAsync("z"));

        Assert.Equal(ErrorTypes.NoSpace, refused.Error.Type);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(false, "/models/z")]
    [InlineData(true, "/models/z?evenIfUsed=true")]
    public async Task TryRemoveModel_AsksAsItIsTold(bool evenIfUsed, string address)
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.NoContent));

        Assert.True(await server.Client().Models.TryRemoveAsync("z", evenIfUsed));
        Assert.Equal((HttpMethod.Delete, address), (server.Requests[0].Method, server.Requests[0].Address));
    }

    [Fact]
    public async Task AddModel_WithItsRepositoryAlone_SendsNothingElse()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.Created, Reports.OfAbsentModel()));

        ImageryModel model = await server.Client().Models.AddAsync(new ModelAddition { Repository = "a/z" });

        Assert.Equal("z", model.Name);
        Assert.Equal((HttpMethod.Post, "/models", """{"repository":"a/z"}"""), server.Requests[0]);
    }

    [Fact]
    public async Task AddModel_OfAPurposeAndABase_SendsBoth()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfAbsentModel()));

        await server.Client().Models.AddAsync(new ModelAddition { Repository = "a/z", Purpose = ModelPurpose.Editing, BaseModel = "b/y" });

        Assert.Equal("""{"repository":"a/z","purpose":"editing","baseModel":"b/y"}""", server.Requests[0].Body);
    }

    [Fact]
    public async Task GetUnlisted_OfTheServer_ReadsThem()
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, """[{"repository":"a/z","bytes":12000000000}]"""));

        Assert.Equal([new UnlistedModel("a/z", 12_000_000_000)], await server.Client().Models.GetUnlistedAsync());
        Assert.Equal("/models/unlisted", server.Requests[0].Address);
    }

    /// <summary>The words stand twice, at the enum for the JSON of a program and in the converter of this client: a purpose added to one alone fails here.</summary>
    [Theory]
    [MemberData(nameof(Purposes))]
    public async Task Purpose_OfEveryKind_IsReadAndWrittenByItsOwnWord(ModelPurpose purpose, string word)
    {
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfInstalledModel(word)));

        ImageryModel model = await server.Client().Models.AddAsync(new ModelAddition { Repository = "a/b", Purpose = purpose });

        Assert.Equal(purpose, model.Purpose);
        Assert.Contains($"\"purpose\":\"{word}\"", server.Requests[0].Body, StringComparison.Ordinal);
    }

    public static TheoryData<ModelPurpose, string> Purposes()
    {
        TheoryData<ModelPurpose, string> purposes = [];

        foreach (ModelPurpose purpose in Enum.GetValues<ModelPurpose>())
            purposes.Add(purpose, JsonSerializer.Serialize(purpose).Trim('"'));

        return purposes;
    }
}
