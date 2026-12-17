using Snail.Toolkit.Imagery.History;
using Snail.Toolkit.Imagery.Http;

namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary><see cref="IEnlargements"/> at /enlargements of the server.</summary>
internal sealed class HttpEnlargements(Transport transport, HistoryRecorder history) : IEnlargements
{
    private readonly Work<EnlargementReport> _work = new(transport, history, "enlargements", ImageryJson.Default.EnlargementReport);

    /// <inheritdoc/>
    public async Task<EnlargementReport> EnlargeAsync(
        ReadOnlyMemory<byte> picture,
        EnlargementRequest? request = null,
        IProgress<EnlargementReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        request ??= new EnlargementRequest();

        return await _work.RunAsync(
            id => StartAsync(id, picture, request, cancellationToken),
            report => HistoryEntry.Of(request, report),
            progress,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<EnlargementReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, EnlargementRequest request, CancellationToken cancellationToken = default)
    {
        PictureSize.ThrowIfTooLarge(picture);
        ArgumentNullException.ThrowIfNull(request);

        return _work.StartAsync(id, request, ImageryJson.Default.EnlargementRequest, "picture", [picture], cancellationToken);
    }

    /// <inheritdoc/>
    public Task<EnlargementReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        _work.FindAsync(id, wait, cancellationToken);

    /// <inheritdoc/>
    public Task<byte[]?> ReadPictureAsync(Guid id, PictureVariant variant = PictureVariant.Original, CancellationToken cancellationToken = default) =>
        _work.ReadFileAsync(id, variant == PictureVariant.Preview ? "picture/preview" : "picture", cancellationToken);

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => _work.TryRemoveAsync(id, cancellationToken);
}
