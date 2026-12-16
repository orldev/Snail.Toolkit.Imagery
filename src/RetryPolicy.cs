using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery;

/// <summary>Asks again a server that stopped answering, until it answers or has been silent for <paramref name="limit"/>, and a busy one until it is free.</summary>
/// <remarks>
/// The silence is counted from the first failure and not from the question: the server may hold a question for 50 seconds
/// and a call may time out after 100, which is the default retry timeout of 60 spent before the first retry.
/// A busy server is there and says so: its refusal ends a silence, and no limit but the caller's holds for it, as none does
/// for work that stands in line.
/// </remarks>
internal sealed class RetryPolicy(TimeSpan limit, TimeProvider time, ILogger logger)
{
    private static readonly TimeSpan PauseBetweenTries = TimeSpan.FromSeconds(2);

    /// <summary>The answer to <paramref name="ask"/>, which is asked again after an outage or a busy server; any other refusal ends the asking at once.</summary>
    public async Task<T> AskAsync<T>(Func<Task<T>> ask, CancellationToken cancellationToken)
    {
        long? silentSince = null;
        bool isBusy = false;

        while (true)
        {
            try
            {
                T answer = await ask().ConfigureAwait(false);

                NoteReturn(silentSince);

                return answer;
            }
            catch (ImageryException refused) when (Refusals.IsBusy(refused))
            {
                NoteReturn(silentSince);
                silentSince = null;

                if (!isBusy)
                    Log.IsBusy(logger, refused.Message);

                isBusy = true;
            }
            catch (Exception failure) when (IsOutage(failure, cancellationToken))
            {
                bool isFirst = silentSince is null;
                silentSince ??= time.GetTimestamp();

                if (time.GetElapsedTime(silentSince.Value) >= limit)
                    throw;

                if (isFirst)
                    Log.WentSilent(logger, limit, failure.Message);
            }

            await Task.Delay(PauseBetweenTries, time, cancellationToken).ConfigureAwait(false);
        }
    }

    private void NoteReturn(long? silentSince)
    {
        if (silentSince is { } since)
            Log.CameBack(logger, time.GetElapsedTime(since));
    }

    private static bool IsOutage(Exception failure, CancellationToken cancellationToken) => failure switch
    {
        HttpRequestException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        ImageryException refused => Refusals.IsOutage(refused),
        _ => false
    };
}
