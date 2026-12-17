using Snail.Toolkit.Imagery.Http;

namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary><see cref="IEmbeddings"/> at /embeddings of the server.</summary>
internal sealed class HttpEmbeddings(Transport transport) : IEmbeddings
{
    private const string Address = "embeddings";

    /// <inheritdoc/>
    public async Task<EmbeddingReport> EmbedAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> pictures,
        EmbeddingRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfNotBatch(pictures);
        request ??= new EmbeddingRequest();

        return await transport.RetryAsync(() => EmbedOnceAsync(pictures, request, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<EmbeddingReport> EmbedTextAsync(TextEmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        TextSize.ThrowIfTooLong(request.Texts);

        return transport.RetryAsync(
            () => transport.PostAsync(Address, request, ImageryJson.Default.TextEmbeddingRequest, ImageryJson.Default.EmbeddingReport, cancellationToken),
            cancellationToken);
    }

    private async Task<EmbeddingReport> EmbedOnceAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> pictures,
        EmbeddingRequest request,
        CancellationToken cancellationToken)
    {
        using MultipartFormDataContent body = MultipartRequest.Of(request, ImageryJson.Default.EmbeddingRequest, "picture", pictures);

        return await transport.PostAsync(Address, body, ImageryJson.Default.EmbeddingReport, cancellationToken).ConfigureAwait(false);
    }

    /// <remarks>Checked here and not left to the server: it may close the connection on a body that is too large, which reads as an outage and would be waited out.</remarks>
    private static void ThrowIfNotBatch(IReadOnlyList<ReadOnlyMemory<byte>> pictures)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        ArgumentOutOfRangeException.ThrowIfZero(pictures.Count, nameof(pictures));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pictures.Count, EmbeddingLimits.MaxPictures, nameof(pictures));

        long bytes = pictures.Sum(picture => (long)picture.Length);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(bytes, EmbeddingLimits.MaxBytes, nameof(pictures));
    }
}
