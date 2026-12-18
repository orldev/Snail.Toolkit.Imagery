using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery.History;

/// <summary>Hands finished work to the store of the program.</summary>
/// <param name="store">The store; null when the program keeps no history.</param>
/// <param name="time">Measures how long the store is waited for.</param>
/// <param name="logger">Told when the store fails.</param>
internal sealed class HistoryRecorder(IHistoryStore? store, TimeProvider time, ILogger logger)
{
    private static readonly TimeSpan StoreTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Records work that ended with pictures.</summary>
    /// <remarks>
    /// The caller's cancelling does not reach the store: the pictures are handed over all the same, and nothing else would say how
    /// they were made. The token asks the store to stop after <see cref="StoreTimeout"/>, and the wait ends then whether it listens
    /// or not: a store that ignored its token held the finished pictures from their caller for ever. The token keeps the wall clock,
    /// since the tests' clock fires every timer at once and would cancel a store that does listen; only the wait is measured on
    /// <c>time</c>.
    /// </remarks>
    public async Task RecordAsync(HistoryEntry entry)
    {
        if (store is null)
            return;

        CancellationTokenSource timeout = new(StoreTimeout);
        Task? adding = null;

        try
        {
            adding = store.AddAsync(entry, timeout.Token);
            await adding.WaitAsync(StoreTimeout, time).ConfigureAwait(false);
        }
        catch (Exception failure)
        {
            Log.NotRecorded(logger, entry.Kind, entry.Id, failure);
        }
        finally
        {
            Release(timeout, adding);
        }
    }

    /// <remarks>
    /// The wait and the token end after the same time on two clocks, and the wait often ends first: the source of a store still at
    /// work is disposed of when the store ends, so that its timer is not taken away before it tells the store to stop.
    /// </remarks>
    private static void Release(CancellationTokenSource timeout, Task? adding)
    {
        if (adding is null || adding.IsCompleted)
        {
            timeout.Dispose();

            return;
        }

        _ = adding.ContinueWith(_ => timeout.Dispose(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }
}
