using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Snail.Toolkit.HttpBuilder.Extensions;

namespace Snail.Toolkit.Imagery;

/// <summary>The calls every kind of work is asked for, followed, read and removed with.</summary>
/// <remarks>
/// The transport is <see cref="TypedHttpClientBase"/>, shared with the other toolkit clients; its
/// <see cref="HttpBuilderException"/> is translated here and never surfaces.
/// </remarks>
internal sealed class ServerCalls(HttpClient http, Patience patience) : TypedHttpClientBase(http)
{
    /// <remarks>Down to a tick and never with an exponent: the server reads digits with a point and refuses "1E-05".</remarks>
    private const string SecondsFormat = "0.#######";

    private static readonly TimeSpan RemovalTimeout = TimeSpan.FromSeconds(5);

    /// <summary>The answer to <paramref name="ask"/>, which is asked again while the server is silent or busy.</summary>
    public Task<T> PatientlyAsync<T>(Func<Task<T>> ask, CancellationToken cancellationToken) => patience.AskAsync(ask, cancellationToken);

    /// <summary>What is at <paramref name="address"/>.</summary>
    public Task<T> GetAsync<T>(string address, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Get(address), shape, cancellationToken);

    /// <summary>What is at <paramref name="address"/>, held by the server for up to <paramref name="wait"/>; null when there is nothing.</summary>
    public async Task<T?> FindAsync<T>(string address, TimeSpan wait, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wait, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(wait, ImageryLimits.MostWait);

        string? seconds = wait == TimeSpan.Zero ? null : wait.TotalSeconds.ToString(SecondsFormat, CultureInfo.InvariantCulture);

        try
        {
            return await ReadAsync(Get(address).Query("wait", seconds), shape, cancellationToken).ConfigureAwait(false);
        }
        catch (ImageryException refused) when (Refusals.IsAbsent(refused))
        {
            return null;
        }
    }

    /// <summary>The bytes of the file at <paramref name="address"/>, a silent server waited out; null when there is none.</summary>
    /// <remarks>The work is done and only its file is missing: given up here, the caller would have it done a second time.</remarks>
    public Task<byte[]?> FindBytesAsync(string address, CancellationToken cancellationToken) =>
        patience.AskAsync(() => FindBytesOnceAsync(address, cancellationToken), cancellationToken);

    /// <summary>Asks for what <paramref name="address"/> names, with nothing more to say about it.</summary>
    public Task<T> PutAsync<T>(string address, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Put(address), shape, cancellationToken);

    /// <summary>Asks for work as JSON.</summary>
    public Task<T> PutAsync<TRequest, T>(string address, TRequest request, JsonTypeInfo<TRequest> requestShape, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Put(address).AsJson(request, requestShape), shape, cancellationToken);

    /// <summary>Asks for work that begins with files.</summary>
    public Task<T> PutAsync<T>(string address, HttpContent body, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Put(address).Content(body), shape, cancellationToken);

    /// <summary>Asks, as JSON, for an answer that leaves nothing on the server.</summary>
    public Task<T> PostAsync<TRequest, T>(string address, TRequest request, JsonTypeInfo<TRequest> requestShape, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Post(address).AsJson(request, requestShape), shape, cancellationToken);

    /// <summary>Asks for an answer about files that leaves nothing on the server.</summary>
    public Task<T> PostAsync<T>(string address, HttpContent body, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Post(address).Content(body), shape, cancellationToken);

    /// <summary>Removes what is at <paramref name="address"/>; false when there is nothing.</summary>
    public Task<bool> TryRemoveAsync(string address, CancellationToken cancellationToken) => TryRemoveAsync(Delete(address), cancellationToken);

    /// <summary>The same, with one parameter of the address, left out when its value is null.</summary>
    public Task<bool> TryRemoveAsync(string address, string parameter, string? value, CancellationToken cancellationToken) =>
        TryRemoveAsync(Delete(address).Query(parameter, value), cancellationToken);

    /// <summary>Starts a piece of work and asks after it until it is finished; cancelled, removes it from the server.</summary>
    /// <remarks>One removed meanwhile is a refusal rather than null: somebody else removed what this call waits for.</remarks>
    /// <param name="start">Asks for the work.</param>
    /// <param name="isUnfinished">Whether a report is not the last one.</param>
    /// <param name="find">Asks where the work stands.</param>
    /// <param name="address">The address of the work.</param>
    /// <param name="progress">Told every report; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the work.</param>
    public async Task<T> FollowAsync<T>(
        Func<CancellationToken, Task<T>> start,
        Func<T, bool> isUnfinished,
        Func<CancellationToken, Task<T?>> find,
        string address,
        IProgress<T>? progress,
        CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            T report = await patience.AskAsync(() => start(cancellationToken), cancellationToken).ConfigureAwait(false);
            progress?.Report(report);

            while (isUnfinished(report))
            {
                report = await patience.AskAsync(() => find(cancellationToken), cancellationToken).ConfigureAwait(false)
                    ?? throw Refusals.Gone($"{address} was removed before it was finished.");
                progress?.Report(report);
            }

            return report;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await RemoveQuietlyAsync(address).ConfigureAwait(false);

            throw;
        }
    }

    /// <remarks>The caller has already given up: a server that does not answer now forgets the work by itself later.</remarks>
    private async Task RemoveQuietlyAsync(string address)
    {
        using CancellationTokenSource limit = new(RemovalTimeout);

        try
        {
            await TryRemoveAsync(address, limit.Token).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is HttpRequestException or OperationCanceledException or ImageryException)
        {
            return;
        }
    }

    private async Task<byte[]?> FindBytesOnceAsync(string address, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(Get(address), cancellationToken).ConfigureAwait(false);

            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ImageryException refused) when (Refusals.IsAbsent(refused))
        {
            return null;
        }
    }

    private static async Task<bool> TryRemoveAsync(IHttpRequestBuilder request, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);

            return true;
        }
        catch (ImageryException refused) when (Refusals.IsAbsent(refused))
        {
            return false;
        }
    }

    private static async Task<T> ReadAsync<T>(IHttpRequestBuilder request, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await request.SendAsync(shape, cancellationToken).ConfigureAwait(false) ?? throw new JsonException("The body is empty.");
        }
        catch (HttpBuilderException failure)
        {
            throw Refusals.Of(failure);
        }
        catch (Exception failure) when (failure is JsonException or NotSupportedException)
        {
            throw Refusals.OfUnreadable(failure);
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(IHttpRequestBuilder request, CancellationToken cancellationToken)
    {
        try
        {
            return await request.SendCheckedAsync(HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpBuilderException failure)
        {
            throw Refusals.Of(failure);
        }
    }
}
