namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>The cutouts of the server: asks for what is in a picture without the rest, follows it and reads the silhouettes.</summary>
/// <remarks>A refusal is an <see cref="ImageryException"/>.</remarks>
public interface ICutouts
{
    /// <summary>Cuts the subject out of a picture, or the things inside boxes, and waits for the end, whether it ends with silhouettes or with <see cref="WorkReport.Failure"/>.</summary>
    /// <remarks>
    /// Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>. When
    /// <paramref name="cancellationToken"/> is cancelled, the cutout is removed from the server as well.
    /// </remarks>
    /// <param name="picture">The bytes of a PNG, JPEG or WebP file within <see cref="ImageryLimits"/>.</param>
    /// <param name="request">What to cut out; the subject of the picture when null.</param>
    /// <param name="progress">Told each time the cutout is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the cutting.</param>
    Task<CutoutReport> CutOutAsync(
        ReadOnlyMemory<byte> picture,
        CutoutRequest? request = null,
        IProgress<CutoutReport>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>Asks for a cutout and answers at once; the same id with the same request and picture answers with the cutout already there.</summary>
    Task<CutoutReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, CutoutRequest request, CancellationToken cancellationToken = default);

    /// <summary>Where a cutout stands; null when the server does not know it.</summary>
    /// <param name="id">The cutout.</param>
    /// <param name="wait">How long the server may hold the answer for the state of an unfinished cutout to change, at most <see cref="ImageryLimits.MaxWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the cutting.</param>
    Task<CutoutReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>The bytes of a silhouette; null when there is no such cutout or silhouette.</summary>
    /// <remarks>Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>.</remarks>
    /// <param name="id">The cutout.</param>
    /// <param name="number">The silhouette's number within it, from 1.</param>
    /// <param name="variant">The thing on transparency, its mask, or a small JPEG.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<byte[]?> ReadSilhouetteAsync(Guid id, int number, SilhouetteVariant variant = SilhouetteVariant.Cutout, CancellationToken cancellationToken = default);

    /// <summary>Removes a cutout: stops it when it is unfinished and deletes its files; false when the server does not know it.</summary>
    Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default);
}
