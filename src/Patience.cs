using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery;

/// <summary>Asks a server that stopped answering again, until it answers or has been silent for <paramref name="limit"/>.</summary>
/// <remarks>
/// The silence is counted from the first failure and not from the question: the server may hold a question for 50 seconds
/// and a call may time out after 100, which is the default patience of 60 spent before the first retry.
/// </remarks>
internal sealed class Patience(TimeSpan limit, TimeProvider time, ILogger logger)
{
    private static readonly TimeSpan PauseBetweenTries = TimeSpan.FromSeconds(2);

    /// <summary>The answer to <paramref name="ask"/>, which is asked again after an outage; a refusal ends the asking at once.</summary>
    public async Task<T> AskAsync<T>(Func<Task<T>> ask, CancellationToken cancellationToken)
    {
        long? silentSince = null;

        while (true)
        {
            try
            {
                T answer = await ask().ConfigureAwait(false);

                if (silentSince is { } since)
                    Log.CameBack(logger, time.GetElapsedTime(since));

                return answer;
            }
            catch (Exception failure) when (IsOutage(failure, cancellationToken))
            {
                bool isFirst = silentSince is null;
                silentSince ??= time.GetTimestamp();

                if (time.GetElapsedTime(silentSince.Value) >= limit)
                    throw;

                if (isFirst)
                    Log.WentSilent(logger, limit, failure.Message);

                await Task.Delay(PauseBetweenTries, time, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static bool IsOutage(Exception failure, CancellationToken cancellationToken) => failure switch
    {
        HttpRequestException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        ImageryException refused => Refusals.IsOutage(refused),
        _ => false
    };
}
