using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Snail.Toolkit.HttpBuilder.Extensions;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>The calls everything on the server is asked for, read and removed with.</summary>
/// <remarks>
/// The transport is <see cref="TypedHttpClientBase"/>, shared with the other toolkit clients; its
/// <see cref="HttpBuilderException"/> is translated here and never surfaces.
/// </remarks>
internal sealed class Transport(HttpClient http, RetryPolicy retryPolicy) : TypedHttpClientBase(http)
{
    /// <remarks>Down to a tick and never with an exponent: the server reads digits with a point and refuses "1E-05".</remarks>
    private const string SecondsFormat = "0.#######";

    /// <summary>The answer to <paramref name="call"/>, which is asked again while the server is silent or busy.</summary>
    public Task<T> RetryAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken) => retryPolicy.RunAsync(call, cancellationToken);

    /// <summary>What is at <paramref name="address"/>.</summary>
    public Task<T> GetAsync<T>(string address, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Get(address), answerType, cancellationToken);

    /// <summary>What is at <paramref name="address"/>, held by the server for up to <paramref name="wait"/>; null when there is nothing.</summary>
    public async Task<T?> FindAsync<T>(string address, TimeSpan wait, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wait, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(wait, ImageryLimits.MaxWait);

        string? seconds = wait == TimeSpan.Zero ? null : wait.TotalSeconds.ToString(SecondsFormat, CultureInfo.InvariantCulture);

        try
        {
            return await ReadAsync(Get(address).Query("wait", seconds), answerType, cancellationToken).ConfigureAwait(false);
        }
        catch (ImageryException exception) when (ServerErrors.IsAbsent(exception))
        {
            return null;
        }
    }

    /// <summary>The bytes of the file at <paramref name="address"/>, a silent server waited out; null when there is none.</summary>
    /// <remarks>The work is done and only its file is missing: given up here, the caller would have it done a second time.</remarks>
    public Task<byte[]?> FindBytesAsync(string address, CancellationToken cancellationToken) =>
        retryPolicy.RunAsync(() => FindBytesOnceAsync(address, cancellationToken), cancellationToken);

    /// <summary>Asks for what <paramref name="address"/> names, with nothing more to say about it.</summary>
    public Task<T> PutAsync<T>(string address, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Put(address), answerType, cancellationToken);

    /// <summary>Asks for work as JSON.</summary>
    public Task<T> PutAsync<TRequest, T>(string address, TRequest request, JsonTypeInfo<TRequest> requestType, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Put(address).AsJson(request, requestType), answerType, cancellationToken);

    /// <summary>Asks for work that begins with files.</summary>
    public Task<T> PutAsync<T>(string address, HttpContent body, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Put(address).Content(body), answerType, cancellationToken);

    /// <summary>Asks, as JSON, for an answer that leaves nothing on the server.</summary>
    public Task<T> PostAsync<TRequest, T>(string address, TRequest request, JsonTypeInfo<TRequest> requestType, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Post(address).AsJson(request, requestType), answerType, cancellationToken);

    /// <summary>Asks for an answer about files that leaves nothing on the server.</summary>
    public Task<T> PostAsync<T>(string address, HttpContent body, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class =>
        ReadAsync(Post(address).Content(body), answerType, cancellationToken);

    /// <summary>Removes what is at <paramref name="address"/>; false when there is nothing.</summary>
    public Task<bool> TryRemoveAsync(string address, CancellationToken cancellationToken) => TryRemoveAsync(Delete(address), cancellationToken);

    /// <summary>The same, with one parameter of the address, left out when its value is null.</summary>
    public Task<bool> TryRemoveAsync(string address, string parameter, string? value, CancellationToken cancellationToken) =>
        TryRemoveAsync(Delete(address).Query(parameter, value), cancellationToken);

    private async Task<byte[]?> FindBytesOnceAsync(string address, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(Get(address), cancellationToken).ConfigureAwait(false);

            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ImageryException exception) when (ServerErrors.IsAbsent(exception))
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
        catch (ImageryException exception) when (ServerErrors.IsAbsent(exception))
        {
            return false;
        }
    }

    private static async Task<T> ReadAsync<T>(IHttpRequestBuilder request, JsonTypeInfo<T> answerType, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await request.SendAsync(answerType, cancellationToken).ConfigureAwait(false) ?? throw new JsonException("The body is empty.");
        }
        catch (HttpBuilderException exception)
        {
            throw ServerErrors.Of(exception);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            throw ServerErrors.OfUnreadable(exception);
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(IHttpRequestBuilder request, CancellationToken cancellationToken)
    {
        try
        {
            return await request.SendCheckedAsync(HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpBuilderException exception)
        {
            throw ServerErrors.Of(exception);
        }
    }
}
