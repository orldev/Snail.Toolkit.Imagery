namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary><see cref="IEmbeddings"/> at /embeddings of the server.</summary>
internal sealed class RemoteEmbeddings(ServerCalls server) : IEmbeddings
{
    private const string Address = "embeddings";

    /// <inheritdoc/>
    public async Task<EmbeddingReport> EmbedAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> pictures,
        EmbeddingRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfNotABatch(pictures);

        return await server.PatientlyAsync(() => EmbedOnceAsync(pictures, request ?? new EmbeddingRequest(), cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<EmbeddingReport> EmbedTextAsync(TextEmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return server.PatientlyAsync(
            () => server.PostAsync(Address, request, ImageryJson.Default.TextEmbeddingRequest, ImageryJson.Default.EmbeddingReport, cancellationToken),
            cancellationToken);
    }

    private async Task<EmbeddingReport> EmbedOnceAsync(IReadOnlyList<ReadOnlyMemory<byte>> pictures, EmbeddingRequest request, CancellationToken cancellationToken)
    {
        using MultipartFormDataContent body = RequestForm.Of(request, ImageryJson.Default.EmbeddingRequest, "picture", [.. pictures]);

        return await server.PostAsync(Address, body, ImageryJson.Default.EmbeddingReport, cancellationToken).ConfigureAwait(false);
    }

    /// <remarks>Checked here and not left to the server: it may close the connection on a body that is too large, which reads as an outage and would be waited out.</remarks>
    private static void ThrowIfNotABatch(IReadOnlyList<ReadOnlyMemory<byte>> pictures)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        ArgumentOutOfRangeException.ThrowIfZero(pictures.Count, nameof(pictures));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pictures.Count, EmbeddingLimits.MostPictures, nameof(pictures));

        long bytes = pictures.Sum(picture => (long)picture.Length);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(bytes, EmbeddingLimits.MostBytes, nameof(pictures));
    }
}
