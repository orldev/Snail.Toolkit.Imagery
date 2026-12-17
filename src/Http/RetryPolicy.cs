using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>Asks again a server that stopped answering, until it answers or has been silent for <paramref name="timeout"/>, and a busy one until it is free.</summary>
/// <remarks>
/// The silence is counted from the first failure and not from the question: the server may hold a question for 50 seconds
/// and a call may time out after 100, which is the default retry timeout of 60 spent before the first retry.
/// A busy server is there and says so: its refusal ends a silence, and no limit but the caller's holds for it, as none does
/// for work that stands in line.
/// </remarks>
internal sealed class RetryPolicy(TimeSpan timeout, TimeProvider time, ILogger logger)
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>The answer to <paramref name="call"/>, which is asked again after an outage or a busy server; any other error ends the calling at once.</summary>
    public async Task<T> RunAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken)
    {
        long? silentSince = null;
        bool isBusy = false;

        while (true)
        {
            try
            {
                T answer = await call().ConfigureAwait(false);

                NoteReturn(silentSince);

                return answer;
            }
            catch (ImageryException exception) when (ServerErrors.IsBusy(exception))
            {
                NoteReturn(silentSince);
                silentSince = null;

                if (!isBusy)
                    Log.IsBusy(logger, exception.Message);

                isBusy = true;
            }
            catch (Exception exception) when (IsOutage(exception, cancellationToken))
            {
                bool isFirst = silentSince is null;
                silentSince ??= time.GetTimestamp();

                if (time.GetElapsedTime(silentSince.Value) >= timeout)
                    throw;

                if (isFirst)
                    Log.WentSilent(logger, timeout, exception.Message);
            }

            await Task.Delay(RetryDelay, time, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Whether <paramref name="exception"/> says that the server is silent or breaking, and neither refuses nor was given up by the caller.</summary>
    public static bool IsOutage(Exception exception, CancellationToken cancellationToken) => exception switch
    {
        HttpRequestException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        ImageryException answered => ServerErrors.IsOutage(answered),
        _ => false
    };

    private void NoteReturn(long? silentSince)
    {
        if (silentSince is { } since)
            Log.CameBack(logger, time.GetElapsedTime(since));
    }
}
