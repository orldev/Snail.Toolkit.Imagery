using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary>The embeddings of the server: turns pictures, and words about them, into vectors that are near each other when they are alike.</summary>
/// <remarks>A refusal is an <see cref="ImageryException"/>.</remarks>
public interface IEmbeddings
{
    /// <summary>Embeds a batch of pictures and answers with their vectors.</summary>
    /// <remarks>
    /// Batches do not stand in the line of drawings and leave nothing on the server to remove. A server busy with another
    /// batch, or with work that leaves no memory for this one, is asked again until it is free, however long that takes: limit
    /// the wait with <paramref name="cancellationToken"/>. Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>.
    /// </remarks>
    /// <param name="pictures">The bytes of 1 to <see cref="EmbeddingLimits.MaxPictures"/> PNG, JPEG or WebP files, together at most <see cref="EmbeddingLimits.MaxBytes"/>; one that cannot be embedded has an <see cref="Embedding.Failure"/> and does not stop the others.</param>
    /// <param name="request">How to embed them, its <see cref="EmbeddingRequest.Model"/> one for <see cref="ModelPurpose.Embedding"/>; with the server's default when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the embedding.</param>
    Task<EmbeddingReport> EmbedAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> pictures,
        EmbeddingRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Embeds texts and answers with their vectors, to find the pictures they describe.</summary>
    /// <remarks>
    /// Waits for its turn and for a silent server as <see cref="EmbedAsync"/> does. The cosine of a text and a picture is much lower than
    /// that of two pictures, even when the text fits: order pictures by it, and do not hold it to a bound that was found for pictures.
    /// </remarks>
    /// <param name="request">The texts, and the model that embeds them, one for <see cref="ModelPurpose.Embedding"/>.</param>
    /// <param name="cancellationToken">Stops the waiting and the embedding.</param>
    Task<EmbeddingReport> EmbedTextAsync(TextEmbeddingRequest request, CancellationToken cancellationToken = default);
}
