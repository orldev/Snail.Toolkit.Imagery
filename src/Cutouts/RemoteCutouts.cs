using System.Globalization;

namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary><see cref="ICutouts"/> at /cutouts of the server.</summary>
internal sealed class RemoteCutouts(ServerCalls server) : ICutouts
{
    /// <inheritdoc/>
    public async Task<CutoutReport> CutOutAsync(
        ReadOnlyMemory<byte> picture,
        CutoutRequest? request = null,
        IProgress<CutoutReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Guid id = Guid.CreateVersion7();

        return await server.FollowAsync(
            token => StartAsync(id, picture, request ?? new CutoutRequest(), token),
            report => report.State is CutoutState.Waiting or CutoutState.Cutting,
            token => FindAsync(id, ImageryLimits.MostWait, token),
            AddressOf(id),
            progress,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<CutoutReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, CutoutRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = RequestForm.Of(request, ImageryJson.Default.CutoutRequest, "picture", picture);

        return await server.PutAsync(AddressOf(id), body, ImageryJson.Default.CutoutReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<CutoutReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        server.FindAsync(AddressOf(id), wait, ImageryJson.Default.CutoutReport, cancellationToken);

    /// <inheritdoc/>
    public async Task<byte[]?> ReadSilhouetteAsync(Guid id, int number, SilhouetteForm form = SilhouetteForm.Cutout, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string address = string.Create(CultureInfo.InvariantCulture, $"{AddressOf(id)}/silhouettes/{number}");
        string ending = form switch
        {
            SilhouetteForm.Mask => "/mask",
            SilhouetteForm.Preview => "/preview",
            _ => ""
        };

        return await server.FindBytesAsync(address + ending, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => server.TryRemoveAsync(AddressOf(id), cancellationToken);

    private static string AddressOf(Guid id) => $"cutouts/{id:D}";
}
