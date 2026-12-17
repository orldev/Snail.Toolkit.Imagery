namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary>The enlargements of the server: asks for a larger picture, follows it and reads it.</summary>
/// <remarks>A refusal is an <see cref="ImageryException"/>.</remarks>
public interface IEnlargements
{
    /// <summary>Makes a picture larger, its details drawn anew by a model, and waits for the end, whether it ends enlarged or with <see cref="WorkReport.Failure"/>.</summary>
    /// <remarks>
    /// What is transparent comes back on white. Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>.
    /// When <paramref name="cancellationToken"/> is cancelled, the enlargement is removed from the server as well.
    /// </remarks>
    /// <param name="picture">The bytes of a PNG, JPEG or WebP file within <see cref="ImageryLimits"/>, small enough for the result to be within <see cref="EnlargementLimits.MaxPixels"/>.</param>
    /// <param name="request">How to enlarge it; twice when null.</param>
    /// <param name="progress">Told each time the enlargement is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the enlarging.</param>
    Task<EnlargementReport> EnlargeAsync(
        ReadOnlyMemory<byte> picture,
        EnlargementRequest? request = null,
        IProgress<EnlargementReport>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>Asks for an enlargement and answers at once; the same id with the same request and picture answers with the enlargement already there.</summary>
    Task<EnlargementReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, EnlargementRequest request, CancellationToken cancellationToken = default);

    /// <summary>Where an enlargement stands; null when the server does not know it.</summary>
    /// <param name="id">The enlargement.</param>
    /// <param name="wait">How long the server may hold the answer for the state of an unfinished enlargement to change, at most <see cref="ImageryLimits.MaxWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the enlarging.</param>
    Task<EnlargementReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>The bytes of the larger picture; null when there is no such enlargement or it is not finished.</summary>
    /// <remarks>Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>.</remarks>
    /// <param name="id">The enlargement.</param>
    /// <param name="variant">The PNG as made, or a small JPEG.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<byte[]?> ReadPictureAsync(Guid id, PictureVariant variant = PictureVariant.Original, CancellationToken cancellationToken = default);

    /// <summary>Removes an enlargement: stops it when it is unfinished and deletes its files; false when the server does not know it.</summary>
    Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default);
}
