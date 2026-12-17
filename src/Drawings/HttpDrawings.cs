using System.Globalization;
using Snail.Toolkit.Imagery.History;
using Snail.Toolkit.Imagery.Http;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary><see cref="IDrawings"/> at /drawings of the server.</summary>
internal sealed class HttpDrawings(Transport transport, HistoryRecorder history) : IDrawings
{
    private readonly Work<DrawingReport> _work = new(transport, history, "drawings", ImageryJson.Default.DrawingReport);

    /// <inheritdoc/>
    public async Task<DrawingReport> DrawAsync(DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await _work.RunAsync(
            id => StartAsync(id, request, cancellationToken),
            report => HistoryEntry.Of(request, report),
            progress,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<DrawingReport> StartAsync(Guid id, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        TextSize.ThrowIfTooLong(request.Prompt);

        return _work.StartAsync(id, request, ImageryJson.Default.DrawingRequest, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<DrawingReport> EditAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> photos,
        DrawingRequest request,
        IProgress<DrawingReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfNotPhotos(photos);
        ArgumentNullException.ThrowIfNull(request);

        return await _work.RunAsync(
            id => StartEditingAsync(id, photos, request, cancellationToken),
            report => HistoryEntry.Of(request, report, photos.Count),
            progress,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<DrawingReport> StartEditingAsync(
        Guid id,
        IReadOnlyList<ReadOnlyMemory<byte>> photos,
        DrawingRequest request,
        CancellationToken cancellationToken = default)
    {
        ThrowIfNotPhotos(photos);
        ArgumentNullException.ThrowIfNull(request);
        TextSize.ThrowIfTooLong(request.Prompt);

        return _work.StartAsync(id, request, ImageryJson.Default.DrawingRequest, "photo", photos, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<DrawingReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        _work.FindAsync(id, wait, cancellationToken);

    /// <inheritdoc/>
    public Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureVariant variant = PictureVariant.Original, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string file = string.Create(CultureInfo.InvariantCulture, $"pictures/{number}");

        return _work.ReadFileAsync(id, variant == PictureVariant.Preview ? $"{file}/preview" : file, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => _work.TryRemoveAsync(id, cancellationToken);

    /// <remarks>Checked here and not left to the server: without a photo it would draw from the words alone, and nobody would hear why.</remarks>
    private static void ThrowIfNotPhotos(IReadOnlyList<ReadOnlyMemory<byte>> photos)
    {
        ArgumentNullException.ThrowIfNull(photos);
        ArgumentOutOfRangeException.ThrowIfZero(photos.Count, nameof(photos));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(photos.Count, DrawingLimits.MaxPhotos, nameof(photos));

        foreach (ReadOnlyMemory<byte> photo in photos)
            PictureSize.ThrowIfTooLarge(photo, nameof(photos));
    }
}
