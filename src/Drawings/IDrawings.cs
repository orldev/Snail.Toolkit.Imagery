using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>The drawings of the server: asks for them in words or with photos, follows them and reads their pictures.</summary>
/// <remarks>A refusal is an <see cref="ImageryException"/>.</remarks>
public interface IDrawings
{
    /// <summary>Draws from words and waits for the end, whether it ends with pictures or with <see cref="WorkReport.Failure"/>.</summary>
    /// <remarks>
    /// Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>. When
    /// <paramref name="cancellationToken"/> is cancelled, the drawing is removed from the server as well.
    /// </remarks>
    /// <param name="request">What to draw.</param>
    /// <param name="progress">Told each time the drawing is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the drawing.</param>
    Task<DrawingReport> DrawAsync(DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Asks for a drawing and answers at once; the same id with the same request answers with the drawing already there.</summary>
    Task<DrawingReport> StartAsync(Guid id, DrawingRequest request, CancellationToken cancellationToken = default);

    /// <summary>Draws from photos and words about them, and waits for the end, whether it ends with pictures or with <see cref="WorkReport.Failure"/>.</summary>
    /// <remarks>
    /// What comes of it is a drawing like any other: <see cref="FindAsync"/>, <see cref="ReadPictureAsync"/> and
    /// <see cref="TryRemoveAsync"/> take its id. Outages and cancelling are met as in <see cref="DrawAsync"/>.
    /// </remarks>
    /// <param name="photos">The bytes of 1 to <see cref="DrawingLimits.MaxPhotos"/> PNG, JPEG or WebP files within <see cref="ImageryLimits"/>; the words may call them the first, the second and so on.</param>
    /// <param name="request">What to make of them; its <see cref="DrawingRequest.Model"/> is one for <see cref="ModelPurpose.Editing"/>.</param>
    /// <param name="progress">Told each time the drawing is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the drawing.</param>
    Task<DrawingReport> EditAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> photos,
        DrawingRequest request,
        IProgress<DrawingReport>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>Asks for a drawing from photos and answers at once; the same id with the same request and photos answers with the drawing already there.</summary>
    Task<DrawingReport> StartEditingAsync(
        Guid id,
        IReadOnlyList<ReadOnlyMemory<byte>> photos,
        DrawingRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Where a drawing stands; null when the server does not know it.</summary>
    /// <param name="id">The drawing.</param>
    /// <param name="wait">How long the server may hold the answer for the state of an unfinished drawing to change, at most <see cref="ImageryLimits.MaxWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the drawing.</param>
    Task<DrawingReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>The bytes of a picture; null when there is no such drawing or picture.</summary>
    /// <remarks>Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>.</remarks>
    /// <param name="id">The drawing.</param>
    /// <param name="number">The picture's number within it, from 1.</param>
    /// <param name="variant">The PNG as drawn, or a small JPEG.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureVariant variant = PictureVariant.Original, CancellationToken cancellationToken = default);

    /// <summary>Removes a drawing: stops it when it is unfinished and deletes its pictures; false when the server does not know it.</summary>
    Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default);
}
