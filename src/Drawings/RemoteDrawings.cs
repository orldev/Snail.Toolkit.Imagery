using System.Globalization;
using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary><see cref="IDrawings"/> at /drawings of the server.</summary>
internal sealed class RemoteDrawings(HttpTransport transport, HistoryRecorder history) : IDrawings
{
    /// <inheritdoc/>
    public async Task<DrawingReport> DrawAsync(DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid id = Guid.CreateVersion7();

        DrawingReport report = await FollowAsync(id, token => StartAsync(id, request, token), progress, cancellationToken).ConfigureAwait(false);

        if (report.State == DrawingState.Drawn)
            await history.RecordAsync(HistoryEntry.Of(request, report), cancellationToken).ConfigureAwait(false);

        return report;
    }

    /// <inheritdoc/>
    public Task<DrawingReport> StartAsync(Guid id, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return transport.PutAsync(AddressOf(id), request, ImageryJson.Default.DrawingRequest, ImageryJson.Default.DrawingReport, cancellationToken);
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

        Guid id = Guid.CreateVersion7();

        DrawingReport report = await FollowAsync(id, token => StartEditingAsync(id, photos, request, token), progress, cancellationToken).ConfigureAwait(false);

        if (report.State == DrawingState.Drawn)
            await history.RecordAsync(HistoryEntry.Of(request, report, photos.Count), cancellationToken).ConfigureAwait(false);

        return report;
    }

    /// <inheritdoc/>
    public async Task<DrawingReport> StartEditingAsync(Guid id, IReadOnlyList<ReadOnlyMemory<byte>> photos, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ThrowIfNotPhotos(photos);
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = MultipartRequest.Of(request, ImageryJson.Default.DrawingRequest, "photo", [.. photos]);

        return await transport.PutAsync(AddressOf(id), body, ImageryJson.Default.DrawingReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<DrawingReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        transport.FindAsync(AddressOf(id), wait, ImageryJson.Default.DrawingReport, cancellationToken);

    /// <inheritdoc/>
    public async Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureVariant variant = PictureVariant.Original, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string address = string.Create(CultureInfo.InvariantCulture, $"{AddressOf(id)}/pictures/{number}");

        return await transport.FindBytesAsync(variant == PictureVariant.Preview ? $"{address}/preview" : address, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => transport.TryRemoveAsync(AddressOf(id), cancellationToken);

    private Task<DrawingReport> FollowAsync(Guid id, Func<CancellationToken, Task<DrawingReport>> start, IProgress<DrawingReport>? progress, CancellationToken cancellationToken) =>
        transport.FollowAsync(
            start,
            report => report.State is DrawingState.Waiting or DrawingState.Drawing,
            token => FindAsync(id, ImageryLimits.MaxWait, token),
            AddressOf(id),
            progress,
            cancellationToken);

    /// <remarks>Checked here and not left to the server: without a photo it would draw from the words alone, and nobody would hear why.</remarks>
    private static void ThrowIfNotPhotos(IReadOnlyList<ReadOnlyMemory<byte>> photos)
    {
        ArgumentNullException.ThrowIfNull(photos);
        ArgumentOutOfRangeException.ThrowIfZero(photos.Count, nameof(photos));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(photos.Count, DrawingLimits.MaxPhotos, nameof(photos));
    }

    private static string AddressOf(Guid id) => $"drawings/{id:D}";
}
