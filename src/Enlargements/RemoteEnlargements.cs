using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary><see cref="IEnlargements"/> at /enlargements of the server.</summary>
internal sealed class RemoteEnlargements(HttpTransport transport, HistoryRecorder history) : IEnlargements
{
    /// <inheritdoc/>
    public async Task<EnlargementReport> EnlargeAsync(
        ReadOnlyMemory<byte> picture,
        EnlargementRequest? request = null,
        IProgress<EnlargementReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Guid id = Guid.CreateVersion7();
        EnlargementRequest asked = request ?? new EnlargementRequest();

        EnlargementReport report = await transport.FollowAsync(
            token => StartAsync(id, picture, asked, token),
            followed => followed.State is EnlargementState.Waiting or EnlargementState.Enlarging,
            token => FindAsync(id, ImageryLimits.MaxWait, token),
            AddressOf(id),
            progress,
            cancellationToken).ConfigureAwait(false);

        if (report.State == EnlargementState.Enlarged)
            await history.RecordAsync(HistoryEntry.Of(asked, report), cancellationToken).ConfigureAwait(false);

        return report;
    }

    /// <inheritdoc/>
    public async Task<EnlargementReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, EnlargementRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = MultipartRequest.Of(request, ImageryJson.Default.EnlargementRequest, "picture", picture);

        return await transport.PutAsync(AddressOf(id), body, ImageryJson.Default.EnlargementReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<EnlargementReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        transport.FindAsync(AddressOf(id), wait, ImageryJson.Default.EnlargementReport, cancellationToken);

    /// <inheritdoc/>
    public Task<byte[]?> ReadPictureAsync(Guid id, PictureVariant variant = PictureVariant.Original, CancellationToken cancellationToken = default)
    {
        string address = $"{AddressOf(id)}/picture";

        return transport.FindBytesAsync(variant == PictureVariant.Preview ? $"{address}/preview" : address, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => transport.TryRemoveAsync(AddressOf(id), cancellationToken);

    private static string AddressOf(Guid id) => $"enlargements/{id:D}";
}
