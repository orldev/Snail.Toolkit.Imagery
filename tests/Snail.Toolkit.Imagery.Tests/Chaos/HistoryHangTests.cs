using System.Net;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery.Tests.Chaos;

/// <summary>A history store of the program that never answers, against a drawing that is already made.</summary>
public sealed class HistoryHangTests
{
    private static readonly DrawingRequest Lemon = new() { Prompt = "a lemon" };

    /// <summary>
    /// The store is given its time through a token; one that does not watch the token held the drawing, already made and paid
    /// for, from its caller for ever. The limit of the wait guards this test from hanging the run if that comes back.
    /// </summary>
    [Fact]
    public async Task Draw_WhenTheStoreIgnoresItsTimeout_StillAnswers()
    {
        RecordedLog written = new();
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        DrawingReport report = await server.Client(logger: written, history: new DeafHistory()).Drawings.DrawAsync(Lemon).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(DrawingState.Drawn, report.State);
        Assert.Contains(written.Lines, line => line.Text.Contains("history", StringComparison.Ordinal));
    }

    /// <summary>
    /// A store the wait gave up on keeps a token that can still tell it to stop. The wait and the token's own timer end after the same
    /// time, and when the wait ended first the token's source was disposed of with its timer: a store that listened wrote on, told
    /// nothing, about one time in three.
    /// </summary>
    [Fact]
    public async Task Draw_WhenTheWaitForTheStoreEnds_LeavesItsTokenAlive()
    {
        DeafHistory history = new();
        ScriptedServer server = new(ScriptedServer.Answers(HttpStatusCode.OK, Reports.OfDrawing("drawn")));

        await server.Client(history: history).Drawings.DrawAsync(Lemon).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(history.Token.WaitHandle.SafeWaitHandle.IsClosed);
    }

    /// <summary>Never answers, and keeps the token it was given without listening to it.</summary>
    private sealed class DeafHistory : IHistoryStore
    {
        public CancellationToken Token { get; private set; }

        public Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken)
        {
            Token = cancellationToken;

            return Task.Delay(Timeout.InfiniteTimeSpan, CancellationToken.None);
        }
    }
}
