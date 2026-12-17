using System.Globalization;
using Snail.Toolkit.Imagery.History;
using Snail.Toolkit.Imagery.Http;

namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary><see cref="ICutouts"/> at /cutouts of the server.</summary>
internal sealed class HttpCutouts(Transport transport, HistoryRecorder history) : ICutouts
{
    private readonly Work<CutoutReport> _work = new(transport, history, "cutouts", ImageryJson.Default.CutoutReport);

    /// <inheritdoc/>
    public async Task<CutoutReport> CutOutAsync(
        ReadOnlyMemory<byte> picture,
        CutoutRequest? request = null,
        IProgress<CutoutReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        request ??= new CutoutRequest();

        return await _work.RunAsync(
            id => StartAsync(id, picture, request, cancellationToken),
            report => HistoryEntry.Of(request, report),
            progress,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<CutoutReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, CutoutRequest request, CancellationToken cancellationToken = default)
    {
        PictureSize.ThrowIfTooLarge(picture);
        ArgumentNullException.ThrowIfNull(request);

        return _work.StartAsync(id, request, ImageryJson.Default.CutoutRequest, "picture", [picture], cancellationToken);
    }

    /// <inheritdoc/>
    public Task<CutoutReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        _work.FindAsync(id, wait, cancellationToken);

    /// <inheritdoc/>
    public Task<byte[]?> ReadSilhouetteAsync(
        Guid id,
        int number,
        SilhouetteVariant variant = SilhouetteVariant.Cutout,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string suffix = variant switch
        {
            SilhouetteVariant.Mask => "/mask",
            SilhouetteVariant.Preview => "/preview",
            _ => ""
        };

        return _work.ReadFileAsync(id, string.Create(CultureInfo.InvariantCulture, $"silhouettes/{number}{suffix}"), cancellationToken);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => _work.TryRemoveAsync(id, cancellationToken);
}
