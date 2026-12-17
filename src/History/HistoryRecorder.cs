using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery.History;

/// <summary>Hands finished work to the store of the program.</summary>
/// <param name="store">The store; null when the program keeps no history.</param>
/// <param name="logger">Told when the store fails.</param>
internal sealed class HistoryRecorder(IHistoryStore? store, ILogger logger)
{
    /// <summary>Records work that ended with pictures.</summary>
    public async Task RecordAsync(HistoryEntry entry, CancellationToken cancellationToken)
    {
        if (store is null)
            return;

        try
        {
            await store.AddAsync(entry, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception failure)
        {
            Log.NotRecorded(logger, entry.Kind, entry.Id, failure);
        }
    }
}
