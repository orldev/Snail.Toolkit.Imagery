using System.Globalization;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary><see cref="IDrawings"/> at /drawings of the server.</summary>
internal sealed class RemoteDrawings(ServerCalls server) : IDrawings
{
    /// <inheritdoc/>
    public async Task<DrawingReport> DrawAsync(DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid id = Guid.CreateVersion7();

        return await FollowAsync(id, token => StartAsync(id, request, token), progress, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<DrawingReport> StartAsync(Guid id, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return server.PutAsync(AddressOf(id), request, ImageryJson.Default.DrawingRequest, ImageryJson.Default.DrawingReport, cancellationToken);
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

        return await FollowAsync(id, token => StartEditingAsync(id, photos, request, token), progress, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<DrawingReport> StartEditingAsync(Guid id, IReadOnlyList<ReadOnlyMemory<byte>> photos, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ThrowIfNotPhotos(photos);
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = RequestForm.Of(request, ImageryJson.Default.DrawingRequest, "photo", [.. photos]);

        return await server.PutAsync(AddressOf(id), body, ImageryJson.Default.DrawingReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<DrawingReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        server.FindAsync(AddressOf(id), wait, ImageryJson.Default.DrawingReport, cancellationToken);

    /// <inheritdoc/>
    public async Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureForm form = PictureForm.Original, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string address = string.Create(CultureInfo.InvariantCulture, $"{AddressOf(id)}/pictures/{number}");

        return await server.FindBytesAsync(form == PictureForm.Preview ? $"{address}/preview" : address, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => server.TryRemoveAsync(AddressOf(id), cancellationToken);

    private Task<DrawingReport> FollowAsync(Guid id, Func<CancellationToken, Task<DrawingReport>> start, IProgress<DrawingReport>? progress, CancellationToken cancellationToken) =>
        server.FollowAsync(
            start,
            report => report.State is DrawingState.Waiting or DrawingState.Drawing,
            token => FindAsync(id, ImageryLimits.MostWait, token),
            AddressOf(id),
            progress,
            cancellationToken);

    /// <remarks>Checked here and not left to the server: without a photo it would draw from the words alone, and nobody would hear why.</remarks>
    private static void ThrowIfNotPhotos(IReadOnlyList<ReadOnlyMemory<byte>> photos)
    {
        ArgumentNullException.ThrowIfNull(photos);
        ArgumentOutOfRangeException.ThrowIfZero(photos.Count, nameof(photos));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(photos.Count, DrawingLimits.MostPhotos, nameof(photos));
    }

    private static string AddressOf(Guid id) => $"drawings/{id:D}";
}
