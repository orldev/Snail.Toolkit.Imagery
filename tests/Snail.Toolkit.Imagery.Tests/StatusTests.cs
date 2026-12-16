using System.Net;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>How the client reads the state of the server, and an answer that is not the server's.</summary>
public sealed class StatusTests
{
    [Fact]
    public async Task GetStatus_OfTheServer_ReadsIt()
    {
        ScriptedServer server = new(ScriptedServer.Answers(
            HttpStatusCode.OK,
            """{"version":"0.1.0","client":"folio","engine":"mflux 0.24.0","isBusy":true,"waiting":2,"freeBytes":465}"""));

        ImageryStatus status = await server.Client().GetStatusAsync();

        Assert.Equal(new ImageryStatus { Version = "0.1.0", Client = "folio", Engine = "mflux 0.24.0", IsBusy = true, Waiting = 2, FreeBytes = 465 }, status);
        Assert.Equal((HttpMethod.Get, "/status"), (server.Requests[0].Method, server.Requests[0].Address));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway, "<html>bad gateway</html>")]
    [InlineData(HttpStatusCode.OK, "<html>a login page</html>")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "null")]
    public async Task GetStatus_AnsweredBySomethingElse_ThrowsAnInternalRefusal(HttpStatusCode status, string body)
    {
        ScriptedServer server = new(ScriptedServer.Answers(status, body));

        ImageryException failure = await Assert.ThrowsAsync<ImageryException>(() => server.Client().GetStatusAsync());

        Assert.Equal(RefusalTypes.Internal, failure.Refusal.Type);
    }
}
