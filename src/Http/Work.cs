using System.Text.Json.Serialization.Metadata;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>Work of one kind at its address of the server: started, followed to its end, read and removed.</summary>
/// <param name="transport">What carries the calls.</param>
/// <param name="address">Where the server keeps work of this kind, such as "drawings".</param>
/// <param name="reportType">How a report is read.</param>
internal sealed class Work<TReport>(Transport transport, string address, JsonTypeInfo<TReport> reportType)
    where TReport : WorkReport
{
    private static readonly TimeSpan RemovalTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Starts work under a new id and asks after it until it is finished; cancelled, removes it from the server.</summary>
    /// <remarks>Work removed meanwhile is an exception rather than null: somebody else removed what this call waits for.</remarks>
    /// <param name="start">Asks for the work under the id it is given.</param>
    /// <param name="progress">Told every report; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the work.</param>
    public async Task<TReport> RunAsync(Func<Guid, Task<TReport>> start, IProgress<TReport>? progress, CancellationToken cancellationToken)
    {
        Guid id = Guid.CreateVersion7();

        try
        {
            TReport report = await transport.RetryAsync(() => start(id), cancellationToken).ConfigureAwait(false);
            progress?.Report(report);

            while (!report.IsFinished)
            {
                report = await transport.RetryAsync(() => FindAsync(id, ImageryLimits.MaxWait, cancellationToken), cancellationToken).ConfigureAwait(false)
                    ?? throw ServerErrors.Gone($"{AddressOf(id)} was removed before it was finished.");
                progress?.Report(report);
            }

            return report;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await RemoveQuietlyAsync(id).ConfigureAwait(false);

            throw;
        }
    }

    /// <summary>Asks for work that is described by its request alone.</summary>
    public Task<TReport> StartAsync<TRequest>(Guid id, TRequest request, JsonTypeInfo<TRequest> requestType, CancellationToken cancellationToken) =>
        transport.PutAsync(AddressOf(id), request, requestType, reportType, cancellationToken);

    /// <summary>Asks for work that begins with files.</summary>
    /// <param name="id">The id of the work.</param>
    /// <param name="request">What to do with the files.</param>
    /// <param name="requestType">How the request is written.</param>
    /// <param name="part">What the server calls each file.</param>
    /// <param name="files">The files, in their order.</param>
    /// <param name="cancellationToken">Stops the asking.</param>
    public async Task<TReport> StartAsync<TRequest>(
        Guid id,
        TRequest request,
        JsonTypeInfo<TRequest> requestType,
        string part,
        IReadOnlyList<ReadOnlyMemory<byte>> files,
        CancellationToken cancellationToken)
    {
        using MultipartFormDataContent body = MultipartRequest.Of(request, requestType, part, files);

        return await transport.PutAsync(AddressOf(id), body, reportType, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Where the work stands; null when the server does not know it.</summary>
    public Task<TReport?> FindAsync(Guid id, TimeSpan wait, CancellationToken cancellationToken) =>
        transport.FindAsync(AddressOf(id), wait, reportType, cancellationToken);

    /// <summary>The bytes of a file of the work, a silent server waited out; null when there is none.</summary>
    public Task<byte[]?> ReadFileAsync(Guid id, string file, CancellationToken cancellationToken) =>
        transport.FindBytesAsync($"{AddressOf(id)}/{file}", cancellationToken);

    /// <summary>Removes the work; false when the server does not know it.</summary>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken) => transport.TryRemoveAsync(AddressOf(id), cancellationToken);

    /// <remarks>The caller has already given up: a server that does not answer now forgets the work by itself later.</remarks>
    private async Task RemoveQuietlyAsync(Guid id)
    {
        using CancellationTokenSource timeout = new(RemovalTimeout);

        try
        {
            await TryRemoveAsync(id, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or ImageryException)
        {
            return;
        }
    }

    private string AddressOf(Guid id) => $"{address}/{id:D}";
}
