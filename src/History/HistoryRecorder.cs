using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery.History;

/// <summary>Hands finished work to the store of the program.</summary>
/// <param name="store">The store; null when the program keeps no history.</param>
/// <param name="logger">Told when the store fails.</param>
internal sealed class HistoryRecorder(IHistoryStore? store, ILogger logger)
{
    private static readonly TimeSpan StoreTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Records work that ended with pictures.</summary>
    /// <remarks>The caller's cancelling does not reach the store: the pictures are handed over all the same, and nothing else would say how they were made.</remarks>
    public async Task RecordAsync(HistoryEntry entry)
    {
        if (store is null)
            return;

        using CancellationTokenSource timeout = new(StoreTimeout);

        try
        {
            await store.AddAsync(entry, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception failure)
        {
            Log.NotRecorded(logger, entry.Kind, entry.Id, failure);
        }
    }
}
