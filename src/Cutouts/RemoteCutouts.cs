using System.Globalization;
using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary><see cref="ICutouts"/> at /cutouts of the server.</summary>
internal sealed class RemoteCutouts(HttpTransport transport, HistoryRecorder history) : ICutouts
{
    /// <inheritdoc/>
    public async Task<CutoutReport> CutOutAsync(
        ReadOnlyMemory<byte> picture,
        CutoutRequest? request = null,
        IProgress<CutoutReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Guid id = Guid.CreateVersion7();
        CutoutRequest asked = request ?? new CutoutRequest();

        CutoutReport report = await transport.FollowAsync(
            token => StartAsync(id, picture, asked, token),
            followed => followed.State is CutoutState.Waiting or CutoutState.Cutting,
            token => FindAsync(id, ImageryLimits.MaxWait, token),
            AddressOf(id),
            progress,
            cancellationToken).ConfigureAwait(false);

        if (report.Silhouettes.Count > 0)
            await history.RecordAsync(HistoryEntry.Of(asked, report), cancellationToken).ConfigureAwait(false);

        return report;
    }

    /// <inheritdoc/>
    public async Task<CutoutReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, CutoutRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = MultipartRequest.Of(request, ImageryJson.Default.CutoutRequest, "picture", picture);

        return await transport.PutAsync(AddressOf(id), body, ImageryJson.Default.CutoutReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<CutoutReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        transport.FindAsync(AddressOf(id), wait, ImageryJson.Default.CutoutReport, cancellationToken);

    /// <inheritdoc/>
    public async Task<byte[]?> ReadSilhouetteAsync(Guid id, int number, SilhouetteVariant variant = SilhouetteVariant.Cutout, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string address = string.Create(CultureInfo.InvariantCulture, $"{AddressOf(id)}/silhouettes/{number}");
        string ending = variant switch
        {
            SilhouetteVariant.Mask => "/mask",
            SilhouetteVariant.Preview => "/preview",
            _ => ""
        };

        return await transport.FindBytesAsync(address + ending, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => transport.TryRemoveAsync(AddressOf(id), cancellationToken);

    private static string AddressOf(Guid id) => $"cutouts/{id:D}";
}
